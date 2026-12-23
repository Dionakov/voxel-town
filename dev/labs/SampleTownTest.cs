using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SampleTownTest
{
    [TestCase]
    public void HasWhatTheScreensNeed()
    {
        SampleTown sample = new(villagerCount: 12);
        AutoFree(sample.Villagers);
        AssertThat(sample.Villagers.Count).IsEqual(12);
        AssertThat(sample.Town.Buildings.Inspect(SampleTown.TradeCounter, "trade_counter")!.IsValid).IsTrue();
        AssertThat(sample.Town.Buildings.Inspect(SampleTown.Millstone, "millstone")!.IsValid).IsTrue();
        AssertThat(sample.Town.Buildings.Inspect(SampleTown.UnfinishedBed, "bed")!.IsValid).IsFalse();
        AssertThat(sample.Town.Chests.Find(SampleTown.Chest)!.IsEmpty).IsFalse();
    }
}
