using Godot;

namespace VoxelTown;

/// <summary>The player's food, from Max down to 0. Being hungry makes the player slower, but never kills them.</summary>
public class Hunger
{
    public const double Max = 100.0;
    /// <summary>The food at the start of a new game. It is below Max, so that the player can eat a first apple.</summary>
    private const double StartFood = 70.0;
    /// <summary>How long it takes to go from Max to 0.</summary>
    public const double SecondsToEmpty = 25.0 * 60.0;
    /// <summary>Below this, the player gets slower.</summary>
    private const double HungryFood = 20.0;
    public const double SpeedWhenEmpty = 0.6;

    public double Food { get; private set; } = StartFood;

    /// <summary>Whether eating now would be a waste.</summary>
    public bool IsFull => Food >= Max - 1.0;

    public bool IsHungry => Food < HungryFood;

    public void Restore(double food) => Food = Mathf.Clamp(food, 0.0, Max);

    public void Tick(double delta) => Food = Mathf.Max(Food - Max / SecondsToEmpty * delta, 0.0);

    public void Eat(double food) => Food = Mathf.Min(Food + food, Max);

    /// <summary>How fast the player can move because of hunger. 1 is the normal speed.</summary>
    public double SpeedRatio => Mathf.Lerp(SpeedWhenEmpty, 1.0, Mathf.Min(Food / HungryFood, 1.0));
}
