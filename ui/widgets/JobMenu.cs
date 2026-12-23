using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The job of a villager, and a menu to change it.</summary>
public partial class JobMenu : OptionButton
{
    private const float Width = 180.0f;

    private readonly Worker _worker;
    private readonly StockGoals _goals;
    private IReadOnlyList<string> _jobs = [];

    public JobMenu(Worker worker, StockGoals goals)
    {
        _worker = worker;
        _goals = goals;
        FocusMode = FocusModeEnum.None;
        CustomMinimumSize = new Vector2(Width, 0.0f);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        ItemSelected += index => worker.ChangeJob(_jobs[(int)index]);
        Update();
    }

    /// <summary>The job can also change elsewhere, and new ones appear when the town grows.</summary>
    public void Update()
    {
        if (!_jobs.SequenceEqual(_goals.Jobs))
        {
            FillMenu();
        }
        int index = _jobs.ToList().IndexOf(_worker.Job);
        if (Selected != index)
        {
            Select(index);
        }
    }

    private void FillMenu()
    {
        _jobs = _goals.Jobs.ToList();
        Clear();
        foreach (string job in _jobs)
        {
            AddItem(job);
        }
    }
}
