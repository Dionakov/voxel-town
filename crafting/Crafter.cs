using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Crafts items from what is in the player's bag, one after the other. Each recipe takes its time, as for a villager.
/// Missing ingredients are made first, if the bag holds enough for them.
/// </summary>
/// <param name="recipes">All the recipes, in the order in which to try them for a missing ingredient.</param>
/// <param name="isUnlocked">Whether the player knows a recipe.</param>
/// <param name="isStationInReach">Whether the player is close enough to a station, given the key of its block.</param>
public class Crafter(
    Inventory inventory,
    ItemCatalog items,
    IReadOnlyList<Recipe> recipes,
    Func<Recipe, bool> isUnlocked,
    Func<StringName, bool> isStationInReach)
{
    /// <summary>Raised with a message for the player.</summary>
    public event Action<string>? Said;

    private readonly List<CraftOrder> _orders = [];
    /// <summary>What is left to make for the first order, with one entry for each use of a recipe. Empty before it starts.</summary>
    private readonly Queue<Recipe> _batches = [];
    private double _secondsDone;

    /// <summary>What the player asked for, starting with what is being made now.</summary>
    public IReadOnlyList<CraftOrder> Orders => _orders;

    /// <summary>What is being made now. Null if nothing is.</summary>
    private Recipe? Current => _batches.TryPeek(out Recipe? recipe) ? recipe : null;

    /// <summary>What the player is making, such as "Making wooden door". Null if they make nothing.</summary>
    public string? Status => Current == null ? null : $"Making {NameOutput(Current)}{(_batches.Count > 1 ? $", {_batches.Count - 1} more to do" : "")}";

    /// <summary>How much of the current item is done, from 0 to 1.</summary>
    public double Progress => Current == null ? 0.0 : Math.Min(_secondsDone / Current.Seconds, 1.0);

    private CraftPlanner Planner => new(recipes, recipe => isUnlocked(recipe) && IsStationInReach(recipe));

    public bool IsStationInReach(Recipe recipe) => recipe.Station.IsEmpty || isStationInReach(recipe.Station);

    public bool CanCraft(Recipe recipe, int times = 1) => Plan(recipe, times) != null;

    /// <summary>
    /// The crafts to do one after the other, the last one being the recipe itself. Null if the ingredients, the station
    /// or the room in the bag are missing.
    /// </summary>
    private IReadOnlyList<CraftStep>? Plan(Recipe recipe, int times = 1) =>
        inventory.HasRoomFor(items.Get(recipe.OutputItemId), recipe.OutputCount * times)
            ? Planner.Find(recipe, times, inventory.ListItems().ToImmutableDictionary(item => item.Id, inventory.CountOf))
            : null;

    /// <summary>
    /// Orders a recipe, to be made after what was ordered before. Returns false if it can't be made that many times.
    /// </summary>
    public bool Craft(Recipe recipe, int times = 1)
    {
        if (!CanCraft(recipe, times))
            return false;
        _orders.Add(new CraftOrder(recipe, times));
        return true;
    }

    /// <summary>Forgets one order. What is already made for it stays in the bag. Does nothing if the order is over.</summary>
    public void Cancel(CraftOrder order)
    {
        if (_orders.FirstOrDefault() == order)
        {
            _batches.Clear();
            _secondsDone = 0.0;
        }
        _orders.Remove(order);
    }

    /// <summary>Forgets every order. What is already made stays in the bag.</summary>
    private void Stop()
    {
        _orders.Clear();
        _batches.Clear();
        _secondsDone = 0.0;
    }

    public void Tick(double delta)
    {
        _secondsDone += delta;
        while (FindNextBatch() is Recipe recipe)
        {
            if (ExplainStop(recipe) is string reason)
            {
                Stop();
                Said?.Invoke($"Crafting stopped: {reason}");
                return;
            }
            if (_secondsDone < recipe.Seconds)
                return;
            _secondsDone -= recipe.Seconds;
            Make(_batches.Dequeue());
            if (recipe == _orders[0].Recipe)
            {
                _orders[0].TimesLeft--;
            }
            if (_batches.Count == 0)
            {
                _orders.RemoveAt(0);
            }
        }
        _secondsDone = 0.0;
    }

    /// <summary>What to make now. Null if there is nothing left to make.</summary>
    private Recipe? FindNextBatch()
    {
        // An order is planned when its turn comes, because the ones before it change what is in the bag.
        while (_batches.Count == 0 && _orders.FirstOrDefault() is CraftOrder order)
        {
            if (Plan(order.Recipe, order.TimesLeft) is IReadOnlyList<CraftStep> steps)
            {
                steps.SelectMany(step => Enumerable.Repeat(step.Recipe, step.Times)).ToList().ForEach(_batches.Enqueue);
            }
            else
            {
                _orders.RemoveAt(0);
                Said?.Invoke($"Not enough left to make {NameOutput(order.Recipe)}");
            }
        }
        return Current;
    }

    private string? ExplainStop(Recipe recipe)
    {
        if (!IsStationInReach(recipe))
            return $"stay next to the {BlockRegistry.GetByKey(recipe.Station).Name.ToLower()}";
        if (!inventory.HasRoomFor(items.Get(recipe.OutputItemId), recipe.OutputCount))
            return "your bag is full";
        return recipe.Ingredients.All(ingredient => inventory.CountOf(items.Get(ingredient.ItemId)) >= ingredient.Count) ? null : "the ingredients are gone";
    }

    private void Make(Recipe recipe)
    {
        foreach (Ingredient ingredient in recipe.Ingredients)
        {
            inventory.Remove(items.Get(ingredient.ItemId), ingredient.Count);
        }
        inventory.Add(items.Get(recipe.OutputItemId), recipe.OutputCount);
    }

    private string NameOutput(Recipe recipe) => items.Get(recipe.OutputItemId).DisplayName.ToLower();
}
