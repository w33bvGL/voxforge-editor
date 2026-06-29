using System.Numerics;
using VoxForge.Core.Voxels;

namespace VoxForge.Core.Meshing;

/// <summary>
/// Greedy mesher (DESIGN.md → "Greedy Meshing"): culls hidden faces, then merges adjacent coplanar
/// faces of the same voxel type into the largest possible quads — cutting triangle count by 50–90%
/// versus one quad per face, which is what keeps both the viewport and the exported glTF lean.
/// </summary>
/// <remarks>
/// Six directional passes (±X, ±Y, ±Z). Each chunk only emits faces for its own solid voxels and
/// reads neighbours through the <see cref="ChunkMap"/>, so seams are culled and never double-emitted.
/// A later <c>BinaryGreedyMesher</c> can replace this behind <see cref="IChunkMesher"/> unchanged.
/// </remarks>
public sealed class GreedyMesher : IChunkMesher
{
    private const int N = Chunk.Size;

    [ThreadStatic] private static MeshBuilder? _builder;
    [ThreadStatic] private static VoxelType[]? _mask;
    [ThreadStatic] private static bool[]? _used;

    public MeshData Mesh(ChunkMap map, ChunkPos pos)
    {
        if (!map.Chunks.TryGetValue(pos, out var chunk) || chunk.IsEmpty)
            return MeshData.Empty;

        var builder = _builder ??= new MeshBuilder();
        var mask = _mask ??= new VoxelType[N * N];
        var used = _used ??= new bool[N * N];
        builder.Clear();

        int ox = pos.X * N, oy = pos.Y * N, oz = pos.Z * N;
        var origin = new[] { ox, oy, oz };

        for (var d = 0; d < 3; d++)
        {
            var u = (d + 1) % 3;
            var v = (d + 2) % 3;

            foreach (var sign in stackalloc[] { 1, -1 })
            {
                var normal = Axis(d, sign);

                for (var di = 0; di < N; di++)
                {
                    BuildMask(map, origin, d, u, v, di, sign, mask);
                    Array.Clear(used, 0, used.Length);
                    EmitQuads(builder, origin, d, u, v, di, sign, normal, mask, used);
                }
            }
        }

        return builder.Build();
    }

    /// <summary>Fills <paramref name="mask"/> with the voxels whose face along (d,sign) is exposed.</summary>
    private static void BuildMask(ChunkMap map, int[] origin, int d, int u, int v, int di, int sign, VoxelType[] mask)
    {
        Span<int> local = stackalloc int[3];
        Span<int> neighbour = stackalloc int[3];
        local[d] = di;

        for (var vv = 0; vv < N; vv++)
        {
            for (var uu = 0; uu < N; uu++)
            {
                local[u] = uu;
                local[v] = vv;
                var current = map.GetVoxel(origin[0] + local[0], origin[1] + local[1], origin[2] + local[2]);

                VoxelType face;
                if (current.IsAir)
                {
                    face = VoxelType.Air;
                }
                else
                {
                    neighbour[0] = origin[0] + local[0];
                    neighbour[1] = origin[1] + local[1];
                    neighbour[2] = origin[2] + local[2];
                    neighbour[d] += sign;
                    var blocker = map.GetVoxel(neighbour[0], neighbour[1], neighbour[2]);
                    face = blocker.IsAir ? current : VoxelType.Air;
                }

                mask[uu + vv * N] = face;
            }
        }
    }

    /// <summary>Greedy-merges equal faces in the mask into maximal rectangles and emits them.</summary>
    private static void EmitQuads(
        MeshBuilder builder, int[] origin, int d, int u, int v, int di, int sign,
        Vector3 normal, VoxelType[] mask, bool[] used)
    {
        // Voxel spans [di, di+1) along d; the +face sits at di+1, the -face at di.
        var faceD = origin[d] + di + (sign > 0 ? 1 : 0);

        for (var j = 0; j < N; j++)
        {
            for (var i = 0; i < N;)
            {
                var cell = i + j * N;
                var type = mask[cell];
                if (type.IsAir || used[cell])
                {
                    i++;
                    continue;
                }

                // Extend width along u, then height along v while the type matches and stays free.
                var w = 1;
                while (i + w < N && !used[cell + w] && mask[cell + w] == type)
                    w++;

                var h = 1;
                var grew = true;
                while (j + h < N && grew)
                {
                    for (var k = 0; k < w; k++)
                    {
                        var probe = (i + k) + (j + h) * N;
                        if (used[probe] || mask[probe] != type)
                        {
                            grew = false;
                            break;
                        }
                    }
                    if (grew) h++;
                }

                for (var dy = 0; dy < h; dy++)
                    for (var dx = 0; dx < w; dx++)
                        used[(i + dx) + (j + dy) * N] = true;

                float u0 = origin[u] + i, u1 = origin[u] + i + w;
                float v0 = origin[v] + j, v1 = origin[v] + j + h;
                var a = Corner(d, u, v, faceD, u0, v0);
                var b = Corner(d, u, v, faceD, u1, v0);
                var c = Corner(d, u, v, faceD, u1, v1);
                var e = Corner(d, u, v, faceD, u0, v1);
                builder.AddQuad(a, b, c, e, normal, type.Color);

                i += w;
            }
        }
    }

    private static Vector3 Corner(int d, int u, int v, float dVal, float uVal, float vVal)
    {
        Span<float> c = stackalloc float[3];
        c[d] = dVal;
        c[u] = uVal;
        c[v] = vVal;
        return new Vector3(c[0], c[1], c[2]);
    }

    private static Vector3 Axis(int d, int sign) => d switch
    {
        0 => new Vector3(sign, 0, 0),
        1 => new Vector3(0, sign, 0),
        _ => new Vector3(0, 0, sign),
    };

    /// <summary>Meshes every solid chunk into one combined mesh — convenient for export/whole-scene draws.</summary>
    public MeshData MeshAll(ChunkMap map)
    {
        var vertices = new List<MeshVertex>();
        var indices = new List<uint>();
        foreach (var pos in map.Chunks.Keys)
        {
            var part = Mesh(map, pos);
            if (part.IsEmpty)
                continue;
            var baseIndex = (uint)vertices.Count;
            vertices.AddRange(part.Vertices);
            foreach (var idx in part.Indices)
                indices.Add(baseIndex + idx);
        }
        return vertices.Count == 0 ? MeshData.Empty : new MeshData([.. vertices], [.. indices]);
    }
}
