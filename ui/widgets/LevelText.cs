using Godot;

namespace VoxelTown;

/// <summary>What to write beside the level of a need: a word if it is low, and the number otherwise.</summary>
/// <param name="Color">Null if nothing is wrong.</param>
public readonly record struct LevelText(string Text, Color? Color)
{
    public static LevelText ForFood(Needs needs) => Create(needs.Food, "Hungry", "Starving");

    public static LevelText ForRest(Needs needs) => Create(needs.Rest, "Tired", "Exhausted");

    public static LevelText ForHealth(Health health)
    {
        if (health.IsDown)
            return new LevelText("Needs help", Widgets.Bad);
        return health.NeedsRest ? new LevelText("Hurt", Widgets.Bad) : new LevelText(Format(health.Points), null);
    }

    public static LevelText ForHappiness(Happiness happiness)
    {
        string text = $"{happiness.Points} of {Happiness.Max}";
        return happiness.Points <= 0 ? new LevelText("Unhappy", Widgets.Idle) : new LevelText(text, null);
    }

    private static LevelText Create(double level, string low, string veryLow) => level switch
    {
        < Needs.SlowLevel => new LevelText(veryLow, Widgets.Bad),
        < Needs.SeekLevel => new LevelText(low, Widgets.Idle),
        _ => new LevelText(Format(level), null),
    };

    private static string Format(double level) => $"{level:0}%";
}
