using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The screens of one town, and the blocks that open them.</summary>
public class TownScreens
{
    /// <summary>Something to tell the player, such as about a block without a screen.</summary>
    public event Action<string>? Said;
    public event Action<Building>? MoveAsked;

    private readonly Town _town;
    private readonly BuildingScreen _buildingScreen;
    private readonly TradeScreen _tradeScreen;
    private readonly ChestScreen _chestScreen;
    private readonly VillagerScreen _villagerScreen;
    private readonly TownScreen _townScreen;
    private readonly AskScreen _askScreen = new();
    /// <summary>The player already had the question once, and may just want to trade.</summary>
    private IReadOnlyList<Person> _askedGroup = [];

    public TownScreens(Screens screens, Town town, Towns towns, Inventory inventory, Func<Vector3> getPlayerPosition, Func<bool> isPlayerHere, Progression progression, ItemCatalog items)
    {
        _town = town;
        _buildingScreen = new BuildingScreen(town);
        _buildingScreen.MoveAsked += building => MoveAsked?.Invoke(building);
        _buildingScreen.TakeDownAsked += TakeDown;
        _tradeScreen = new TradeScreen(town.Trade, town.Recruiter, inventory);
        _chestScreen = new ChestScreen(town.Chests, inventory);
        _villagerScreen = new VillagerScreen(town, towns, items);
        screens.AddChild(_buildingScreen);
        screens.AddChild(_tradeScreen);
        screens.AddChild(_chestScreen);
        screens.AddChild(_villagerScreen);
        screens.AddChild(_askScreen);
        town.PlayerCameBack += changes => Said?.Invoke($"{town.Name}, while you were away: {AwayReport.Describe(changes)}");
        town.Records.Broken += (person, item) => Said?.Invoke($"{person.Name} is the first in the {town.Name.ToLower()} with {Records.Threshold} {item.DisplayName.ToLower()} to their name!");
        town.Arrivals.GroupCame += () => Said?.Invoke($"{town.Arrivals.Group.Count} people want to live in the {town.Name.ToLower()}. Answer them at the trade counter.");
        _townScreen = new TownScreen(town, towns, progression, items, getPlayerPosition, isPlayerHere, _villagerScreen, _buildingScreen);
        screens.AddChild(_townScreen);
    }

    public void ShowVillager(Villager villager)
    {
        _villagerScreen.Choose(villager);
        _villagerScreen.Open();
    }

    /// <summary>Returns false if the block has no screen, and nothing to tell.</summary>
    public bool TryToUse(Vector3I position, BlockType type)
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
        else if (position == _town.Flag)
        {
            _townScreen.Open();
        }
        else
        {
            return false;
        }
        return true;
    }

    private void TakeDown(Building building)
    {
        _town.Sites.Add(_town.Demolition.Plan(building));
        Said?.Invoke($"Builders will take the {building.Type.Name.ToLower()} down and bring its blocks to a chest. Press {KeyNames.Get("toggle_designs")} to cancel.");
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
