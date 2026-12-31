using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Opens the right screen when the player uses a block or a villager.</summary>
public class UseScreens
{
    /// <summary>Raised with a text to show the player, for example about a block that has no screen.</summary>
    public event Action<string>? Said;
    public event Action<Building>? MoveAsked;
    public event Action<Building>? SaveAsked;
    public event Action<Building>? TakeDownAsked;

    private readonly TownScreens _townScreens;
    private readonly BagScreen _bagScreen;
    private readonly OldChestScreen _oldChestScreen;
    private readonly OldChests _oldChests;
    private readonly Func<StringName, bool> _hasRecipes;
    private readonly IReadOnlyDictionary<Vector3I, string> _graves;

    public UseScreens(
        Screens screens,
        Town town,
        OldChests oldChests,
        Inventory inventory,
        Func<Vector3> getPlayerPosition,
        ItemCatalog items,
        Progression progression,
        Crafter crafter)
    {
        _oldChests = oldChests;
        _graves = town.Casualties.Graves;
        _oldChestScreen = new OldChestScreen(items);
        screens.AddChild(_oldChestScreen);
        _townScreens = new TownScreens(screens, town, inventory, getPlayerPosition, items);
        _townScreens.Said += text => Said?.Invoke(text);
        _townScreens.MoveAsked += building => MoveAsked?.Invoke(building);
        _townScreens.SaveAsked += building => SaveAsked?.Invoke(building);
        _townScreens.TakeDownAsked += building => TakeDownAsked?.Invoke(building);

        RecipeCatalog recipes = RecipeCatalog.Load();
        _bagScreen = new BagScreen(inventory, new ItemFacts(recipes.All, items, progression), new CraftingPanel(recipes, crafter, inventory, items, progression), crafter, items);
        screens.AddChild(_bagScreen);
        screens.AddChild(new ProgressScreen(progression, items));
        _hasRecipes = station => recipes.All.Any(recipe => recipe.Station == station && progression.IsUnlocked(recipe));
    }

    public void OnVillagerUsed(Villager villager) =>
        _townScreens.ShowVillager(villager);

    public void OnBlockUsed(Vector3I position, BlockType type)
    {
        if (_graves.TryGetValue(position, out string? text))
        {
            Said?.Invoke(text);
            return;
        }
        // A block that only makes a sound has no screen.
        if (type.UseSound != null)
            return;
        if (_hasRecipes(type.Key))
        {
            _bagScreen.OpenAt(type, _townScreens.FindBuildingScreen(position, type, _bagScreen));
            return;
        }
        if (_townScreens.TryToUse(position, type))
            return;
        if (type.Key == OldChests.BlockKey)
        {
            OpenOldChest(position);
        }
        else
        {
            _bagScreen.Open();
        }
    }

    private void OpenOldChest(Vector3I position)
    {
        OldChestFind find = _oldChests.Open(position);
        string? nextPlace = find.Map is MapMark mark
            ? $"There is an old map too! It leads to a chest with much more inside: {mark.Name.ToLower()}, {Widgets.FormatDistance(position.DistanceTo(mark.Chest))} away. Follow the arrow"
            : null;
        _oldChestScreen.Show(find, nextPlace);
    }
}
