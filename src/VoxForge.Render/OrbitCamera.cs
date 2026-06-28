using System.Numerics;
using VoxForge.Core;

namespace VoxForge.Render;

/// <summary>
/// Turntable camera (DESIGN.md → "Орбитальная камера"): orbits a target by yaw/pitch, dollies in
/// and out, and pans. Avalonia-agnostic — the viewport feeds it pointer deltas and asks for the
/// view/projection matrices and screen→world rays, so the same camera works under any host.
/// </summary>
public sealed class OrbitCamera
{
    private const float MinPitch = -1.55f; // ~±89° — avoids the look-at up-vector flipping
    private const float MaxPitch = 1.55f;

    public Vector3 Target { get; set; } = Vector3.Zero;
    public float Distance { get; set; } = 48f;
    public float Yaw { get; set; } = 0.7f;
    public float Pitch { get; set; } = 0.6f;
    public float FieldOfViewDegrees { get; set; } = 50f;
    public float NearPlane { get; set; } = 0.05f;
    public float FarPlane { get; set; } = 5000f;
    public float AspectRatio { get; set; } = 1f;

    public Vector3 Forward
    {
        get
        {
            var cp = MathF.Cos(Pitch);
            return -new Vector3(cp * MathF.Sin(Yaw), MathF.Sin(Pitch), cp * MathF.Cos(Yaw));
        }
    }

    public Vector3 Eye => Target - Forward * Distance;

    public Matrix4x4 View => Matrix4x4.CreateLookAt(Eye, Target, Vector3.UnitY);

    public Matrix4x4 Projection => Matrix4x4.CreatePerspectiveFieldOfView(
        FieldOfViewDegrees * MathF.PI / 180f, MathF.Max(AspectRatio, 0.01f), NearPlane, FarPlane);

    /// <summary>Row-vector view·projection, ready to upload to GL untransposed (Silk.NET convention).</summary>
    public Matrix4x4 ViewProjection => View * Projection;

    public void Orbit(float deltaYaw, float deltaPitch)
    {
        Yaw += deltaYaw;
        Pitch = Math.Clamp(Pitch + deltaPitch, MinPitch, MaxPitch);
    }

    /// <summary>Positive <paramref name="amount"/> dollies in. Distance is kept in a sane range.</summary>
    public void Dolly(float amount) =>
        Distance = Math.Clamp(Distance * MathF.Exp(-amount * 0.12f), 1.5f, 4000f);

    /// <summary>Pans the target in the camera plane; deltas are in pixels, scaled by distance.</summary>
    public void Pan(float dxPixels, float dyPixels, float viewportHeight)
    {
        var worldPerPixel = 2f * Distance * MathF.Tan(FieldOfViewDegrees * MathF.PI / 360f) / MathF.Max(viewportHeight, 1f);
        var right = Vector3.Normalize(Vector3.Cross(Forward, Vector3.UnitY));
        var up = Vector3.Normalize(Vector3.Cross(right, Forward));
        Target += (-right * dxPixels + up * dyPixels) * worldPerPixel;
    }

    /// <summary>Frames an axis-aligned box so it comfortably fills the view.</summary>
    public void Frame(Vector3 min, Vector3 max)
    {
        Target = (min + max) * 0.5f;
        var radius = MathF.Max((max - min).Length() * 0.5f, 1f);
        Distance = radius / MathF.Sin(FieldOfViewDegrees * MathF.PI / 360f) * 1.1f;
    }

    /// <summary>Unprojects a pixel position into a world-space ray (for voxel picking).</summary>
    public Ray ScreenPointToRay(float pixelX, float pixelY, float viewportWidth, float viewportHeight)
    {
        var ndcX = 2f * pixelX / MathF.Max(viewportWidth, 1f) - 1f;
        var ndcY = 1f - 2f * pixelY / MathF.Max(viewportHeight, 1f);

        Matrix4x4.Invert(ViewProjection, out var inv);
        var nearW = Vector4.Transform(new Vector4(ndcX, ndcY, -1f, 1f), inv);
        var farW = Vector4.Transform(new Vector4(ndcX, ndcY, 1f, 1f), inv);
        var near = new Vector3(nearW.X, nearW.Y, nearW.Z) / nearW.W;
        var far = new Vector3(farW.X, farW.Y, farW.Z) / farW.W;
        return new Ray(near, Vector3.Normalize(far - near));
    }
}
