using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Debug keys to see the whole loop quickly: a kit of goods and money (G), the next stage (N), and faster time (K).</summary>
public partial class DebugTown(Town town, Progression progression, Inventory inventory, ItemCatalog items, Messages messages) : Node
{
    private const int KitToxels = 1000;
    private const double FastTimeScale = 5.0;

    /// <summary>Enough for a home and a workshop.</summary>
    private static readonly Dictionary<string, int> Kit = new()
    {
        ["planks"] = 200,
        ["log"] = 50,
        ["stone"] = 50,
        ["fiber"] = 20,
        ["wheat_seeds"] = 20,
        ["apple"] = 10,
        ["carpentry_bench"] = 1,
        ["bed"] = 1,
        ["table"] = 1,
        ["chair"] = 1,
        ["door"] = 2,
        ["chest"] = 1,
        ["trade_counter"] = 1,
    };

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_give_kit"))
        {
            GiveKit();
        }
        else if (@event.IsActionPressed("debug_finish_stage"))
        {
            progression.FinishStage();
        }
        else if (@event.IsActionPressed("debug_fast_forward"))
        {
            Engine.TimeScale = Engine.TimeScale > 1.0 ? 1.0 : FastTimeScale;
            messages.Say($"Time goes {Engine.TimeScale:0} times as fast");
        }
    }

    private void GiveKit()
    {
        town.Trade.Earn(KitToxels);
        foreach ((string itemId, int count) in Kit)
        {
            inventory.Add(items.Get(itemId), count);
        }
        messages.Say($"Debug kit: {KitToxels} Toxels and building materials");
    }
}
