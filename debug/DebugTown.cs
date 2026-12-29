using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Testing keys to see the whole loop quickly, with Ctrl held: a kit of goods and money (G), everything to decorate with (L), the next stage (N), faster time (K), and a whole town at work (U).</summary>
public partial class DebugTown(IBlockSpace blocks, Town town, Progression progression, Player player, ItemCatalog items, Messages messages) : Node
{
    private const int KitToxels = 1000;
    /// <summary>How many stages are left to finish once the town is built, after the current one.</summary>
    private const int StagesLeftForTown = 2;
    private const double FastTimeScale = 5.0;

    /// <summary>Enough goods for a home and a workshop.</summary>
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
        ["stone_axe"] = 1,
        ["stone_pickaxe"] = 1,
        ["stone_hoe"] = 1,
        ["stone_shovel"] = 1,
    };

    private const int DecorationCount = 40;
    private static readonly string[] Decorations =
    [
        "timber_wall", "braced_timber_wall", "framed_planks", "braced_framed_planks", "shuttered_window", "wooden_shuttered_window", "glass_window", "roof_tiles",
        "wooden_steps", "stone_steps", "garden_fence", "low_wall", "awning", "flower_box", "red_carpet", "blue_carpet", "green_carpet",
        "bench", "bookshelf", "fireplace", "barrel", "apple_crate", "wall_banner",
    ];

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_give_kit"))
        {
            GiveKit();
        }
        else if (@event.IsActionPressed("debug_give_decorations"))
        {
            GiveDecorations();
        }
        else if (@event.IsActionPressed("debug_finish_stage"))
        {
            FinishStage();
        }
        else if (@event.IsActionPressed("debug_build_town"))
        {
            BuildTown();
        }
        else if (@event.IsActionPressed("debug_fast_forward"))
        {
            Engine.TimeScale = Engine.TimeScale > 1.0 ? 1.0 : FastTimeScale;
            messages.Say($"Testing: time goes {Engine.TimeScale:0} times as fast");
        }
    }

    private void FinishStage()
    {
        if (progression.CurrentStage is Stage stage)
        {
            progression.FinishStage();
            messages.Say($"Testing: finished the stage {stage.Name}");
        }
    }

    private void GiveKit()
    {
        town.Purse.Earn(KitToxels);
        foreach ((string itemId, int count) in Kit)
        {
            player.Inventory.Add(items.Get(itemId), count);
        }
        messages.Say($"Testing: {KitToxels} Toxels and building materials are in your bag");
    }

    private void GiveDecorations()
    {
        foreach (string itemId in Decorations)
        {
            player.Inventory.Add(items.Get(itemId), DecorationCount);
        }
        messages.Say($"Testing: {Decorations.Length} kinds of decoration are in your bag");
    }

    /// <summary>Builds the town around the player, and finishes the stages that lead to it.</summary>
    private void BuildTown()
    {
        DebugSettlement settlement = new(blocks, town, items, WorldCoords.WorldToBlock(player.Position));
        if (!settlement.IsLandLoaded)
        {
            messages.Say("Testing: the land around you is still loading, try again in a moment");
            return;
        }
        town.Purse.Earn(KitToxels);
        while (progression.NextStages.Count > StagesLeftForTown)
        {
            progression.FinishStage();
        }
        settlement.Build();
        messages.Say($"Testing: built a town with {DebugSettlement.VillagerCount} people at work around you. Press {KeyNames.Get("toggle_town")}");
    }
}
