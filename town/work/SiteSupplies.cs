using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Explains to the player where the blocks of a construction site will come from, and why it has stopped. Every
/// screen and message about a site takes its text from here, so that they all say the same.
/// </summary>
/// <param name="explainNoStation">Why nobody can work at the block with that key, or null if somebody can.</param>
public class SiteSupplies(ConstructionSites sites, Chests chests, StockGoals goals, Priorities priorities, BuildWork building, ItemCatalog items, Func<StringName, string?> explainNoStation)
{
    private const string AskForBuilder = "nobody builds. Give somebody the job of builder";

    /// <summary>Why the site can't go on without the player. Null if it can, or if it isn't loaded.</summary>
    public string? ExplainStop(ConstructionSite site)
    {
        if (sites.FindTodo(site) is not SiteTodo todo)
            return null;
        if (!priorities.DoesAnybody(Jobs.Builder))
            return AskForBuilder;
        if (!site.IsRoad && !BuildWork.IsChestNear(chests, site))
            return $"no chest within {TownWork.WorkDistance} blocks. Put one beside it";
        if (todo.ToClear.Count > 0)
            return null;
        List<BlockType> next = BuildWork.ListNextToPlace(site, todo).Select(cell => site.Find(cell)!).ToList();
        if (next.Exists(type => type.Ground != GroundKind.None))
            return null;
        IReadOnlyList<SiteSupply> supplies = List(next);
        return supplies.Count > 0 && supplies.All(supply => supply.State == SiteSupplyState.Blocked) ? supplies[0].Describe() : null;
    }

    /// <summary>What the sites still need. An item is in the list several times if a part of it is ready and the rest isn't.</summary>
    public IReadOnlyList<SiteSupply> List(IEnumerable<ConstructionSite> wanted) => List(wanted
        .SelectMany(site => (sites.FindTodo(site)?.ToPlace ?? []).Select(cell => site.Find(cell)!))
        .OrderBy(BuildWork.GetStage));

    /// <summary>What it takes to place these blocks. Ground is left out, because builders don't need to bring it.</summary>
    public IReadOnlyList<SiteSupply> List(IEnumerable<BlockType> blocks)
    {
        List<(ItemDefinition Item, int Count)> needed = blocks
            .Where(type => type.Ground == GroundKind.None)
            .Select(items.FindFor)
            .OfType<ItemDefinition>()
            .CountBy(item => item)
            .Select(entry => (entry.Key, entry.Value))
            .ToList();
        // First set aside what is ready: planks that go into the walls can't become a door.
        Stock stock = new(item => chests.CountOf(item) + building.CountOnTheWay(item));
        List<(ItemDefinition Item, int Ready, int Missing)> parts = needed.Select(entry =>
        {
            int ready = stock.TakeUpTo(entry.Item, entry.Count);
            return (entry.Item, ready, entry.Count - ready);
        }).ToList();
        return
        [
            .. parts.Where(part => part.Ready > 0).Select(part => new SiteSupply(part.Item, part.Ready, SiteSupplyState.Ready)),
            .. parts.Where(part => part.Missing > 0).SelectMany(part => ListMissing(part.Item, part.Missing, stock)).OrderBy(supply => supply.State),
        ];
    }

    private IEnumerable<SiteSupply> ListMissing(ItemDefinition item, int count, Stock stock)
    {
        if (goals.FindCraftTask(item) is not CraftTask task)
        {
            SiteSupply source = ExplainSource(item, isGoalIgnored: true);
            yield return source with { Count = count, Explanation = Words.LowerFirst(source.Explanation) };
            yield break;
        }
        if (explainNoStation(task.Station) is string problem)
        {
            yield return new SiteSupply(item, count, SiteSupplyState.Blocked, Words.LowerFirst(problem));
            yield break;
        }
        string[] makers = new[] { Jobs.Builder, task.Job }.Where(priorities.DoesAnybody).Select(job => Words.WithArticle(job.ToLower())).ToArray();
        if (makers.Length == 0)
        {
            yield return new SiteSupply(item, count, SiteSupplyState.Blocked, $"nobody makes it. Give somebody the job of builder or {task.Job.ToLower()}");
            yield break;
        }
        List<Recipe> known = task.Recipes.Where(goals.IsRecipeUnlocked).ToList();
        int made = Math.Min(known.Sum(recipe => stock.Craft(recipe, items, count)), count);
        if (made > 0)
        {
            yield return new SiteSupply(item, made, SiteSupplyState.CanBeMade, $"{string.Join(" or ", makers)} will make {(made == 1 ? "it" : "them")}");
        }
        if (made < count)
        {
            yield return ExplainIngredient(known[0], count - made, stock) with { Item = item, Count = count - made };
        }
    }

    /// <summary>Explains the first ingredient that is missing to make that many items.</summary>
    private SiteSupply ExplainIngredient(Recipe recipe, int count, Stock stock)
    {
        int batches = recipe.CountBatchesFor(count);
        (ItemDefinition item, int missing) = recipe.Ingredients
            .Select(ingredient => (Item: items.Get(ingredient.ItemId), Missing: batches * ingredient.Count - stock.CountOf(items.Get(ingredient.ItemId))))
            .First(entry => entry.Missing > 0);
        SiteSupply source = ExplainSource(item, isGoalIgnored: false);
        return source with { Explanation = $"needs {missing} {item.DisplayName.ToLower()}. {source.Explanation}" };
    }

    /// <summary>Explains who will bring an item that isn't in the chests, or why nobody will.</summary>
    /// <param name="isGoalIgnored">True for the blocks of a site, which villagers bring even if the stock goal is 0.</param>
    private SiteSupply ExplainSource(ItemDefinition item, bool isGoalIgnored)
    {
        string name = item.DisplayName.ToLower();
        WorkTask? mainTask = goals.FindTask(item);
        if ((mainTask ?? goals.FindTaskWithByproduct(item)) is not WorkTask task)
            return Blocked($"No job brings {name}, so put some in a chest");
        if (!priorities.DoesAnybody(task.Job))
            return Blocked($"Give somebody the job of {task.Job.ToLower()}, or put some in a chest");
        if (!isGoalIgnored && goals.HasEmptyGoal(item))
            return Blocked($"The stock goal of {name} is 0");
        if (mainTask == null && !goals.IsBelowGoal(task))
            return Blocked($"It comes with {task.Name.ToLower()}. Raise the stock goal of {task.Name.ToLower()}, or put some in a chest");
        return new SiteSupply(item, 0, SiteSupplyState.Waiting, $"Waiting for {Words.WithArticle(task.Job.ToLower())}");

        SiteSupply Blocked(string explanation) => new(item, 0, SiteSupplyState.Blocked, explanation);
    }

    /// <summary>What is left of the goods in the chests while they are handed out to the blocks one after the other.</summary>
    private sealed class Stock(Func<ItemDefinition, int> countOf)
    {
        private readonly Dictionary<ItemDefinition, int> _taken = [];

        public int CountOf(ItemDefinition item) => countOf(item) - _taken.GetValueOrDefault(item);

        public int TakeUpTo(ItemDefinition item, int count)
        {
            int taken = Math.Clamp(count, 0, CountOf(item));
            _taken[item] = _taken.GetValueOrDefault(item) + taken;
            return taken;
        }

        /// <summary>Takes the ingredients to make that many items, or as many as possible. Returns how many it makes.</summary>
        public int Craft(Recipe recipe, ItemCatalog items, int count)
        {
            int batches = Math.Min(recipe.CountBatchesFor(count), recipe.Ingredients.Min(ingredient => CountOf(items.Get(ingredient.ItemId)) / ingredient.Count));
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                TakeUpTo(items.Get(ingredient.ItemId), batches * ingredient.Count);
            }
            return batches * recipe.OutputCount;
        }
    }
}
