using System;
using Godot;

namespace VoxelTown;

/// <summary>Opens the right screen when the player uses a block or a villager.</summary>
public class UseScreens
{
    /// <summary>Raised with a text to show the player, for example about a block that has no screen.</summary>
    public event Action<string>? Said;
    public event Action<Building>? MoveAsked;
    public event Action<Building>? TakeDownAsked;

    private readonly TownScreens _townScreens;
    private readonly BagScreen _bagScreen;
    private readonly OldChests _oldChests;
    private readonly OldMap _oldMap;
    private readonly ItemCatalog _items;

    public UseScreens(
        Screens screens,
        Town town,
        OldChests oldChests,
        OldMap oldMap,
        Inventory inventory,
        Func<Vector3> getPlayerPosition,
        ItemCatalog items,
        Progression progression,
        Crafter crafter)
    {
        _oldChests = oldChests;
        _oldMap = oldMap;
        _items = items;
        _townScreens = new TownScreens(screens, town, inventory, getPlayerPosition, items);
        _townScreens.Said += text => Said?.Invoke(text);
        _townScreens.MoveAsked += building => MoveAsked?.Invoke(building);
        _townScreens.TakeDownAsked += building => TakeDownAsked?.Invoke(building);

        RecipeCatalog recipes = RecipeCatalog.Load();
        _bagScreen = new BagScreen(inventory, new ItemFacts(recipes.All, items, progression), new CraftingPanel(recipes, crafter, inventory, items, progression));
        screens.AddChild(_bagScreen);
        screens.AddChild(new ProgressScreen(progression, items));
    }

    public void OnVillagerUsed(Villager villager) =>
        _townScreens.ShowVillager(villager);

    public void OnBlockUsed(Vector3I position, BlockType type)
    {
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
        Said?.Invoke(find.DescribeGoods());
        if (find.Plans != null)
        {
            Said?.Invoke(find.DescribePlans(_items));
        }
        if (_oldMap.Mark is MapMark mark)
        {
            Said?.Invoke($"There is an old map too! It leads to another place: {mark.Name.ToLower()}, {Widgets.FormatDistance(position.DistanceTo(mark.Chest))} away. Follow the arrow");
        }
    }
}
