using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DesignCopierTest
{
    private static readonly Vector3I Bed = new(1, 1, 1);
    private static readonly Vector3I DoorCell = new(2, 1, 0);

    private BlockSketch _blocks = null!;
    private DesignCopier _copier = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _copier = new DesignCopier(_blocks, TestContent.Items);
        _blocks.FillNaturally(new Vector3I(-5, -1, -5), new Vector3I(10, 0, 10), "grass");
        _blocks.BuildHome(Bed);
    }

    [TestCase]
    public void CopiesTheRoomAndItsWalls()
    {
        DesignCopier.Copy copy = CopyHome();
        AssertThat(copy.Origin).IsEqual(Vector3I.Zero);
        AssertThat(copy.Design.Size).IsEqual(new Vector3I(5, 5, 5));
        AssertThat(GetKey(copy.Design, Bed)).IsEqual("bed");
        AssertThat(GetKey(copy.Design, DoorCell + Vector3I.Up)).IsEqual("door_top");
        AssertThat(GetKey(copy.Design, new Vector3I(2, 2, 2))).IsEqual("air");
    }

    [TestCase]
    public void AFloorLevelWithTheGrassIsOneDeep()
    {
        AssertThat(CopyHome().Design.Depth).IsEqual(1);
        _blocks.FillNaturally(new Vector3I(-5, -1, -5), new Vector3I(10, 0, 10), "air");
        _blocks.BuildHome(Bed);
        AssertThat(CopyHome().Design.Depth).IsEqual(0);
    }

    [TestCase]
    public void OnlyItsBlocksAndRoomsCount()
    {
        Vector3I porch = new(2, 4, -2);
        BuildingDesign design = CopyHomeAnd(porch, porch + Vector3I.Back).Design;
        AssertThat(design.Size).IsEqual(new Vector3I(5, 5, 7));
        AssertThat(design.Depth).IsEqual(1);
        AssertThat(GetKey(design, new Vector3I(2, 4, 0))).IsEqual("planks");
        AssertThat(design.Blocks.ContainsKey(new Vector3I(2, 1, 0))).IsFalse();
        AssertThat(GetKey(design, new Vector3I(2, 2, 4))).IsEqual("air");
    }

    [TestCase]
    public void ASecondRoomStaysEmptyToo()
    {
        _blocks.Fill(new Vector3I(4, 0, 0), new Vector3I(8, 4, 4), "planks");
        _blocks.Fill(new Vector3I(5, 1, 1), new Vector3I(7, 3, 3), "air");
        IEnumerable<Vector3I> secondRoom = new BlockBox(new Vector3I(5, 0, 0), new Vector3I(8, 4, 4)).Cells.Where(cell => _blocks.GetKey(cell) == "planks");
        BuildingDesign design = _copier.CopyBlocks("Home 1", _blocks.FindBuilding(Bed), FindRoom().Concat(secondRoom).ToHashSet()).Design;
        AssertThat(GetKey(design, new Vector3I(6, 2, 2))).IsEqual("air");
    }

    [TestCase]
    public void DoesNotCutADoorInTwo()
    {
        HashSet<Vector3I> cells = [.. FindRoom()];
        cells.Remove(DoorCell + Vector3I.Up);
        BuildingDesign design = _copier.CopyBlocks("Home 1", _blocks.FindBuilding(Bed), cells).Design;
        AssertThat(design.Blocks.ContainsKey(DoorCell)).IsFalse();
    }

    [TestCase]
    public void DoesNotCutABedInTwo()
    {
        HashSet<Vector3I> cells = [.. FindRoom()];
        cells.Remove(Bed + Vector3I.Back);
        BuildingDesign design = _copier.CopyBlocks("Home 1", _blocks.FindBuilding(Bed), cells).Design;
        AssertThat(GetKey(design, Bed)).IsEqual("air");
    }

    [TestCase]
    public void ABoxCopiesOnlyWhatIsPlacedInIt()
    {
        BlockBox frontWall = new(new Vector3I(-3, 0, -3), new Vector3I(8, 3, 0));
        DesignCopier.Copy copy = _copier.CopyBox("Part 1", frontWall)!;
        AssertThat(copy.Origin).IsEqual(Vector3I.Zero);
        AssertThat(copy.Design.Size).IsEqual(new Vector3I(5, 4, 1));
        AssertThat(copy.Design.Depth).IsEqual(1);
        AssertThat(GetKey(copy.Design, DoorCell)).IsEqual("door");
        AssertThat(_copier.CopyBox("Part 1", new BlockBox(new Vector3I(-3, 0, -3), new Vector3I(8, 3, -1))) == null).IsTrue();
    }

    [TestCase]
    public void FourTurnsBringItBack()
    {
        Vector3I corner = new(5, 1, 0);
        BuildingDesign design = CopyHomeAnd(corner).Design;
        BuildingDesign turned = design.Turn();
        AssertThat(turned.Size).IsEqual(new Vector3I(5, 5, 6));
        AssertThat(GetKey(turned, new Vector3I(4, 1, 2))).IsEqual("door");
        AssertThat(turned.Blocks.Values.Single(type => type.Key == "bed").Turns).IsEqual(3);
        AssertThat(GetKey(turned, Bed + 2 * Vector3I.Right)).IsEqual("bed");
        AssertThat(GetKey(turned, Bed + Vector3I.Right)).IsEqual("bed_head");
        AssertThat(turned.Turn().Turn().Turn().Blocks.All(entry => design.Blocks[entry.Key] == entry.Value)).IsTrue();
    }

    [TestCase]
    public void SwapsAMaterial()
    {
        BuildingDesign design = CopyHome().Design;
        BlockType planks = BlockRegistry.GetByKey("planks");
        BlockType stone = BlockRegistry.GetByKey("stone");
        BuildingDesign swapped = design.Swap(new Dictionary<BlockType, BlockType> { [planks] = stone });
        AssertThat(swapped.CountBlocks()[stone]).IsEqual(design.CountBlocks()[planks]);
        AssertThat(swapped.CountBlocks()[BlockRegistry.GetByKey("door")]).IsEqual(1);
        AssertThat(swapped.CountBlocks().ContainsKey(planks)).IsFalse();
    }

    private DesignCopier.Copy CopyHome() => _copier.CopyRoom(_blocks.FindBuilding(Bed));

    private DesignCopier.Copy CopyHomeAnd(params Vector3I[] added)
    {
        foreach (Vector3I cell in added)
        {
            _blocks.Set(cell, "planks");
        }
        return _copier.CopyBlocks("Home 1", _blocks.FindBuilding(Bed), FindRoom().Concat(added).ToHashSet());
    }

    private IReadOnlySet<Vector3I> FindRoom() => new BuildingBlocks(_blocks).FindRoom(_blocks.FindBuilding(Bed));

    private static string GetKey(BuildingDesign design, Vector3I cell) => design.Blocks[cell].Key;
}
