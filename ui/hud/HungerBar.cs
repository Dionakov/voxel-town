using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class HungerBar : ProgressBar
{
    private static readonly Color HungryColor = new(1.0f, 0.45f, 0.45f);

    [Export]
    public Player Player { get; set; } = null!;
    /// <summary>The item whose icon is shown beside the bar.</summary>
    [Export]
    public ItemDefinition Food { get; set; } = null!;

    public override void _Ready() => GetNode<TextureRect>("Icon").Texture = Food.Icon;

    public override void _Process(double _delta)
    {
        Value = Player.Hunger.Food;
        Modulate = Player.Hunger.IsHungry ? HungryColor : Colors.White;
    }
}
