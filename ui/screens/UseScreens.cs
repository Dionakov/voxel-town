using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Opens the screen that goes with the block or the villager the player uses, in whichever town they are.</summary>
public class UseScreens
{
    /// <summary>From a station to craft with it, in blocks.</summary>
    private const float CraftingReach = 6.0f;

    /// <summary>Something to tell the player, such as about a block without a screen.</summary>
    public event Action<string>? Said;

    private readonly Towns _towns;
    private readonly Dictionary<Town, TownScreens> _townScreens = [];
    private readonly BagScreen _bagScreen;

    public UseScreens(Screens screens, Towns towns, Inventory inventory, Func<Vector3> getPlayerPosition, ItemCatalog items, Progression progression)
    {
        _towns = towns;
        towns.ForEach(town =>
        {
            TownScreens townScreens = new(screens, town, inventory, getPlayerPosition, () => towns.FindAt(WorldCoords.WorldToBlock(getPlayerPosition())) == town, items);
            townScreens.Said += text => Said?.Invoke(text);
            _townScreens[town] = townScreens;
        });

        Crafter crafter = new(inventory, items, station => towns.Fixtures.Find(station).Any(IsInReach));
        RecipeCatalog recipes = RecipeCatalog.Load();
        _bagScreen = new BagScreen(inventory, new ItemFacts(recipes.All, items, progression), new CraftingPanel(recipes, crafter, inventory, items, progression));
        screens.AddChild(_bagScreen);

        bool IsInReach(Vector3I position) =>
            getPlayerPosition().DistanceTo(position + Vector3.One / 2.0f) <= CraftingReach;
    }

    public void OnVillagerUsed(Villager villager) =>
        _townScreens[_towns.All.First(town => town.Villagers.All.Contains(villager))].ShowVillager(villager);

    public void OnBlockUsed(Vector3I position, BlockType type)
    {
        if (!_townScreens[_towns.FindAt(position)].TryToUse(position, type))
        {
            _bagScreen.Open();
        }
    }
}
