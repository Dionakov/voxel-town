using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The screens of the town, and the rules for which block opens which screen.</summary>
public class TownScreens
{
    /// <summary>Raised with a text to show the player, for example about a block that has no screen.</summary>
    public event Action<string>? Said;
    public event Action<Building>? MoveAsked;
    public event Action<Building>? TakeDownAsked;

    private const int FaceSize = 40;

    private readonly Town _town;
    private readonly BuildingScreen _buildingScreen;
    private readonly TradeScreen _tradeScreen;
    private readonly ChestScreen _chestScreen;
    private readonly VillagerScreen _villagerScreen;
    private readonly AskScreen _askScreen = new();
    /// <summary>
    /// The last group that the player was asked about. The question doesn't block the trade screen a second time.
    /// </summary>
    private IReadOnlyList<Person> _askedGroup = [];

    public TownScreens(Screens screens, Town town, Inventory inventory, Func<Vector3> getPlayerPosition, ItemCatalog items)
    {
        _town = town;
        _buildingScreen = new BuildingScreen(town);
        _buildingScreen.MoveAsked += building => MoveAsked?.Invoke(building);
        _buildingScreen.TakeDownAsked += building => TakeDownAsked?.Invoke(building);
        _tradeScreen = new TradeScreen(town.Trade, town.Sales, inventory);
        _chestScreen = new ChestScreen(town.Chests, inventory);
        _villagerScreen = new VillagerScreen(town, items);
        PrioritiesScreen prioritiesScreen = new(town.Priorities, items);
        screens.AddChild(prioritiesScreen);
        screens.AddChild(_buildingScreen);
        screens.AddChild(_tradeScreen);
        screens.AddChild(_chestScreen);
        screens.AddChild(_villagerScreen);
        screens.AddChild(_askScreen);
        town.PlayerCameBack += changes => Said?.Invoke($"While you were away: {AwayReport.Describe(changes)}");
        town.Records.Broken += (person, item) => Said?.Invoke($"{person.Name} is the first in the town with {Records.Threshold} {item.DisplayName.ToLower()} to their name!");
        town.Arrivals.GroupCame += () => Said?.Invoke(town.Arrivals.Describe());
        screens.AddChild(new TownScreen(town, items, getPlayerPosition, _villagerScreen, _buildingScreen, prioritiesScreen));
    }

    public void ShowVillager(Villager villager)
    {
        _villagerScreen.Choose(villager);
        _villagerScreen.Open();
    }

    /// <summary>Opens the screen of a block, or shows a text about it. Returns false if the block has neither.</summary>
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
        else
        {
            return false;
        }
        return true;
    }

    /// <summary>
    /// Asks about a new group before trading. If the player already saw the question, it comes
    /// after the trade screen is closed.
    /// </summary>
    private void UseTradeCounter(Vector3I position)
    {
        IReadOnlyList<Person> group = _town.Arrivals.Group;
        if (group.Count == 0 || ReferenceEquals(group, _askedGroup))
        {
            _tradeScreen.Open();
        }
        if (group.Count > 0)
        {
            _askedGroup = group;
            AskAboutGroup(group, position);
        }
    }

    private void AskAboutGroup(IReadOnlyList<Person> group, Vector3I tradeCounter)
    {
        _askScreen.Ask(
            group.Count == 1 ? $"{group[0].Name} wants to live here" : $"{group.Count} people want to live here",
            "Everybody needs a free bed, food and a job.",
            group.Count == 1 ? "Welcome" : "Welcome them",
            () => Said?.Invoke(_town.Arrivals.Welcome(tradeCounter) ? "Welcome! Give them a job in the town screen." : $"They need {Widgets.Count(group.Count, "free bed")}. They keep waiting."),
            group.Count == 1 ? "Send away" : "Send them away",
            _town.Arrivals.SendAway,
            new VBoxContainer().Row([.. group.Select(CreatePersonRow)]));

        HBoxContainer CreatePersonRow(Person person)
        {
            Trait trait = _town.Recruiter.GetTrait(person);
            return new HBoxContainer().Row(
                Widgets.Icon(VillagerSkins.LoadFace(person), FaceSize),
                Widgets.Text(person.Name).Expand(),
                Widgets.Text($"{trait.Name}: {trait.Description.TrimEnd('.').ToLower()}", Widgets.SmallFontSize, Widgets.Muted));
        }
    }
}
