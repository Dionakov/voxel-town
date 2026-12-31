using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows the worst problems of the town, then a table with one row for each job, and the people who have no job.
/// </summary>
public partial class WorkTab : VBoxContainer
{
    private const int FaceSize = 32;
    private const string LastDay = "During the last day";

    private static readonly Dictionary<string, string> SpecialJobs = new()
    {
        [Jobs.Builder] = "Builds your designs",
        [Jobs.Any] = "Does what the town needs most",
    };

    private readonly Town _town;
    private readonly Workforce _workforce;
    private readonly ItemCatalog _items;
    private readonly Action<string> _showPriorities;
    private readonly Action<Villager> _showVillager;
    private readonly ProblemStrip _problems;
    private readonly VBoxContainer _list = new();
    private readonly PanelContainer _tray = new() { ThemeTypeVariation = "Card" };
    private readonly HBoxContainer _freeFaces = new();
    private readonly Label _freeText = Widgets.Text();
    private IReadOnlyList<Villager> _shownFree = [];
    private Dictionary<string, JobRow> _rows = [];
    private IReadOnlyList<WorkTask> _shownTasks = [];
    private IReadOnlyList<string> _shownJobs = [];

    /// <param name="showPriorities">Opens the screen that changes the priorities of that job.</param>
    public WorkTab(Town town, Workforce workforce, ItemCatalog items, Action<string> showPriorities, Action<Villager> showVillager, Action showBuildings)
    {
        Name = "Work";
        _town = town;
        _workforce = workforce;
        _items = items;
        _showPriorities = showPriorities;
        _showVillager = showVillager;
        _problems = new ProblemStrip(town, workforce, showVillager, showBuildings, Refresh);
        _list.AddThemeConstantOverride("separation", 0);
        VBoxContainer table = new VBoxContainer().Row(CreateHeadings(), _list);
        table.AddThemeConstantOverride("separation", 2);
        ScrollContainer scroll = Widgets.Scroll(table);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        _tray.AddChild(new HBoxContainer().Row(_freeFaces, _freeText));
        this.Row(_problems, scroll, _tray);
    }

    public void Refresh()
    {
        // Create the rows again when the growth of the town adds new goods or jobs.
        if (!_shownTasks.SequenceEqual(_town.Goals.Tasks) || !_shownJobs.SequenceEqual(_town.Goals.Jobs))
        {
            MakeRows();
        }
        _problems.Refresh();
        ShowFreePeople();
        IReadOnlyList<Duty> duties = _town.Priorities.ListDuties();
        foreach ((string job, JobRow row) in _rows)
        {
            row.Refresh(_town.Priorities.ListFor(job, duties));
        }
    }

    private static HBoxContainer CreateHeadings()
    {
        return new HBoxContainer().Row(
            Create("Job", JobRow.JobWidth),
            Create("People", JobRow.PeopleWidth),
            Create("Good").Expand(),
            Create("In stock / goal", GoodRow.StockWidth),
            Create("Made", GoodRow.NumberWidth, HorizontalAlignment.Right, LastDay),
            Create("Used", GoodRow.NumberWidth, HorizontalAlignment.Right, LastDay),
            Create("Working, walking, waiting", JobRow.TimeWidth));

        static Label Create(string text, float width = 0.0f, HorizontalAlignment alignment = HorizontalAlignment.Left, string hint = "")
        {
            Label label = Widgets.Text(text, Widgets.SmallFontSize, Widgets.Muted);
            label.CustomMinimumSize = new Vector2(width, 0.0f);
            label.HorizontalAlignment = alignment;
            label.TooltipText = hint;
            label.MouseFilter = MouseFilterEnum.Pass;
            return label;
        }
    }

    private void MakeRows()
    {
        _shownTasks = _town.Goals.Tasks.ToList();
        _shownJobs = _town.Goals.Jobs;
        _list.Clear();
        // The jobs that make goods come first, because the special ones have nothing to compare.
        _rows = _shownJobs.Where(job => job != Jobs.None).OrderBy(SpecialJobs.ContainsKey).ToDictionary(job => job, CreateRow);
        foreach (JobRow row in _rows.Values)
        {
            _list.AddChild(row);
        }
    }

    private JobRow CreateRow(string job) =>
        new(job, SpecialJobs.GetValueOrDefault(job, ""), _town, _workforce, _items, () => _showPriorities(job), _showVillager, Refresh);

    private void ShowFreePeople()
    {
        IReadOnlyList<Villager> free = _workforce.List(Jobs.None);
        _tray.Visible = free.Count > 0;
        if (free.SequenceEqual(_shownFree))
            return;
        _shownFree = free;
        _freeFaces.Clear();
        foreach (Villager villager in free)
        {
            _freeFaces.AddChild(new FaceButton(villager, Jobs.None, FaceSize, _showVillager));
        }
        _freeText.Text = $"{(free.Count == 1 ? $"{free[0].Person.Name} has" : $"{free.Count} people have")} no job. Drag a face onto a job.";
    }
}
