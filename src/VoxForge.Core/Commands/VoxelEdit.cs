using VoxForge.Core.Voxels;

namespace VoxForge.Core.Commands;

/// <summary>A single cell's before/after pair — the atom every edit command is built from.</summary>
public readonly record struct VoxelEdit(int X, int Y, int Z, VoxelType Before, VoxelType After);
