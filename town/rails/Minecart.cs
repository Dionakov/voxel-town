using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Carries goods along rails, from the chest beside its starting block to the chest at
/// the other end, then comes back.
/// </summary>
/// <param name="home">The position of the minecart's block, where every trip starts and ends.</param>
public class Minecart(Vector3I home, Rails rails)
{
    /// <summary>How many items it can carry.</summary>
    public const int Capacity = 60;
    /// <summary>In blocks per second.</summary>
    private const double Speed = 6.0;
    private const double SecondsBetweenChecks = 2.0;
    /// <summary>The distance from the middle of the minecart to its wheels, in blocks.</summary>
    private const double WheelBase = 0.3;

    /// <summary>Raised when the minecart empties its load into the other chest, with the number of items.</summary>
    public event Action<int>? Unloaded;

    public Vector3I Home => home;
    public Load Load { get; } = new(Capacity);
    /// <summary>What the minecart is doing or what it is missing, to show the player.</summary>
    public string Status { get; private set; } = "";
    public bool IsMoving => _route != null;

    /// <summary>The rails from home to the other chest. Null while the minecart waits at home.</summary>
    private IReadOnlyList<Vector3I>? _route;
    /// <summary>How far the minecart is along its route, counted in rails from home.</summary>
    private double _distance;
    private bool _isReturning;
    private double _secondsToCheck;

    /// <summary>The point of the track where the minecart is now.</summary>
    public Vector3 Position => GetPoint(_distance);

    /// <summary>The direction of the rails under the minecart. It is the same on the way back.</summary>
    public Vector3 Direction => _route == null
        ? rails.ListLinks(home).FirstOrDefault(home + Vector3I.Back) - home
        : GetPoint(Math.Min(_distance + WheelBase, _route.Count - 1)) - GetPoint(Math.Max(_distance - WheelBase, 0.0));

    public void Tick(double delta)
    {
        if (_route != null)
        {
            Move(_route, delta);
            return;
        }
        _secondsToCheck -= delta;
        if (_secondsToCheck <= 0.0)
        {
            _secondsToCheck = SecondsBetweenChecks;
            Status = TryToLeave();
        }
    }

    private string TryToLeave()
    {
        if (rails.FindChestBeside(home) is not Vector3I ownChest)
            return "it needs a chest beside it to load from";
        if (rails.FindRoute(home) is not IReadOnlyList<Vector3I> route)
        {
            Load.MoveTo(rails.FindChest(ownChest)!);
            return "it needs rails up to another chest";
        }
        Vector3I otherChest = rails.FindChestBeside(route[^1], except: ownChest)!.Value;
        if (rails.FindChest(otherChest)!.FreeSpace == 0)
            return "the chest at the other end is full";
        TakeGoods(rails.FindChest(ownChest)!);
        if (Load.IsEmpty)
            return "it waits for goods in the chest beside it, except food and tools";
        _route = route;
        return $"it carries goods to a chest {home.DistanceTo(otherChest):0} blocks away";
    }

    private void TakeGoods(Chest chest)
    {
        foreach (ItemDefinition item in chest.Counts.Keys.Where(IsGoods).ToList())
        {
            Load.Add(item, chest.Take(item, Capacity - Load.Counts.Values.Sum()));
        }
    }

    /// <summary>Food, tools and carts stay in the chest, because the people who work there need them.</summary>
    private static bool IsGoods(ItemDefinition item) => item.Food == 0.0 && item.Tool == null && item.CartCapacity == 0;

    private void Move(IReadOnlyList<Vector3I> route, double delta)
    {
        if (!route.Skip(1).All(rails.IsRail))
        {
            GoHome();
            Status = "its rails are broken";
            return;
        }
        _distance = Math.Clamp(_distance + (_isReturning ? -Speed : Speed) * delta, 0.0, route.Count - 1);
        if (_isReturning && _distance == 0.0)
        {
            GoHome();
        }
        else if (!_isReturning && _distance == route.Count - 1)
        {
            Unload(route[^1]);
            _isReturning = true;
        }
    }

    /// <summary>Empties the load into the chest at the end of the rails. The minecart brings back what doesn't fit.</summary>
    private void Unload(Vector3I end)
    {
        if (rails.FindChestBeside(end, except: rails.FindChestBeside(home)) is not Vector3I position)
            return;
        int before = Load.Counts.Values.Sum();
        Load.MoveTo(rails.FindChest(position)!);
        Unloaded?.Invoke(before - Load.Counts.Values.Sum());
    }

    private void GoHome()
    {
        _route = null;
        _distance = 0.0;
        _isReturning = false;
        if (rails.FindChestBeside(home) is Vector3I ownChest)
        {
            Load.MoveTo(rails.FindChest(ownChest)!);
        }
    }

    private Vector3 GetPoint(double distance)
    {
        if (_route == null)
            return rails.GetMiddle(home);
        int index = Math.Min((int)distance, _route.Count - 2);
        (Vector3I cell, Vector3I next) = (_route[index], _route[index + 1]);
        float share = (float)(distance - index);
        Vector3 joint = Rails.GetJoint(cell, next);
        return share < 0.5f
            ? rails.GetMiddle(cell).Lerp(joint, share * 2.0f)
            : joint.Lerp(rails.GetMiddle(next), share * 2.0f - 1.0f);
    }
}
