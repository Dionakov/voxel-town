using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class GrowthTest
{
    private static readonly Vector3I Spot = new(3, 1, -4);

    private BlockSketch _blocks = null!;
    private Growth _growth = null!;
    private bool _isOccupied;

    [BeforeTest]
    public void BeforeTest()
    {
        _isOccupied = false;
        _blocks = new BlockSketch();
        _growth = Create();
    }

    [TestCase]
    public void ASeedlingBecomesATreeWithTime()
    {
        _blocks.Set(Spot, "oak_seedling");
        _growth.Tick(GetSeconds("oak_seedling") - 1.0);
        AssertThat(_blocks.GetKey(Spot)).IsEqual("oak_seedling");
        _growth.Tick(1.0);
        AssertThat(Tree.Find(Spot, _blocks.GetBlock)).IsNotNull();
    }

    [TestCase]
    public void ATreeGrowsAroundWhatIsAlreadyThere()
    {
        Vector3I roof = Spot + new Vector3I(1, 3, 0);
        _blocks.Fill(roof, roof + Vector3I.Up * 5, "planks");
        _blocks.Set(Spot, "oak_seedling");
        _growth.Tick(GetSeconds("oak_seedling"));
        AssertThat(_blocks.GetKey(roof)).IsEqual("planks");
    }

    [TestCase]
    public void PickedLeavesGetTheirApplesBack()
    {
        _blocks.Set(Spot, "picked_apple_leaves");
        _growth.Tick(GetSeconds("picked_apple_leaves"));
        AssertThat(_blocks.GetKey(Spot)).IsEqual("apple_leaves");
    }

    [TestCase]
    public void NothingGrowsOnSomebodyOrWhereNothingIsLoaded()
    {
        _blocks.Set(Spot, "oak_seedling");
        _isOccupied = true;
        _growth.Tick(GetSeconds("oak_seedling"));
        AssertThat(_blocks.GetKey(Spot)).IsEqual("oak_seedling");
        _isOccupied = false;
        _blocks.IsEverythingLoaded = false;
        _growth.Tick(100.0);
        AssertThat(_blocks.GetKey(Spot)).IsEqual("oak_seedling");
        _blocks.IsEverythingLoaded = true;
        _growth.Tick(100.0);
        AssertThat(_blocks.GetKey(Spot)).IsEqual("log");
    }

    [TestCase]
    public void ARemovedSeedlingIsForgotten()
    {
        _blocks.Set(Spot, "oak_seedling");
        _blocks.RemoveBlock(Spot);
        AssertThat(_growth.GetState().SecondsLeft).IsEmpty();
    }

    [TestCase]
    public void ASavedSeedlingGoesOnGrowing()
    {
        _blocks.Set(Spot, "oak_seedling");
        _growth.Tick(GetSeconds("oak_seedling") - 1.0);
        GrowthState state = TestSave.Reload(_growth.GetState());
        Growth loaded = Create();
        loaded.Restore(state);
        loaded.Tick(1.5);
        AssertThat(_blocks.GetKey(Spot)).IsEqual("log");
    }

    [TestCase("sown_wheat", 300.0)]
    [TestCase("oak_seedling", 900.0)]
    [TestCase("stone", 0.0)]
    public void TheTimeToRipeCountsEveryStage(string key, double seconds) =>
        AssertThat(Growth.GetSecondsToRipe(BlockRegistry.GetByKey(key))).IsEqual(seconds);

    private Growth Create()
    {
        Growth growth = new(_blocks, _ => _isOccupied, new SeededRandom(1));
        _blocks.BlockChanged += growth.OnBlockChanged;
        return growth;
    }

    private static double GetSeconds(string key) => BlockRegistry.GetByKey(key).GrowSeconds;
}
