using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class NeedsTest
{
    [TestCase]
    public void ANeedSlowsWorkDownOnlyWhenItIsLow()
    {
        Needs needs = new();
        needs.Restore(food: Needs.SeekLevel - 1.0, rest: 100.0);
        AssertThat(needs.IsHungry).IsTrue();
        AssertThat(needs.SpeedRatio).IsEqual(1.0);
        needs.Restore(food: 0.0, rest: 100.0);
        AssertThat(needs.SpeedRatio).IsEqual(Needs.SpeedWhenEmpty);
    }

    [TestCase]
    public void TimeEmptiesTheNeedsAndMealsAndSleepFillThem()
    {
        Needs needs = new();
        needs.Restore(food: 100.0, rest: 100.0);
        needs.Tick(Needs.FoodSecondsToEmpty / 2.0);
        AssertThat(needs.Food).IsEqualApprox(50.0, 0.01);
        AssertThat(needs.Rest).IsGreater(50.0);
        needs.Eat(80.0);
        needs.Sleep(isComfortable: false);
        AssertThat(needs.Food).IsEqual(Needs.Max);
        AssertThat(needs.Rest).IsEqual(Needs.Max);
    }
}
