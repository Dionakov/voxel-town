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
    public event Action<Building>? SaveAsked;
    public event Action<Building>? TakeDownAsked;

    private const int FaceSize = 40;
    /// <summary>How many jobs to show for each newcomer, starting with those they are best at.</summary>
    private const int ShownSkills = 3;

    private readonly Town _town;
    private readonly BuildingScreen _buildingScreen;
    private readonly ChestScreen _chestScreen;
    private readonly VillagerScreen _villagerScreen;
    private readonly AskScreen _askScreen = new();

    public TownScreens(Screens screens, Town town, Inventory inventory, Func<Vector3> getPlayerPosition, ItemCatalog items)
    {
        _town = town;
        _buildingScreen = new BuildingScreen(town);
        _buildingScreen.MoveAsked += building => MoveAsked?.Invoke(building);
        _buildingScreen.SaveAsked += building => SaveAsked?.Invoke(building);
        _buildingScreen.TakeDownAsked += building => TakeDownAsked?.Invoke(building);
        ChestLimitScreen chestLimitScreen = new(new ItemGroups(items, RecipeCatalog.Load().All));
        _chestScreen = new ChestScreen(town.Chests, inventory, chestLimitScreen);
        _villagerScreen = new VillagerScreen(town, items, _buildingScreen);
        PrioritiesScreen prioritiesScreen = new(town.Priorities, items);
        screens.AddChild(prioritiesScreen);
        screens.AddChild(_buildingScreen);
        screens.AddChild(_chestScreen);
        screens.AddChild(chestLimitScreen);
        screens.AddChild(_villagerScreen);
        screens.AddChild(_askScreen);
        town.PlayerCameBack += changes => Said?.Invoke($"While you were away: {AwayReport.Describe(changes)}");
        town.Records.Broken += (person, item) => Said?.Invoke($"{person.Name} is the first in the town with {Records.Threshold} {item.DisplayName.ToLower()} to their name!");
        town.Villagers.BecameMaster += (person, job) => Said?.Invoke($"{person.Name} is now a master {job.ToLower()}!");
        town.ChestWatch.Filled += () => Said?.Invoke("Every chest is full. Villagers can't put anything down until you add a chest");
        town.Arrivals.GroupCame += () => Said?.Invoke(town.Arrivals.Describe());
        screens.AddChild(new TownScreen(town, items, getPlayerPosition, _villagerScreen, _buildingScreen, prioritiesScreen));
    }

    public void ShowVillager(Villager villager)
    {
        _villagerScreen.Choose(villager);
        _villagerScreen.Open();
    }

    /// <summary>What opens the screen of a building over another one. Null if the block isn't the special block of a building.</summary>
    public Action? FindBuildingScreen(Vector3I position, BlockType type, GameScreen previous) => _town.Buildings.FindType(type.Key) == null
        ? null
        : () =>
        {
            _buildingScreen.Choose(position, type.Key);
            _buildingScreen.OpenOver(previous);
        };

    /// <summary>Opens the screen of a block, or shows a text about it. Returns false if the block has neither.</summary>
    public bool TryToUse(Vector3I position, BlockType type)
    {
        if (type.Key == Arrivals.TradeCounterKey && _town.Arrivals.Group.Count > 0 && _town.Buildings.Inspect(position, type.Key) is { IsValid: true })
        {
            AskAboutGroup(_town.Arrivals.Group, position);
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

    private void AskAboutGroup(IReadOnlyList<Person> group, Vector3I tradeCounter)
    {
        _askScreen.Ask(
            group.Count == 1 ? $"{group[0].Name} wants to live here" : $"{group.Count} people want to live here",
            group.Count == 1 ? "They need a free bed, food and a job." : "Each needs a free bed, food and a job.",
            group.Count == 1 ? "Welcome" : "Welcome them",
            () => Said?.Invoke(_town.Arrivals.Welcome(tradeCounter) ? "Welcome! Give them a job in the town screen." : $"They need {Widgets.Count(group.Count, "free bed")}. They keep waiting."),
            group.Count == 1 ? "Send away" : "Send them away",
            _town.Arrivals.SendAway,
            new VBoxContainer().Row([.. group.Select(CreatePersonRow)]));

        HBoxContainer CreatePersonRow(Person person)
        {
            Trait trait = _town.Recruiter.GetTrait(person);
            return new HBoxContainer().Row(
                Widgets.Icon(Wardrobe.LoadFace(person), FaceSize),
                new VBoxContainer().Row(
                    new HBoxContainer().Row(
                        Widgets.Text(person.Name).Expand(),
                        Widgets.Text(DescribeTrait(trait), Widgets.SmallFontSize, trait.Kind == TraitKind.Talent ? Widgets.Good : Widgets.Idle)),
                    SkillList.Create(new Skills(person.Stars ?? new Dictionary<string, int>()), ShownSkills)).Expand());
        }
    }

    /// <summary>What makes somebody special. Empty for ordinary people.</summary>
    private static string DescribeTrait(Trait trait) => trait.Kind == TraitKind.Ordinary ? "" : $"{trait.Name}: {trait.Description.TrimEnd('.').ToLower()}";
}
