using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Opens the screen that goes with the block or the villager the player uses.</summary>
public class TownScreens
{
    /// <summary>From a station to craft with it, in blocks.</summary>
    private const float CraftingReach = 6.0f;

    /// <summary>Something to tell the player, about a block without a screen.</summary>
    public event Action<string>? Said;

    private readonly Town _town;
    private readonly BagScreen _bagScreen;
    private readonly BuildingScreen _buildingScreen;
    private readonly TradeScreen _tradeScreen;
    private readonly ChestScreen _chestScreen;
    private readonly VillagerScreen _villagerScreen;

    public TownScreens(Screens screens, Town town, Villagers villagers, Inventory inventory, Func<Vector3> getPlayerPosition, ItemCatalog items, Progression progression)
    {
        _town = town;
        _buildingScreen = new BuildingScreen(town.Buildings, town.Workshops);
        _tradeScreen = new TradeScreen(town.Trade, town.Recruiter, inventory);
        _chestScreen = new ChestScreen(town.Chests, inventory);
        _villagerScreen = new VillagerScreen(town.Goals, town.Recruiter);
        screens.AddChild(_buildingScreen);
        screens.AddChild(_tradeScreen);
        screens.AddChild(_chestScreen);
        screens.AddChild(_villagerScreen);
        screens.AddChild(new TownScreen(town, villagers, items, getPlayerPosition, _villagerScreen, _buildingScreen));

        Crafter crafter = new(inventory, items, station => town.Fixtures.Find(station).Any(IsInReach));
        RecipeCatalog recipes = RecipeCatalog.Load();
        _bagScreen = new BagScreen(inventory, new ItemFacts(recipes.All, items, progression), new CraftingPanel(recipes, crafter, inventory, items, progression));
        screens.AddChild(_bagScreen);

        bool IsInReach(Vector3I position) =>
            getPlayerPosition().DistanceTo(position + Vector3.One / 2.0f) <= CraftingReach;
    }

    public void OnVillagerUsed(Villager villager)
    {
        _villagerScreen.Choose(villager);
        _villagerScreen.Open();
    }

    public void OnBlockUsed(Vector3I position, BlockType type)
    {
        bool isValidBuilding = _town.Buildings.Inspect(position, type.Key)?.IsValid ?? false;
        if (type.Key == "trade_counter" && isValidBuilding)
        {
            _tradeScreen.Show(position);
        }
        else if (_town.Buildings.FindType(type.Key) != null)
        {
            _buildingScreen.Choose(position, type.Key);
            _buildingScreen.Open();
        }
        else if (type.Key == Chests.BlockKey)
        {
            _chestScreen.Show(position);
        }
        else if (_town.Machines.Describe(position, type.Key) is string description)
        {
            Said?.Invoke(description);
        }
        else
        {
            _bagScreen.Open();
        }
    }
}
