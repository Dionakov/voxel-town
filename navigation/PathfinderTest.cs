using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class PathfinderTest
{
    [TestCase]
    public void AFreeWayIsStraight()
    {
        IReadOnlyList<Vector3I> path = FindPath(FlatGround(), new Vector3I(0, 1, 2), new Vector3I(3, 1, 2));
        AssertThat(path.SequenceEqual([new Vector3I(1, 1, 2), new Vector3I(2, 1, 2), new Vector3I(3, 1, 2)])).IsTrue();
    }

    [TestCase]
    public void AWallIsWalkedAround()
    {
        SketchedBlocks blocks = FlatGround();
        BuildWall(blocks, x: 3, fromZ: 0, toZ: 3);
        Vector3I start = new(0, 1, 0);
        Vector3I goal = new(6, 1, 0);
        IReadOnlyList<Vector3I> path = FindPath(blocks, start, goal);
        AssertThat(path[^1]).IsEqual(goal);
        AssertThat(path.Any(cell => cell == new Vector3I(3, 1, 4))).IsTrue();
        AssertThat(path.Prepend(start).Zip(path).All(step => blocks.Grid.CanStep(step.First, step.Second))).IsTrue();
    }

    [TestCase]
    public void AClosedRoomHasNoWayIn()
    {
        SketchedBlocks blocks = FlatGround();
        BuildWall(blocks, x: 3, fromZ: 0, toZ: 4);
        AssertThat(new Pathfinder(blocks.Grid).FindPath(new Vector3I(0, 1, 0), new Vector3I(6, 1, 0)) == null).IsTrue();
    }

    [TestCase]
    public void AWayTooLongIsGivenUp()
    {
        WalkGrid grid = new(cell => cell.Y == 0 || cell == new Vector3I(1000, 2, 0), _ => false, _ => 1.0);
        AssertThat(new Pathfinder(grid).FindPath(new Vector3I(0, 1, 0), new Vector3I(1000, 3, 0)) == null).IsTrue();
    }

    [TestCase]
    public void AFarGoalIsWorthALongerSearch()
    {
        WalkGrid grid = new(cell => cell.Y == 0 || (cell.X == 50 && cell.Y < 4 && Mathf.Abs(cell.Z) < 40), _ => false, _ => 1.0);
        Vector3I goal = new(100, 1, 0);
        AssertThat(new Pathfinder(grid).FindPath(new Vector3I(0, 1, 0), goal, maxExplored: 4000) == null).IsTrue();
        AssertThat(new Pathfinder(grid).FindPath(new Vector3I(0, 1, 0), goal)![^1]).IsEqual(goal);
    }

    [TestCase]
    public void WaterIsAvoidedWhenTheWayAroundIsShort()
    {
        AssertThat(CrossesPond(waterDepth: 2)).IsFalse();
        AssertThat(CrossesPond(waterDepth: 5)).AppendFailureMessage("no way around").IsTrue();
    }

    private static bool CrossesPond(int waterDepth)
    {
        SketchedBlocks blocks = FlatGround();
        for (int z = 0; z < waterDepth; z++)
        {
            blocks.Set(new Vector3I(3, 0, z), '~');
            blocks.Set(new Vector3I(3, -1, z), '#');
        }
        return FindPath(blocks, new Vector3I(2, 1, 1), new Vector3I(4, 1, 1)).Any(blocks.Grid.IsWater);
    }

    [TestCase]
    public void PeopleWalkAroundAChestButClimbOverARowOfThem()
    {
        AssertThat(ClimbsOverChests(count: 2)).IsFalse();
        AssertThat(ClimbsOverChests(count: 5)).AppendFailureMessage("no way around").IsTrue();
    }

    private static bool ClimbsOverChests(int count)
    {
        SketchedBlocks blocks = FlatGround();
        for (int z = 0; z < count; z++)
        {
            blocks.Set(new Vector3I(3, 1, z), 'c');
        }
        return FindPath(blocks, new Vector3I(2, 1, 0), new Vector3I(4, 1, 0)).Any(blocks.Grid.IsOnFurniture);
    }

    [TestCase]
    public void ASearchInSmallPartsFindsTheSameWay()
    {
        WalkGrid grid = FlatGround().Grid;
        (Vector3I start, Vector3I goal) = (new Vector3I(0, 1, 2), new Vector3I(3, 1, 2));
        PathSearch search = new Pathfinder(grid).StartSearch(start, goal);
        int parts = 0;
        while (!search.IsOver)
        {
            AssertThat(search.Path == null).IsTrue();
            AssertThat(search.Continue(maxCells: 1)).IsLessEqual(1);
            parts += 1;
        }
        AssertThat(parts).IsGreater(1);
        AssertThat(search.Path!).ContainsExactly(new Pathfinder(grid).FindPath(start, goal)!);
    }

    [TestCase]
    public void ARoadIsWorthAShortDetour()
    {
        SketchedBlocks blocks = new(12, new string(' ', 30), new string('#', 30));
        for (int x = 0; x < 30; x++)
        {
            blocks.Set(new Vector3I(x, 0, 3), '=');
        }
        AssertThat(FindPath(blocks, new Vector3I(0, 1, 0), new Vector3I(29, 1, 0)).Count(cell => cell.Z == 3)).IsGreater(20);
        AssertThat(FindPath(blocks, new Vector3I(0, 1, 11), new Vector3I(8, 1, 11)).Any(cell => cell.Z == 3)).IsFalse();
    }

    private static IReadOnlyList<Vector3I> FindPath(SketchedBlocks blocks, Vector3I start, Vector3I goal) =>
        new Pathfinder(blocks.Grid).FindPath(start, goal)!;

    /// <summary>7 blocks along x and 5 along z. Feet are at y = 1.</summary>
    private static SketchedBlocks FlatGround() => new(5, "       ", "#######");

    private static void BuildWall(SketchedBlocks blocks, int x, int fromZ, int toZ)
    {
        for (int z = fromZ; z <= toZ; z++)
        {
            blocks.Set(new Vector3I(x, 1, z), '#');
            blocks.Set(new Vector3I(x, 2, z), '#');
        }
    }
}
