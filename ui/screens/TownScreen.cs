using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The people, with the job of each, and how much of each good the town should keep.</summary>
public partial class TownScreen : PanelScreen
{
    private const int GoalStep = 10;

    private readonly Villagers _villagers;
    private readonly StockGoals _goals;
    private readonly Trade _trade;
    private readonly VBoxContainer _people = new();
    private readonly VBoxContainer _tasks = new();

    protected override string ToggleAction => "toggle_town";

    public TownScreen(Villagers villagers, StockGoals goals, Trade trade) : base(new Vector2(1060.0f, 540.0f))
    {
        _villagers = villagers;
        _goals = goals;
        _trade = trade;
        HBoxContainer columns = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.Row(Widgets.Scroll(_people), new VSeparator(), Widgets.Scroll(_tasks));
        Content.AddChild(columns);
    }

    protected override void Refresh()
    {
        Title = $"Town  -  {_villagers.Count} villagers, {_trade.Toxels} Toxels";
        _people.Clear();
        _people.Row([Widgets.Text("Villagers: click a job to change it", color: Widgets.Muted), .. _villagers.All.Select(CreatePersonRow)]);
        if (_villagers.Count == 0)
        {
            _people.AddChild(Widgets.Text("Nobody yet. Hire people at a Trade Spot.", Widgets.SmallFontSize));
        }
        _tasks.Clear();
        _tasks.Row([Widgets.Text("Stock in chests, and goals", color: Widgets.Muted), .. _goals.Tasks.Select(CreateTaskRow)]);
    }

    private Control CreatePersonRow(Villager villager)
    {
        Worker worker = villager.Worker;
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(villager.Person.Name));
        Label status = Widgets.Text($"{worker.Status}\nFood {worker.Needs.Food:0}, rest {worker.Needs.Rest:0}", Widgets.SmallFontSize, worker.IsBusy ? Widgets.Muted : Widgets.Bad);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        texts.AddChild(status);
        return new HBoxContainer().Row(
            texts.Expand(),
            Widgets.Button("<", () => ChangeJob(worker, -1)),
            Widgets.Button(worker.Job, () => ChangeJob(worker, 1)),
            Widgets.Button(">", () => ChangeJob(worker, 1)));
    }

    private void ChangeJob(Worker worker, int offset)
    {
        List<string> jobs = [Jobs.None, Jobs.Any, .. _goals.Trades];
        worker.ChangeJob(jobs[Mathf.PosMod(jobs.IndexOf(worker.Job) + offset, jobs.Count)]);
        RefreshSoon();
    }

    private Control CreateTaskRow(WorkTask task)
    {
        int stock = _goals.CountStock(task);
        int goal = _goals.GetGoal(task);
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(task.Name));
        texts.AddChild(Widgets.Text(task.Job, Widgets.SmallFontSize, Widgets.Muted));
        return new HBoxContainer().Row(
            texts.Expand(),
            Widgets.Text($"{stock} of {goal}", color: stock >= goal ? Widgets.Good : Colors.White),
            Widgets.Button("-", () => ChangeGoal(task, -GoalStep)),
            Widgets.Button("+", () => ChangeGoal(task, GoalStep)));
    }

    private void ChangeGoal(WorkTask task, int change)
    {
        _goals.SetGoal(task, _goals.GetGoal(task) + change);
        RefreshSoon();
    }
}
