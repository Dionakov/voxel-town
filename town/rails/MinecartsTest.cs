using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class MinecartsTest
{
    private static readonly Vector3I MineChest = new(10, 1, 0);
    private static readonly Vector3I Home = new(9, 1, 0);

    private TestTown _town = null!;

    /// <summary>Builds a mine at x = 10 and the town's chest at x = 0, with rails between them.</summary>
    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Blocks.Set(MineChest, Chests.BlockKey);
        _town.Blocks.Set(Home, Rails.MinecartKey);
        foreach (int x in Enumerable.Range(1, 8))
        {
            _town.Blocks.Set(new Vector3I(x, 1, 0), Rails.BlockKey);
        }
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void BringsGoodsToTheOtherChestAndComesBack()
    {
        GiveToMine("iron_ore", 80);
        TickFor(seconds: 0.5);
        AssertThat(Minecart.IsMoving).IsTrue();
        AssertThat(Minecart.Load.Counts.Values.Sum()).IsEqual(Minecart.Capacity);
        TickFor(seconds: 10.0);
        AssertThat(_town.Town.Chests.Find(TestTown.ChestCell)!.CountOf(TestContent.Items.Get("iron_ore"))).IsEqual(80);
        AssertThat(_town.Town.Minecarts.CarriedCount).IsEqual(80);
        TickFor(seconds: 5.0);
        AssertThat(Minecart.IsMoving).IsFalse();
    }

    [TestCase]
    public void LeavesFoodAndToolsInTheMine()
    {
        GiveToMine("bread", 5);
        GiveToMine("steel_pickaxe", 1);
        TickFor(seconds: 5.0);
        AssertThat(Minecart.IsMoving).IsFalse();
        AssertThat(Minecart.Status).IsEqual("it waits for goods other than food and tools. Raise the stock goal of what is mined there");
    }

    [TestCase]
    public void NeedsRailsUpToTheOtherChest()
    {
        _town.Blocks.Set(new Vector3I(4, 1, 0), "air");
        GiveToMine("iron_ore", 5);
        TickFor(seconds: 5.0);
        AssertThat(Minecart.Status).IsEqual("it needs rails up to another chest");
        AssertThat(_town.CountStock("iron_ore")).IsEqual(5);
    }

    [TestCase]
    public void RailsGoOverAHill()
    {
        foreach (int x in new[] { 4, 5 })
        {
            _town.Blocks.Set(new Vector3I(x, 1, 0), "stone");
            _town.Blocks.Set(new Vector3I(x, 2, 0), Rails.BlockKey);
        }
        AssertThat(_town.Town.Rails.FindRoute(Home)!.Max(cell => cell.Y)).IsEqual(2);
    }

    [TestCase]
    public void NothingIsLostWhenTheRailsBreak()
    {
        GiveToMine("iron_ore", 30);
        TickFor(seconds: 0.5);
        _town.Blocks.Set(new Vector3I(3, 1, 0), "air");
        TickFor(seconds: 0.1);
        AssertThat(Minecart.IsMoving).IsFalse();
        AssertThat(_town.CountStock("iron_ore")).IsEqual(30);
    }

    [TestCase]
    public void ALoadedMinecartCannotBeBroken()
    {
        AssertThat(_town.Town.ExplainProtection(Home) == null).IsTrue();
        GiveToMine("iron_ore", 30);
        TickFor(seconds: 0.5);
        AssertThat(_town.Town.ExplainProtection(Home)).IsEqual("Wait until the minecart has unloaded");
    }

    [TestCase]
    public void ASaveKeepsTheLoad()
    {
        GiveToMine("iron_ore", 30);
        TickFor(seconds: 0.5);
        MinecartsState saved = TestSave.Reload(_town.Town.Minecarts.GetState());
        Minecart.Load.Remove(TestContent.Items.Get("iron_ore"), 30);
        _town.Town.Minecarts.Restore(saved);
        AssertThat(Minecart.Load.CountOf(TestContent.Items.Get("iron_ore"))).IsEqual(30);
    }

    private Minecart Minecart => _town.Town.Minecarts.Find(Home)!;

    private void GiveToMine(string itemId, int count) => _town.Town.Chests.Find(MineChest)!.Add(TestContent.Items.Get(itemId), count);

    private void TickFor(double seconds)
    {
        for (int tick = 0; tick < seconds * 60.0; tick++)
        {
            _town.Town.Minecarts.Tick(1.0 / 60.0);
        }
    }
}
