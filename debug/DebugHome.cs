using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>A debug key (J) that builds a finished home in front of the player, and a full chest beside it, to try designs at once.</summary>
public partial class DebugHome(IBlockSpace blocks, Player player, Towns towns, ItemCatalog items, Messages messages) : Node
{
    private const int Distance = 6;
    private const int Side = 5;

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
            messages.Say($"Debug home: look at it and press {KeyNames.Get("toggle_designs")}");
        }
    }

    private Vector3I FindOrigin()
    {
        Vector3 ahead = (-player.Camera.GlobalBasis.Z with { Y = 0.0f }).Normalized();
        return WorldCoords.WorldToBlock(player.Position + ahead * Distance) - new Vector3I(Side / 2, 1, Side / 2);
    }

    private void Build(Vector3I origin)
    {
        BlockBox box = new(origin, origin + (Side - 1) * Vector3I.One);
        BlockBox inside = new(box.First + Vector3I.One, box.Last - Vector3I.One);
        foreach (Vector3I cell in box.Cells)
        {
            Set(cell, inside.Contains(cell) ? "air" : "planks");
        }
        Set(origin + new Vector3I(1, 1, 1), "bed");
        Set(origin + new Vector3I(3, 1, 3), "table");
        Set(origin + new Vector3I(2, 1, 3), "chair");
        Set(origin + new Vector3I(2, 1, 0), "door");
        Set(origin + new Vector3I(2, 2, 0), "door_top");
        Vector3I chest = origin + new Vector3I(0, 1, -2);
        Set(chest, Chests.BlockKey);
        foreach ((string itemId, int count) in ChestContent)
        {
            towns.FindAt(chest).Chests.Find(chest)?.Add(items.Get(itemId), count);
        }
    }

    private void Set(Vector3I cell, string key) => blocks.SetBlock(cell, BlockRegistry.GetByKey(key).Id);
}
