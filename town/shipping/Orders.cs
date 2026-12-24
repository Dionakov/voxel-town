using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>How much of each item a town wants to have. The other towns send what is missing.</summary>
public class Orders(ItemCatalog items)
{
    private readonly Dictionary<ItemDefinition, int> _wanted = [];

    /// <summary>The items that are ordered. Items with an order of 0 are left out.</summary>
    public IReadOnlyDictionary<ItemDefinition, int> All => _wanted;

    /// <summary>0 when nothing is ordered.</summary>
    public int Get(ItemDefinition item) => _wanted.GetValueOrDefault(item);

    public void Set(ItemDefinition item, int count)
    {
        _wanted[item] = Math.Max(count, 0);
        if (_wanted[item] == 0)
        {
            _wanted.Remove(item);
        }
    }

    public OrdersState GetState() => new(_wanted.Select(order => new SavedStack(order.Key.Id, order.Value)).ToList());

    public void Restore(OrdersState state)
    {
        foreach (SavedStack order in state.Orders)
        {
            if (items.Find(order.ItemId) is ItemDefinition item)
            {
                Set(item, order.Count);
            }
        }
    }
}

/// <summary>What a save keeps about the orders of a town.</summary>
public sealed record OrdersState(IReadOnlyList<SavedStack> Orders)
{
    public Godot.Collections.Dictionary Export() =>
        new() { ["list"] = new Godot.Collections.Array(Orders.Select(SavedStack.Export)) };

    public static OrdersState Import(Godot.Collections.Dictionary data) =>
        new(data.GetValueOrDefault("list", new Godot.Collections.Array()).Select(SavedStack.Import).OfType<SavedStack>().ToList());
}
