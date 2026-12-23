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

    [TestCase]
    public void ABlockGoesAgainstTheAimedFace()
    {
        AssertThat(PlaceRules.ChoosePosition(TopFace, _ => BlockId.Stone)).IsEqual(new Vector3I(3, 8, -2));
    }

    [TestCase]
    public void ABlockTakesThePlaceOfAPlant()
    {
        BlockId plant = BlockRegistry.BlockTypes.First(type => type.IsReplaceable && BlockRegistry.IsPlant(type.Id)).Id;
        AssertThat(PlaceRules.ChoosePosition(TopFace, _ => plant)).IsEqual(TopFace.Position);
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
    public void ADoorNeedsRoomForItsUpperHalf()
    {
        BlockType door = BlockRegistry.GetByKey("door");
        Vector3I above = TopFace.Position + Vector3I.Up;
        AssertThat(PlaceRules.CanStandThere(door, TopFace.Position, _ => BlockId.Air)).IsTrue();
        AssertThat(PlaceRules.CanStandThere(door, TopFace.Position, cell => cell == above ? BlockId.Stone : BlockId.Air)).IsFalse();
    }
}
