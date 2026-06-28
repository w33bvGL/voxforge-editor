using System;
using System.Collections.Concurrent;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Rendering;
using VoxForge.App.Editor;
using VoxForge.App.ViewModels.Editor;
using VoxForge.Core;
using VoxForge.Core.Voxels;
using VoxForge.Render;

namespace VoxForge.App.Controls;

/// <summary>
/// The 3D editing surface. Hosts the Silk.NET <see cref="VoxelSceneRenderer"/> inside Avalonia's
/// <see cref="OpenGlControlBase"/>, routes pointer input to either the orbit camera or the active
/// tool, and bridges the threading boundary: voxel edits + meshing happen on the UI thread (so they
/// never race the data model), and only the finished mesh upload + draw run on the GL render thread.
/// </summary>
/// <remarks>
/// Implements <see cref="ICustomHitTest"/>: <see cref="OpenGlControlBase"/> presents its GL surface
/// through the compositor and emits no hit-test geometry, so without this Avalonia's hit-tester never
/// routes pointer events here — clicks, drags and hover would all silently no-op.
/// </remarks>
public sealed class ViewportControl : OpenGlControlBase, ICustomHitTest
{
    public static readonly StyledProperty<VoxelWorkspace?> WorkspaceProperty =
        AvaloniaProperty.Register<ViewportControl, VoxelWorkspace?>(nameof(Workspace));

    public static readonly StyledProperty<EditorToolKind> ActiveToolProperty =
        AvaloniaProperty.Register<ViewportControl, EditorToolKind>(nameof(ActiveTool), EditorToolKind.Paint);

    public static readonly StyledProperty<bool> ShowGridProperty =
        AvaloniaProperty.Register<ViewportControl, bool>(nameof(ShowGrid), true);

    public static readonly StyledProperty<bool> ShowAxesProperty =
        AvaloniaProperty.Register<ViewportControl, bool>(nameof(ShowAxes), true);

    // Outputs other controls (status bar, nav gizmo) bind to.
    public static readonly StyledProperty<double> CameraYawProperty =
        AvaloniaProperty.Register<ViewportControl, double>(nameof(CameraYaw));

    public static readonly StyledProperty<double> CameraPitchProperty =
        AvaloniaProperty.Register<ViewportControl, double>(nameof(CameraPitch));

    public static readonly StyledProperty<string> HoverTextProperty =
        AvaloniaProperty.Register<ViewportControl, string>(nameof(HoverText), "—");

    public static readonly StyledProperty<int> TriangleCountProperty =
        AvaloniaProperty.Register<ViewportControl, int>(nameof(TriangleCount));

    private readonly OrbitCamera _camera = new();
    private readonly RenderOptions _options = new();
    private readonly ConcurrentQueue<(ChunkPos Pos, Core.Meshing.MeshData Mesh)> _uploads = new();
    private VoxelSceneRenderer? _renderer;
    private VoxelWorkspace? _attached;

    private enum DragMode { None, Orbit, Pan, Paint, Erase, Box }
    private DragMode _drag;
    private Point _last;
    private (int X, int Y, int Z)? _boxStart;
    private int _frameLog;

    // ── Diagnostics ──────────────────────────────────────────────────────────────────────────
    // OutputType is WinExe → no console on Windows, so also append to a file next to the exe.
    private static readonly string LogPath = Path.Combine(AppContext.BaseDirectory, "voxforge-gl.log");
    private static bool _logReset;

    internal static void Log(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
        try { Console.Error.WriteLine("[GL] " + line); } catch { /* no console */ }
        try
        {
            if (!_logReset) { File.WriteAllText(LogPath, ""); _logReset = true; }
            File.AppendAllText(LogPath, line + Environment.NewLine);
        }
        catch { /* ignore IO issues */ }
    }

    public ViewportControl()
    {
        Focusable = true;
        ClipToBounds = true;
    }

    public VoxelWorkspace? Workspace
    {
        get => GetValue(WorkspaceProperty);
        set => SetValue(WorkspaceProperty, value);
    }

    public EditorToolKind ActiveTool
    {
        get => GetValue(ActiveToolProperty);
        set => SetValue(ActiveToolProperty, value);
    }

    public bool ShowGrid { get => GetValue(ShowGridProperty); set => SetValue(ShowGridProperty, value); }

    public bool ShowAxes { get => GetValue(ShowAxesProperty); set => SetValue(ShowAxesProperty, value); }

    public double CameraYaw { get => GetValue(CameraYawProperty); private set => SetValue(CameraYawProperty, value); }

    public double CameraPitch { get => GetValue(CameraPitchProperty); private set => SetValue(CameraPitchProperty, value); }

    public string HoverText { get => GetValue(HoverTextProperty); private set => SetValue(HoverTextProperty, value); }

    public int TriangleCount { get => GetValue(TriangleCountProperty); private set => SetValue(TriangleCountProperty, value); }

    /// <summary>Raised when the colour picker samples a voxel, so the palette UI can follow.</summary>
    public event Action<uint>? ColorPicked;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WorkspaceProperty)
            Attach(change.GetNewValue<VoxelWorkspace?>());
        else if (change.Property == ShowGridProperty)
            _options.ShowGrid = ShowGrid;
        else if (change.Property == ShowAxesProperty)
            _options.ShowAxes = ShowAxes;
    }

    private void Attach(VoxelWorkspace? workspace)
    {
        if (_attached is not null)
            _attached.GeometryChanged -= OnGeometryChanged;

        _attached = workspace;
        if (workspace is null)
            return;

        workspace.GeometryChanged += OnGeometryChanged;
        _options.GridSize = new System.Numerics.Vector3(workspace.Width, workspace.Height, workspace.Depth);
        var (min, max) = workspace.FramingBounds();
        _camera.Frame(min, max);
        PublishCamera();
        QueueAllChunks();
    }

    private void OnGeometryChanged()
    {
        // UI thread: mesh the dirty chunks now (no race with edits), hand uploads to the GL thread.
        if (_attached is null)
            return;
        foreach (var pos in _attached.Map.DirtyChunks.ToArray())
            _uploads.Enqueue((pos, _attached.Mesher.Mesh(_attached.Map, pos)));
        _attached.Map.ClearDirty();
        RequestNextFrameRendering();
    }

    private void QueueAllChunks()
    {
        if (_attached is null)
            return;
        foreach (var pos in _attached.Map.Chunks.Keys)
            _uploads.Enqueue((pos, _attached.Mesher.Mesh(_attached.Map, pos)));
        _attached.Map.ClearDirty();
        RequestNextFrameRendering();
    }

    // ── GL lifecycle ─────────────────────────────────────────────────────────────────────────

    protected override void OnOpenGlInit(GlInterface gl)
    {
        Log($"OnOpenGlInit: GlVersion.Type={GlVersion.Type} {GlVersion.Major}.{GlVersion.Minor}, " +
            $"GL_VERSION='{gl.GetString(0x1F02)}', GL_RENDERER='{gl.GetString(0x1F01)}', " +
            $"GL_VENDOR='{gl.GetString(0x1F00)}', GLSL='{gl.GetString(0x8B8C)}'");
        try
        {
            _renderer = new VoxelSceneRenderer();
            _renderer.Initialize(name => gl.GetProcAddress(name), GlVersion.Type == GlProfileType.OpenGLES, Log);
            Log($"Renderer initialized. Workspace={(_attached is null ? "null" : "set")}, " +
                $"chunks={_attached?.Map.Chunks.Count ?? -1}, voxels={_attached?.VoxelCount ?? -1}");
            QueueAllChunks();
        }
        catch (Exception ex)
        {
            Log($"!! OnOpenGlInit FAILED: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            _renderer = null;
        }
    }

    protected override void OnOpenGlDeinit(GlInterface gl)
    {
        Log("OnOpenGlDeinit");
        _renderer?.Dispose();
        _renderer = null;
    }

    protected override void OnOpenGlRender(GlInterface gl, int fb)
    {
        if (_renderer is null)
        {
            if (_frameLog++ < 3) Log("OnOpenGlRender: renderer is null (init failed) — nothing to draw");
            return;
        }

        try
        {
            var scaling = (VisualRoot as TopLevel)?.RenderScaling ?? 1.0;
            _renderer.SetViewportSize((int)(Bounds.Width * scaling), (int)(Bounds.Height * scaling));

            while (_uploads.TryDequeue(out var upload))
                _renderer.SyncChunk(upload.Pos, upload.Mesh);

            _renderer.Render(_camera, _options, fb);
            TriangleCount = _renderer.TriangleCount;

            if (_frameLog++ < 3)
                Log($"OnOpenGlRender frame#{_frameLog}: fb={fb}, bounds={Bounds.Width:0}x{Bounds.Height:0}, " +
                    $"scaling={scaling}, drawCalls={_renderer.DrawCalls}, tris={TriangleCount}, glError={_renderer.LastGlError}");
        }
        catch (Exception ex)
        {
            if (_frameLog++ < 5) Log($"!! OnOpenGlRender FAILED: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
        }
    }

    // ── Input ────────────────────────────────────────────────────────────────────────────────

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        if (_attached is null)
            return;

        var point = e.GetCurrentPoint(this);
        _last = point.Position;
        var props = point.Properties;

        if (props.IsRightButtonPressed) { _drag = DragMode.Orbit; }
        else if (props.IsMiddleButtonPressed) { _drag = DragMode.Pan; }
        else if (props.IsLeftButtonPressed) { BeginLeftAction(point.Position); }

        e.Pointer.Capture(this);
        RequestNextFrameRendering();
    }

    private void BeginLeftAction(Point position)
    {
        var ray = RayAt(position);
        switch (ActiveTool)
        {
            case EditorToolKind.Paint:
                _attached!.BeginStroke();
                Place(_attached.PlacementCell(ray));
                _drag = DragMode.Paint;
                break;
            case EditorToolKind.Eraser:
                _attached!.BeginStroke();
                EraseAt(_attached.EraseCell(ray));
                _drag = DragMode.Erase;
                break;
            case EditorToolKind.Box:
                _boxStart = _attached!.PlacementCell(ray);
                _drag = DragMode.Box;
                break;
            case EditorToolKind.Fill:
                var cell = _attached!.SolidCell(ray) ?? _attached.PlacementCell(ray);
                if (cell is { } c)
                    _attached.FloodFill(c);
                break;
            case EditorToolKind.Picker:
                if (_attached!.SolidCell(ray) is { } pick)
                {
                    var color = _attached.Map.GetVoxel(pick.X, pick.Y, pick.Z).Color;
                    _attached.ActiveVoxel = _attached.ActiveVoxel with { Color = color };
                    ColorPicked?.Invoke(color);
                }
                break;
            default:
                _drag = DragMode.None; // Select / Move / Bone — behaviour lands with those phases
                break;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_attached is null)
            return;

        var position = e.GetCurrentPoint(this).Position;
        var dx = position.X - _last.X;
        var dy = position.Y - _last.Y;
        _last = position;

        switch (_drag)
        {
            case DragMode.Orbit:
                _camera.Orbit((float)(-dx * 0.01), (float)(-dy * 0.01));
                PublishCamera();
                break;
            case DragMode.Pan:
                _camera.Pan((float)dx, (float)dy, (float)Bounds.Height);
                break;
            case DragMode.Paint:
                Place(_attached.PlacementCell(RayAt(position)));
                break;
            case DragMode.Erase:
                EraseAt(_attached.EraseCell(RayAt(position)));
                break;
            default:
                UpdateHover(position);
                break;
        }

        if (_drag != DragMode.None)
            RequestNextFrameRendering();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_attached is not null)
        {
            switch (_drag)
            {
                case DragMode.Paint:
                    _attached.CommitStroke("Paint");
                    break;
                case DragMode.Erase:
                    _attached.CommitStroke("Erase");
                    break;
                case DragMode.Box when _boxStart is { } start:
                    if (_attached.PlacementCell(RayAt(e.GetCurrentPoint(this).Position)) is { } end)
                        _attached.FillBox(start, end);
                    _boxStart = null;
                    break;
            }
        }

        _drag = DragMode.None;
        e.Pointer.Capture(null);
        RequestNextFrameRendering();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        _camera.Dolly((float)e.Delta.Y);
        RequestNextFrameRendering();
    }

    public void FrameCamera()
    {
        if (_attached is null)
            return;
        var (min, max) = _attached.FramingBounds();
        _camera.Frame(min, max);
        PublishCamera();
        RequestNextFrameRendering();
    }

    private void Place((int X, int Y, int Z)? cell)
    {
        if (cell is { } c)
            _attached!.StrokePaint(c);
        _options.HighlightVoxel = cell;
    }

    private void EraseAt((int X, int Y, int Z)? cell)
    {
        if (cell is { } c)
            _attached!.StrokeErase(c);
        _options.HighlightVoxel = cell;
    }

    private void UpdateHover(Point position)
    {
        var ray = RayAt(position);
        var cell = ActiveTool == EditorToolKind.Eraser || ActiveTool == EditorToolKind.Picker || ActiveTool == EditorToolKind.Fill
            ? _attached!.SolidCell(ray) ?? _attached.PlacementCell(ray)
            : _attached!.PlacementCell(ray);
        _options.HighlightVoxel = cell;
        HoverText = cell is { } c ? $"{c.X}, {c.Y}, {c.Z}" : "—";
        RequestNextFrameRendering();
    }

    private Ray RayAt(Point p) => _camera.ScreenPointToRay((float)p.X, (float)p.Y, (float)Bounds.Width, (float)Bounds.Height);

    /// <summary>The GL surface is hit-test-opaque across its whole extent (point is control-local).</summary>
    public bool HitTest(Point point) => new Rect(Bounds.Size).Contains(point);

    private void PublishCamera()
    {
        CameraYaw = _camera.Yaw;
        CameraPitch = _camera.Pitch;
    }
}
