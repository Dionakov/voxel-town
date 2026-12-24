using Godot;

namespace VoxelTown;

/// <summary>The place that an old map leads to.</summary>
/// <param name="Name">The name of the ruin.</param>
/// <param name="Chest">The position of the old chest in that ruin.</param>
public sealed record MapMark(string Name, Vector3I Chest)
{
    public Godot.Collections.Dictionary Export() => new() { ["name"] = Name, ["x"] = Chest.X, ["y"] = Chest.Y, ["z"] = Chest.Z };

    public static MapMark Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault("name", ""),
        new Vector3I(data.GetValueOrDefault("x", 0), data.GetValueOrDefault("y", 0), data.GetValueOrDefault("z", 0)));
}
