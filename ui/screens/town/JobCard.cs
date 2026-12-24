using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>One job of the WorkTab.</summary>
public partial class JobCard : PanelContainer
{
    /// <summary>From this share of the time.</summary>
    private const double WorthAdvice = 0.5;

    private readonly string _job;
    private readonly StockGoals _goals;
    private readonly Workforce _workforce;
    private readonly Label _count = Widgets.Text();
    private readonly Button _remove;
    private readonly Button _add;
    private readonly Label _warning = Widgets.Text("Nobody does this", Widgets.SmallFontSize, Widgets.Bad);
    private readonly Func<string> _describe;
    private readonly Label _description = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    private readonly TimeUseBar _timeUse = new();
    private readonly Label _advice = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Idle);
    private readonly List<GoodRow> _goods;

    public int GoodsCount => _goods.Count;

    /// <param name="describe">For a job that makes nothing by itself. Else empty.</param>
    /// <param name="onStaffChanged">After somebody got or lost the job: the other cards depend on it.</param>
    public JobCard(string job, Func<string> describe, IReadOnlyList<WorkTask> tasks, StockGoals goals, ProductionLog production, Workforce workforce, Sales sales, ItemCatalog items, Action onStaffChanged)
    {
        _job = job;
        _goals = goals;
        _workforce = workforce;
        _describe = describe;
        ThemeTypeVariation = "Card";
        _remove = Widgets.Button("-", () => Change(workforce.Remove));
        _add = Widgets.Button("+", () => Change(workforce.Add));
        _goods = tasks.Select(task => new GoodRow(task, goals, production, sales, items)).ToList();
        VBoxContainer rows = new VBoxContainer().Row(new HBoxContainer().Row(Widgets.Text(job).Expand(), _warning, _count, _remove, _add));
        AddChild(rows.Row(_description, _timeUse, _advice).Row([.. _goods]));

        void Change(Func<string, bool> addOrRemove)
        {
            addOrRemove(job);
            onStaffChanged();
        }
    }

    public void Refresh()
    {
        int count = _workforce.Count(_job);
        _count.Text = Widgets.Count(count, "villager");
        _count.AddThemeColorOverride("font_color", count == 0 ? Widgets.Muted : Colors.White);
        _remove.Disabled = count == 0;
        _add.Disabled = _workforce.Count(Jobs.None) == 0;
        _warning.Visible = count == 0 && _workforce.Count(Jobs.Any) == 0 && _goods.Any(good => _goals.IsBelowGoal(good.Task));
        _count.Visible = !_warning.Visible;
        _description.Text = _describe();
        _description.Visible = _description.Text != "";
        TimeUse timeUse = _workforce.SumTimeUse(_job);
        _timeUse.Update(timeUse);
        _advice.Text = _timeUse.Visible ? GetAdvice(timeUse) : "";
        _advice.Visible = _advice.Text != "";
        foreach (GoodRow good in _goods)
        {
            good.CanSell = _workforce.Count(Jobs.Merchant) > 0;
            good.Refresh();
        }
    }

    /// <summary>What slows this job down. Empty when nothing does.</summary>
    private string GetAdvice(TimeUse timeUse)
    {
        if (timeUse.GetShare(Activity.Waiting) >= WorthAdvice && _workforce.FindReasonToWait(_job) is string reason)
            return $"Waiting: {reason}";
        return timeUse.GetShare(Activity.OnTheWay) >= WorthAdvice ? "They walk a lot. A chest or a workplace closer by, a road or a cart helps." : "";
    }
}
