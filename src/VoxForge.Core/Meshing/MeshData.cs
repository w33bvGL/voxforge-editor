using System.Numerics;
using System.Runtime.InteropServices;

namespace VoxForge.Core.Meshing;

/// <summary>
/// One mesh vertex in the renderer-friendly layout: world position, face normal, packed RGBA.
/// (DESIGN.md describes a future bit-packed uint64 vertex; this explicit layout is the clear,
/// correct first form — the mesher is the only thing that would change to adopt packing.)
/// Sequential layout is required: the renderer uploads <c>MeshVertex[]</c> straight into a GL
/// buffer and maps attribute pointers by byte offset (12 + 12 + 4 = 28-byte stride).
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MeshVertex(Vector3 Position, Vector3 Normal, uint Color);

/// <summary>An indexed triangle mesh: the output of meshing and the input to upload/export.</summary>
public sealed class MeshData(MeshVertex[] vertices, uint[] indices)
{
    public static MeshData Empty { get; } = new([], []);

    public MeshVertex[] Vertices { get; } = vertices;

    public uint[] Indices { get; } = indices;

    public int VertexCount => Vertices.Length;

    public int IndexCount => Indices.Length;

    public int TriangleCount => Indices.Length / 3;

    public bool IsEmpty => Indices.Length == 0;
}

/// <summary>Growable accumulator for building a <see cref="MeshData"/>, reused per chunk remesh.</summary>
public sealed class MeshBuilder
{
    private readonly List<MeshVertex> _vertices = [];
    private readonly List<uint> _indices = [];

    public int VertexCount => _vertices.Count;

    public void Clear()
    {
        _vertices.Clear();
        _indices.Clear();
    }

    /// <summary>Adds a quad as two triangles. Corners must wind CCW about <paramref name="normal"/>.</summary>
    public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, uint color)
    {
        var baseIndex = (uint)_vertices.Count;
        _vertices.Add(new MeshVertex(a, normal, color));
        _vertices.Add(new MeshVertex(b, normal, color));
        _vertices.Add(new MeshVertex(c, normal, color));
        _vertices.Add(new MeshVertex(d, normal, color));
        _indices.Add(baseIndex);
        _indices.Add(baseIndex + 1);
        _indices.Add(baseIndex + 2);
        _indices.Add(baseIndex);
        _indices.Add(baseIndex + 2);
        _indices.Add(baseIndex + 3);
    }

    public MeshData Build() =>
        _vertices.Count == 0 ? MeshData.Empty : new MeshData([.. _vertices], [.. _indices]);
}
