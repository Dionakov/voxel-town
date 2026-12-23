using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a villager does: one errand after the other. TownWork finds the errands.</summary>
public class Worker(Walker walker, Trait trait, Claims claims)
{
    private const double SecondsBetweenSearches = 2.0;

    public Walker Walker => walker;
    public Needs Needs { get; } = new();
    public Load Load { get; } = new(trait.CarryCapacity);
    public OutOfReach OutOfReach { get; } = new();
    /// <summary>Errands that couldn't be done since the last one that was: a lot of them means that the villager is stuck.</summary>
    public int FailuresInARow { get; private set; }
    /// <summary>A name from Jobs.</summary>
    public string Job { get; private set; } = Jobs.None;
    /// <summary>What the villager is doing, or why nothing.</summary>
    public string Status { get; private set; } = "";
    /// <summary>1 is ordinary.</summary>
    public double WorkSpeed => trait.WorkSpeedRatio * Needs.SpeedRatio;
    /// <summary>Null when there is nothing to do.</summary>
    public Step? CurrentStep { get; private set; }
    /// <summary>The block of the errand. Null when there is nothing to do.</summary>
    public Vector3I? Target => _errand?.Target;
    public bool IsBusy => _errand != null;
    /// <summary>Looking for an errand is slow, so the owner of a crowd decides when each one happens.</summary>
    public bool WantsErrand => _errand == null && _secondsToSearch <= 0.0;
    /// <summary>Counts the errands that ended.</summary>
    public int Revision { get; private set; }

    private Errand? _errand;
    private IEnumerator<Step>? _steps;
    private double _secondsToSearch;

    public WorkerState GetState() =>
        new(Job, Needs.Food, Needs.Rest, Load.Counts.Select(entry => new SavedStack(entry.Key.Id, entry.Value)).ToList());

    public void Restore(WorkerState state, ItemCatalog items)
    {
        Job = state.Job;
        Needs.Restore(state.Food, state.Rest);
        foreach (SavedStack stack in state.Load)
        {
            if (items.Find(stack.ItemId) is ItemDefinition item)
            {
                Load.Add(item, stack.Count);
            }
        }
    }

    public void ChangeJob(string job)
    {
        Job = job;
        Revision += 1;
        Stop();
        _secondsToSearch = 0.0;
        Status = "";
    }

    public void Start(ErrandChoice choice)
    {
        Stop();
        if (choice.Errand is not Errand errand)
        {
            Status = choice.Reason;
            _secondsToSearch = SecondsBetweenSearches;
            return;
        }
        Status = errand.Description;
        _errand = errand;
        _steps = errand.Steps.GetEnumerator();
        if (!errand.IsShared)
        {
            claims.Take(errand.Target);
        }
        GoToNextStep();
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
        switch (CurrentStep?.Tick(this, delta))
        {
            case StepResult.Done:
                GoToNextStep();
                break;
            case StepResult.Failed:
                OutOfReach.Add(_errand!.Target);
                FailuresInARow += 1;
                Stop();
                _secondsToSearch = SecondsBetweenSearches;
                break;
        }
    }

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
