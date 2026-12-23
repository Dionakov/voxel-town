using Godot;

namespace VoxelTown;

/// <summary>Debug keys that add villagers where the player looks (V) and send them all there (B).</summary>
[GlobalClass]
public partial class DebugVillagers : Node
{
    public const int MaxVillagers = 30;
    private const double Reach = 64.0;

    [Export]
    public World World { get; set; } = null!;
    [Export]
    public Player Player { get; set; } = null!;
    [Export]
    public Villagers Villagers { get; set; } = null!;

    public override void _Input(InputEvent @event)
    {
        // Holding the key adds a crowd.
        if (@event.IsActionPressed("debug_add_villager", allowEcho: true) && Villagers.Count < MaxVillagers)
        {
            if (FindAimedCell() is Vector3I cell)
            {
                Villagers.Add(cell);
            }
        }
        else if (@event.IsActionPressed("debug_send_villagers") && FindAimedCell() is Vector3I destination)
        {
            Villagers.SendAllTo(destination);
        }
    }

    /// <summary>The space against the aimed face: above the ground, or beside a wall.</summary>
    private Vector3I? FindAimedCell()
    {
        Camera3D camera = Player.Camera;
        VoxelRaycast.Hit? target = VoxelRaycast.Raycast(
            camera.GlobalPosition, -camera.GlobalBasis.Z, Reach, cell => World.IsSolid(cell) || World.IsWater(cell));
        if (target is not VoxelRaycast.Hit hit)
            return null;
        return World.IsWater(hit.Position) ? hit.Position : hit.GetNeighborPosition();
    }
}
