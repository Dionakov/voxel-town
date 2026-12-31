using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The working side of a villager: their job, needs, tool, load and current errand. TownWork finds the errands.
/// </summary>
public class Worker(Walker walker, Trait trait, Skills skills, Claims claims) : IFighter
{
    /// <summary>How far from their bed villagers prefer to work, in blocks.</summary>
    private const float MaxDistanceToWork = 48.0f;
    private const double SecondsBetweenSearches = 2.0;
    /// <summary>How long it takes to get completely well by resting.</summary>
    private const double SecondsToHeal = 20.0 * 60.0;
    /// <summary>How much slower wounds heal while they are up.</summary>
    private const double HealingWithoutRest = 0.25;
    private static readonly IReadOnlyDictionary<string, string> NoObstacles = new Dictionary<string, string>();

    public Walker Walker => walker;
    public Vector3 Position => walker.Position;
    public Skills Skills => skills;
    public Trait Trait => trait;
    /// <summary>How fast they earn stars now. It is higher than 1 while a teacher is near.</summary>
    public double LessonRatio { get; set; } = 1.0;
    public Needs Needs { get; } = new(trait.HungerSpeedRatio);
    public Health Health { get; } = new();
    /// <summary>The position of their bed. Null for a villager without a home.</summary>
    public Vector3I? Bed { get; set; }
    /// <summary>Whether a place is close enough to their bed to be the first where they look for work.</summary>
    public bool LivesNear(Vector3I place) => Bed is Vector3I bed && bed.DistanceTo(place) <= MaxDistanceToWork;
    public Load Load { get; } = new(trait.CarryCapacity);
    public OutOfReach OutOfReach { get; } = new();
    /// <summary>
    /// The tool that the villager got from the town. They keep it until a change of job makes it useless. Null if they
    /// work with their hands.
    /// </summary>
    public ItemDefinition? Tool { get; private set; }
    /// <summary>
    /// The cart that the villager got from the town. They keep it as long as they have a job.
    /// Null if they carry things by hand.
    /// </summary>
    public ItemDefinition? Cart { get; private set; }
    /// <summary>The weapon that the villager got from the town. They always keep it. Null if they fight with their fists.</summary>
    public ItemDefinition? Weapon { get; private set; }
    /// <summary>
    /// How many errands failed since the last one that succeeded. A high number means that the villager is stuck.
    /// </summary>
    public int FailuresInARow { get; private set; }
    /// <summary>The jobs that the villager may do, never empty. Each is one of VoxelTown.Jobs, or the Job of a WorkTask.</summary>
    public IReadOnlyList<string> Jobs { get; private set; } = [VoxelTown.Jobs.None];
    /// <summary>The job that they are doing now, or did last: one of Jobs.</summary>
    public string Job { get; private set; } = VoxelTown.Jobs.None;
    /// <summary>The id of the crew. Its foreman chooses the villager's job. Null for a villager who isn't in a crew.</summary>
    public string? CrewId { get; private set; }
    /// <summary>What the villager is doing, or why they do nothing, to show the player.</summary>
    public string Status { get; private set; } = "";
    public string StatusText => Status == "" ? "Taking a walk" : Status;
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
    /// <summary>How the villager spent their time since the player gave them their first job of now.</summary>
    public TimeUse TimeUse { get; private set; }
    /// <summary>How happy they are with where they live. Null until somebody has checked, and they then act as usual.</summary>
    public Happiness? Happiness { get; set; }
    /// <summary>How fast the villager works, from their trait, needs, happiness and skill in the current work. 1 is the normal speed.</summary>
    public double WorkSpeed => MeasureWorkSpeed(_errand?.Job);
    /// <summary>How fast the villager does everything, walking included.</summary>
    private double SpeedRatio => Needs.SpeedRatio * (Happiness?.SpeedRatio ?? 1.0);
    /// <summary>Null when the villager has no errand.</summary>
    public Step? CurrentStep { get; private set; }
    /// <summary>The block that the current errand is about. Null when the villager has no errand.</summary>
    public Vector3I? Target => _errand?.Target;
    public bool IsBusy => _errand != null;
    /// <summary>Whether the last search found no errand, and the next search is still to come.</summary>
    public bool IsIdle => _errand == null && _secondsToSearch > 0.0;
    /// <summary>
    /// Whether it is time to look for an errand. The owner does the search, because it is slow and a crowd
    /// must not do them all in one tick.
    /// </summary>
    public bool WantsErrand => !Health.IsDown && _errand == null && _secondsToSearch <= 0.0;

    /// <summary>How many of each item the villager has made, gathered or earned since they arrived, by item id.</summary>
    public IReadOnlyDictionary<StringName, int> Made => _made;
    /// <summary>How many blocks the villager has placed on construction sites since they arrived.</summary>
    public int BlocksBuilt { get; private set; }

    private readonly Dictionary<StringName, int> _made = [];
    private Errand? _errand;
    private IEnumerator<Step>? _steps;
    private double _secondsToSearch;

    public WorkerState GetState() => new(
        Jobs,
        Needs.Food,
        Needs.Rest,
        Load.Counts.Select(entry => new SavedStack(entry.Key.Id, entry.Value)).ToList(),
        Tool?.Id,
        Cart?.Id,
        CrewId,
        _made.ToDictionary(),
        BlocksBuilt,
        OwnOrder,
        skills.GetState(),
        Health.GetState(),
        Weapon?.Id);

    public void Restore(WorkerState state, ItemCatalog items)
    {
        Jobs = state.Jobs;
        Job = state.Jobs[0];
        CrewId = state.CrewId;
        OwnOrder = state.OwnOrder;
        Needs.Restore(state.Food, state.Rest);
        Tool = state.ToolId is string toolId ? items.Find(toolId) : null;
        Weapon = state.WeaponId is string weaponId ? items.Find(weaponId) : null;
        SetCart(state.CartId is string cartId ? items.Find(cartId) : null);
        BlocksBuilt = state.BlocksBuilt;
        if (state.Health != null)
        {
            Health.Restore(state.Health);
        }
        skills.Restore(state.Practice ?? new Dictionary<string, double>());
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

    /// <param name="job">Null for something that isn't part of a job.</param>
    public double MeasureWorkSpeed(string? job) => trait.WorkSpeedRatio * SpeedRatio * (job != null ? skills.GetSpeedRatio(job) : 1.0);

    /// <summary>What MeasureWorkSpeed multiplies, without the factors that change nothing.</summary>
    public IReadOnlyList<SpeedFactor> ListSpeedFactors(string job)
    {
        int stars = skills.GetStars(job);
        return new SpeedFactor[]
        {
            new(trait.Name, trait.WorkSpeedRatio),
            new(stars == 1 ? "1 star" : $"{stars} stars", skills.GetSpeedRatio(job)),
            new(Needs.Food < Needs.Rest ? "Hungry" : "Tired", Needs.SpeedRatio),
            new("Happiness", Happiness?.SpeedRatio ?? 1.0),
        }.Where(factor => Math.Abs(factor.Ratio - 1.0) > 0.001).ToList();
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
    }

    /// <summary>Replaces the weapon. The previous one goes into the load, and the villager brings it to a chest later.</summary>
    /// <param name="weapon">Null for no weapon.</param>
    public void ChangeWeapon(ItemDefinition? weapon)
    {
        if (Weapon != null)
        {
            Load.Add(Weapon, 1);
        }
        Weapon = weapon;
    }

    private void SetCart(ItemDefinition? cart)
    {
        Cart = cart;
        Load.CartCapacity = cart?.CartCapacity ?? 0;
    }

    public bool HasTool(ToolKind kind) => Tool?.Tool?.Kind == kind;

    /// <summary>How much faster the villager works with their tool. 1 if they have no tool of that kind.</summary>
    public double GetToolSpeed(ToolKind kind) => Tool?.Tool is ToolStats own && own.Kind == kind ? own.Speed : 1.0;

    /// <param name="crewId">The crew to be in from now on. Null to be in no crew.</param>
    public void ChangeJob(string job, string? crewId = null) => ChangeJobs([job], crewId);

    /// <summary>
    /// Adds a job to the others, or takes it away. Somebody who helps everywhere has no other job, and a crew chooses
    /// the job of its people, so a change by hand takes them out of it.
    /// </summary>
    public void SetJob(string job, bool isOn)
    {
        IEnumerable<string> chosen = CrewId != null ? [] : Jobs.Where(other => other != job && other != VoxelTown.Jobs.None);
        if (isOn)
        {
            chosen = job == VoxelTown.Jobs.Any ? [job] : chosen.Where(other => other != VoxelTown.Jobs.Any).Append(job);
        }
        string[] jobs = chosen.ToArray();
        ChangeJobs(jobs.Length == 0 ? [VoxelTown.Jobs.None] : jobs, crewId: null);
    }

    private void ChangeJobs(IReadOnlyList<string> jobs, string? crewId)
    {
        bool isNewWork = !jobs.Intersect(Jobs).Any();
        if (isNewWork)
        {
            TimeUse = new TimeUse();
        }
        // The player's order only makes sense for the duties of the same crew or jobs.
        if (crewId != CrewId || (crewId == null && isNewWork))
        {
            OwnOrder = null;
        }
        Jobs = jobs;
        Job = jobs.Contains(Job) ? Job : jobs[0];
        CrewId = crewId;
        Stop();
        _secondsToSearch = 0.0;
        Status = "";
        DutyId = null;
        Obstacles = NoObstacles;
    }

    /// <summary>Changes to another of their jobs, or another job of the same crew, for the errand that is about to start.</summary>
    public void TakeJob(string job)
    {
        if (!Jobs.Contains(job))
        {
            Jobs = [job];
            TimeUse = new TimeUse();
        }
        Job = job;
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
        if (Health.IsDown)
        {
            LieDown(delta);
            return;
        }
        Needs.Tick(delta);
        Health.Heal(Health.Max / SecondsToHeal * delta * (CurrentStep is { IsResting: true } ? 1.0 : HealingWithoutRest));
        OutOfReach.Tick(delta);
        walker.SpeedRatio = SpeedRatio;
        _secondsToSearch = Math.Max(_secondsToSearch - delta, 0.0);
        if (_errand is not { IsPersonal: true })
        {
            TimeUse = TimeUse.Add(GetActivity(), delta);
        }
        if (_errand?.Job is string job && GetActivity() == Activity.AtWork)
        {
            skills.Practice(job, delta * LessonRatio);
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

    private void LieDown(double delta)
    {
        if (IsBusy || walker.Destination != null)
        {
            Stop();
        }
        Status = "Knocked down: needs help to get up";
        Health.TickDown(delta);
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
        FailuresInARow = 0;
        Stop();
    }
}
