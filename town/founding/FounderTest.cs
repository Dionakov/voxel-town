using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class FounderTest
{
    private static readonly Vector3I Flag = new(300, 1, 0);
    private static readonly Vector3I Outpost = Flag + new Vector3I(5, 0, 0);

    private TestTown _town = null!;
    private Founder _founder = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Blocks.Fill(Flag + new Vector3I(-10, -1, -10), Flag + new Vector3I(10, -1, 10), "grass");
        _founder = new Founder(_town.Towns, _town.Blocks, Founder.LoadSupplies(), TestContent.Items);
        foreach (int _ in Enumerable.Range(0, Founder.MinVillagers))
        {
            _town.AddWorker(Jobs.Any);
        }
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void PioneersMoveToTheNewTown()
    {
        AssertThat(_founder.ExplainRefusal(Flag)).IsNull();
        Town town = _founder.Found(Flag);
        AssertThat(town.Villagers.Count).IsEqual(Founder.PioneerCount);
        AssertThat(_town.Villagers.Count).IsEqual(Founder.MinVillagers - Founder.PioneerCount);
        AssertThat(town.Villagers.All.All(villager => (villager.Cell - Flag).LengthSquared() <= 3)).IsTrue();
        AssertThat(_town.Towns.CountFor(new Goal { Kind = GoalKind.Towns })).IsEqual(2);
    }

    [TestCase]
    public void TheyBringWhatTheirTownCanSpare()
    {
        ItemDefinition bread = TestContent.Items.Get("bread");
        _town.Give("bed", 10);
        _town.Give("bread", _town.Town.Goals.GetGoal(bread) / 2 + 3);
        Town town = _founder.Found(Flag);
        AssertThat(town.Chests.All.Keys.Single().DistanceTo(Flag)).IsLess(3.0f);
        AssertThat(town.Chests.CountOf(TestContent.Items.Get("bed"))).IsEqual(4);
        AssertThat(_town.CountStock("bed")).IsEqual(6);
        AssertThat(town.Chests.CountOf(bread)).IsEqual(3);
        AssertThat(town.Chests.CountOf(TestContent.Items.Get("planks"))).IsEqual(0);
    }

    [TestCase]
    public void AForemanStaysWithTheCrew()
    {
        Villager foreman = _town.Villagers.All[^1];
        foreman.Worker.ChangeJob(Jobs.Foreman);
        AssertThat(_founder.ListPioneers().Contains(foreman)).IsFalse();
    }

    [TestCase]
    public void EachTownHasItsOwnStock()
    {
        Town town = _founder.Found(Flag);
        _town.Blocks.Set(Outpost, Chests.BlockKey);
        town.Chests.Find(Outpost)!.Add(TestContent.Items.Get("bread"), 5);
        AssertThat(_town.CountStock("bread")).IsEqual(0);
        AssertThat(_town.Town.Chests.Find(Outpost)).IsNull();
        AssertThat(_town.Towns.FindAt(Outpost)).IsSame(town);
        AssertThat(_town.Towns.FindAt(TestTown.ChestCell)).IsSame(_town.Town);
    }

    [TestCase]
    public void TheNewTownTakesOverWhatIsAround()
    {
        _town.Blocks.Set(Outpost, Chests.BlockKey);
        _town.Town.Chests.Find(Outpost)!.Add(TestContent.Items.Get("coal"), 30);
        Town town = _founder.Found(Flag);
        AssertThat(town.Chests.Find(Outpost)!.CountOf(TestContent.Items.Get("coal"))).IsEqual(30);
        AssertThat(_town.CountStock("coal")).IsEqual(0);
    }

    [TestCase]
    public void RailsLeadFromOneTownToTheOther()
    {
        Vector3I minecart = Outpost + Vector3I.Right;
        Vector3I farChest = Flag + new Vector3I(Town.Radius + 10, 0, 0);
        _town.Blocks.Set(Outpost, Chests.BlockKey);
        _town.Blocks.Set(minecart, Rails.MinecartKey);
        for (Vector3I cell = minecart + Vector3I.Right; cell != farChest; cell += Vector3I.Right)
        {
            _town.Blocks.Set(cell, Rails.BlockKey);
        }
        _town.Blocks.Set(farChest, Chests.BlockKey);
        Town town = _founder.Found(Flag);
        town.Chests.Find(Outpost)!.Add(TestContent.Items.Get("coal"), 30);
        town.Minecarts.Tick(1.0);
        town.Minecarts.Tick(60.0);
        AssertThat(_town.CountStock("coal")).IsEqual(30);
    }

    [TestCase]
    public void TheFlagStaysOnceTheTownIsThere()
    {
        AssertThat(_town.Towns.ExplainProtection(Flag)).IsNull();
        _founder.Found(Flag);
        AssertThat(_town.Towns.ExplainProtection(Flag)).IsNotNull();
    }

    [TestCase]
    public void BothTownsComeBackFromASave()
    {
        _town.Give("bread", 3);
        _town.Blocks.Set(Outpost, Chests.BlockKey);
        Town town = _founder.Found(Flag);
        town.Chests.Find(Outpost)!.Add(TestContent.Items.Get("bread"), 5);
        NewTownsState newTowns = NewTownsState.Import(Json.ParseString(Json.Stringify(_town.Towns.GetNewTownsState().Export())).AsGodotDictionary());
        TownState firstTown = _town.Town.GetState();

        TestTown loaded = new();
        loaded.Blocks.Set(Outpost, Chests.BlockKey);
        loaded.Towns.Restore(newTowns);
        loaded.Town.Start(firstTown);

        Town loadedTown = loaded.Towns.FindAt(Outpost);
        AssertThat(loadedTown.Villagers.Count).IsEqual(Founder.PioneerCount);
        AssertThat(loadedTown.Chests.CountOf(TestContent.Items.Get("bread"))).IsEqual(5);
        AssertThat(loaded.CountStock("bread")).IsEqual(3);
        loaded.Free();
    }

    [TestCase]
    public void SomebodyMovesToAFreeBedOfTheOtherTown()
    {
        Town town = _founder.Found(Flag);
        Villager foreman = _town.Villagers.All[0];
        foreman.Worker.ChangeJob(Jobs.Foreman, "food");
        AssertThat(_town.Towns.Move(foreman, town)).IsFalse();
        _town.Blocks.BuildHome(Outpost);
        AssertThat(_town.Towns.Move(foreman, town)).IsTrue();
        Villager moved = town.Villagers.All[^1];
        AssertThat(moved.Bed!.Value).IsEqual(Outpost);
        AssertThat(moved.Worker.Job).IsEqual(Jobs.None);
        AssertThat(_town.Villagers.Count).IsEqual(Founder.MinVillagers - Founder.PioneerCount - 1);
    }

    [TestCase]
    public void AnotherTownMustBeFarAndLargeEnough()
    {
        _town.Blocks.Set(Flag + new Vector3I(-150, 0, 0), "bed");
        AssertThat(_founder.ExplainRefusal(Flag)).Contains("150 blocks away");
        _town.Blocks.RemoveBlock(Flag + new Vector3I(-150, 0, 0));
        _founder.Found(Flag);
        AssertThat(_founder.ExplainRefusal(Flag + new Vector3I(5, 0, 5))).Contains("flag");
        AssertThat(_founder.ExplainRefusal(Flag + new Vector3I(400, 0, 0))).Contains("8 villagers");
    }
}
