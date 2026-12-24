using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Records each past day of a town, for the History tab.</summary>
public class TownHistory(Func<int> countVillagers, ProductionLog production, double secondsPerDay)
{
    public const int MaxDays = 60;

    private readonly List<TownDay> _days = [];
    private double _secondsInDay;

    /// <summary>The past days, from the oldest to the latest. The current day is not included.</summary>
    public IReadOnlyList<TownDay> Days => _days;

    /// <summary>The ids of all the items made on at least one of these days.</summary>
    public IReadOnlyList<StringName> ListMade() => _days.SelectMany(day => day.Made.Keys).Distinct().ToList();

    /// <summary>Call it before ProductionLog.Tick(), which forgets the oldest hour of the day that is recorded here.</summary>
    public void Tick(double delta)
    {
        _secondsInDay += delta;
        while (_secondsInDay >= secondsPerDay)
        {
            _secondsInDay -= secondsPerDay;
            Remember(new TownDay(countVillagers(), production.ListItems().ToDictionary(itemId => itemId, production.CountMade)));
        }
    }

    public HistoryState GetState() => new(_secondsInDay, _days.ToList());

    public void Restore(HistoryState state)
    {
        _secondsInDay = Math.Max(state.SecondsInDay, 0.0);
        _days.Clear();
        foreach (TownDay day in state.Days)
        {
            Remember(day);
        }
    }

    private void Remember(TownDay day)
    {
        _days.Add(day);
        if (_days.Count > MaxDays)
        {
            _days.RemoveAt(0);
        }
    }
}
