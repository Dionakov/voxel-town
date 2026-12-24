namespace VoxelTown;

/// <summary>
/// What ChunkMesher built: one set of arrays per surface, each with its own material. Plain data,
/// so a worker can hand it to the main thread. Arrays are indexed by Mesh.ARRAY_*, or empty.
/// </summary>
public class ChunkSurfaces(Godot.Collections.Array? blockArrays = null, Godot.Collections.Array? plantArrays = null, Godot.Collections.Array? waterArrays = null)
{
    public Godot.Collections.Array Blocks { get; } = blockArrays ?? [];
    public Godot.Collections.Array Plants { get; } = plantArrays ?? [];
    public Godot.Collections.Array Water { get; } = waterArrays ?? [];

    public bool IsEmpty() => Blocks.Count == 0 && Plants.Count == 0 && Water.Count == 0;
}
