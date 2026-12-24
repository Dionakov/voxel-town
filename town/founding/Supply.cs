using Godot;

namespace VoxelTown;

/// <summary>Goods that pioneers take along to start a town.</summary>
[Tool]
[GlobalClass]
public partial class Supply : Resource
{
    [Export]
    public StringName ItemId { get; set; } = null!;
    /// <summary>At most. They take less when their town can't do without.</summary>
    [Export]
    public int Count { get; set; } = 1;
}
