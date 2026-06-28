using System.Numerics;
using System.Runtime.InteropServices;
using Silk.NET.OpenGL;
using VoxForge.Core.Meshing;
using VoxForge.Core.Voxels;

namespace VoxForge.Render;

/// <summary>
/// The OpenGL voxel renderer (DESIGN.md → "Рендер-пайплайн"). Owns one GPU buffer set per chunk and
/// redraws the scene each frame with simple directional shading plus an overlay pass for the ground
/// grid, world axes and the tool hover highlight. It knows nothing about Avalonia: the host hands it
/// a GL proc-address loader, the surface size, an <see cref="OrbitCamera"/> and <see cref="RenderOptions"/>.
/// </summary>
public sealed class VoxelSceneRenderer : IDisposable
{
    // Shader bodies are version-agnostic; Initialize prepends the right #version header for the
    // context Avalonia actually gave us. This matters because Avalonia defaults to ANGLE (OpenGL ES)
    // on Windows — a desktop "#version 330 core" shader fails to compile there, OnOpenGlInit throws,
    // and the viewport renders blank. GLES 3.0 ("#version 300 es" + precision qualifiers) supports
    // everything this renderer uses (VAOs, layout qualifiers, in/out, integer uniforms).
    private const string VertexBody = """
        layout(location = 0) in vec3 aPos;
        layout(location = 1) in vec3 aNormal;
        layout(location = 2) in vec4 aColor;
        uniform mat4 uViewProj;
        out vec3 vNormal;
        out vec4 vColor;
        void main()
        {
            gl_Position = uViewProj * vec4(aPos, 1.0);
            vNormal = aNormal;
            vColor = aColor;
        }
        """;

    private const string FragmentBody = """
        in vec3 vNormal;
        in vec4 vColor;
        out vec4 FragColor;
        uniform int uUnlit;
        uniform vec3 uLightDir;
        void main()
        {
            if (uUnlit == 1) { FragColor = vColor; return; }
            vec3 n = normalize(vNormal);
            float diff = max(dot(n, normalize(uLightDir)), 0.0);
            float ambient = 0.46 + 0.12 * n.y;            // top a touch brighter, bottom darker
            float light = clamp(ambient + 0.55 * diff, 0.0, 1.25);
            FragColor = vec4(vColor.rgb * light, vColor.a);
        }
        """;

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct LineVertex(Vector3 Position, uint Color);

    private sealed record GpuMesh(uint Vao, uint Vbo, uint Ebo, int IndexCount);

    private const uint AxisX = 0xFF2233EE; // R-dominant (R|G<<8|B<<16|A<<24)
    private const uint AxisY = 0xFF33CC44;
    private const uint AxisZ = 0xFFEE6622;
    private const uint GridThin = 0xFF332A26;
    private const uint GridBold = 0xFF4A3F38;
    private const uint Highlight = 0xFFFFFFFF;

    private readonly Dictionary<ChunkPos, GpuMesh> _chunks = [];

    private GL _gl = null!;
    private GlShader _shader = null!;
    private uint _lineVao;
    private uint _lineVbo;
    private int _lineCount;
    private string _lineState = "";
    private int _width = 1;
    private int _height = 1;
    private uint _depthRbo;
    private int _depthW;
    private int _depthH;
    private int _depthFb = -1;
    private bool _initialized;
    private Action<string>? _log;

    public int TriangleCount { get; private set; }

    public int DrawCalls => _chunks.Count;

    public bool IsInitialized => _initialized;

    /// <summary>Last value read from <c>glGetError</c> during <see cref="Render"/> (0 = GL_NO_ERROR).</summary>
    public uint LastGlError { get; private set; }

    public unsafe void Initialize(Func<string, nint> getProcAddress, bool isGles = false, Action<string>? log = null)
    {
        _log = log;
        _gl = GL.GetApi(getProcAddress);

        var header = isGles
            ? "#version 300 es\nprecision highp float;\nprecision highp int;\n"
            : "#version 330 core\n";
        _log?.Invoke($"Compiling shaders (isGles={isGles}, header='{header.Replace("\n", " ")}')");
        _shader = new GlShader(_gl, header + VertexBody, header + FragmentBody);
        _log?.Invoke("Shaders compiled + linked OK");

        _lineVao = _gl.GenVertexArray();
        _lineVbo = _gl.GenBuffer();
        _gl.BindVertexArray(_lineVao);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _lineVbo);
        _gl.EnableVertexAttribArray(0);
        _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, (uint)sizeof(LineVertex), (void*)0);
        _gl.EnableVertexAttribArray(2);
        _gl.VertexAttribPointer(2, 4, VertexAttribPointerType.UnsignedByte, true, (uint)sizeof(LineVertex), (void*)12);
        _gl.BindVertexArray(0);

        _initialized = true;
    }

    public void SetViewportSize(int width, int height)
    {
        _width = Math.Max(width, 1);
        _height = Math.Max(height, 1);
    }

    /// <summary>Uploads (or replaces, or drops if empty) the GPU mesh for one chunk.</summary>
    public unsafe void SyncChunk(ChunkPos pos, MeshData mesh)
    {
        if (mesh.IsEmpty)
        {
            RemoveChunk(pos);
            return;
        }

        if (!_chunks.TryGetValue(pos, out var gpu))
        {
            gpu = new GpuMesh(_gl.GenVertexArray(), _gl.GenBuffer(), _gl.GenBuffer(), 0);
            _gl.BindVertexArray(gpu.Vao);
            _gl.BindBuffer(BufferTargetARB.ArrayBuffer, gpu.Vbo);
            _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, gpu.Ebo);
            _gl.EnableVertexAttribArray(0);
            _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, (uint)sizeof(MeshVertex), (void*)0);
            _gl.EnableVertexAttribArray(1);
            _gl.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, (uint)sizeof(MeshVertex), (void*)12);
            _gl.EnableVertexAttribArray(2);
            _gl.VertexAttribPointer(2, 4, VertexAttribPointerType.UnsignedByte, true, (uint)sizeof(MeshVertex), (void*)24);
        }
        else
        {
            _gl.BindVertexArray(gpu.Vao);
            _gl.BindBuffer(BufferTargetARB.ArrayBuffer, gpu.Vbo);
            _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, gpu.Ebo);
        }

        fixed (MeshVertex* v = mesh.Vertices)
            _gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(mesh.Vertices.Length * sizeof(MeshVertex)), v, BufferUsageARB.DynamicDraw);
        fixed (uint* i = mesh.Indices)
            _gl.BufferData(BufferTargetARB.ElementArrayBuffer, (nuint)(mesh.Indices.Length * sizeof(uint)), i, BufferUsageARB.DynamicDraw);
        _gl.BindVertexArray(0);

        _chunks[pos] = gpu with { IndexCount = mesh.IndexCount };
        RecomputeStats();
    }

    public void RemoveChunk(ChunkPos pos)
    {
        if (!_chunks.Remove(pos, out var gpu))
            return;
        _gl.DeleteVertexArray(gpu.Vao);
        _gl.DeleteBuffer(gpu.Vbo);
        _gl.DeleteBuffer(gpu.Ebo);
        RecomputeStats();
    }

    /// <summary>
    /// Avalonia's <c>OpenGlControlBase</c> hands us a colour-only framebuffer — it has no depth
    /// attachment, so with depth-testing enabled a software GL stack (llvmpipe under WSLg) rejects
    /// every fragment and the viewport renders blank. Attach our own depth renderbuffer to its FBO,
    /// resizing it whenever the surface does. Mirrors the Avalonia ControlCatalog GL sample.
    /// </summary>
    public void EnsureDepthBuffer(int framebuffer, int width, int height)
    {
        if (_depthRbo != 0 && width == _depthW && height == _depthH && framebuffer == _depthFb)
            return;

        _depthW = width;
        _depthH = height;
        _depthFb = framebuffer;
        if (_depthRbo == 0)
            _depthRbo = _gl.GenRenderbuffer();

        _gl.BindRenderbuffer(RenderbufferTarget.Renderbuffer, _depthRbo);
        _gl.RenderbufferStorage(RenderbufferTarget.Renderbuffer, InternalFormat.DepthComponent24, (uint)width, (uint)height);
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, (uint)framebuffer);
        _gl.FramebufferRenderbuffer(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, RenderbufferTarget.Renderbuffer, _depthRbo);
        _gl.BindRenderbuffer(RenderbufferTarget.Renderbuffer, 0);
    }

    public unsafe void Render(OrbitCamera camera, RenderOptions options, int framebuffer)
    {
        camera.AspectRatio = (float)_width / _height;

        EnsureDepthBuffer(framebuffer, _width, _height);
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, (uint)framebuffer);
        _gl.Viewport(0, 0, (uint)_width, (uint)_height);
        var bg = options.BackgroundColor;
        _gl.ClearColor(bg.X, bg.Y, bg.Z, 1f);
        _gl.Clear((uint)(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit));
        _gl.Enable(EnableCap.DepthTest);
        _gl.Disable(EnableCap.CullFace); // greedy quads are already inside-culled; two-sided is safe

        _shader.Use();
        _shader.SetMatrix("uViewProj", camera.ViewProjection);
        _shader.SetVector3("uLightDir", Vector3.Normalize(new Vector3(0.45f, 1f, 0.65f)));

        _shader.SetInt("uUnlit", 0);
        foreach (var gpu in _chunks.Values)
        {
            _gl.BindVertexArray(gpu.Vao);
            _gl.DrawElements(PrimitiveType.Triangles, (uint)gpu.IndexCount, DrawElementsType.UnsignedInt, (void*)0);
        }

        DrawOverlay(options);
        _gl.BindVertexArray(0);

        LastGlError = (uint)_gl.GetError();
        if (LastGlError != 0)
            _log?.Invoke($"glGetError=0x{LastGlError:X} after Render (chunks={_chunks.Count}, lines={_lineCount})");
    }

    private void DrawOverlay(RenderOptions options)
    {
        RebuildLinesIfNeeded(options);
        if (_lineCount == 0)
            return;
        _shader.SetInt("uUnlit", 1);
        _gl.BindVertexArray(_lineVao);
        _gl.DrawArrays(PrimitiveType.Lines, 0, (uint)_lineCount);
    }

    private unsafe void RebuildLinesIfNeeded(RenderOptions o)
    {
        var hv = o.HighlightVoxel;
        var state = $"{o.ShowGrid}|{o.ShowAxes}|{o.GridSize}|{hv}";
        if (state == _lineState)
            return;
        _lineState = state;

        var verts = new List<LineVertex>();
        int w = (int)o.GridSize.X, h = (int)o.GridSize.Y, d = (int)o.GridSize.Z;

        if (o.ShowGrid)
        {
            for (var x = 0; x <= w; x++)
            {
                var c = x % 8 == 0 ? GridBold : GridThin;
                verts.Add(new LineVertex(new Vector3(x, 0, 0), c));
                verts.Add(new LineVertex(new Vector3(x, 0, d), c));
            }
            for (var z = 0; z <= d; z++)
            {
                var c = z % 8 == 0 ? GridBold : GridThin;
                verts.Add(new LineVertex(new Vector3(0, 0, z), c));
                verts.Add(new LineVertex(new Vector3(w, 0, z), c));
            }
        }

        if (o.ShowAxes)
        {
            verts.Add(new LineVertex(Vector3.Zero, AxisX));
            verts.Add(new LineVertex(new Vector3(w, 0, 0), AxisX));
            verts.Add(new LineVertex(Vector3.Zero, AxisY));
            verts.Add(new LineVertex(new Vector3(0, h, 0), AxisY));
            verts.Add(new LineVertex(Vector3.Zero, AxisZ));
            verts.Add(new LineVertex(new Vector3(0, 0, d), AxisZ));
        }

        if (hv is { } cell)
            AddWireCube(verts, cell.X, cell.Y, cell.Z, Highlight);

        _lineCount = verts.Count;
        var array = verts.ToArray();
        _gl.BindVertexArray(_lineVao);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _lineVbo);
        fixed (LineVertex* p = array)
            _gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(array.Length * sizeof(LineVertex)), p, BufferUsageARB.DynamicDraw);
        _gl.BindVertexArray(0);
    }

    private static void AddWireCube(List<LineVertex> verts, int x, int y, int z, uint color)
    {
        Span<Vector3> c =
        [
            new(x, y, z), new(x + 1, y, z), new(x + 1, y, z + 1), new(x, y, z + 1),
            new(x, y + 1, z), new(x + 1, y + 1, z), new(x + 1, y + 1, z + 1), new(x, y + 1, z + 1),
        ];
        int[] edges = [0, 1, 1, 2, 2, 3, 3, 0, 4, 5, 5, 6, 6, 7, 7, 4, 0, 4, 1, 5, 2, 6, 3, 7];
        foreach (var e in edges)
            verts.Add(new LineVertex(c[e], color));
    }

    private void RecomputeStats()
    {
        var indices = 0;
        foreach (var gpu in _chunks.Values)
            indices += gpu.IndexCount;
        TriangleCount = indices / 3;
    }

    public void Dispose()
    {
        if (!_initialized)
            return;
        foreach (var gpu in _chunks.Values)
        {
            _gl.DeleteVertexArray(gpu.Vao);
            _gl.DeleteBuffer(gpu.Vbo);
            _gl.DeleteBuffer(gpu.Ebo);
        }
        _chunks.Clear();
        _gl.DeleteVertexArray(_lineVao);
        _gl.DeleteBuffer(_lineVbo);
        if (_depthRbo != 0)
        {
            _gl.DeleteRenderbuffer(_depthRbo);
            _depthRbo = 0;
        }
        _shader.Dispose();
        _initialized = false;
    }
}
