using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What villagers do for themselves: eating and sleeping.</summary>
public class DailyLife
{
    private const double SecondsPerMeal = 2.0;
    private const double SleepSeconds = 45.0;

    /// <summary>Null if the villager needs nothing, or if there is no food or no bed for them.</summary>
    /// <param name="bed">The villager's own bed. Null if they have none.</param>
    public Errand? FindErrand(Worker worker, TownWork work, Vector3I? bed)
    {
        if (FindLarder(worker, work) is Vector3I larder)
            return new Errand("Eating", larder, Eat(worker, work, larder), IsShared: true, IsPersonal: true);
        return worker.Needs.IsTired && bed is Vector3I ownBed && work.IsFree(worker, ownBed)
            ? new Errand("Sleeping", ownBed, Sleep(worker, work, ownBed), IsPersonal: true)
            : null;
    }

    /// <summary>The chest where a hungry villager goes to eat. Null if they aren't hungry, or if there is no food.</summary>
    public static Vector3I? FindLarder(Worker worker, TownWork work) =>
        worker.Needs.IsHungry ? work.FindChest(worker, chest => FindMeal(chest) != null) : null;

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

    private static IEnumerable<Step> Sleep(Worker worker, TownWork work, Vector3I bed)
    {
        yield return new GoStep(bed, work.ListCellsAround(bed, worker.Walker.Cell));
        yield return new WorkStep(bed, SleepSeconds, isResting: true);
        worker.Needs.Sleep();
    }

    /// <summary>The most filling food in the chest. Null if there is none.</summary>
    private static ItemDefinition? FindMeal(Chest chest) =>
        chest.Counts.Keys.Where(item => item.Food > 0.0).MaxBy(item => item.Food);
}
