using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows a card for each job: how many villagers have it, what they make, and how
/// much of it the town should keep.
/// </summary>
public partial class WorkTab : VBoxContainer
{
    private const int Columns = 2;
    /// <summary>
    /// The approximate height of the top of a card, counted in rows of goods. It is only
    /// used to fill the columns evenly.
    /// </summary>
    private const int CardHeadingHeight = 3;

    private static readonly Dictionary<string, string> SpecialJobs = new()
    {
        [Jobs.Builder] = "Builds the designs you place",
        [Jobs.Merchant] = "Sells the goods you mark at the Trade Spot, as long as their price is good",
        [Jobs.Any] = "Does whatever the town needs most",
    };

    private readonly StockGoals _goals;
    private readonly ProductionLog _production;
    private readonly Workforce _workforce;
    private readonly Sales _sales;
    private readonly ItemCatalog _items;
    private readonly Priorities _priorities;
    private readonly Action<string> _showPriorities;
    private readonly Label _free = Widgets.Text();
    private readonly VBoxContainer[] _columns = Enumerable.Range(0, Columns).Select(_ => new VBoxContainer().Row().Expand()).ToArray();
    private IReadOnlyList<JobCard> _cards = [];
    private IReadOnlyList<WorkTask> _shownTasks = [];
    private IReadOnlyList<string> _shownJobs = [];

    /// <param name="showPriorities">Opens the screen that changes the priorities of that job.</param>
    public WorkTab(StockGoals goals, ProductionLog production, Workforce workforce, Sales sales, ItemCatalog items, Priorities priorities, Action<string> showPriorities)
    {
        Name = "Work";
        _goals = goals;
        _production = production;
        _workforce = workforce;
        _sales = sales;
        _items = items;
        _priorities = priorities;
        _showPriorities = showPriorities;
        ScrollContainer scroll = Widgets.Scroll(new HBoxContainer().Row([.. _columns]));
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(_free, scroll);
    }

    public void Refresh()
    {
        // Create the cards again when the growth of the town adds new goods or jobs.
        if (_cards.Count == 0 || !_shownTasks.SequenceEqual(_goals.Tasks) || !_shownJobs.SequenceEqual(_goals.Jobs))
        {
            MakeCards();
        }
        int free = _workforce.Count(Jobs.None);
        _free.Text = free == 0
            ? "Everybody has a job. Press - on a job to take it from somebody, or give people several jobs in the Villagers tab."
            : $"{Widgets.Count(free, "villager")} without a job. Press + on a job to give it to one of them.";
        _free.AddThemeColorOverride("font_color", free == 0 ? Widgets.Muted : Widgets.Good);
        IReadOnlyList<Duty> duties = _priorities.ListDuties();
        foreach (JobCard card in _cards)
        {
            card.Refresh(_priorities.ListFor(card.Job, duties));
        }
    }

    private void MakeCards()
    {
        _shownTasks = _goals.Tasks.ToList();
        _shownJobs = _goals.Jobs;
        _cards = _shownJobs.Where(job => job != Jobs.None).Select(CreateCard).ToList();
        foreach (VBoxContainer column in _columns)
        {
            column.Clear();
        }
        LayOut();
    }

    private JobCard CreateCard(string job)
    {
        List<WorkTask> tasks = _shownTasks.Where(task => task.Job == job).ToList();
        return new JobCard(job, () => Describe(job), tasks, _goals, _production, _workforce, _sales, _items, () => _showPriorities(job), Refresh);
    }

    private string Describe(string job)
    {
        string description = SpecialJobs.GetValueOrDefault(job, "");
        if (job != Jobs.Merchant)
            return description;
        if (_sales.IsAnythingForSale && _workforce.Count(Jobs.Merchant) == 0)
            return $"{description}. Nobody has this job yet, so nothing is sold";
        int earned = _sales.CountEarned();
        return earned > 0
            ? $"{description}. Earned in the last day: {Widgets.FormatToxels(earned)}"
            : description;
    }

    /// <summary>Puts each card in the column that is the shortest so far.</summary>
    private void LayOut()
    {
        int[] heights = new int[Columns];
        foreach (JobCard card in _cards)
        {
            int shortest = heights.Index().MinBy(column => column.Item).Index;
            _columns[shortest].AddChild(card);
            heights[shortest] += CardHeadingHeight + card.GoodsCount;
        }
    }
}
