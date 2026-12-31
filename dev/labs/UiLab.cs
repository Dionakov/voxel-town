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
    /// <summary>How many stages are already finished. A higher number shows the recipes of later stages.</summary>
    [Export]
    public int FinishedStages { get; set; } = 1;

    private readonly Dictionary<string, Action> _openByAction = [];
    private Crafter? _crafter;

    public override void _Ready()
    {
        SampleTown sample = new(VillagerCount);
        AddChild(sample.Villagers);
        for (int stage = 0; stage < FinishedStages; stage++)
        {
            sample.Progression.FinishStage();
        }
        Screens screens = GetNode<Screens>("Screens");
        screens.IsUnlocked = sample.Progression.IsScreenUnlocked;
        GetNode<Hotbar>("HUD/Hotbar").Bind(sample.Inventory);
        TimeOfDay timeOfDay = new() { Day = 3, DayProgress = 0.6 };
        AddChild(timeOfDay);
        Messages messages = new();
        messages.Say("Settle in: done! You can now make a trade counter and a chest.");
        messages.Say("Your bag is full: 3 Dirt lost");
        Gains gains = new(sample.Inventory);
        gains.Show(sample.Items.Get("log"), 5);
        gains.Show(sample.Items.Get("fiber"), 4);
        GetNode("HUD").AddChild(messages);
        GetNode("HUD").AddChild(gains);
        GetNode("HUD").AddChild(new AimHintPanel(() => AimHint.Describe(BlockRegistry.GetByKey("chest"), BlockInteractor.ToolHand)));
        GetNode("HUD").AddChild(new GoalsPanel(sample.Progression, sample.Town, timeOfDay, () => "Tonight: 6 raccoons from the north"));
        OldMap oldMap = new(_ => [], sample.Blocks);
        OldChests oldChests = new(sample.Blocks, OldChests.LoadLoot(), _ => [], sample.Items, sample.Inventory, sample.Progression, oldMap, new SeededRandom(1));
        _crafter = new Crafter(sample.Inventory, sample.Items, RecipeCatalog.Load().All, sample.Progression.IsUnlocked, _ => true);
        GetNode("HUD").AddChild(CraftingBar.CreateForHud(_crafter));
        UseScreens useScreens = new(
            screens,
            sample.Town,
            oldChests,
            sample.Inventory,
            () => new Vector3(4.0f, 1.0f, 2.0f),
            sample.Items,
            sample.Progression,
            _crafter);
        SettingsStore settings = new("user://ui_lab_settings.json");
        settings.Changed += changed => GetWindow().ContentScaleFactor = (float)changed.InterfaceScale;
        SettingsScreen settingsScreen = new(settings, sceneViewDistance: 32);
        KeysScreen keysScreen = new();
        screens.AddChild(settingsScreen);
        screens.AddChild(keysScreen);
        screens.AddChild(new PauseScreen(settingsScreen, keysScreen, () => true, () => GetTree().Quit(), () => GetTree().Quit()));
        Building? mill = sample.Town.Buildings.FindAround(SampleTown.Millstone);
        screens.AddChild(new DesignsScreen(MakeDesigns(sample, mill), sample.Town, sample.Inventory, sample.Items, () => mill, () => true));
        AddBlock("hotbar_1", SampleTown.Chest, Chests.BlockKey);
        AddBlock("hotbar_2", SampleTown.TradeCounter, "trade_counter");
        AddBlock("hotbar_3", SampleTown.Millstone, "millstone");
        AddBlock("hotbar_4", SampleTown.UnfinishedBed, "bed");
        AddBlock("hotbar_7", SampleTown.FinishedBed, "bed");
        AddBlock("hotbar_6", SampleTown.Chest + 3 * Vector3I.Back, OldChests.BlockKey);
        SettlerScreen settlerScreen = new(sample.Settlers, sample.Town, sample.Inventory, sample.Items);
        screens.AddChild(settlerScreen);
        AddChild(sample.Settlers.Met);
        _openByAction["hotbar_8"] = () =>
        {
            settlerScreen.Choose(sample.Settlers.Met.All[0]);
            settlerScreen.Open();
        };
        _openByAction["hotbar_5"] = () =>
        {
            sample.Town.Arrivals.Restore(new ArrivalsState(SecondsToNext: 0.0, sample.MakeGroup(4)));
            useScreens.OnBlockUsed(SampleTown.TradeCounter, BlockRegistry.GetByKey(Arrivals.TradeCounterKey));
        };
        _ = BakeIcons();

        void AddBlock(string action, Vector3I position, string key) =>
            _openByAction[action] = () => useScreens.OnBlockUsed(position, BlockRegistry.GetByKey(key));

        async System.Threading.Tasks.Task BakeIcons()
        {
            await IconBaker.BakeBlockIcons(this, sample.Items);
            GetNode<Hotbar>("HUD/Hotbar").Redraw();
        }
    }

    private static DesignBook MakeDesigns(SampleTown sample, Building? building)
    {
        DesignBook designs = new();
        if (building != null)
        {
            DesignCopier copier = new(sample.Blocks, sample.Items);
            designs.Add(copier.CopyRoom(building).Design with { Name = designs.MakeName(building.Type.Name) });
        }
        return designs;
    }

    public override void _Process(double delta) => _crafter?.Tick(delta);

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
