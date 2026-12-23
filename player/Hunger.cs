using Godot;

namespace VoxelTown;

/// <summary>The player's food, from Max down to 0. Being hungry slows the player down and never kills.</summary>
public class Hunger
{
    public const double Max = 100.0;
    /// <summary>In a new game: enough room for a first apple.</summary>
    public const double StartFood = 70.0;
    /// <summary>From full to empty.</summary>
    public const double SecondsToEmpty = 25.0 * 60.0;
    /// <summary>Under this, the player starts to slow down.</summary>
    public const double HungryFood = 20.0;
    public const double SpeedWhenEmpty = 0.6;

    public double Food { get; private set; } = StartFood;

    public bool IsHungry => Food < HungryFood;

    public void Restore(double food) => Food = Mathf.Clamp(food, 0.0, Max);

    public void Tick(double delta) => Food = Mathf.Max(Food - Max / SecondsToEmpty * delta, 0.0);

    /// <summary>False when there's no room for more: the food isn't wasted.</summary>
    public bool Eat(double food)
    {
        if (Food >= Max - 1.0)
            return false;
        Food = Mathf.Min(Food + food, Max);
        return true;
    }

    /// <summary>1 when fed.</summary>
    public double SpeedRatio => Mathf.Lerp(SpeedWhenEmpty, 1.0, Mathf.Min(Food / HungryFood, 1.0));
}
