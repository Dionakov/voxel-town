using Godot;

namespace VoxelTown;

/// <summary>A testing key (Ctrl + V) that adds villagers where the player looks.</summary>
public partial class DebugVillagers(World world, Player player, Towns towns, Messages messages) : Node
{
    private const int MaxVillagers = 30;
    private const double Reach = 64.0;

    public override void _Input(InputEvent @event)
    {
        // Holding the key adds many villagers.
        if (@event.IsActionPressed("debug_add_villager", allowEcho: true) && FindAimedCell() is Vector3I cell)
        {
            Villagers villagers = towns.FindAt(cell).Villagers;
            if (villagers.Count < MaxVillagers)
            {
                villagers.Add(cell);
                messages.Say("Testing: added a villager");
            }
        }
    }

    /// <summary>The empty cell beside the aimed face: above the ground, or beside a wall.</summary>
    private Vector3I? FindAimedCell()
    {
        Camera3D camera = player.Camera;
        VoxelRaycast.Hit? target = VoxelRaycast.Raycast(
            camera.GlobalPosition, -camera.GlobalBasis.Z, Reach, cell => world.IsSolid(cell) || world.IsWater(cell));
        if (target is not VoxelRaycast.Hit hit)
            return null;
        return world.IsWater(hit.Position) ? hit.Position : hit.GetNeighborPosition();
    }
}
