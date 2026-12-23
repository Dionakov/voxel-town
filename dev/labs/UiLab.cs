using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Every screen over a sample town, without loading a world. The keys 1 to 9 open the screens of blocks,
/// and the other keys work as in the game.
/// </summary>
public partial class UiLab : Node
{
    [Export]
    public int VillagerCount { get; set; } = 12;
    /// <summary>To see the recipes of later stages.</summary>
    [Export]
    public int FinishedStages { get; set; } = 1;

    private readonly Dictionary<string, Action> _openByAction = [];

    public override void _Ready()
    {
        SampleTown sample = new(VillagerCount);
        AddChild(sample.Villagers);
        for (int stage = 0; stage < FinishedStages; stage++)
        {
            sample.Progression.FinishStage();
        }
        Screens screens = GetNode<Screens>("Screens");
        BagScreen bag = screens.GetNode<BagScreen>("BagScreen");
        bag.Bind(sample.Inventory);
        GetNode<Hotbar>("HUD/Hotbar").Bind(sample.Inventory);
        GetNode("HUD").AddChild(new GoalsPanel(sample.Progression, sample.Town.Trade));
        TownScreens townScreens = new(screens, sample.Town, sample.Villagers, sample.Inventory, () => new Vector3(4.0f, 1.0f, 2.0f), sample.Items, sample.Progression);
        SettingsStore settings = new("user://ui_lab_settings.json");
        settings.Changed += changed => GetWindow().ContentScaleFactor = (float)changed.InterfaceScale;
        SettingsScreen settingsScreen = new(settings, sceneViewDistance: 32);
        KeysScreen keysScreen = new();
        screens.AddChild(settingsScreen);
        screens.AddChild(keysScreen);
        screens.AddChild(new PauseScreen(settingsScreen, keysScreen, () => true, () => GetTree().Quit()));
        Building? mill = sample.Town.Buildings.FindAround(SampleTown.Millstone);
        screens.AddChild(new DesignsScreen(MakeDesigns(sample, mill), sample.Town, sample.Villagers, sample.Inventory, sample.Items, () => mill));
        AddBlock("hotbar_1", SampleTown.Chest, Chests.BlockKey);
        AddBlock("hotbar_2", SampleTown.TradeCounter, "trade_counter");
        AddBlock("hotbar_3", SampleTown.Millstone, "millstone");
        AddBlock("hotbar_4", SampleTown.UnfinishedBed, "bed");
        _ = BakeIcons();

        void AddBlock(string action, Vector3I position, string key) =>
            _openByAction[action] = () => townScreens.OnBlockUsed(position, BlockRegistry.GetByKey(key));

        async System.Threading.Tasks.Task BakeIcons()
        {
            await IconBaker.BakeBlockIcons(this, sample.Items);
            GetNode<Hotbar>("HUD/Hotbar").Redraw();
            bag.Redraw();
        }
    }

    private static DesignBook MakeDesigns(SampleTown sample, Building? building)
    {
        DesignBook designs = new();
        if (building != null)
        {
            DesignCopier copier = new(sample.Blocks, sample.Items);
            designs.Add(copier.CopyBox(designs.MakeName(building.Type), building.Type.SpecialBlock, DesignCopier.GetBox(building.Room)).Design);
        }
        return designs;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        foreach ((string action, Action open) in _openByAction)
        {
            if (@event.IsActionPressed(action) && !GetNode<Screens>("Screens").IsAnyOpen)
            {
                open();
            }
        }
    }
}
