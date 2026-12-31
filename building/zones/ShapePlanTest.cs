using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ShapePlanTest
{
    private static readonly Vector3I Corner = new(6, 0, 6);
    private static readonly Vector3I Opposite = new(10, 0, 9);

    private TestTown _town = null!;
    private string? _material;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _material = "planks";
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void WallsLeaveTheInsideEmpty()
    {
        ConstructionSite site = Plan(ShapeKind.Walls)!;
        AssertThat(site.Design.Size).IsEqual(new Vector3I(5, 3, 4));
        AssertThat(site.Design.Blocks.Count).IsEqual(3 * 14);
        AssertThat(site.Find(new Vector3I(7, 1, 7)) == null).IsTrue();
        AssertThat(site.Origin.Y).IsEqual(1);
    }

    [TestCase]
    public void AFloorReplacesTheGroundOrLiesHigher()
    {
        AssertThat(Plan(ShapeKind.Floor)!.Origin.Y).IsEqual(0);
        AssertThat(Plan(ShapeKind.Floor)!.Design.Blocks.Count).IsEqual(20);
        AssertThat(Plan(ShapeKind.Floor, height: 4)!.Origin.Y).IsEqual(4);
    }

    [TestCase]
    public void WhatPeopleBuiltStays()
    {
        _town.Blocks.Set(new Vector3I(8, 1, 6), "door");
        ConstructionSite site = Plan(ShapeKind.Walls)!;
        AssertThat(site.Find(new Vector3I(8, 1, 6)) == null).IsTrue();
        AssertThat(site.Find(new Vector3I(9, 1, 6)) == null).IsFalse();
    }

    [TestCase]
    public void TheSlopesOfARoofRiseTowardTheMiddle()
    {
        _material = "roof_tiles";
        ConstructionSite site = Plan(ShapeKind.Roof)!;
        AssertThat(site.Design.Size).IsEqual(new Vector3I(5, 2, 4));
        AssertThat(FacingRules.Fronts[site.Find(new Vector3I(8, 4, 6))!.Turns]).IsEqual(Vector3I.Back);
        AssertThat(FacingRules.Fronts[site.Find(new Vector3I(8, 4, 9))!.Turns]).IsEqual(Vector3I.Forward);
        AssertThat(FacingRules.Fronts[site.Find(new Vector3I(6, 4, 7))!.Turns]).IsEqual(Vector3I.Right);
    }

    [TestCase]
    public void PlanksCloseTheEndsOfATentOfRoofTiles()
    {
        _material = "roof_tiles";
        ConstructionSite site = Plan(ShapeKind.Roof, turns: 2)!;
        AssertThat(site.Design.Size).IsEqual(new Vector3I(5, 3, 4));
        AssertThat(site.Find(new Vector3I(8, 4, 6))!.Key).IsEqual(new StringName("planks"));
        AssertThat(site.Find(new Vector3I(8, 6, 6))!.Key).IsEqual(new StringName("roof_tiles"));
        AssertThat(site.Find(new Vector3I(6, 4, 6))!.Key).IsEqual(new StringName("roof_tiles"));
    }

    [TestCase]
    public void ARoofLiesOnTheWallsAndFollowsThem()
    {
        // An L: the corner at the highest x and z is outside.
        foreach (Vector3I cell in new BlockBox(Corner + Vector3I.Up, Opposite + 5 * Vector3I.Up).Cells)
        {
            bool isInside = cell.X < 9 || cell.Z < 8;
            bool isEdge = cell.X is 6 or 10 || cell.Z is 6 or 9 || (cell.X >= 8 && cell.Z >= 7);
            if (isInside && isEdge)
            {
                _town.Blocks.Set(cell, "planks");
            }
        }
        ConstructionSite site = Plan(ShapeKind.Roof)!;
        AssertThat(site.Origin.Y).IsEqual(6);
        AssertThat(site.Find(new Vector3I(10, 6, 9)) == null).IsTrue();
        AssertThat(site.Find(new Vector3I(8, 6, 9)) == null).IsFalse();
    }

    [TestCase]
    public void LoweringARoofMakesItFlatter()
    {
        ConstructionSite site = Plan(ShapeKind.Roof, height: -1)!;
        AssertThat(site.Design.Size).IsEqual(new Vector3I(5, 1, 4));
        AssertThat(site.Design.Blocks.Count).IsEqual(20);
    }

    [TestCase("bed")]
    [TestCase("dirt")]
    [TestCase("door")]
    [TestCase("rug")]
    [TestCase(null)]
    public void OnlyABlockThatMakesAWallWillDo(string? material)
    {
        _material = material;
        AssertThat(MakePlan(ShapeKind.Walls).Problem).IsNotNull();
        AssertThat(Plan(ShapeKind.Walls) == null).IsTrue();
    }

    [TestCase]
    public void BuildersRaiseARoomAroundADoor()
    {
        Vector3I door = new(8, 1, 6);
        Vector3I oven = new(7, 1, 7);
        _town.Blocks.Set(door, "door");
        _town.Blocks.Set(door + Vector3I.Up, "door_top");
        _town.Blocks.Set(oven, "oven");
        foreach (ShapeKind kind in new[] { ShapeKind.Floor, ShapeKind.Walls, ShapeKind.Roof })
        {
            _town.Town.Sites.Add(Plan(kind)!);
        }
        _town.Give("planks", 100);
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(() => _town.Town.Sites.All.Count == 0, maxSeconds: 900.0);
        AssertThat(_town.Town.Sites.All.Count).IsEqual(0);
        AssertThat(Room.Find(oven, _town.Blocks.GetBlock)).IsNotNull();
    }

    private ConstructionSite? Plan(ShapeKind kind, int? height = null, int turns = 0)
    {
        ShapePlan plan = MakePlan(kind);
        for (int i = 0; i < turns; i++)
        {
            plan.Turn();
        }
        return plan.Plan(plan.MakeBox(Corner, Opposite, height ?? plan.StartHeight));
    }

    private ShapePlan MakePlan(ShapeKind kind) =>
        new(kind, _town.Blocks, _town.Town.Sites, () => _material == null ? null : BlockRegistry.GetByKey(_material));
}
