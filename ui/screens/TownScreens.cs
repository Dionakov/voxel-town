using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Opens the screen that goes with the block or the villager the player uses.</summary>
public class TownScreens
{
    /// <summary>From a station to craft with it, in blocks.</summary>
    private const float CraftingReach = 6.0f;

    /// <summary>Something to tell the player, such as about a block without a screen.</summary>
    public event Action<string>? Said;

    private readonly Town _town;
    private readonly BagScreen _bagScreen;
    private readonly BuildingScreen _buildingScreen;
    private readonly TradeScreen _tradeScreen;
    private readonly ChestScreen _chestScreen;
    private readonly VillagerScreen _villagerScreen;
    private readonly AskScreen _askScreen = new();
    /// <summary>The player already had the question once, and may just want to trade.</summary>
    private IReadOnlyList<Person> _askedGroup = [];

    public TownScreens(Screens screens, Town town, Villagers villagers, Inventory inventory, Func<Vector3> getPlayerPosition, ItemCatalog items, Progression progression)
    {
        _town = town;
        _buildingScreen = new BuildingScreen(town.Buildings, town.Workshops);
        _tradeScreen = new TradeScreen(town.Trade, town.Recruiter, inventory);
        _chestScreen = new ChestScreen(town.Chests, inventory);
        _villagerScreen = new VillagerScreen(town.Goals, town.Crews, town.Recruiter);
        screens.AddChild(_buildingScreen);
        screens.AddChild(_tradeScreen);
        screens.AddChild(_chestScreen);
        screens.AddChild(_villagerScreen);
        screens.AddChild(_askScreen);
        town.PlayerCameBack += changes => Said?.Invoke(AwayReport.Describe(changes));
        town.Arrivals.GroupCame += () => Said?.Invoke($"{town.Arrivals.Group.Count} people want to live here. Answer them at the trade counter.");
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
            UseTradeCounter(position);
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
        else if (_town.Minecarts.Find(position) is Minecart minecart)
        {
            Said?.Invoke($"Minecart: {minecart.Status}");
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

    /// <summary>A new group comes first. Later the question follows the trade.</summary>
    private void UseTradeCounter(Vector3I position)
    {
        IReadOnlyList<Person> group = _town.Arrivals.Group;
        if (group.Count == 0 || ReferenceEquals(group, _askedGroup))
        {
            _tradeScreen.Show(position);
        }
        if (group.Count > 0)
        {
            _askedGroup = group;
            AskAboutGroup(group, position);
        }
    }

    private void AskAboutGroup(IReadOnlyList<Person> group, Vector3I tradeCounter)
    {
        string people = string.Join("\n", group.Select(person => $"{person.Name}: {_town.Recruiter.GetTrait(person).Name}"));
        _askScreen.Ask(
            $"{group.Count} people want to live here",
            $"They come for free. Each needs a free bed, food and a job.\n\n{people}",
            "Welcome them",
            () => Said?.Invoke(_town.Arrivals.Welcome(tradeCounter) ? "They moved in. Give them a job in the town screen." : $"They need {group.Count} free beds in homes. They keep waiting."),
            "Send them away",
            _town.Arrivals.SendAway);
    }
}
