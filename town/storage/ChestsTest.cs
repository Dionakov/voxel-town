using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ChestsTest
{
    private static readonly ItemDefinition Log = TestContent.Items.Get("log");
    private static readonly Vector3I Near = new(1, 0, 0);
    private static readonly Vector3I Far = new(9, 0, 0);

    private BlockSketch _blocks = null!;
    private Chests _chests = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        Fixtures fixtures = new(WorldEdits.None, _blocks.GetBlock);
        _blocks.BlockChanged += fixtures.OnBlockChanged;
        _chests = new Chests(fixtures, TestContent.Items);
        _blocks.Set(Near, Chests.BlockKey);
        _blocks.Set(Far, Chests.BlockKey);
    }

    [TestCase]
    public void TheStockIsWhatAllChestsHold()
    {
        _chests.Find(Near)!.Add(Log, 10);
        _chests.Find(Far)!.Add(Log, 5);
        AssertThat(_chests.CountOf(Log)).IsEqual(15);
        _blocks.RemoveBlock(Far);
        AssertThat(_chests.CountOf(Log)).IsEqual(10);
    }

    [TestCase]
    public void AFullChestTakesNoMore()
    {
        Chest chest = _chests.Find(Near)!;
        AssertThat(chest.Add(Log, Chest.Capacity + 3)).IsEqual(3);
        AssertThat(chest.FreeSpace).IsEqual(0);
        AssertThat(chest.Take(Log, Chest.Capacity + 3)).IsEqual(Chest.Capacity);
        AssertThat(chest.IsEmpty).IsTrue();
    }

    [TestCase]
    public void FindsTheNearestChestThatWillDo()
    {
        _chests.Find(Far)!.Add(Log, 1);
        AssertThat(_chests.FindNearest(Vector3I.Zero, (_, _) => true)!.Value).IsEqual(Near);
        AssertThat(_chests.FindNearest(Vector3I.Zero, (_, chest) => chest.CountOf(Log) > 0)!.Value).IsEqual(Far);
    }

    [TestCase]
    public void AChestCanAcceptOnlySomeItems()
    {
        Chest chest = _chests.Find(Near)!;
        AssertThat(chest.Accepts(Log)).IsTrue();
        chest.AcceptedKinds = [TestContent.Items.Get("wheat")];
        AssertThat(chest.Accepts(Log)).IsFalse();
        AssertThat(_chests.Add(Log, 5)).IsEqual(5);
        AssertThat(_chests.Find(Far)!.CountOf(Log)).IsEqual(5);
        _chests.Restore(TestSave.Reload(_chests.GetState()));
        AssertThat(chest.AcceptedKinds).ContainsExactly(TestContent.Items.Get("wheat"));
    }

    [TestCase]
    public void IsTheSameAfterASave()
    {
        _chests.Find(Far)!.Add(Log, 7);
        ChestsState saved = TestSave.Reload(_chests.GetState());
        _chests.Find(Far)!.Take(Log, 7);
        _chests.Restore(saved);
        AssertThat(_chests.Find(Far)!.CountOf(Log)).IsEqual(7);
    }
}
