using System.Numerics;

namespace VoxForge.Core;

/// <summary>A world-space ray. The camera produces one per pointer position; tools cast it.</summary>
public readonly record struct Ray(Vector3 Origin, Vector3 Direction)
{
    public Vector3 At(float t) => Origin + Direction * t;
}
