using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Debug keys that move the player to the screenshot spots and to the nearest resource node.</summary>
[GlobalClass]
public partial class DebugTeleports : Node
{
    private static readonly int NodeViewDistance = NodeFootprint.Size.Z - 1 + TreePlacer.NodeClearance;

    private static readonly Dictionary<StringName, ScreenshotTransform> SpotByAction = new()
    {
        ["debug_teleport_hillside"] = GD.Load<ScreenshotTransform>("res://debug/screenshot_hillside.tres"),
        ["debug_teleport_horizon"] = GD.Load<ScreenshotTransform>("res://debug/screenshot_horizon.tres"),
        ["debug_teleport_corner"] = GD.Load<ScreenshotTransform>("res://debug/screenshot_corner.tres"),
    };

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
        foreach ((StringName action, ScreenshotTransform spot) in SpotByAction)
        {
            if (@event.IsActionPressed(action))
            {
                Teleport(spot.GlobalPosition, spot.Rotation.X, spot.Rotation.Y);
            }
        }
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
        Teleport(feet, Mathf.Atan2(eyesToBoulder.Y, NodeViewDistance), 0.0);
    }

    private void Teleport(Vector3 position, double verticalAngle, double horizontalAngle)
    {
        Player.Respawn(position);
        Camera.VerticalAngle = verticalAngle;
        Camera.HorizontalAngle = horizontalAngle;
        World.SetFocusChunk(WorldCoords.WorldToChunk(position));
    }
}
