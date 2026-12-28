using Godot;

namespace VoxelTown;

/// <summary>Testing keys that move the player to the nearest resource node, and let them fly.</summary>
public partial class DebugTeleports(World world, Player player, FirstPersonCamera camera, Messages messages) : Node
{
    private static readonly int NodeViewDistance = NodeFootprint.Size.Z - 1 + TreePlacer.NodeClearance;

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_teleport_node"))
        {
            TeleportInFrontOfNearestNode();
        }
        else if (@event.IsActionPressed("debug_toggle_fly_mode"))
        {
            player.IsFlyMode = !player.IsFlyMode;
            messages.Say(player.IsFlyMode ? "Testing: you can fly" : "Testing: you walk again");
        }
    }

    private void TeleportInFrontOfNearestNode()
    {
        Vector3I anchor = world.FindNearestNodeAnchor(WorldCoords.WorldToBlock(player.Position));
        Vector3 feet = world.GetSpawnPosition(new Vector2I(anchor.X + 1, anchor.Z + NodeViewDistance));
        Vector3 eyesToBoulder = anchor + NodeFootprint.Size / 2 - (feet + player.GetNode<Node3D>("PlayerEyes").Position);
        player.Respawn(feet);
        camera.VerticalAngle = Mathf.Atan2(eyesToBoulder.Y, NodeViewDistance);
        camera.HorizontalAngle = 0.0;
        world.SetFocusChunk(WorldCoords.WorldToChunk(feet));
        messages.Say("Testing: moved you to the nearest resource node");
    }
}
