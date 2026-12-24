using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DesignSelectionTest
{
    private static readonly Vector3I Bed = Vector3I.One;
    private static readonly Vector3I DoorCell = new(2, 1, 0);
    private static readonly Vector3I Corner = new(4, 4, 4);

    private BlockSketch _blocks = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _blocks.FillNaturally(new Vector3I(-30, -1, -30), new Vector3I(30, 0, 30), "grass");
        _blocks.BuildHome(Bed);
    }

    [TestCase]
    public void ABlockCanGoAndComeBack()
    {
        DesignSelection selection = Select();
        AssertThat(selection.Change(Corner, isIn: false)).IsNull();
        AssertThat(selection.Cells.Contains(Corner)).IsFalse();
        AssertThat(selection.MakeDesign("Home 1").Blocks.ContainsKey(Corner)).IsFalse();
        AssertThat(selection.Change(Corner, isIn: true)).IsNull();
        AssertThat(selection.MakeDesign("Home 1").Blocks.ContainsKey(Corner)).IsTrue();
    }

    [TestCase]
    public void TakesInNaturalBlocksWhenAsked()
    {
        Vector3I step = new(2, 0, -1);
        _blocks.FillNaturally(step, step, "stone");
        DesignSelection selection = Select();
        AssertThat(selection.Cells.Contains(step)).IsFalse();
        AssertThat(selection.Change(step, isIn: true)).IsNull();
        AssertThat(selection.MakeDesign("Home 1").Blocks.Values.Count(type => type.Key == "stone")).IsEqual(1);
    }

    [TestCase]
    public void ADoorGoesInOnePiece()
    {
        DesignSelection selection = Select();
        selection.Change(DoorCell + Vector3I.Up, isIn: false);
        AssertThat(selection.Cells.Contains(DoorCell)).IsFalse();
    }

    [TestCase]
    public void SaysWhatCannotChange()
    {
        _blocks.Set(new Vector3I(0, 2, 2), "moss");
        DesignSelection selection = Select();
        AssertThat(selection.LeftOut.Select(type => type.Key.ToString())).ContainsExactly("moss");
        AssertThat(selection.Change(new Vector3I(0, 2, 2), isIn: true)).Contains("nobody can carry it");
        AssertThat(selection.Change(Bed, isIn: false)).Contains("makes it a home");
        AssertThat(selection.Cells.Contains(Bed)).IsTrue();
        AssertThat(selection.Change(new Vector3I(28, 0, 0), isIn: true)).IsEqual("Too far from the building");
    }

    private DesignSelection Select() => new(_blocks.FindBuilding(Bed), [], _blocks, TestContent.Items);
}
