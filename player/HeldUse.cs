using System;

namespace VoxelTown;

/// <summary>Something that takes effect only after the player holds the use button for a while, such as shaking a tree.</summary>
/// <param name="canContinue">Whether the player still aims at the same thing, for example.</param>
/// <param name="show">Shows the progress, from 0 to 1. It also receives the length of the tick.</param>
/// <param name="finish">What happens at the end.</param>
public class HeldUse(double seconds, Func<bool> canContinue, Action<double, double> show, Action finish)
{
    /// <summary>Whether the player eats, which the hand shows.</summary>
    public bool IsEating { get; init; }

    private double _elapsedSeconds;

    /// <summary>Call it on each tick while the button is held. Returns false once it is over.</summary>
    public bool Tick(double delta)
    {
        if (!canContinue())
            return false;
        _elapsedSeconds += delta;
        if (_elapsedSeconds >= seconds)
        {
            finish();
            return false;
        }
        show(_elapsedSeconds / seconds, delta);
        return true;
    }
}
