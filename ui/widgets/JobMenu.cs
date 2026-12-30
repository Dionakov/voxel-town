using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the jobs or the crew of a villager, with a menu to tick one or several jobs, or to choose a crew. The menu says how many villagers have each job.</summary>
public partial class JobMenu : MenuButton
{
    private const float Width = 210.0f;

    private readonly Worker _worker;
    private readonly StockGoals _goals;
    private readonly Crews _crews;
    private readonly Workforce _workforce;
    private IReadOnlyList<string> _jobs = [];
    private IReadOnlyList<CrewType> _shownCrews = [];

    public JobMenu(Worker worker, StockGoals goals, Crews crews, Workforce workforce)
    {
        _worker = worker;
        _goals = goals;
        _crews = crews;
        _workforce = workforce;
        FocusMode = FocusModeEnum.None;
        Flat = false;
        Alignment = HorizontalAlignment.Left;
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        CustomMinimumSize = new Vector2(Width, 0.0f);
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
        string crew = _crews.Types.FirstOrDefault(type => type.Id == _worker.CrewId)?.Name ?? "";
        Text = crew != "" ? crew : string.Join(", ", _worker.Jobs);
        TooltipText = Text;
        foreach ((int index, string job) in jobs.Index())
        {
            GetPopup().SetItemText(index, $"{job} ({_workforce.Count(job)})");
            GetPopup().SetItemChecked(index, _worker.CrewId == null && _worker.Jobs.Contains(job));
        }
        foreach ((int index, CrewType type) in crews.Index())
        {
            GetPopup().SetItemChecked(jobs.Count + index, type.Id == _worker.CrewId);
        }
    }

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
