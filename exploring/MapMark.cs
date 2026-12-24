using Godot;

namespace VoxelTown;

/// <summary>Where an old map leads.</summary>
/// <param name="Name">Of the ruin.</param>
/// <param name="Chest">The old chest there.</param>
public sealed record MapMark(string Name, Vector3I Chest)
{
    public Godot.Collections.Dictionary Export() => new() { ["name"] = Name, ["x"] = Chest.X, ["y"] = Chest.Y, ["z"] = Chest.Z };

    public static MapMark Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault("name", ""),
        new Vector3I(data.GetValueOrDefault("x", 0), data.GetValueOrDefault("y", 0), data.GetValueOrDefault("z", 0)));
}
