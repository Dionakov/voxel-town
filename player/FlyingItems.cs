using Godot;

namespace VoxelTown;

/// <summary>Shows the items that the player gets from a block as small copies that fly from the block to the player.</summary>
public partial class FlyingItems(Camera3D camera) : Node3D
{
    /// <summary>A felled tree gives many logs at once. More copies than this would hide the view.</summary>
    public const int MaxCopies = 5;
    private const double SecondsBetweenCopies = 0.06;
    /// <summary>How far from each other the copies start, in blocks.</summary>
    private const float Spread = 0.25f;

    /// <param name="from">Where the items start, in the world.</param>
    public void Show(ItemDefinition item, int count, Vector3 from)
    {
        for (int copy = 0; copy < Mathf.Min(count, MaxCopies); copy++)
        {
            Vector3 offset = new((float)GD.RandRange(-Spread, Spread), (float)GD.RandRange(-Spread, Spread), (float)GD.RandRange(-Spread, Spread));
            AddChild(new FlyingItem(item, from + offset, copy * SecondsBetweenCopies, camera));
        }
    }
}
