using System.Collections.Generic;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class WorkshopsTest
{
    private static readonly Vector3I Millstone = new(-12, 1, 6);

    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Blocks.BuildHome(Millstone);
        _town.Blocks.Set(Millstone, "millstone");
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void SaysWhatIsMissing()
    {
        AssertThat(Describe()).ContainsExactly("Nobody has the job of miller");
        _town.AddWorker("Miller");
        _town.TickFor(seconds: 1.0);
        AssertThat(Describe()).ContainsExactly("Ada: No wheat in the chests");
    }

    [TestCase]
    public void SaysWhoIsThere()
    {
        _town.Give("wheat", 10);
        _town.AddWorker("Miller");
        _town.TickFor(seconds: 1.0);
        AssertThat(Describe()).ContainsExactly("Ada: Making flour");
    }

    [TestCase]
    public void OnlyWhatStopsTheWorkIsAProblem()
    {
        AssertThat(Inspect().Activity).IsEqual(WorkshopActivity.Empty);
        _town.AddWorker("Miller");
        _town.TickFor(seconds: 1.0);
        AssertThat(Inspect().Activity).IsEqual(WorkshopActivity.Waiting);
        AssertThat(Inspect().Problem).IsEqual("No wheat in the chests");
        _town.Give("flour", 200);
        _town.TickFor(seconds: 3.0);
        AssertThat(Inspect().Activity).IsEqual(WorkshopActivity.Quiet);
        AssertThat(Inspect().Problem).IsNull();
        _town.Town.Chests.Take(TestContent.Items.Get("flour"), 200);
        _town.Give("wheat", 10);
        _town.TickFor(seconds: 3.0);
        AssertThat(Inspect().Activity).IsEqual(WorkshopActivity.Working);
    }

    [TestCase]
    public void AChestOutOfReachDoesNotStopTheWorkshop()
    {
        AddChest(new Vector3I(-9, 6, 6), "wheat", 10);
        _town.AddWorker("Miller");
        _town.TickFor(seconds: 10.0);
        AssertThat(Describe()).ContainsExactly("Ada: No wheat in the chests");
        _town.Give("wheat", 10);
        _town.TickFor(seconds: 140.0);
        AssertThat(_town.CountStock("flour")).IsGreater(0);
    }

    [TestCase]
    public void TheIngredientsCanBeInSeveralChests()
    {
        _town.Blocks.Set(Millstone, "furnace");
        _town.Blocks.Set(Millstone + 2 * Vector3I.Back, "anvil");
        AddChest(new Vector3I(6, 1, 6), "iron_ore", 1);
        AddChest(new Vector3I(6, 1, -6), "iron_ore", 1);
        AddChest(new Vector3I(-6, 1, -6), "coal", 1);
        _town.AddWorker("Smith");
        _town.TickFor(seconds: 60.0);
        AssertThat(_town.Town.Production.CountMade("iron")).IsEqual(1);
    }

    [TestCase]
    public void NobodyWorksAtABed()
    {
        AssertThat(_town.Town.Workshops.Inspect(Millstone, "bed") == null).IsTrue();
    }

    private void AddChest(Vector3I cell, string itemId, int count)
    {
        _town.Blocks.Set(cell, Chests.BlockKey);
        _town.Town.Chests.Find(cell)!.Add(TestContent.Items.Get(itemId), count);
    }

    private IReadOnlyList<string> Describe() => Inspect().Lines;

    private WorkshopState Inspect() => _town.Town.Workshops.Inspect(Millstone, "millstone")!;
}
