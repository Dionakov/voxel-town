using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Opens the screen that goes with the block the player uses.</summary>
public class TownScreens
{
    /// <summary>From a station to craft with it, in blocks.</summary>
    private const float CraftingReach = 6.0f;

    private readonly Town _town;
    private readonly BagScreen _bagScreen;
    private readonly BuildingScreen _buildingScreen;
    private readonly TradeScreen _tradeScreen;
    private readonly ChestScreen _chestScreen;

    /// <param name="screens">It already has the bag.</param>
    public TownScreens(Screens screens, Town town, Villagers villagers, Inventory inventory, Func<Vector3> getPlayerPosition, ItemCatalog items, Progression progression)
    {
        _town = town;
        _bagScreen = screens.GetNode<BagScreen>("BagScreen");
        _buildingScreen = new BuildingScreen(town.Buildings, town.Workshops);
        _tradeScreen = new TradeScreen(town.Trade, town.Recruiter, inventory);
        _chestScreen = new ChestScreen(town.Chests, inventory);
        screens.AddChild(_buildingScreen);
        screens.AddChild(_tradeScreen);
        screens.AddChild(_chestScreen);
        screens.AddChild(new TownScreen(villagers, town.Goals, town.Trade));

        Crafter crafter = new(inventory, items, station => town.Fixtures.Find(station).Any(IsInReach));
        _bagScreen.GetNode<CraftingPanel>("CraftingPanel").Setup(RecipeCatalog.Load(), crafter, inventory, items, progression);

        bool IsInReach(Vector3I position) =>
            getPlayerPosition().DistanceTo(position + Vector3.One / 2.0f) <= CraftingReach;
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
            _buildingScreen.Show(position, type.Key);
        }
        else if (type.Key == Chests.BlockKey)
        {
            _chestScreen.Show(position);
        }
        else
        {
            _bagScreen.Open();
        }
    }
}
