using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// A testing key (Ctrl + J) that builds a finished home in front of the player, with a full chest
/// beside it, to try designs quickly.
/// </summary>
public partial class DebugHome(IBlockSpace blocks, Player player, Towns towns, ItemCatalog items, Messages messages) : Node
{
    private const int Distance = 6;

    private static readonly Dictionary<string, int> ChestContent = new()
    {
        ["planks"] = 250,
        ["stone_bricks"] = 100,
        ["bed"] = 1,
        ["table"] = 1,
        ["chair"] = 1,
        ["door"] = 1,
        ["fiber"] = 40,
        ["apple"] = 30,
    };

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_build_home"))
        {
            Build(FindOrigin());
            messages.Say($"Testing: built a home. Look at it and press {KeyNames.Get("toggle_designs")}");
        }
    }

    private Vector3I FindOrigin()
    {
        Vector3 ahead = (-player.Camera.GlobalBasis.Z with { Y = 0.0f }).Normalized();
        return WorldCoords.WorldToBlock(player.Position + ahead * Distance) - new Vector3I(DebugRoom.Side / 2, 1, DebugRoom.Side / 2);
    }

    private void Build(Vector3I origin)
    {
        DebugRoom.Build(blocks, origin, ["bed", "table", "chair"]);
        Vector3I chest = origin + new Vector3I(0, 1, -2);
        DebugRoom.Set(blocks, chest, Chests.BlockKey);
        foreach ((string itemId, int count) in ChestContent)
        {
            towns.FindAt(chest).Chests.Find(chest)?.Add(items.Get(itemId), count);
        }
    }
}
