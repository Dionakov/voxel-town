using Godot;

namespace VoxelTown;

/// <summary>Goods that pioneers take along to start a town.</summary>
[Tool]
[GlobalClass]
public partial class Supply : Resource
{
    [Export]
    public StringName ItemId { get; set; } = null!;
    /// <summary>The most that they take. They take less if their town can't spare that many.</summary>
    [Export]
    public int Count { get; set; } = 1;
}
