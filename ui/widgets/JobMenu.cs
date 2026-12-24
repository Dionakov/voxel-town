using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the job or the crew of a villager, with a menu to change it.</summary>
public partial class JobMenu : OptionButton
{
    private const float Width = 180.0f;

    private readonly Worker _worker;
    private readonly StockGoals _goals;
    private readonly Crews _crews;
    private IReadOnlyList<Choice> _choices = [];

    /// <param name="CrewId">The crew to join. Null if the choice is a job.</param>
    private sealed record Choice(string Text, string? CrewId = null);

    public JobMenu(Worker worker, StockGoals goals, Crews crews)
    {
        _worker = worker;
        _goals = goals;
        _crews = crews;
        FocusMode = FocusModeEnum.None;
        CustomMinimumSize = new Vector2(Width, 0.0f);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        ItemSelected += index => Choose(_choices[(int)index]);
        Update();
    }

    /// <summary>Updates the menu, because the job can also change elsewhere, and the growth of the town adds new jobs.</summary>
    public void Update()
    {
        List<Choice> choices = ListChoices();
        if (!_choices.SequenceEqual(choices))
        {
            _choices = choices;
            FillMenu();
        }
        int index = choices.FindIndex(choice => _worker.CrewId != null ? choice.CrewId == _worker.CrewId : choice.Text == _worker.Job);
        if (Selected != index)
        {
            Select(index);
        }
    }

    private List<Choice> ListChoices()
    {
        IEnumerable<Choice> jobs = _goals.Jobs.Select(job => new Choice(job));
        return _crews.IsOpen ? [.. jobs, .. _crews.Types.Select(crew => new Choice(crew.Name, crew.Id))] : jobs.ToList();
    }

    private void Choose(Choice choice)
    {
        if (_crews.Types.FirstOrDefault(crew => crew.Id == choice.CrewId) is CrewType crew)
        {
            _crews.Join(crew, _worker);
        }
        else
        {
            _worker.ChangeJob(choice.Text);
        }
    }

    private void FillMenu()
    {
        Clear();
        foreach (Choice choice in _choices)
        {
            AddItem(choice.Text);
        }
    }
}
