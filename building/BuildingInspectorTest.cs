using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class BuildingInspectorTest
{
    private static readonly Vector3I Bed = new(1, 1, 1);
    private static readonly Vector3I Doorway = new(2, 1, 0);

    private BlockSketch _blocks = null!;
    private Fixtures _fixtures = null!;
    private BuildingInspector _inspector = null!;

    [BeforeTest]
    public void BuildHome()
    {
        _blocks = new BlockSketch();
        _fixtures = new Fixtures(WorldEdits.None, _blocks.GetBlock);
        _inspector = new BuildingInspector(BuildingInspector.LoadTypes(), _fixtures, _blocks);
        _blocks.BlockChanged += _fixtures.OnBlockChanged;
        _blocks.BlockChanged += _inspector.OnBlockChanged;

        _blocks.Fill(new Vector3I(0, 0, 0), new Vector3I(4, 4, 4), "planks");
        _blocks.Fill(new Vector3I(1, 1, 1), new Vector3I(3, 3, 3), "air");
        _blocks.Set(Bed, "bed");
        _blocks.Set(new Vector3I(3, 1, 3), "table");
        _blocks.Set(new Vector3I(2, 1, 3), "chair");
        _blocks.Set(Doorway, "door");
        _blocks.Set(Doorway + Vector3I.Up, "door_top");
    }

    [TestCase]
    public void AClosedRoomWithItsFurnitureIsAHome()
    {
        AssertThat(ListBrokenRules()).IsEmpty();
        AssertThat(_inspector.ListValid("bed").Single()).IsEqual(Bed);
    }

    [TestCase]
    public void AHoleInTheRoofOpensIt()
    {
        _blocks.RemoveBlock(new Vector3I(3, 4, 3));
        AssertThat(ListBrokenRules()).Contains("Closed by walls and a roof");
        AssertThat(_inspector.ListValid("bed").Any()).IsFalse();
    }

    [TestCase]
    public void GrassIsNotAFloor()
    {
        _blocks.Set(new Vector3I(2, 0, 2), "grass");
        AssertThat(ListBrokenRules()).ContainsExactly("No bare ground on the floor");
    }

    [TestCase]
    public void SaysWhatFurnitureIsMissing()
    {
        _blocks.RemoveBlock(new Vector3I(3, 1, 3));
        AssertThat(ListBrokenRules()).ContainsExactly("Wooden table");
    }

    [TestCase]
    public void ABuildingThatIsNotLoadedIsTakenAsValid()
    {
        _blocks.RemoveBlock(new Vector3I(3, 4, 3));
        _blocks.IsEverythingLoaded = false;
        AssertThat(_inspector.ListValid("bed").Single()).IsEqual(Bed);
    }

    [TestCase]
    public void EveryBuildingTypeNamesBlocksThatExist()
    {
        string[] keys = BlockRegistry.BlockTypes.Select(type => type.Key.ToString()).ToArray();
        foreach (BuildingType type in BuildingInspector.LoadTypes())
        {
            AssertThat(keys).Contains([type.SpecialBlock, .. type.NeededBlocks.Select(key => key.ToString())]);
            AssertThat(BlockRegistry.GetByKey(type.SpecialBlock).IsFixture).AppendFailureMessage(type.Name).IsTrue();
        }
    }

    private string[] ListBrokenRules() =>
        _inspector.Inspect(Bed, "bed")!.Rules.Where(rule => !rule.IsMet).Select(rule => rule.Text).ToArray();
}
