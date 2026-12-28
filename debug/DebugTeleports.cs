using Godot;

namespace VoxelTown;

/// <summary>A debug key that moves the player to the nearest resource node.</summary>
[GlobalClass]
public partial class DebugTeleports : Node
{
    private static readonly int NodeViewDistance = NodeFootprint.Size.Z - 1 + TreePlacer.NodeClearance;

    [Export]
    public World World { get; set; } = null!;
    [Export]
    public Player Player { get; set; } = null!;
    [Export]
    public Node3D PlayerEyes { get; set; } = null!;
    [Export]
    public FirstPersonCamera Camera { get; set; } = null!;

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_teleport_node"))
        {
            TeleportInFrontOfNearestNode();
        }
    }

    private void TeleportInFrontOfNearestNode()
    {
        Vector3I anchor = World.FindNearestNodeAnchor(WorldCoords.WorldToBlock(Player.Position));
        Vector3 feet = World.GetSpawnPosition(new Vector2I(anchor.X + 1, anchor.Z + NodeViewDistance));
        Vector3 eyesToBoulder = anchor + NodeFootprint.Size / 2 - (feet + PlayerEyes.Position);
        Player.Respawn(feet);
        Camera.VerticalAngle = Mathf.Atan2(eyesToBoulder.Y, NodeViewDistance);
        Camera.HorizontalAngle = 0.0;
        World.SetFocusChunk(WorldCoords.WorldToChunk(feet));
    }
}
