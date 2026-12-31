using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class LevelTextTest
{
    [TestCase(62.0, "62%")]
    [TestCase(39.0, "Tired")]
    [TestCase(14.0, "Exhausted")]
    public void ALowNeedIsAWord(double rest, string text)
    {
        Needs needs = new(hungerSpeedRatio: 1.0);
        needs.Restore(food: 100.0, rest);
        AssertThat(LevelText.ForRest(needs).Text).IsEqual(text);
    }

    [TestCase]
    public void SomebodyKnockedDownNeedsHelp()
    {
        Health health = new();
        AssertThat(LevelText.ForHealth(health).Text).IsEqual("100%");
        health.Hit(Health.Max);
        AssertThat(LevelText.ForHealth(health).Text).IsEqual("Needs help");
    }
}
