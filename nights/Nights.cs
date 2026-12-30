using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Sends raccoons to the town every night, and tells the player about it. A raid isn't saved: after loading a
/// world during the night, the raccoons only come back the next evening.
/// </summary>
public partial class Nights(Town town, Raccoons raccoons, TimeOfDay clock, Func<Vector3> getPlayerPosition) : Node
{
    private const double Hour = 1.0 / 24.0;
    private const double WarningTime = 20.0 * Hour;
    private const double RaidTime = 21.0 * Hour;

    private readonly WaysHome _waysHome = new(town);
    private readonly Defense _defense = new(town.Villagers, raccoons);
    /// <summary>The time of the previous tick, in days. Null before the first one.</summary>
    private double? _lastTime;

    /// <summary>Raised with a text to show the player.</summary>
    public event Action<string>? Said;

    /// <summary>Whether nothing ever comes at night, as the player chose for this world.</summary>
    public bool ArePeaceful { get; set; }
    /// <summary>Where the raccoons come from, from the warning until the last one is gone. Null if none comes.</summary>
    public Vector3I? Den { get; private set; }

    public override void _Ready() => raccoons.AllLeft += OnAllLeft;

    /// <summary>What comes the next night, in a few words. Null if nothing does.</summary>
    public string? GetForecast() =>
        clock.DayProgress < WarningTime && MakePlan() is { RaccoonCount: > 0 } plan
            ? $"Tonight: {Widgets.Count(plan.RaccoonCount, "raccoon")} from the {plan.SideName}"
            : null;

    public override void _PhysicsProcess(double delta) => Tick();

    public void Tick()
    {
        double time = clock.Day + clock.DayProgress;
        double lastTime = _lastTime ?? time;
        _lastTime = time;
        if (IsPassing(WarningTime))
        {
            Warn();
        }
        if (IsPassing(RaidTime) && Den is Vector3I den)
        {
            raccoons.Send(den, MakePlan().RaccoonCount);
        }
        _defense.Tick();

        bool IsPassing(double timeOfDay) => lastTime < clock.Day + timeOfDay && time >= clock.Day + timeOfDay;
    }

    private NightPlan MakePlan() =>
        !ArePeaceful && _waysHome.FindCenter() is Vector3I center ? NightPlan.Make(clock.Day, center, town.Villagers.Count) : default;

    /// <summary>Chooses where the raccoons appear. None comes if the land around the town isn't loaded.</summary>
    private void Warn()
    {
        NightPlan plan = MakePlan();
        if (plan.RaccoonCount == 0 || raccoons.All.Count > 0 || _waysHome.FindCenter() is not Vector3I center)
            return;
        Den = raccoons.FindDen(center, plan.Side, getPlayerPosition());
        if (Den != null)
        {
            Said?.Invoke($"Night is falling. {Widgets.Count(plan.RaccoonCount, "raccoon")} will come from the {plan.SideName}: keep your chests behind doors");
        }
    }

    private void OnAllLeft(IReadOnlyDictionary<ItemDefinition, int> stolen)
    {
        Den = null;
        string goods = string.Join(" and ", stolen.Select(entry => $"{entry.Value} {entry.Key.DisplayName.ToLower()}"));
        Said?.Invoke(goods == "" ? "The raccoons left with nothing" : $"The raccoons left with {goods}");
    }
}
