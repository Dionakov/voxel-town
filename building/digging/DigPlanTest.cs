using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DigPlanTest
{
    private TestTown _town = null!;
    private DigPlan _plan = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _plan = new DigPlan(_town.Blocks, _town.Town.Sites);
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void TheFirstCornerDecidesTheHeight()
    {
        Vector3I first = new(5, 3, 5);
        Vector3I second = new(2, 7, 9);
        AssertThat(DigPlan.MakeBox(first, second, height: 0) == new BlockBox(new Vector3I(2, 3, 5), new Vector3I(5, 3, 9))).IsTrue();
        AssertThat(DigPlan.MakeBox(first, second, height: 2) == new BlockBox(new Vector3I(2, 4, 5), new Vector3I(5, 5, 9))).IsTrue();
        AssertThat(DigPlan.MakeBox(first, second, height: -2) == new BlockBox(new Vector3I(2, 1, 5), new Vector3I(5, 3, 9))).IsTrue();
        AssertThat(DigPlan.MakeBox(first, first + 100 * Vector3I.Right, height: 0).Size.X).IsEqual(DigPlan.MaxLength);
    }

    [TestCase]
    public void WhatPeopleBuiltAndTheShoreStay()
    {
        _town.Blocks.Set(new Vector3I(6, 1, 5), "planks");
        _town.Blocks.Set(new Vector3I(8, 0, 5), "water");
        ConstructionSite site = _plan.Plan(new BlockBox(new Vector3I(5, 0, 5), new Vector3I(9, 1, 5)))!;
        AssertThat(site.Cells.Select(entry => entry.Key).ToArray()).ContainsExactly(new Vector3I(5, 0, 5), new Vector3I(6, 0, 5));
        AssertThat(_plan.Plan(new BlockBox(new Vector3I(5, 5, 5), new Vector3I(9, 6, 5))) == null).IsTrue();
    }

    [TestCase]
    public void BuildersFlattenAHillAndKeepSomeOfIt()
    {
        BlockBox hill = new(new Vector3I(6, 1, 6), new Vector3I(12, 3, 12));
        _town.Blocks.FillNaturally(hill.First, hill.Last, "dirt");
        _town.Town.Sites.Add(_plan.Plan(hill)!);
        _town.AddWorker(Jobs.Builder);
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(() => _town.Town.Sites.All.Count == 0, maxSeconds: 900.0);
        AssertThat(_town.Town.Sites.All.Count).IsEqual(0);
        AssertThat(hill.Cells.All(cell => _town.Blocks.GetKey(cell) == "air")).IsTrue();
        _town.TickFor(seconds: 30.0);
        AssertThat(_town.CountStock("dirt")).IsBetween(StockGoals.MaxByproducts, StockGoals.MaxByproducts + 20);
    }

    [TestCase]
    public void BuildersCanWalkOutOfAPit()
    {
        _town.Blocks.FillNaturally(new Vector3I(-25, -6, -25), new Vector3I(25, -1, 25), "dirt");
        BlockBox pit = new(new Vector3I(6, -3, 6), new Vector3I(13, 0, 13));
        ConstructionSite site = _plan.Plan(pit)!;
        AssertThat(site.Design.Blocks.Count).AppendFailureMessage("steps of 3, 2 and 1 blocks stay").IsEqual(pit.Cells.Count() - 6);
        _town.Town.Sites.Add(site);
        Villager builder = _town.AddWorker(Jobs.Builder);
        _town.TickUntil(() => _town.Town.Sites.All.Count == 0, maxSeconds: 1800.0);
        AssertThat(_town.Town.Sites.All.Count).IsEqual(0);
        _town.TickFor(seconds: 30.0);
        AssertThat(builder.Worker.Load.IsEmpty).AppendFailureMessage("back at the chest").IsTrue();
    }
}
