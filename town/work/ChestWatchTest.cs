using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ChestWatchTest
{
    private TestTown _town = null!;
    private ChestWatch _watch = null!;
    private int _timesFilled;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _watch = new ChestWatch(_town.Town.Chests);
        _timesFilled = 0;
        _watch.Filled += () => _timesFilled++;
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void SaysOnceThatEveryChestIsFull()
    {
        _town.Give("planks", Chest.Capacity - 1);
        _watch.Tick();
        AssertThat(_timesFilled).IsEqual(0);
        _town.Give("planks", 1);
        _watch.Tick();
        _watch.Tick();
        AssertThat(_timesFilled).IsEqual(1);
    }

    [TestCase]
    public void SaysItAgainOnlyAfterThereWasEnoughRoom()
    {
        _town.Give("planks", Chest.Capacity);
        _watch.Tick();
        TakeAndGiveBack(1);
        AssertThat(_timesFilled).IsEqual(1);
        TakeAndGiveBack(100);
        AssertThat(_timesFilled).IsEqual(2);
    }

    [TestCase]
    public void SaysNothingWithoutAChest()
    {
        _town.Blocks.Set(TestTown.ChestCell, "air");
        _watch.Tick();
        AssertThat(_timesFilled).IsEqual(0);
    }

    private void TakeAndGiveBack(int count)
    {
        _town.Town.Chests.Take(TestContent.Items.Get("planks"), count);
        _watch.Tick();
        _town.Give("planks", count);
        _watch.Tick();
    }
}
