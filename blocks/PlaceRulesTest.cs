using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class PlaceRulesTest
{
    private static readonly VoxelRaycast.Hit TopFace = new(new Vector3I(3, 7, -2), Vector3I.Up, 2.0);
    private static BlockType Planks => BlockRegistry.GetByKey("planks");

    [TestCase]
    public void ABlockGoesAgainstTheAimedFace()
    {
        AssertThat(PlaceRules.ChoosePosition(Planks, TopFace, _ => BlockId.Stone)).IsEqual(new Vector3I(3, 8, -2));
    }

    [TestCase]
    public void ABlockTakesThePlaceOfAPlant()
    {
        BlockId plant = BlockRegistry.BlockTypes.First(type => type.IsReplaceable && BlockRegistry.IsPlant(type.Id)).Id;
        AssertThat(PlaceRules.ChoosePosition(Planks, TopFace, _ => plant)).IsEqual(TopFace.Position);
    }

    [TestCase]
    public void PavingGoesIntoTheGround()
    {
        BlockType paving = new() { ReplacesGround = true };
        BlockId plant = BlockRegistry.GetByKey("tall_grass").Id;
        AssertThat(PlaceRules.ChoosePosition(paving, TopFace, _ => BlockId.Grass)).IsEqual(TopFace.Position);
        AssertThat(PlaceRules.ChoosePosition(paving, TopFace, cell => cell == TopFace.Position ? plant : BlockId.Grass)).IsEqual(TopFace.Position + Vector3I.Down);
        AssertThat(PlaceRules.ChoosePosition(paving, TopFace, _ => Planks.Id)).IsEqual(TopFace.Position + Vector3I.Up);
    }

    [TestCase]
    public void SeedsOnlyGoOnSoil()
    {
        BlockType seedling = BlockRegistry.GetByKey("oak_seedling");
        AssertThat(PlaceRules.CanStandThere(seedling, TopFace.Position, _ => BlockId.Grass)).IsTrue();
        AssertThat(PlaceRules.CanStandThere(seedling, TopFace.Position, _ => BlockId.Stone)).IsFalse();
        AssertThat(PlaceRules.CanStandThere(BlockRegistry.GetType(BlockId.Log), TopFace.Position, _ => BlockId.Stone)).IsTrue();
    }

    [TestCase]
    public void ABedNeedsRoomForItsPillow()
    {
        BlockType bed = BlockRegistry.GetTurned(BlockRegistry.GetByKey("bed"), 1);
        Vector3I pillow = TopFace.Position + Vector3I.Right;
        AssertThat(PlaceRules.CanStandThere(bed, TopFace.Position, cell => cell == pillow ? BlockId.Air : BlockId.Stone)).IsTrue();
        AssertThat(PlaceRules.CanStandThere(bed, TopFace.Position, cell => cell == pillow ? BlockId.Stone : BlockId.Air)).IsFalse();
    }

    [TestCase]
    public void ADoorNeedsRoomForItsUpperHalf()
    {
        BlockType door = BlockRegistry.GetByKey("door");
        Vector3I above = TopFace.Position + Vector3I.Up;
        AssertThat(PlaceRules.CanStandThere(door, TopFace.Position, _ => BlockId.Air)).IsTrue();
        AssertThat(PlaceRules.CanStandThere(door, TopFace.Position, cell => cell == above ? BlockId.Stone : BlockId.Air)).IsFalse();
    }
}
