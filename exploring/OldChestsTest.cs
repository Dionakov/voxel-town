using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class OldChestsTest
{
    private static readonly Vector3I Cell = new(4, 1, 4);

    private BlockSketch _blocks = null!;
    private Inventory _inventory = null!;
    private Purse _purse = null!;
    private OldChests _chests = null!;
    private IReadOnlyList<Loot> _treasures = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _treasures = [];
        _inventory = new Inventory(TestContent.Items);
        _purse = new Purse();
        Progression progression = new(Progression.LoadStages(), RecipeCatalog.Load().Better, _ => 0);
        _chests = new OldChests(_blocks, OldChests.LoadLoot(), _ => _treasures, TestContent.Items, _inventory, _purse, progression, new OldMap(_ => [], _blocks), new SeededRandom(1));
    }

    [TestCase]
    public void ThePlayerGetsWhatIsInsideOnce()
    {
        _blocks.Set(Cell, OldChests.BlockKey);
        OldChestFind find = _chests.Open(Cell);
        AssertThat(_blocks.GetKey(Cell)).IsEqual("air");
        AssertThat(find.Goods.Count).IsEqual(OldChests.GoodsPerChest);
        AssertThat(find.Goods.All(stack => _inventory.CountOf(stack.Item) == stack.Count)).IsTrue();
        AssertThat(_purse.Toxels).IsEqual(find.Toxels);
        AssertThat(find.Toxels).IsBetween(OldChests.MinToxels, OldChests.MaxToxels);
    }

    [TestCase]
    public void TheTreasuresOfAPlaceComeOnTop()
    {
        Landmark forge = LoadLandmarks().Single(landmark => landmark.Name == "Old forge");
        _treasures = forge.Treasures;
        OldChestFind find = _chests.Open(Cell);
        AssertThat(find.Goods.Count).IsEqual(OldChests.GoodsPerChest + 2);
        AssertThat(find.Goods.Count(stack => stack.Item.Id == "nails")).IsEqual(1);
        AssertThat(_inventory.CountOf(TestContent.Items.Get("iron_hammer"))).IsEqual(1);
    }

    [TestCase]
    public void EveryPlaceWithAnOldChestHasTreasuresOfItsOwn()
    {
        foreach (Landmark landmark in LoadLandmarks())
        {
            AssertThat(landmark.Treasures.Length > 0).AppendFailureMessage(landmark.Name).IsEqual(landmark.IsBuiltByPeople);
            AssertThat(landmark.Treasures.All(treasure => TestContent.Items.Find(treasure.ItemId) != null)).AppendFailureMessage(landmark.Name).IsTrue();
        }
    }

    [TestCase]
    public void EachChestHasOtherPlansUntilAllAreKnown()
    {
        int count = RecipeCatalog.Load().Better.Count;
        List<OldChestFind> finds = Enumerable.Range(0, count + 1).Select(_ => _chests.Open(Cell)).ToList();
        AssertThat(finds.Select(find => find.Plans).Distinct().Count()).IsEqual(count + 1);
        AssertThat(finds[^1].DescribePlans(TestContent.Items)).IsEqual("");
    }

    [TestCase]
    public void PlansSayWhatIsBetter()
    {
        Recipe bread = RecipeCatalog.Load().Better.Single(recipe => recipe.OutputItemId == "bread");
        AssertThat(new OldChestFind([], 0, bread).DescribePlans(TestContent.Items)).IsEqual("Old plans! 3 bread from 1 flour. Usually it's 2 from 1 flour");
    }

    private static IReadOnlyList<Landmark> LoadLandmarks() => DataFolder.Load<Landmark>("res://world/generation/landmarks/data");
}
