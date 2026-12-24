using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>How often people walked over each place lately. Older steps count less and less.</summary>
public class Footfall
{
    /// <summary>After this long, a step counts for about a third.</summary>
    public const double FadingSeconds = TimeOfDay.DefaultDayLengthSeconds;
    private const double ForgottenCount = 0.5;
    private const double SecondsBetweenCleanings = 60.0;

    private readonly Dictionary<Vector3I, (double Count, double Time)> _steps = [];
    private double _time;
    private double _secondsToCleaning = SecondsBetweenCleanings;

    /// <param name="cell">Of the feet.</param>
    public void Add(Vector3I cell) => _steps[cell] = (GetCount(cell) + 1.0, _time);

    public double GetCount(Vector3I cell) => _steps.TryGetValue(cell, out (double Count, double Time) step) ? Fade(step) : 0.0;

    /// <summary>The most used places first.</summary>
    public IReadOnlyList<(Vector3I Cell, double Count)> ListBusiest(int maxCells) => _steps
        .Select(step => (step.Key, Count: Fade(step.Value)))
        .OrderByDescending(step => step.Count)
        .Take(maxCells)
        .ToList();

    public void Tick(double delta)
    {
        _time += delta;
        _secondsToCleaning -= delta;
        if (_secondsToCleaning > 0.0)
            return;
        _secondsToCleaning = SecondsBetweenCleanings;
        foreach (Vector3I cell in _steps.Where(step => Fade(step.Value) < ForgottenCount).Select(step => step.Key).ToList())
        {
            _steps.Remove(cell);
        }
    }

    private double Fade((double Count, double Time) step) => step.Count * Math.Exp((step.Time - _time) / FadingSeconds);
}
