using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class Ingredient : Resource
{
    [Export]
    public StringName ItemId { get; set; } = null!;
    [Export]
    public int Count { get; set; } = 1;
}
