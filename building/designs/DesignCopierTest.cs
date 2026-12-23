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

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _blocks.FillNaturally(new Vector3I(-5, -1, -5), new Vector3I(10, 0, 10), "grass");
        _blocks.BuildHome(Bed);
    }

    [TestCase]
    public void CopiesTheRoomAndItsWalls()
    {
        DesignCopier.Copy copy = CopyHome();
        AssertThat(copy.LeftOut).IsEmpty();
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
    public void LeavesTheGroundAndTheTreesOut()
    {
        _blocks.FillNaturally(new Vector3I(6, 1, 0), new Vector3I(6, 3, 0), "log");
        _blocks.Set(new Vector3I(6, 1, 2), "dirt");
        BuildingDesign design = Copy(new BlockBox(Vector3I.Zero, new Vector3I(6, 4, 4))).Design;
        AssertThat(design.Blocks.ContainsKey(new Vector3I(6, 0, 2))).IsFalse();
        AssertThat(design.Blocks.ContainsKey(new Vector3I(6, 1, 0))).IsFalse();
        AssertThat(GetKey(design, new Vector3I(6, 1, 2))).IsEqual("dirt");
    }

    [TestCase]
    public void SaysWhatNobodyCouldPlaceAgain()
    {
        _blocks.Set(new Vector3I(0, 2, 2), "moss");
        AssertThat(CopyHome().LeftOut.Select(type => type.Key.ToString())).ContainsExactly("moss");
    }

    [TestCase]
    public void DoesNotCutADoorInTwo()
    {
        BuildingDesign design = Copy(new BlockBox(Vector3I.Zero, new Vector3I(4, 1, 4))).Design;
        AssertThat(design.Blocks.ContainsKey(DoorCell)).IsFalse();
    }

    [TestCase]
    public void FourTurnsBringItBack()
    {
        _blocks.Set(new Vector3I(5, 1, 0), "stone");
        BuildingDesign design = Copy(new BlockBox(Vector3I.Zero, new Vector3I(5, 4, 4))).Design;
        BuildingDesign turned = design.Turn();
        AssertThat(turned.Size).IsEqual(new Vector3I(5, 5, 6));
        AssertThat(GetKey(turned, new Vector3I(4, 1, 2))).IsEqual("door");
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

    private DesignCopier.Copy CopyHome() => Copy(DesignCopier.GetBox(Room.Find(Bed, _blocks.GetBlock)!));

    private DesignCopier.Copy Copy(BlockBox box) => new DesignCopier(_blocks, TestContent.Items).CopyBox("Home 1", "bed", box);

    private static string GetKey(BuildingDesign design, Vector3I cell) => design.Blocks[cell].Key;
}
