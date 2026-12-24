using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What villagers do for themselves: they eat and sleep.</summary>
public class DailyLife(BuildingInspector buildings)
{
    private static readonly StringName BedKey = "bed";
    private const double SecondsPerMeal = 2.0;
    private const double SleepSeconds = 45.0;

    /// <summary>Null when they need nothing, or can't get it.</summary>
    /// <param name="bed">Null for somebody without one.</param>
    public Errand? FindErrand(Worker worker, TownWork work, Vector3I? bed)
    {
        if (worker.Needs.IsHungry && work.FindChest(worker, chest => FindMeal(chest) != null) is Vector3I larder)
            return new Errand("Eating", larder, Eat(worker, work, larder), IsShared: true, IsPersonal: true);
        return worker.Needs.IsTired && bed is Vector3I ownBed && work.IsFree(worker, ownBed)
            ? new Errand("Sleeping", ownBed, Sleep(worker, work, ownBed), IsPersonal: true)
            : null;
    }

    private static IEnumerable<Step> Eat(Worker worker, TownWork work, Vector3I position)
    {
        yield return new GoStep(position, work.ListCellsAround(position, worker.Walker.Cell));
        while (work.Chests.Find(position) is Chest chest && FindMeal(chest) is ItemDefinition meal && worker.Needs.Food + meal.Food <= Needs.Max)
        {
            chest.Take(meal, 1);
            work.Production.AddUsed(meal.Id, 1);
            yield return new WorkStep(position, SecondsPerMeal);
            worker.Needs.Eat(meal.Food);
        }
    }

    private IEnumerable<Step> Sleep(Worker worker, TownWork work, Vector3I bed)
    {
        yield return new GoStep(bed, work.ListCellsAround(bed, worker.Walker.Cell));
        yield return new WorkStep(bed, SleepSeconds, isResting: true);
        worker.Needs.Sleep(isComfortable: buildings.Inspect(bed, BedKey)?.IsComfortable ?? false);
    }

    /// <summary>The most filling one. Null if there's nothing to eat.</summary>
    private static ItemDefinition? FindMeal(Chest chest) =>
        chest.Counts.Keys.Where(item => item.Food > 0.0).MaxBy(item => item.Food);
}
