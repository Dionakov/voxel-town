using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a villager does: one errand after the other. TownWork finds the errands.</summary>
public class Worker(Walker walker, Trait trait, Claims claims)
{
    private const double SecondsBetweenSearches = 2.0;
    private static readonly IReadOnlyDictionary<string, string> NoObstacles = new Dictionary<string, string>();

    public Walker Walker => walker;
    public Needs Needs { get; } = new();
    public Load Load { get; } = new(trait.CarryCapacity);
    public OutOfReach OutOfReach { get; } = new();
    /// <summary>Theirs until they change jobs. Null for somebody who only has the basic ones that everybody has.</summary>
    public ItemDefinition? Tool { get; private set; }
    /// <summary>Theirs as long as they have a job. Null for somebody who carries things by hand.</summary>
    public ItemDefinition? Cart { get; private set; }
    /// <summary>Errands that couldn't be done since the last one that was: a lot of them means that the villager is stuck.</summary>
    public int FailuresInARow { get; private set; }
    /// <summary>A name from Jobs.</summary>
    public string Job { get; private set; } = Jobs.None;
    /// <summary>The crew whose foreman chooses the job. Null for somebody whose job the player chose.</summary>
    public string? CrewId { get; private set; }
    /// <summary>What the villager is doing, or why nothing.</summary>
    public string Status { get; private set; } = "";
    /// <summary>What the player wants them to do first: the ids of duties. Null to do as their crew, or as the others with their job.</summary>
    public IReadOnlyList<string>? OwnOrder { get; set; }
    /// <summary>What they work on for the town, also while they carry it away or eat. Null for somebody with nothing to do.</summary>
    public string? DutyId { get; private set; }
    /// <summary>Why they couldn't do what comes before their duty, by the id of the duty. From the last time they looked for work.</summary>
    public IReadOnlyDictionary<string, string> Obstacles { get; set; } = NoObstacles;
    /// <summary>In this job.</summary>
    public TimeUse TimeUse { get; private set; }
    /// <summary>1 is ordinary.</summary>
    public double WorkSpeed => trait.WorkSpeedRatio * Needs.SpeedRatio;
    /// <summary>Null when there is nothing to do.</summary>
    public Step? CurrentStep { get; private set; }
    /// <summary>The block of the errand. Null when there is nothing to do.</summary>
    public Vector3I? Target => _errand?.Target;
    public bool IsBusy => IsAway || _errand != null;
    /// <summary>Travels to another town.</summary>
    public bool IsAway { get; private set; }
    /// <summary>Where they are on a road while they are away. Null when nobody can see them.</summary>
    public Vector3? RoadPosition { get; private set; }
    /// <summary>Looked for an errand and found none.</summary>
    public bool IsIdle => !IsAway && _errand == null && _secondsToSearch > 0.0;
    /// <summary>Looking for an errand is slow, so the owner of a crowd decides when each one happens.</summary>
    public bool WantsErrand => !IsAway && _errand == null && _secondsToSearch <= 0.0;
    /// <summary>Counts the errands that ended.</summary>
    public int Revision { get; private set; }

    /// <summary>All that they made, gathered or earned since they came, by the id of the items.</summary>
    public IReadOnlyDictionary<StringName, int> Made => _made;
    /// <summary>Since they came.</summary>
    public int BlocksBuilt { get; private set; }

    private readonly Dictionary<StringName, int> _made = [];
    private Errand? _errand;
    private IEnumerator<Step>? _steps;
    private double _secondsToSearch;

    public WorkerState GetState() =>
        new(Job, Needs.Food, Needs.Rest, Load.Counts.Select(entry => new SavedStack(entry.Key.Id, entry.Value)).ToList(), Tool?.Id, Cart?.Id, CrewId, _made.ToDictionary(), BlocksBuilt, OwnOrder);

    public void Restore(WorkerState state, ItemCatalog items)
    {
        Job = state.Job;
        CrewId = state.CrewId;
        OwnOrder = state.OwnOrder;
        Needs.Restore(state.Food, state.Rest);
        Tool = state.ToolId is string toolId ? items.Find(toolId) : null;
        SetCart(state.CartId is string cartId ? items.Find(cartId) : null);
        BlocksBuilt = state.BlocksBuilt;
        foreach ((StringName itemId, int count) in state.Made ?? new Dictionary<StringName, int>())
        {
            AddMade(itemId, count);
        }
        foreach (SavedStack stack in state.Load)
        {
            if (items.Find(stack.ItemId) is ItemDefinition item)
            {
                Load.Add(item, stack.Count);
            }
        }
    }

    public void AddMade(StringName itemId, int count) => _made[itemId] = _made.GetValueOrDefault(itemId) + count;

    public void AddBuilt() => BlocksBuilt += 1;

    /// <summary>The tool they had goes into their hands, to be put in a chest.</summary>
    /// <param name="tool">Null to have none.</param>
    public void ChangeTool(ItemDefinition? tool)
    {
        if (Tool != null)
        {
            Load.Add(Tool, 1);
        }
        Tool = tool;
        Revision += 1;
    }

    /// <summary>The cart they had goes into their hands, to be put in a chest.</summary>
    /// <param name="cart">Null to have none.</param>
    public void ChangeCart(ItemDefinition? cart)
    {
        if (Cart != null)
        {
            Load.Add(Cart, 1);
        }
        SetCart(cart);
        Revision += 1;
    }

    private void SetCart(ItemDefinition? cart)
    {
        Cart = cart;
        Load.CartCapacity = cart?.CartCapacity ?? 0;
    }

    /// <summary>How many times as fast their tool makes a kind of work: 1 without the right one.</summary>
    public double GetToolSpeed(ToolKind kind) => Tool?.Tool is ToolStats own && own.Kind == kind ? own.Speed : 1.0;

    /// <summary>Their own tool, if it's better than the basic one.</summary>
    public ToolStats ChooseTool(ToolStats basic) => GetToolSpeed(basic.Kind) > basic.Speed ? Tool!.Tool! : basic;

    /// <param name="crewId">Null to leave the crew too.</param>
    public void ChangeJob(string job, string? crewId = null)
    {
        if (job != Job)
        {
            TimeUse = new TimeUse();
        }
        // An order is for the duties of a job, or of a crew.
        if (crewId != CrewId || (crewId == null && job != Job))
        {
            OwnOrder = null;
        }
        Job = job;
        CrewId = crewId;
        Revision += 1;
        Stop();
        _secondsToSearch = 0.0;
        Status = "";
        DutyId = null;
        Obstacles = NoObstacles;
    }

    /// <summary>For the errand that they are about to start.</summary>
    public void TakeJobOfCrew(string job)
    {
        if (job != Job)
        {
            TimeUse = new TimeUse();
            Job = job;
        }
    }

    /// <summary>Looks for work again at once. A meal, a night or a trip to a chest goes on.</summary>
    public void DropDuty()
    {
        if (_errand?.DutyId != null)
        {
            Stop();
        }
        _secondsToSearch = 0.0;
    }

    public void Start(ErrandChoice choice)
    {
        Stop();
        if (choice.Errand is not Errand errand)
        {
            Status = choice.Reason;
            DutyId = null;
            _secondsToSearch = SecondsBetweenSearches;
            return;
        }
        Status = errand.Description;
        DutyId = errand.DutyId ?? DutyId;
        _errand = errand;
        _steps = errand.Steps.GetEnumerator();
        if (!errand.IsShared)
        {
            claims.Take(errand.Target);
        }
        GoToNextStep();
    }

    /// <summary>To another town. Call it at the end of an errand, or without one.</summary>
    public void Leave() => IsAway = true;

    /// <summary>Instead of Tick() while they are away: they don't get hungry or tired.</summary>
    /// <param name="roadPosition">Null away from the roads.</param>
    public void Travel(string status, Vector3? roadPosition, double delta)
    {
        Status = status;
        RoadPosition = roadPosition;
        TimeUse = TimeUse.Add(Activity.OnTheWay, delta);
    }

    /// <summary>To where they left.</summary>
    public void ComeBack()
    {
        IsAway = false;
        RoadPosition = null;
        Status = "";
        Revision += 1;
    }

    /// <summary>Out of a pit, for example.</summary>
    public void Rescue(Vector3I cell)
    {
        Stop();
        FailuresInARow = 0;
        walker.PutAt(cell);
    }

    /// <summary>Gives up the errand. What's in the hands stays there.</summary>
    public void Stop()
    {
        if (_errand is { IsShared: false })
        {
            claims.Release(_errand.Target);
        }
        _steps?.Dispose();
        _steps = null;
        _errand = null;
        CurrentStep = null;
        walker.Stop();
    }

    public void Tick(double delta)
    {
        Needs.Tick(delta);
        OutOfReach.Tick(delta);
        walker.SpeedRatio = Needs.SpeedRatio;
        _secondsToSearch = Math.Max(_secondsToSearch - delta, 0.0);
        if (_errand is not { IsPersonal: true })
        {
            TimeUse = TimeUse.Add(GetActivity(), delta);
        }
        switch (CurrentStep?.Tick(this, delta))
        {
            case StepResult.Done:
                GoToNextStep();
                break;
            case StepResult.Failed:
                OutOfReach.Add(CurrentStep is GoStep walk ? walk.Block : _errand!.Target);
                FailuresInARow += 1;
                Stop();
                _secondsToSearch = SecondsBetweenSearches;
                break;
        }
    }

    private Activity GetActivity() => CurrentStep switch
    {
        null => Activity.Waiting,
        GoStep => Activity.OnTheWay,
        _ => Activity.AtWork,
    };

    private void GoToNextStep()
    {
        if (_steps!.MoveNext())
        {
            CurrentStep = _steps.Current;
            return;
        }
        Revision += 1;
        FailuresInARow = 0;
        Stop();
    }
}
