using Godot;

namespace VoxelTown;

/// <summary>A crowd of new villagers in rows, to look at their clothes.</summary>
public partial class VillagerLab : Node3D
{
    private const int Rows = 3;
    private const int PeoplePerRow = 9;
    private const float Spacing = 1.3f;

    [Export]
    public PackedScene VillagerScene { get; set; } = null!;

    // Kept in a field, because Godot can crash when the garbage collector lets go of one of its resources.
    private readonly Wardrobe _wardrobe = new();

    public override void _Ready()
    {
        SeededRandom random = new(1);
        for (int index = 0; index < Rows * PeoplePerRow; index++)
        {
            Villager villager = VillagerScene.Instantiate<Villager>();
            VillagerLook look = villager.Look;
            villager.RemoveChild(look);
            villager.Free();
            AddChild(look);
            int row = index / PeoplePerRow;
            look.Position = Spacing * new Vector3(index % PeoplePerRow - (PeoplePerRow - 1) / 2.0f, 0.0f, -2.0f * row);
            look.Wear(_wardrobe.GetParts(_wardrobe.Pick(random)));
            look.Stand();
        }
    }
}
