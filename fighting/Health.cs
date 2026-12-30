using System;

namespace VoxelTown;

/// <summary>
/// How well somebody is. Without health they are knocked down, and they die if nobody helps them up in time.
/// </summary>
/// <param name="max">The health of somebody who is completely well.</param>
public class Health(double max = Health.Max)
{
    public const double Max = 100.0;
    public const double SecondsUntilDeath = 5.0 * 60.0;
    /// <summary>Below this share, somebody has to rest.</summary>
    private const double RestShare = 0.3;
    /// <summary>Somebody who rests gets back to work above this share.</summary>
    private const double RestedShare = 0.5;
    private const double ShareWhenHelpedUp = 0.1;

    private readonly double _max = max;

    public double Points { get; private set; } = max;
    public bool IsDown => Points <= 0.0;
    /// <summary>Whether they are too weak to fight and work.</summary>
    public bool NeedsRest { get; private set; }
    /// <summary>How long somebody who is knocked down can wait for help.</summary>
    private double _secondsLeft = SecondsUntilDeath;
    public bool IsDead => _secondsLeft <= 0.0;

    public void Hit(double damage)
    {
        Points = Math.Max(Points - damage, 0.0);
        NeedsRest |= Points < RestShare * _max;
    }

    /// <summary>Has no effect on somebody who is knocked down.</summary>
    public void Heal(double points)
    {
        if (IsDown)
            return;
        Points = Math.Min(Points + points, _max);
        NeedsRest &= Points < RestedShare * _max;
    }

    public void HelpUp()
    {
        Points = ShareWhenHelpedUp * _max;
        _secondsLeft = SecondsUntilDeath;
    }

    /// <summary>Counts the time that somebody spends on the ground.</summary>
    public void TickDown(double delta)
    {
        if (IsDown)
        {
            _secondsLeft = Math.Max(_secondsLeft - delta, 0.0);
        }
    }

    public HealthState GetState() => new(Points, NeedsRest, _secondsLeft);

    public void Restore(HealthState state)
    {
        Points = Math.Clamp(state.Points, 0.0, _max);
        NeedsRest = state.NeedsRest;
        _secondsLeft = state.SecondsLeft;
    }
}
