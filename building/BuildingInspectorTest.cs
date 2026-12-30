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

    private BlockSketch _blocks = null!;
    private Fixtures _fixtures = null!;
    private BuildingInspector _inspector = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _fixtures = new Fixtures(WorldEdits.None, _blocks.GetBlock);
        _inspector = new BuildingInspector(BuildingInspector.LoadTypes(), _fixtures, _blocks);
        _blocks.BlockChanged += _fixtures.OnBlockChanged;
        _blocks.BlockChanged += _inspector.OnBlockChanged;

        _blocks.BuildHome(Bed);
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
        AssertThat(_inspector.ListAll().Single().Position).IsEqual(Bed);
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
    public void AWorkshopCanStandOutside()
    {
        Vector3I oven = new(20, 1, 0);
        _blocks.Set(oven, "oven");
        AssertThat(_inspector.Inspect(oven, "oven")!.IsValid).IsTrue();
        AssertThat(_inspector.FindAround(oven)).AppendFailureMessage("no walls to copy or move").IsNull();
    }

    [TestCase]
    public void ASmithyNeedsItsAnvilNearby()
    {
        Vector3I furnace = new(20, 1, 0);
        _blocks.Set(furnace, "furnace");
        _blocks.Set(furnace + 6 * Vector3I.Right, "anvil");
        AssertThat(_inspector.Inspect(furnace, "furnace")!.IsValid).IsFalse();
        _blocks.Set(furnace + 5 * Vector3I.Left, "anvil");
        AssertThat(_inspector.Inspect(furnace, "furnace")!.IsValid).IsTrue();
    }

    [TestCase]
    public void AHomeIsComfortableWithSpaceAndItsThreeExtras()
    {
        AssertThat(Rate().Name).IsEqual("Simple");
        AssertThat(ListMissingForNextLevel()).ContainsExactly("12 blocks of floor for each bed (now 9)", "Lamp", "Cupboard", "Rug");
        _blocks.BuildHome(Bed, length: 4);
        AddExtras("lamp", "cupboard");
        AssertThat(_inspector.ListComfortable("bed").Any()).IsFalse();
        AssertThat(ListMissingForNextLevel()).ContainsExactly("Rug");
        AddExtras("lamp", "cupboard", "rug");
        AssertThat(Rate().Name).IsEqual("Comfortable");
        AssertThat(_inspector.ListComfortable("bed").Single()).IsEqual(Bed);
    }

    [TestCase]
    public void NobodyKnowsHowGoodAHomeIsFromFarAway()
    {
        _blocks.IsEverythingLoaded = false;
        _inspector.OnBlockChanged(Bed);
        AssertThat(_inspector.Inspect(Bed, "bed")!.IsValid).IsTrue();
        AssertThat(_inspector.Inspect(Bed, "bed")!.Home).IsNull();
    }

    [TestCase]
    public void SeveralBedsShareTheFloor()
    {
        _blocks.BuildHome(Bed, length: 8);
        AddExtras("lamp", "cupboard", "rug");
        AssertThat(Rate().Name).IsEqual("Comfortable");
        AddBed(new Vector3I(0, 0, 4));
        AssertThat(Rate().Name).AppendFailureMessage("a shared room is never comfortable").IsEqual("Simple");
        AssertThat(Rate().Beds.Count).IsEqual(2);
        AssertThat(ListMissingForNextLevel()).ContainsExactly("Only one bed in the room");
        AddBed(new Vector3I(1, 0, 4));
        AddBed(new Vector3I(2, 0, 4));
        AddBed(new Vector3I(0, 0, 6));
        AssertThat(Rate().Name).AppendFailureMessage("24 blocks of floor for 5 beds").IsEqual("Cramped");
        AssertThat(ListMissingForNextLevel()).ContainsExactly("6 blocks of floor for each bed (now 4)");
    }

    [TestCase]
    public void AMansionIsTheBestHome()
    {
        _blocks.BuildHome(Bed, length: 10);
        AddExtras("lamp", "cupboard", "rug", "fireplace");
        AssertThat(ListMissingForNextLevel()).ContainsExactly("Shelf of books and jars");
        AddExtras("lamp", "cupboard", "rug", "fireplace", "bookshelf");
        AssertThat(Rate().Name).IsEqual("Mansion");
        AssertThat(Rate().NextName).IsNull();
    }

    [TestCase]
    public void ABuildingThatIsNotLoadedIsTakenAsValid()
    {
        _blocks.RemoveBlock(new Vector3I(3, 4, 3));
        _blocks.IsEverythingLoaded = false;
        AssertThat(_inspector.ListValid("bed").Single()).IsEqual(Bed);
    }

    [TestCase]
    public void FindsTheBuildingAroundSomebody()
    {
        AssertThat(_inspector.FindAround(new Vector3I(3, 1, 1))!.Position).IsEqual(Bed);
        AssertThat(_inspector.FindAround(new Vector3I(2, 1, -3))).IsNull();
        AssertThat(_inspector.ListIn(new BlockBox(Bed, Bed)).Count()).IsEqual(1);
        AssertThat(_inspector.ListIn(new BlockBox(Bed + Vector3I.Up, Bed + Vector3I.Up)).Count()).IsEqual(0);
        _blocks.RemoveBlock(new Vector3I(3, 1, 3));
        AssertThat(_inspector.FindAround(new Vector3I(3, 1, 1))).IsNull();
    }

    [TestCase]
    public void EveryBuildingTypeNamesBlocksThatExist()
    {
        string[] keys = BlockRegistry.BlockTypes.Select(type => type.Key.ToString()).ToArray();
        foreach (BuildingType type in BuildingInspector.LoadTypes())
        {
            AssertThat(keys).Contains([type.SpecialBlock, .. type.NeededBlocks.Concat(type.HomeLevels.SelectMany(level => level.NeededBlocks)).Select(key => key.ToString())]);
            AssertThat(BlockRegistry.GetByKey(type.SpecialBlock).IsFixture).AppendFailureMessage(type.Name).IsTrue();
        }
    }

    /// <summary>Puts the blocks in a row at mid-height, where they take no floor.</summary>
    private void AddExtras(params string[] keys)
    {
        foreach ((string key, int index) in keys.Select((key, index) => (key, index)))
        {
            _blocks.Set(Bed + new Vector3I(index % 3, 1, 2 + index / 3), key);
        }
    }

    private void AddBed(Vector3I fromFirstBed) => PairedBlocks.Place(_blocks, Bed + fromFirstBed, BlockRegistry.GetTurned(BlockRegistry.GetByKey("bed"), 2));

    private HomeReport Rate() => _inspector.Inspect(Bed, "bed")!.Home!;

    private string[] ListMissingForNextLevel() => Rate().NextRules.Where(rule => !rule.IsMet).Select(rule => rule.Text).ToArray();

    private string[] ListBrokenRules() =>
        _inspector.Inspect(Bed, "bed")!.Rules.Where(rule => !rule.IsMet).Select(rule => rule.Text).ToArray();
}
