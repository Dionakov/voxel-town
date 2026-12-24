using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The working side of a villager: their job, needs, tool, load and current errand. TownWork finds the errands.
/// </summary>
public class Worker(Walker walker, Trait trait, Claims claims)
{
    private const double SecondsBetweenSearches = 2.0;
    private static readonly IReadOnlyDictionary<string, string> NoObstacles = new Dictionary<string, string>();

    public Walker Walker => walker;
    public Needs Needs { get; } = new();
    public Load Load { get; } = new(trait.CarryCapacity);
    public OutOfReach OutOfReach { get; } = new();
    /// <summary>
    /// The better tool that the villager got from the town. They keep it until a change of job makes it useless. Null
    /// if they only use the basic tools, which everyone has.
    /// </summary>
    public ItemDefinition? Tool { get; private set; }
    /// <summary>
    /// The cart that the villager got from the town. They keep it as long as they have a job.
    /// Null if they carry things by hand.
    /// </summary>
    public ItemDefinition? Cart { get; private set; }
    /// <summary>
    /// How many errands failed since the last one that succeeded. A high number means that the villager is stuck.
    /// </summary>
    public int FailuresInARow { get; private set; }
    /// <summary>The name of the job: one of Jobs, or the Job of a WorkTask.</summary>
    public string Job { get; private set; } = Jobs.None;
    /// <summary>The id of the crew. Its foreman chooses the villager's job. Null for a villager who isn't in a crew.</summary>
    public string? CrewId { get; private set; }
    /// <summary>What the villager is doing, or why they do nothing, to show the player.</summary>
    public string Status { get; private set; } = "";
    /// <summary>
    /// The order of duties that the player chose for this villager: a list of duty ids. Null to follow
    /// the order of their crew or job.
    /// </summary>
    public IReadOnlyList<string>? OwnOrder { get; set; }
    /// <summary>
    /// The id of the duty they are working on. It stays the same while they carry the result away or eat.
    /// Null when they have nothing to do.
    /// </summary>
    public string? DutyId { get; private set; }
    /// <summary>
    /// The duties that they should do first but can't: the reason why, by duty id.
    /// Updated each time they look for work.
    /// </summary>
    public IReadOnlyDictionary<string, string> Obstacles { get; set; } = NoObstacles;
    /// <summary>How the villager spent their time in the current job.</summary>
    public TimeUse TimeUse { get; private set; }
    /// <summary>How fast the villager works, from their trait and their needs. 1 is the normal speed.</summary>
    public double WorkSpeed => trait.WorkSpeedRatio * Needs.SpeedRatio;
    /// <summary>Null when the villager has no errand.</summary>
    public Step? CurrentStep { get; private set; }
    /// <summary>The block that the current errand is about. Null when the villager has no errand.</summary>
    public Vector3I? Target => _errand?.Target;
    public bool IsBusy => IsAway || _errand != null;
    /// <summary>Whether the villager is on a trip to another town.</summary>
    public bool IsAway { get; private set; }
    /// <summary>Their position on the road during a trip. Null when they are away from the roads, or not on a trip.</summary>
    public Vector3? RoadPosition { get; private set; }
    /// <summary>Whether the last search found no errand, and the next search is still to come.</summary>
    public bool IsIdle => !IsAway && _errand == null && _secondsToSearch > 0.0;
    /// <summary>
    /// Whether it is time to look for an errand. The owner does the search, because it is slow and a crowd
    /// must not do them all in one tick.
    /// </summary>
    public bool WantsErrand => !IsAway && _errand == null && _secondsToSearch <= 0.0;
    /// <summary>
    /// Changes when an errand ends or when the job or the equipment changes, so that the game
    /// knows there is something to save.
    /// </summary>
    public int Revision { get; private set; }

    /// <summary>How many of each item the villager has made, gathered or earned since they arrived, by item id.</summary>
    public IReadOnlyDictionary<StringName, int> Made => _made;
    /// <summary>How many blocks the villager has placed on construction sites since they arrived.</summary>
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

    /// <summary>Replaces the tool. The previous one goes into the load, and the villager brings it to a chest later.</summary>
    /// <param name="tool">Null for no tool.</param>
    public void ChangeTool(ItemDefinition? tool)
    {
        if (Tool != null)
        {
            Load.Add(Tool, 1);
        }
        Tool = tool;
        Revision += 1;
    }

    /// <summary>Replaces the cart. The previous one goes into the load, and the villager brings it to a chest later.</summary>
    /// <param name="cart">Null for no cart.</param>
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

    /// <summary>How much faster the villager works with their tool. 1 if they have no tool of that kind.</summary>
    public double GetToolSpeed(ToolKind kind) => Tool?.Tool is ToolStats own && own.Kind == kind ? own.Speed : 1.0;

    /// <summary>The villager's own tool if it is faster than the basic one, else the basic one.</summary>
    public ToolStats ChooseTool(ToolStats basic) => GetToolSpeed(basic.Kind) > basic.Speed ? Tool!.Tool! : basic;

    /// <param name="crewId">The crew to be in from now on. Null to be in no crew.</param>
    public void ChangeJob(string job, string? crewId = null)
    {
        if (job != Job)
        {
            TimeUse = new TimeUse();
        }
        // The player's order only makes sense for the duties of one crew or one job.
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

    /// <summary>Changes to another job of the same crew, for the errand that is about to start.</summary>
    public void TakeJobOfCrew(string job)
    {
        if (job != Job)
        {
            TimeUse = new TimeUse();
            Job = job;
        }
    }

    /// <summary>
    /// Looks for work again at once. An errand that isn't for a duty continues, such as a meal or a trip to a chest.
    /// </summary>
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

    /// <summary>Starts a trip to another town. Call it at the end of an errand, or when there is no errand.</summary>
    public void Leave() => IsAway = true;

    /// <summary>Call it instead of Tick() during a trip. The villager doesn't get hungry or tired meanwhile.</summary>
    /// <param name="roadPosition">Null when the villager is away from the roads.</param>
    public void Travel(string status, Vector3? roadPosition, double delta)
    {
        Status = status;
        RoadPosition = roadPosition;
        TimeUse = TimeUse.Add(Activity.OnTheWay, delta);
    }

    /// <summary>Ends a trip. The villager is back where they left from.</summary>
    public void ComeBack()
    {
        IsAway = false;
        RoadPosition = null;
        Status = "";
        Revision += 1;
    }

    /// <summary>Moves a villager who is stuck, for example in a pit, to that cell.</summary>
    public void Rescue(Vector3I cell)
    {
        Stop();
        FailuresInARow = 0;
        walker.PutAt(cell);
    }

    /// <summary>Gives up the errand. The villager keeps what they carry.</summary>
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
