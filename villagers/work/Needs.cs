using System;
using Godot;

namespace VoxelTown;

/// <summary>Food and rest, from 100 down to 0. Rest starts higher after a night in a comfortable home. A villager in need works more slowly, and never dies or leaves.</summary>
public class Needs
{
    public const double Max = 100.0;
    /// <summary>What a night in a comfortable home gives, instead of Max.</summary>
    public const double ComfortableRest = 150.0;
    public const double FoodSecondsToEmpty = 30.0 * 60.0;
    public const double RestSecondsToEmpty = 45.0 * 60.0;
    /// <summary>Looks for food or a bed under this.</summary>
    public const double SeekLevel = 40.0;
    /// <summary>Slows down under this.</summary>
    public const double SlowLevel = 15.0;
    public const double SpeedWhenEmpty = 0.5;

    public double Food { get; private set; } = 80.0;
    public double Rest { get; private set; } = Max;

    public bool IsHungry => Food < SeekLevel;
    public bool IsTired => Rest < SeekLevel;

    /// <summary>1 when both needs are fine.</summary>
    public double SpeedRatio => Mathf.Lerp(SpeedWhenEmpty, 1.0, Math.Min(Math.Min(Food, Rest) / SlowLevel, 1.0));

    public void Restore(double food, double rest)
    {
        Food = Mathf.Clamp(food, 0.0, Max);
        Rest = Mathf.Clamp(rest, 0.0, ComfortableRest);
    }

    public void Tick(double delta)
    {
        Food = Math.Max(Food - Max / FoodSecondsToEmpty * delta, 0.0);
        Rest = Math.Max(Rest - Max / RestSecondsToEmpty * delta, 0.0);
    }

    public void Eat(double food) => Food = Math.Min(Food + food, Max);

    public void Sleep(bool isComfortable) => Rest = isComfortable ? ComfortableRest : Max;
}
