using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one job in the WorkTab.</summary>
public partial class JobCard : PanelContainer
{
    /// <summary>Advice appears when the villagers lose at least this share of their time.</summary>
    private const double WorthAdvice = 0.5;
    private const int ShownPriorities = 3;

    private readonly StockGoals _goals;
    private readonly Workforce _workforce;
    private readonly Label _count = Widgets.Text();
    private readonly Button _remove;
    private readonly Button _add;
    private readonly Label _warning = Widgets.Text("Nobody does this", Widgets.SmallFontSize, Widgets.Bad);
    private readonly Func<string> _describe;
    private readonly Label _description = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    private readonly Label _first = Widgets.Paragraph("", Widgets.SmallFontSize);
    private readonly HBoxContainer _priorities = new();
    private readonly TimeUseBar _timeUse = new();
    private readonly Label _advice = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Idle);
    private readonly List<GoodRow> _goods;

    public string Job { get; }
    public int GoodsCount => _goods.Count;

    /// <param name="describe">Returns a description, for a job that doesn't make any goods. Empty for the other jobs.</param>
    /// <param name="showPriorities">Opens the screen that changes the priorities of this job.</param>
    /// <param name="onStaffChanged">Called after someone got or lost the job, because the other cards must be updated too.</param>
    public JobCard(
        string job,
        Func<string> describe,
        IReadOnlyList<WorkTask> tasks,
        StockGoals goals,
        ProductionLog production,
        Workforce workforce,
        Sales sales,
        ItemCatalog items,
        Action showPriorities,
        Action onStaffChanged)
    {
        Job = job;
        _goals = goals;
        _workforce = workforce;
        _describe = describe;
        ThemeTypeVariation = "Card";
        _remove = Widgets.Button("-", () => Change(workforce.Remove));
        _add = Widgets.Button("+", () => Change(workforce.Add));
        _goods = tasks.Select(task => new GoodRow(task, goals, production, sales, items)).ToList();
        _priorities.Row(_first, Widgets.Button("Priorities", showPriorities));
        VBoxContainer rows = new VBoxContainer().Row(new HBoxContainer().Row(Widgets.Text(job).Expand(), _warning, _count, _remove, _add));
        AddChild(rows.Row(_description, _priorities, _timeUse, _advice).Row([.. _goods]));

        void Change(Func<string, bool> addOrRemove)
        {
            addOrRemove(job);
            onStaffChanged();
        }
    }

    /// <param name="duties">The duties of this job, from the first priority to the last.</param>
    public void Refresh(IReadOnlyList<Duty> duties)
    {
        ShowPriorities(duties);
        int count = _workforce.Count(Job);
        _count.Text = Widgets.Count(count, "villager");
        _count.AddThemeColorOverride("font_color", count == 0 ? Widgets.Muted : Colors.White);
        _remove.Disabled = count == 0;
        _add.Disabled = _workforce.Count(Jobs.None) == 0;
        _warning.Visible = count == 0 && _workforce.Count(Jobs.Any) == 0 && _goods.Any(good => _goals.IsBelowGoal(good.Task));
        _count.Visible = !_warning.Visible;
        _description.Text = _describe();
        _description.Visible = _description.Text != "";
        TimeUse timeUse = _workforce.SumTimeUse(Job);
        _timeUse.Update(timeUse);
        _advice.Text = _timeUse.Visible ? GetAdvice(timeUse) : "";
        _advice.Visible = _advice.Text != "";
        foreach (GoodRow good in _goods)
        {
            good.HasMerchant = _workforce.Count(Jobs.Merchant) > 0;
            good.Refresh();
        }
    }

    private void ShowPriorities(IReadOnlyList<Duty> duties)
    {
        _priorities.Visible = duties.Count(duty => duty.Wanted > 0) > 1;
        List<string> toDo = duties.Where(duty => duty.IsToDo).Select(duty => duty.Name.ToLower()).Take(ShownPriorities).ToList();
        _first.Text = toDo.Count == 0 ? "Every goal is reached" : $"First {string.Join(", then ", toDo)}";
    }

    /// <summary>Explains what slows this job down. Empty if nothing does.</summary>
    private string GetAdvice(TimeUse timeUse)
    {
        if (timeUse.GetShare(Activity.Waiting) >= WorthAdvice && _workforce.FindReasonToWait(Job) is string reason)
            return $"Waiting: {reason}";
        return timeUse.GetShare(Activity.OnTheWay) >= WorthAdvice ? "They walk a lot. A chest or a workplace closer by, a road or a cart helps." : "";
    }
}
