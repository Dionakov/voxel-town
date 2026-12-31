using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Finds what goes wrong in the town, so that the player doesn't have to compare numbers.</summary>
public class TownProblems(StockGoals goals, ProductionLog production, Villagers villagers)
{
    private const int ShownNames = 2;

    /// <summary>The problems of the town, the worst first.</summary>
    public IReadOnlyList<Problem> List() =>
        [.. ListStarving(), .. goals.Tasks.Where(HasRunOut).Select(DescribeRunOut), .. ListJobsWithoutWorker(), .. ListHomeless(), .. ListWaiting()];

    /// <summary>Whether the town used these goods during the last day and has none left.</summary>
    public bool HasRunOut(WorkTask task) => goals.CountStock(task) == 0 && CountUsed(task) > 0;

    public int CountMade(WorkTask task) => task.OutputItemIds.Sum(production.CountMade);

    public int CountUsed(WorkTask task) => task.OutputItemIds.Sum(production.CountUsed);

    private Problem DescribeRunOut(WorkTask task) =>
        new(ProblemKind.RanOut, $"No {task.Name.ToLower()} left", $"{CountMade(task)} made, {CountUsed(task)} used last day", task);

    private IEnumerable<Problem> ListStarving()
    {
        List<Villager> starving = villagers.All.Where(villager => villager.Worker.Needs.Food < Needs.SlowLevel).ToList();
        return starving.Count == 0 ? [] : [new Problem(ProblemKind.Starving, $"{CountPeople(starving)} starving", ListNames(starving), Villager: starving[0])];
    }

    private IEnumerable<Problem> ListJobsWithoutWorker()
    {
        HashSet<string> taken = villagers.All.SelectMany(villager => villager.Worker.Jobs).ToHashSet();
        return taken.Contains(Jobs.Any)
            ? []
            : goals.Tasks.Where(task => goals.IsBelowGoal(task) && !taken.Contains(task.Job)).GroupBy(task => task.Job).Select(tasks => new Problem(
                ProblemKind.NobodyWorks,
                $"No {tasks.Key.ToLower()}",
                $"{string.Join(", ", tasks.Select(task => task.Name))} below the goal",
                Job: tasks.Key));
    }

    private IEnumerable<Problem> ListHomeless()
    {
        List<Villager> homeless = villagers.All.Where(villager => villager.Bed == null).ToList();
        return homeless.Count == 0 ? [] : [new Problem(ProblemKind.NoBed, $"{CountPeople(homeless)} without a bed", "Nobody new will come")];
    }

    /// <summary>One problem for each reason why people can't work. The reason that stops the most people comes first.</summary>
    private IEnumerable<Problem> ListWaiting() =>
        from villager in villagers.All
        where villager.Worker is { IsIdle: true } worker && worker.Job != Jobs.None && worker.Status is not ("" or TownWork.GoalsReached or BuildWork.NothingToBuild)
        group villager by villager.Worker.Status into waiting
        orderby waiting.Count() descending
        select new Problem(
            ProblemKind.Waiting,
            waiting.Key,
            $"{ListNames(waiting.ToList())} {(waiting.Count() == 1 ? "waits" : "wait")}",
            goals.FindTaskWithoutGoal(waiting.First().Worker.Jobs),
            Villager: waiting.First());

    private static string CountPeople(IReadOnlyCollection<Villager> people) => people.Count == 1 ? "1 person" : $"{people.Count} people";

    private static string ListNames(IReadOnlyList<Villager> people)
    {
        string names = string.Join(", ", people.Take(ShownNames).Select(villager => villager.Person.Name));
        return people.Count > ShownNames ? $"{names} and {people.Count - ShownNames} more" : names;
    }
}
