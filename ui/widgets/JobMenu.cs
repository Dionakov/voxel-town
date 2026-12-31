using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the jobs or the crew of a villager, with a menu to tick one or several jobs, or to choose a crew. The menu says how many villagers have each job, and how good this one is at it.</summary>
public partial class JobMenu : MenuButton
{
    private const float Width = 240.0f;
    private const int StarsWidth = 80;

    private readonly Worker _worker;
    private readonly StockGoals _goals;
    private readonly Crews _crews;
    private readonly Workforce _workforce;
    private readonly string? _label;
    private IReadOnlyList<string> _jobs = [];
    private IReadOnlyList<CrewType> _shownCrews = [];

    /// <param name="label">The text of the button. Null to show the jobs.</param>
    public JobMenu(Worker worker, StockGoals goals, Crews crews, Workforce workforce, string? label = null)
    {
        _label = label;
        _worker = worker;
        _goals = goals;
        _crews = crews;
        _workforce = workforce;
        FocusMode = FocusModeEnum.None;
        Flat = false;
        Alignment = HorizontalAlignment.Left;
        AddThemeConstantOverride("icon_max_width", StarsWidth);
        IconAlignment = HorizontalAlignment.Right;
        TextOverrunBehavior = label == null ? TextServer.OverrunBehavior.TrimEllipsis : TextServer.OverrunBehavior.NoTrimming;
        CustomMinimumSize = new Vector2(label == null ? Width : 0.0f, 0.0f);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        // The menu stays open, to tick several jobs in a row.
        GetPopup().HideOnCheckableItemSelection = false;
        GetPopup().IndexPressed += index => Choose((int)index);
        Update();
    }

    /// <summary>Updates the menu, because the jobs can also change elsewhere, and the growth of the town adds new ones.</summary>
    public void Update()
    {
        List<string> jobs = _goals.Jobs.Where(job => job != Jobs.None).ToList();
        IReadOnlyList<CrewType> crews = _crews.IsOpen ? _crews.Types : [];
        if (!_jobs.SequenceEqual(jobs) || !_shownCrews.SequenceEqual(crews))
        {
            _jobs = jobs;
            _shownCrews = crews;
            FillMenu();
        }
        TooltipText = Describe(_worker, _crews);
        Text = _label ?? TooltipText;
        Icon = _label == null && IsTrade(_worker.Job) ? Stars.GetPicture(_worker.Skills.GetStars(_worker.Job)) : null;
        foreach ((int index, string job) in jobs.Index())
        {
            GetPopup().SetItemText(index, $"{job} ({_workforce.Count(job)})");
            GetPopup().SetItemIcon(index, IsTrade(job) ? Stars.GetPicture(_worker.Skills.GetStars(job)) : null);
            GetPopup().SetItemChecked(index, _worker.CrewId == null && _worker.Jobs.Contains(job));
        }
        foreach ((int index, CrewType type) in crews.Index())
        {
            GetPopup().SetItemChecked(jobs.Count + index, type.Id == _worker.CrewId);
        }
    }

    /// <summary>The name of their crew, or else their jobs.</summary>
    public static string Describe(Worker worker, Crews crews) =>
        crews.Types.FirstOrDefault(type => type.Id == worker.CrewId)?.Name ?? string.Join(", ", worker.Jobs);

    /// <summary>Whether one can earn stars in this job.</summary>
    public static bool IsTrade(string job) => job is not (Jobs.None or Jobs.Any or Jobs.Foreman);

    private void Choose(int index)
    {
        if (index < _jobs.Count)
        {
            _worker.SetJob(_jobs[index], !GetPopup().IsItemChecked(index));
        }
        else
        {
            _crews.Join(_shownCrews[index - _jobs.Count], _worker);
        }
        Update();
    }

    private void FillMenu()
    {
        PopupMenu menu = GetPopup();
        menu.Clear();
        foreach (string job in _jobs)
        {
            menu.AddCheckItem(job);
        }
        foreach (CrewType crew in _shownCrews)
        {
            menu.AddRadioCheckItem(crew.Name);
        }
    }
}
