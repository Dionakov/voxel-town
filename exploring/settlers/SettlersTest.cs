using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SettlersTest
{
    private static readonly Vector3I Forge = new(Settlers.MinDistance + 10, 1, 0);
    private static readonly Vector3I OtherForge = Forge + 200 * Vector3I.Right;
    private static readonly Vector3I Bed = new(-10, 1, -10);
    private const double SecondsPerCheck = 3.0;

    private TestTown _town = null!;
    private Villagers _met = null!;
    private Settlers _settlers = null!;
    private Inventory _inventory = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _inventory = new Inventory(TestContent.Items);
        _met = TestTown.CreateVillagers(_town.Blocks);
        LandmarkPlan[] forges = [new(LoadForge(), Forge), new(LoadForge(), OtherForge)];
        foreach (LandmarkPlan forge in forges)
        {
            _town.Blocks.FillNaturally(forge.Origin + new Vector3I(-5, -1, -5), forge.Origin + new Vector3I(5, -1, 5), "grass");
        }
        _settlers = new Settlers(
            Settlers.Load(),
            _met,
            _town.Town,
            WalkGrid.Over(_town.Blocks),
            _ => forges,
            TestContent.Items,
            new Wardrobe(),
            new SeededRandom(1));
    }

    [AfterTest]
    public void AfterTest()
    {
        _met.Free();
        _town.Free();
    }

    [TestCase]
    public void EachSettlerExistsOnlyOnce()
    {
        GoTo(Vector3I.Zero);
        AssertThat(_met.Count).AppendFailureMessage("too far to meet anybody").IsEqual(0);
        AssertThat(_settlers.MayLiveIn(new LandmarkPlan(LoadForge(), OtherForge))).IsTrue();
        AssertThat(_settlers.MayLiveIn(new LandmarkPlan(LoadForge(), Vector3I.One))).AppendFailureMessage("too close to the middle").IsFalse();
        GoTo(Forge);
        AssertThat(_met.All.Single().NameWithTitle).IsEqual("Aldo, master smith");
        GoTo(OtherForge);
        AssertThat(_met.Count).IsEqual(1);
        AssertThat(_settlers.MayLiveIn(new LandmarkPlan(LoadForge(), OtherForge))).IsFalse();
    }

    [TestCase]
    public void TheyJoinOnceTheyHaveTheirGoodsAndABed()
    {
        GoTo(Forge);
        Villager smith = _met.All.Single();
        AssertThat(_settlers.CanHire(smith, _inventory)).IsFalse();
        _inventory.Add(TestContent.Items.Get("iron"), 25);
        _inventory.Add(TestContent.Items.Get("coal"), 20);
        AssertThat(_settlers.CanHire(smith, _inventory)).IsTrue();
        _settlers.Hire(smith, _inventory);
        AssertThat(_inventory.CountOf(TestContent.Items.Get("iron"))).IsEqual(5);

        GoTo(Vector3I.Zero);
        AssertThat(_town.Villagers.Count).AppendFailureMessage("no bed yet").IsEqual(0);
        _town.Blocks.BuildHome(Bed);
        GoTo(Forge);
        AssertThat(_met.Count).AppendFailureMessage("they don't vanish in front of the player").IsEqual(1);
        GoTo(Vector3I.Zero);
        AssertThat(_met.Count).IsEqual(0);
        AssertThat(_town.Villagers.All.Single().Bed == Bed).IsTrue();
        GoTo(OtherForge);
        AssertThat(_met.Count).AppendFailureMessage("they live in the town now").IsEqual(0);
    }

    [TestCase]
    public void EverySettlerHasARuinATraitAndGoodsThatExist()
    {
        HashSet<string> ruins = TestContent.World.Landmarks.Where(landmark => landmark.IsBuiltByPeople).Select(landmark => landmark.Name).ToHashSet();
        foreach (Settler settler in Settlers.Load())
        {
            AssertThat(ruins.Contains(settler.Ruin)).OverrideFailureMessage($"no ruin named {settler.Ruin}").IsTrue();
            AssertThat(Traits.Load().Find(settler.TraitId)?.Kind).IsEqual(TraitKind.Settler);
            AssertThat(settler.MasteredJob == "" || StockGoals.ListTrades().Contains(settler.MasteredJob)).IsTrue();
            AssertThat(settler.Wishes.All(wish => TestContent.Items.Find(wish.ItemId) != null)).IsTrue();
        }
    }

    private void GoTo(Vector3I position) => _settlers.Tick(position, SecondsPerCheck);

    private static Landmark LoadForge() => GD.Load<Landmark>("res://world/generation/landmarks/data/old_forge.tres");
}
