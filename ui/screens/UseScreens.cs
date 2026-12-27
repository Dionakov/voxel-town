using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Opens the right screen when the player uses a block or a villager, in any town.</summary>
public class UseScreens
{
    /// <summary>How far from a station the player can craft with it, in blocks.</summary>
    private const float CraftingReach = 6.0f;

    /// <summary>Raised with a text to show the player, for example about a block that has no screen.</summary>
    public event Action<string>? Said;
    public event Action<Building>? MoveAsked;
    public event Action<Building>? TakeDownAsked;

    private readonly Towns _towns;
    private readonly Dictionary<Town, TownScreens> _townScreens = [];
    private readonly BagScreen _bagScreen;
    private readonly AskScreen _askScreen = new();
    private readonly Founder _founder;
    private readonly OldChests _oldChests;
    private readonly OldMap _oldMap;
    private readonly ItemCatalog _items;

    public UseScreens(
        Screens screens,
        Towns towns,
        Founder founder,
        OldChests oldChests,
        OldMap oldMap,
        Inventory inventory,
        Func<Vector3> getPlayerPosition,
        ItemCatalog items,
        Progression progression)
    {
        _towns = towns;
        _founder = founder;
        _oldChests = oldChests;
        _oldMap = oldMap;
        _items = items;
        towns.ForEach(town =>
        {
            TownScreens townScreens = new(screens, town, towns, inventory, getPlayerPosition, () => towns.FindAt(WorldCoords.WorldToBlock(getPlayerPosition())) == town, progression, items);
            townScreens.Said += text => Said?.Invoke(text);
            townScreens.MoveAsked += building => MoveAsked?.Invoke(building);
            townScreens.TakeDownAsked += building => TakeDownAsked?.Invoke(building);
            _townScreens[town] = townScreens;
        });

        Crafter crafter = new(inventory, items, station => towns.Fixtures.Find(station).Any(IsInReach));
        RecipeCatalog recipes = RecipeCatalog.Load();
        _bagScreen = new BagScreen(inventory, new ItemFacts(recipes.All, items, progression), new CraftingPanel(recipes, crafter, inventory, items, progression));
        screens.AddChild(_bagScreen);
        screens.AddChild(_askScreen);

        bool IsInReach(Vector3I position) =>
            getPlayerPosition().DistanceTo(position + Vector3.One / 2.0f) <= CraftingReach;
    }

    public void OnVillagerUsed(Villager villager) =>
        _townScreens[_towns.FindTownOf(villager)].ShowVillager(villager);

    public void OnBlockUsed(Vector3I position, BlockType type)
    {
        if (_townScreens[_towns.FindAt(position)].TryToUse(position, type))
            return;
        if (type.Key == Town.FlagKey)
        {
            AskToFound(position);
        }
        else if (type.Key == OldChests.BlockKey)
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
        Said?.Invoke(find.DescribeGoods());
        if (find.Plans != null)
        {
            Said?.Invoke(find.DescribePlans(_items));
        }
        if (_oldMap.Mark is MapMark mark)
        {
            Said?.Invoke($"There is an old map too! It leads to another place: {mark.Name.ToLower()}, {position.DistanceTo(mark.Chest):0} blocks away. Follow the arrow");
        }
    }

    private void AskToFound(Vector3I flag)
    {
        if (_founder.ExplainRefusal(flag) is string refusal)
        {
            Said?.Invoke(refusal);
            return;
        }
        string pioneers = string.Join(", ", _founder.ListPioneers().Select(villager => villager.Person.Name));
        _askScreen.Ask(
            "Found a new town here?",
            $"{pioneers} will leave their homes and come here now, with their tools. They keep their jobs.\n\n"
            + $"{DescribeSupplies()}\n\n"
            + "Each town has its own chests, buildings and jobs. You share the money and the recipes. "
            + $"The new town goes {Town.Radius} blocks around the flag, which stays here.",
            "Found the town",
            () => Found(flag));
    }

    private string DescribeSupplies()
    {
        ILookup<bool, (ItemDefinition Item, int Count)> supplies = _founder.ListSupplies().ToLookup(supply => supply.Count > 0);
        string brought = string.Join(", ", supplies[true].Select(supply => $"{supply.Item.DisplayName.ToLower()} ×{supply.Count}"));
        string missing = string.Join(", ", supplies[false].Select(supply => supply.Item.DisplayName.ToLower()));
        return (brought == "" ? "They bring nothing." : $"They bring a chest with {brought}.")
            + (missing == "" ? "" : $" Their town can't spare any {missing}. To have them here, put some in its chests first.");
    }

    private void Found(Vector3I flag)
    {
        // Check again, because something may have changed while the question was open.
        if (_founder.ExplainRefusal(flag) is string refusal)
        {
            Said?.Invoke(refusal);
            return;
        }
        Town town = _founder.Found(flag);
        Said?.Invoke($"The {town.Name.ToLower()} is founded. What its people brought is in the chest beside the flag. They need homes.");
    }
}
