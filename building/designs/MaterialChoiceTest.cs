using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class MaterialChoiceTest
{
    private static readonly BlockType Planks = BlockRegistry.GetByKey("planks");
    private static readonly BlockType Bed = BlockRegistry.GetByKey("bed");

    [TestCase]
    public void GoesThroughWhatThePlayerHasAndBack()
    {
        BuildingDesign design = new("Home 1", "bed", Vector3I.One, 0, new Dictionary<Vector3I, BlockType> { [Vector3I.Zero] = Planks, [Vector3I.Up] = Bed });
        MaterialChoice choice = new(design);
        BlockType[] available = [BlockRegistry.GetByKey("stone_bricks"), Bed, BlockRegistry.GetByKey("dirt")];
        choice.Change(Planks, 1, available);
        AssertThat(choice.Result.Blocks[Vector3I.Zero].Key.ToString()).IsEqual("stone_bricks");
        AssertThat(choice.Result.Blocks[Vector3I.Up]).IsEqual(Bed);
        AssertThat(design.Blocks[Vector3I.Zero]).IsEqual(Planks);
        choice.Change(Planks, 1, available);
        AssertThat(choice.GetReplacement(Planks)).IsEqual(Planks);
    }

    [TestCase]
    public void ARenamedDesignKeepsTheReplacedMaterials()
    {
        BlockType stone = BlockRegistry.GetByKey("stone_bricks");
        BuildingDesign design = new("Home 1", "bed", Vector3I.One, 0, new Dictionary<Vector3I, BlockType> { [Vector3I.Zero] = Planks });
        MaterialChoice choice = new(design);
        choice.Change(Planks, 1, [stone]);
        choice.Original = design with { Name = "Cottage" };
        AssertThat(choice.Result.Name).IsEqual("Cottage");
        AssertThat(choice.Result.Blocks[Vector3I.Zero]).IsEqual(stone);
    }

    [TestCase]
    public void FurnitureIsNotAMaterial() =>
        AssertThat(new[] { "bed", "door", "chest", "oven", "leaves", "grass" }.Any(key => MaterialChoice.IsMaterial(BlockRegistry.GetByKey(key)))).IsFalse();
}
