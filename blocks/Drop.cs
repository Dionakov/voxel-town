using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class Drop : Resource
{
    [Export]
    public StringName ItemId { get; set; } = null!;
    [Export]
    public int MinCount { get; set; } = 1;
    [Export]
    public int MaxCount { get; set; } = 1;
    [Export(PropertyHint.Range, "0.0,1.0")]
    public double Chance { get; set; } = 1.0;
}
