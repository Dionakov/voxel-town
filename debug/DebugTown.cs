using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Debug keys to see the whole loop quickly: a kit of goods and money (G), the next stage (N), faster time (K), and a whole town at work (U).</summary>
public partial class DebugTown(IBlockSpace blocks, Towns towns, Progression progression, Player player, ItemCatalog items, Messages messages) : Node
{
    private const int KitToxels = 1000;
    /// <summary>After the current one.</summary>
    private const int StagesLeftForTown = 2;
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
        else if (@event.IsActionPressed("debug_build_town"))
        {
            BuildTown();
        }
        else if (@event.IsActionPressed("debug_fast_forward"))
        {
            Engine.TimeScale = Engine.TimeScale > 1.0 ? 1.0 : FastTimeScale;
            messages.Say($"Time goes {Engine.TimeScale:0} times as fast");
        }
    }

    private void GiveKit()
    {
        towns.Purse.Earn(KitToxels);
        foreach ((string itemId, int count) in Kit)
        {
            player.Inventory.Add(items.Get(itemId), count);
        }
        messages.Say($"Debug kit: {KitToxels} Toxels and building materials");
    }

    /// <summary>Around the player, with the stages finished that lead to it.</summary>
    private void BuildTown()
    {
        DebugSettlement settlement = new(blocks, towns, items, WorldCoords.WorldToBlock(player.Position));
        if (!settlement.IsLandLoaded)
        {
            messages.Say("The land around you is still loading: try again in a moment");
            return;
        }
        towns.Purse.Earn(KitToxels);
        while (progression.NextStages.Count > StagesLeftForTown)
        {
            progression.FinishStage();
        }
        settlement.Build();
        messages.Say($"Debug town: {DebugSettlement.VillagerCount} people at work around you. Press {KeyNames.Get("toggle_town")}");
    }
}
