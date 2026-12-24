using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class FacingTest
{
    private readonly Dictionary<Vector3I, BlockId> _neighbors = [];

    [BeforeTest]
    public void BeforeTest() => _neighbors.Clear();

    [TestCase]
    public void ACupboardStandsWithItsBackToTheWall()
    {
        foreach (Vector3I wall in FacingRules.Fronts)
        {
            _neighbors.Clear();
            Put(wall, "planks");
            AssertThat(FindFront(Facing.AwayFromWall)).IsEqual(-wall);
            AssertThat(FindFront(Facing.ToWall)).IsEqual(wall);
        }
    }

    [TestCase]
    public void AChestInANicheOpensToTheRoom()
    {
        Put(Vector3I.Right, "planks");
        Put(Vector3I.Left, "planks");
        Put(Vector3I.Forward, "planks");
        AssertThat(FindFront(Facing.AwayFromWall)).IsEqual(Vector3I.Back);
    }

    [TestCase]
    public void AChairLooksAtTheTableRatherThanAwayFromTheWall()
    {
        Put(Vector3I.Back, "planks");
        AssertThat(FindFront(Facing.ToTable)).IsEqual(Vector3I.Forward);
        Put(Vector3I.Left, "table");
        AssertThat(FindFront(Facing.ToTable)).IsEqual(Vector3I.Left);
    }

    [TestCase]
    public void AWindowLooksThroughItsWall()
    {
        Put(Vector3I.Forward, "planks");
        Put(Vector3I.Back, "planks");
        AssertThat(FindFront(Facing.AcrossWall).X).IsNotEqual(0);
        _neighbors.Clear();
        Put(Vector3I.Left, "planks");
        Put(Vector3I.Right, "shuttered_window");
        AssertThat(FindFront(Facing.AcrossWall).Z).IsNotEqual(0);
    }

    [TestCase]
    public void StepsLeadUpToTheBlockThatOneCanClimbOnto()
    {
        Put(Vector3I.Forward, "planks");
        Put(Vector3I.Forward + Vector3I.Up, "planks");
        Put(Vector3I.Right, "planks");
        AssertThat(FindFront(Facing.Uphill)).IsEqual(Vector3I.Right);
    }

    [TestCase]
    public void StepsFollowTheFlightTheyBelongTo()
    {
        Put(Vector3I.Right, "planks");
        Put(Vector3I.Back + Vector3I.Up, "wooden_steps");
        AssertThat(FindFront(Facing.Uphill)).IsEqual(Vector3I.Back);
        _neighbors.Clear();
        Put(Vector3I.Right + Vector3I.Down, "roof_tiles");
        AssertThat(FindFront(Facing.Uphill)).AppendFailureMessage("the ridge of a roof").IsEqual(Vector3I.Left);
    }

    [TestCase]
    public void WithoutAWallNothingTurns()
    {
        Put(Vector3I.Right, "table");
        AssertThat(FindFront(Facing.AwayFromWall)).IsEqual(Vector3I.Forward);
        Put(Vector3I.Right, "planks");
        AssertThat(FindFront(Facing.Always)).IsEqual(Vector3I.Forward);
    }

    [TestCase]
    public void AModelTurnsLikeItsFront()
    {
        BlockType chair = BlockRegistry.GetByKey("chair");
        for (int turns = 0; turns < FacingRules.Fronts.Length; turns++)
        {
            Vector3 highest = BlockRegistry.GetModel(chair.Id, turns).Where(vertex => vertex.Position.Y > 0.9f).Aggregate(Vector3.Zero, (sum, vertex) => sum + vertex.Position - 0.5f * Vector3.One);
            AssertThat(highest.Dot(FacingRules.Fronts[turns])).AppendFailureMessage("the back of a chair is behind it").IsLess(0.0f);
        }
    }

    private void Put(Vector3I side, string key) => _neighbors[side] = BlockRegistry.GetByKey(key).Id;

    private Vector3I FindFront(Facing facing) => FacingRules.Fronts[FacingRules.FindTurns(facing, side => _neighbors.GetValueOrDefault(side, BlockId.Air))];
}
