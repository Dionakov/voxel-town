using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class SeededRandomTest
{
    /// <summary>
    /// If this fails after an engine update, keep our numbers, because other numbers
    /// would change the existing worlds.
    /// </summary>
    [TestCase]
    public void GivesTheSameNumbersAsGodot()
    {
        foreach (ulong seed in new ulong[] { 0, 1, 42, 3293283, uint.MaxValue, ulong.MaxValue })
        {
            SeededRandom random = new(seed);
            RandomNumberGenerator godotRandom = new();
            godotRandom.Seed = seed;
            for (int roll = 0; roll < 500; roll++)
            {
                AssertThat(random.NextUInt()).IsEqual(godotRandom.Randi());
                AssertThat(random.NextFraction()).IsEqual(godotRandom.Randf());
                AssertThat(random.NextFloat(-3.5f, 120.0f)).IsEqual(godotRandom.RandfRange(-3.5f, 120.0f));
                AssertThat(random.NextInt(-7, roll)).IsEqual(godotRandom.RandiRange(-7, roll));
                AssertThat(random.NextInt(5, 5)).IsEqual(godotRandom.RandiRange(5, 5));
            }
        }
    }
}
