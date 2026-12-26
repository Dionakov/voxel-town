using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows everything about one villager.</summary>
public partial class VillagerScreen : PanelScreen
{
    private const float BarWidth = 200.0f;
    private const float MaxListHeight = 220.0f;
    private const int IconSize = 28;
    /// <summary>How many kinds of goods to list, starting with those that the villager made most.</summary>
    private const int ShownGoods = 4;

    private readonly Town _town;
    private readonly Towns _towns;
    private readonly ItemCatalog _items;
    private readonly Label _trait = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    private readonly HBoxContainer _job = new();
    private readonly Label _status = Widgets.Paragraph("");
    private readonly TimeUseBar _timeUse = new();
    private readonly NeedBar _food = new("Food", BarWidth);
    private readonly NeedBar _rest = new("Rest", BarWidth);
    private readonly Label _advice = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Bad);
    private readonly PriorityList _priorities;
    private readonly ScrollContainer _prioritiesScroll;
    private readonly Label _beforeWork = Widgets.Paragraph("Before work, they put down what they carry, eat, sleep and fetch a tool.", Widgets.SmallFontSize, Widgets.Muted);
    private readonly HBoxContainer _gear = new();
    private readonly HBoxContainer _load = new();
    private readonly HFlowContainer _made = new();
    private readonly Label _walkedDistanceTotal = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    /// <summary>Contains one button for each other town.</summary>
    private readonly VBoxContainer _moves = new();
    private Villager? _villager;
    private JobMenu? _jobMenu;

    public VillagerScreen(Town town, Towns towns, ItemCatalog items) : base(new Vector2(560.0f, 0.0f))
    {
        _town = town;
        _towns = towns;
        _items = items;
        _priorities = new PriorityList(town.Priorities, items);
        _prioritiesScroll = Widgets.Scroll(_priorities);
        Content.Row(
            _trait,
            _job,
            _status,
            _timeUse,
            _prioritiesScroll,
            _beforeWork,
            new HSeparator(),
            new HBoxContainer().Row(_food.Expand(), _rest.Expand()),
            _advice,
            new HSeparator(),
            _gear,
            _load,
            new HSeparator(),
            _made,
            _walkedDistanceTotal,
            _moves);
    }

    /// <summary>Chooses the villager to show. Call it before opening the screen.</summary>
    public void Choose(Villager villager)
    {
        _villager = villager;
        Trait trait = _town.Recruiter.GetTrait(villager.Person);
        Title = villager.Person.Name;
        _trait.Text = $"{trait.Name}. {trait.Description}";
        _jobMenu = new JobMenu(villager.Worker, _town.Goals, _town.Crews);
        _job.Clear();
        _job.Row(Widgets.Text("Job").Expand(), _jobMenu);
        _priorities.ShowVillager(villager);
        ShowMoves(villager);
    }

    protected override void Refresh()
    {
        if (_villager == null)
        {
            Close();
            return;
        }
        Worker worker = _villager.Worker;
        _jobMenu?.Update();
        _status.Text = worker.Status == "" ? "Taking a walk" : worker.Status;
        _status.AddThemeColorOverride("font_color", worker.IsBusy || worker.Job == Jobs.None ? Colors.White : Widgets.Idle);
        _timeUse.Update(worker.TimeUse);
        _food.Update(worker.Needs.Food);
        _rest.Update(worker.Needs.Rest);
        _advice.Text = string.Join("\n", ListAdvice(_villager));
        _advice.Visible = _advice.Text != "";
        ShowPriorities();
        ShowGear(worker);
        ShowLoad(worker.Load);
        ShowMade(worker);
        _walkedDistanceTotal.Text = $"Walked {Widgets.FormatDistance(_villager.WalkedDistanceTotal)}";
    }

    /// <summary>The height of the list is limited, because a villager without a fixed job has many duties.</summary>
    private void ShowPriorities()
    {
        _priorities.Refresh(_town.Priorities.ListDuties());
        _prioritiesScroll.Visible = _priorities.Visible;
        _beforeWork.Visible = _priorities.Visible;
        _prioritiesScroll.CustomMinimumSize = new Vector2(0.0f, Mathf.Min(_priorities.GetCombinedMinimumSize().Y, MaxListHeight));
    }

    private void ShowMoves(Villager villager)
    {
        _moves.Clear();
        foreach (Town destination in _towns.All.Where(town => town != _town))
        {
            bool hasRoom = destination.Recruiter.FindFreeBed() != null;
            Button move = Widgets.Button(hasRoom ? $"Move to the {destination.Name.ToLower()}" : $"No free bed in the {destination.Name.ToLower()}", () => Move(villager, destination));
            move.Disabled = !hasRoom || villager.Worker.IsAway;
            _moves.AddChild(move);
        }
    }

    private void Move(Villager villager, Town destination)
    {
        if (_towns.Move(villager, destination))
        {
            _villager = null;
            Close();
        }
    }

    private static IEnumerable<string> ListAdvice(Villager villager)
    {
        Needs needs = villager.Worker.Needs;
        if (villager.Bed == null)
        {
            yield return "No home: build one, with a bed for each person.";
        }
        if (needs.IsHungry)
        {
            yield return "Hungry: keep food in a chest.";
        }
        if (needs.SpeedRatio < 1.0)
        {
            yield return $"Works at {needs.SpeedRatio * 100.0:0}% of the usual speed.";
        }
    }

    private void ShowGear(Worker worker)
    {
        _gear.Clear();
        ItemDefinition[] gear = new[] { worker.Tool, worker.Cart }.OfType<ItemDefinition>().ToArray();
        _gear.Row(Widgets.Text(gear.Length == 0 ? "No tool: a good one in a chest makes many jobs faster" : "Uses", Widgets.SmallFontSize, Widgets.Muted));
        foreach (ItemDefinition item in gear)
        {
            _gear.Row(Widgets.Icon(item.Icon, IconSize), Widgets.Text(item.DisplayName));
        }
    }

    private void ShowLoad(Load load)
    {
        _load.Clear();
        _load.Row(Widgets.Text(load.Counts.Count == 0 ? "Carries nothing" : "Carries", Widgets.SmallFontSize, Widgets.Muted));
        foreach ((ItemDefinition item, int count) in load.Counts.OrderBy(entry => entry.Key.DisplayName))
        {
            _load.Row(Widgets.Icon(item.Icon, IconSize), Widgets.Text($"{item.DisplayName} ×{count}"));
        }
    }

    private void ShowMade(Worker worker)
    {
        _made.Clear();
        List<string> texts = [];
        if (worker.BlocksBuilt > 0)
        {
            texts.Add($"built {Widgets.Count(worker.BlocksBuilt, "block")}");
        }
        if (worker.Made.TryGetValue(Purse.CurrencyId, out int earned))
        {
            texts.Add($"earned {Widgets.FormatToxels(earned)}");
        }
        List<(ItemDefinition Item, int Count)> goods = worker.Made
            .Where(made => _items.Find(made.Key) != null)
            .Select(made => (_items.Get(made.Key), made.Value))
            .OrderByDescending(made => made.Value)
            .Take(ShownGoods)
            .ToList();
        string heading = texts.Count + goods.Count == 0 ? "Has made nothing yet" : $"So far: {string.Join(", ", texts)}";
        _made.AddChild(Widgets.Text(heading, Widgets.SmallFontSize, Widgets.Muted));
        foreach ((ItemDefinition item, int count) in goods)
        {
            _made.AddChild(new HBoxContainer().Row(Widgets.Icon(item.Icon, IconSize), Widgets.Text($"{item.DisplayName} ×{Widgets.Format(count)}")));
        }
    }
}
