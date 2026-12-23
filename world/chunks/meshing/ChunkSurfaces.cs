using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// What ChunkMesher built: one set of arrays per surface, each with its own material. Plain data,
/// so a worker can hand it to the main thread. Arrays are indexed by Mesh.ARRAY_*, or empty.
/// </summary>
public class ChunkSurfaces
{
    public Godot.Collections.Array Blocks { get; set; }
    public Godot.Collections.Array Plants { get; set; }
    public Godot.Collections.Array Water { get; set; }

    public ChunkSurfaces(Godot.Collections.Array blockArrays = null, Godot.Collections.Array plantArrays = null, Godot.Collections.Array waterArrays = null)
    {
        blockArrays ??= [];
        plantArrays ??= [];
        waterArrays ??= [];
        Blocks = blockArrays;
        Plants = plantArrays;
        Water = waterArrays;
    }

    public bool IsEmpty() => Blocks.Count == 0 && Plants.Count == 0 && Water.Count == 0;
}
