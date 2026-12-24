using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Counts what the villagers made and used during the last day. The counts are kept per hour, and an hour is
/// forgotten when it is a day old.
/// </summary>
public class ProductionLog(double secondsPerDay)
{
    public const int HoursPerDay = 24;

    /// <summary>The current hour is first, the oldest one is last.</summary>
    private readonly LinkedList<Hour> _hours = new([new Hour()]);
    private double _secondsInHour;

    public double SecondsPerHour => secondsPerDay / HoursPerDay;

    public int CountMade(StringName itemId) => _hours.Sum(hour => hour.Made.GetValueOrDefault(itemId));

    public int CountUsed(StringName itemId) => _hours.Sum(hour => hour.Used.GetValueOrDefault(itemId));

    /// <summary>The ids of the items that were made or used during the last day.</summary>
    public IReadOnlyList<StringName> ListItems() => _hours.SelectMany(hour => hour.Made.Keys.Concat(hour.Used.Keys)).Distinct().ToList();

    public void AddMade(StringName itemId, int count) => Add(_hours.First!.Value.Made, itemId, count);

    public void AddUsed(StringName itemId, int count) => Add(_hours.First!.Value.Used, itemId, count);

    public void Tick(double delta)
    {
        _secondsInHour += delta;
        while (_secondsInHour >= SecondsPerHour)
        {
            _secondsInHour -= SecondsPerHour;
            _hours.AddFirst(new Hour());
            if (_hours.Count > HoursPerDay)
            {
                _hours.RemoveLast();
            }
        }
    }

    public ProductionState GetState() => new(_secondsInHour, _hours.Select(hour => new SavedHour(hour.Made.ToDictionary(), hour.Used.ToDictionary())).ToList());

    public void Restore(ProductionState state)
    {
        _secondsInHour = Math.Max(state.SecondsInHour, 0.0);
        _hours.Clear();
        foreach (SavedHour saved in state.Hours.Take(HoursPerDay).DefaultIfEmpty(SavedHour.Empty))
        {
            _hours.AddLast(new Hour(saved.Made.ToDictionary(), saved.Used.ToDictionary()));
        }
    }

    private static void Add(Dictionary<StringName, int> counts, StringName itemId, int count) =>
        counts[itemId] = counts.GetValueOrDefault(itemId) + count;

    private sealed record Hour(Dictionary<StringName, int> Made, Dictionary<StringName, int> Used)
    {
        public Hour() : this([], []) { }
    }
}
