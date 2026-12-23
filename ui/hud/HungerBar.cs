using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class HungerBar : ProgressBar
{
    [Export]
    public Player Player { get; set; } = null!;

    public override void _Process(double _delta) => Value = Player.Hunger.Food;
}
