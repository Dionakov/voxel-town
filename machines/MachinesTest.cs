using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class MachinesTest
{
    private static readonly MachineType Wheel = new() { Name = "Wheel", Block = "table", Stations = ["millstone"], Reach = 5.0, SpeedRatio = 3.0, NeedsWater = true };
    private static readonly Vector3I Station = new(0, 1, 0);

    private BlockSketch _blocks = null!;
    private Machines _machines = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        Fixtures fixtures = new(WorldEdits.None, _blocks.GetBlock);
        _blocks.BlockChanged += fixtures.OnBlockChanged;
        _machines = new Machines([Wheel], fixtures, _blocks);
    }

    [TestCase]
    public void AWheelNeedsWater()
    {
        _blocks.Set(new Vector3I(3, 1, 0), "table");
        AssertThat(_machines.GetSpeedRatio(Station, "millstone")).IsEqual(1.0);
        _blocks.Set(new Vector3I(4, 0, 0), "water");
        AssertThat(_machines.GetSpeedRatio(Station, "millstone")).IsEqual(3.0);
        AssertThat(_machines.GetSpeedRatio(Station, "oven")).IsEqual(1.0);
    }

    [TestCase]
    public void AWheelTooFarAwayDoesNothing()
    {
        _blocks.Set(new Vector3I(6, 1, 0), "table");
        _blocks.Set(new Vector3I(6, 0, 0), "water");
        AssertThat(_machines.GetSpeedRatio(Station, "millstone")).IsEqual(1.0);
    }

    [TestCase]
    public void EveryMachineNamesBlocksThatExist()
    {
        foreach (MachineType type in Machines.LoadTypes())
        {
            AssertThat(BlockRegistry.GetByKey(type.Block).IsFixture).AppendFailureMessage(type.Name).IsTrue();
            AssertThat(type.Stations.All(key => BlockRegistry.GetByKey(key).IsFixture)).AppendFailureMessage(type.Name).IsTrue();
        }
    }
}
