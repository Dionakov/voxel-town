using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class HungerTest
{
    private Hunger _hunger = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _hunger = new Hunger();
        _hunger.Restore(Hunger.Max);
    }

    [TestCase]
    public void BeingHungryOnlySlowsThePlayerDown()
    {
        AssertThat(_hunger.SpeedRatio).IsEqual(1.0);
        _hunger.Tick(Hunger.SecondsToEmpty * 2.0);
        AssertThat(_hunger.Food).IsEqual(0.0);
        AssertThat(_hunger.SpeedRatio).IsEqual(Hunger.SpeedWhenEmpty);
    }

    [TestCase]
    public void EatingGivesFoodBackUpToTheMaximum()
    {
        AssertThat(_hunger.IsFull).IsTrue();
        _hunger.Tick(Hunger.SecondsToEmpty / 2.0);
        AssertThat(_hunger.IsFull).IsFalse();
        _hunger.Eat(20.0);
        AssertThat(_hunger.Food).IsEqualApprox(70.0, 0.001);
        _hunger.Eat(1000.0);
        AssertThat(_hunger.Food).IsEqual(Hunger.Max);
    }
}
