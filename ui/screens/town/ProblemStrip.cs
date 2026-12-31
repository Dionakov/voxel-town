using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the worst problems of the town side by side.</summary>
public partial class ProblemStrip : HBoxContainer
{
    private const int MaxShown = 3;

    private readonly Town _town;
    private readonly Workforce _workforce;
    private readonly ProblemCard[] _cards = Enumerable.Range(0, MaxShown).Select(_ => new ProblemCard()).ToArray();
    private readonly Action<Villager> _showVillager;
    private readonly Action _showBuildings;
    private readonly Action _onFixed;

    /// <param name="onFixed">Called after a button changed the town.</param>
    public ProblemStrip(Town town, Workforce workforce, Action<Villager> showVillager, Action showBuildings, Action onFixed)
    {
        _town = town;
        _workforce = workforce;
        _showVillager = showVillager;
        _showBuildings = showBuildings;
        _onFixed = onFixed;
        this.Row([.. _cards]);
    }

    public void Refresh()
    {
        IReadOnlyList<Problem> problems = _town.Problems.List();
        Visible = problems.Count > 0;
        foreach ((int index, ProblemCard card) in _cards.Index())
        {
            card.Visible = index < problems.Count;
            if (card.Visible)
            {
                Show(card, problems[index]);
            }
        }
    }

    private void Show(ProblemCard card, Problem problem)
    {
        if (problem.Task is WorkTask task && _town.Goals.GetGoal(task) == 0)
        {
            card.Update(problem, $"Keep {task.FirstGoal}", isFix: true, () => Fix(() => _town.Goals.SetGoal(task, task.FirstGoal)));
        }
        else if (problem.Job is string job && _workforce.Count(Jobs.None) > 0)
        {
            card.Update(problem, "Add one", isFix: true, () => Fix(() => _workforce.Add(job)));
        }
        else if (problem.Villager is Villager villager)
        {
            card.Update(problem, "Show", isFix: false, () => _showVillager(villager));
        }
        else if (problem.Kind == ProblemKind.NoBed)
        {
            card.Update(problem, "Homes", isFix: false, _showBuildings);
        }
        else
        {
            card.Update(problem, "", isFix: false, () => { });
        }
    }

    private void Fix(Action change)
    {
        change();
        _onFixed();
    }
}
