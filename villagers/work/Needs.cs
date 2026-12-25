using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// The food and rest of a villager, which go down from 100 to 0. Below SlowLevel the villager gets
/// slower, but they never die or leave.
/// </summary>
public class Needs(double hungerSpeedRatio)
{
    public const double Max = 100.0;
    /// <summary>The rest after a night in a comfortable home. An ordinary night only gives Max.</summary>
    private const double ComfortableRest = 150.0;
    public const double FoodSecondsToEmpty = 30.0 * 60.0;
    private const double RestSecondsToEmpty = 45.0 * 60.0;
    /// <summary>Below this, the villager looks for food or goes to bed.</summary>
    public const double SeekLevel = 40.0;
    /// <summary>Below this, the villager gets slower.</summary>
    public const double SlowLevel = 15.0;
    public const double SpeedWhenEmpty = 0.5;

    public double Food { get; private set; } = 80.0;
    public double Rest { get; private set; } = Max;

    public bool IsHungry => Food < SeekLevel;
    public bool IsTired => Rest < SeekLevel;

    /// <summary>How fast the villager is because of their needs: 1 at full speed, SpeedWhenEmpty at the slowest.</summary>
    public double SpeedRatio => Mathf.Lerp(SpeedWhenEmpty, 1.0, Math.Min(Math.Min(Food, Rest) / SlowLevel, 1.0));

    public void Restore(double food, double rest)
    {
        Food = Mathf.Clamp(food, 0.0, Max);
        Rest = Mathf.Clamp(rest, 0.0, ComfortableRest);
    }

    public void Tick(double delta)
    {
        Food = Math.Max(Food - Max / FoodSecondsToEmpty * delta * hungerSpeedRatio, 0.0);
        Rest = Math.Max(Rest - Max / RestSecondsToEmpty * delta, 0.0);
    }

    public void Eat(double food) => Food = Math.Min(Food + food, Max);

    public void Sleep(bool isComfortable) => Rest = isComfortable ? ComfortableRest : Max;
}
