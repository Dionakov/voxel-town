using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Remembers each day of a town, so that the player sees it grow.</summary>
public class TownHistory(Func<int> countVillagers, ProductionLog production, double secondsPerDay)
{
    public const int MaxDays = 60;

    private readonly List<TownDay> _days = [];
    private double _secondsInDay;

    /// <summary>The finished ones, the latest one last.</summary>
    public IReadOnlyList<TownDay> Days => _days;

    /// <summary>Everything the town made on some day, by the id of the items.</summary>
    public IReadOnlyList<StringName> ListMade() => _days.SelectMany(day => day.Made.Keys).Distinct().ToList();

    /// <summary>Call before the production forgets its oldest hour.</summary>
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
