using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SlopeRulesTest
{
    private const int Forward = 1;
    private const int Right = 2;
    private const int Back = 4;
    private const int Left = 8;

    private readonly Dictionary<Vector3I, BlockId> _blocks = [];

    [BeforeTest]
    public void BeforeTest() => _blocks.Clear();

    [TestCase]
    public void StepsFollowTheFlightTheyBelongTo()
    {
        Put(new Vector3I(1, 0, 0), "planks");
        Lay(new Vector3I(0, 0, 0), new Vector3I(0, 1, 1));
        AssertThat(FindAt(new Vector3I(0, 0, 0))).ContainsExactly(new Slope(Forward));
        AssertThat(FindAt(new Vector3I(0, 1, 1))).ContainsExactly(new Slope(Forward));
    }

    [TestCase]
    public void StepsOnTheirOwnRiseInTheirDirection()
    {
        Put(Vector3I.Forward, "planks");
        Lay(Vector3I.Zero, Vector3I.Right);
        AssertThat(SlopeRules.Find(uphill: 1, GetBlock)).ContainsExactly(new Slope(Left));
        AssertThat(SlopeRules.FindAmongOthers(GetBlock)).IsNull();
        Lay(Vector3I.Forward + Vector3I.Up);
        AssertThat(SlopeRules.Find(uphill: 1, GetBlock)).ContainsExactly(new Slope(Back));
    }

    [TestCase]
    public void ARoofWithFourSlopesHasCornersAndAPeak()
    {
        LayRing(side: 5, height: 0);
        LayRing(side: 3, height: 1);
        LayRing(side: 1, height: 2);
        AssertThat(FindAt(new Vector3I(-2, 0, -2))).ContainsExactly(new Slope(Forward | Left));
        AssertThat(FindAt(new Vector3I(2, 0, 2))).ContainsExactly(new Slope(Back | Right));
        AssertThat(FindAt(new Vector3I(1, 1, -1))).ContainsExactly(new Slope(Forward | Right));
        AssertThat(FindAt(new Vector3I(0, 0, 2))).ContainsExactly(new Slope(Back));
        AssertThat(FindAt(new Vector3I(0, 2, 0))).ContainsExactly(new Slope(Forward | Right | Back | Left));
    }

    [TestCase]
    public void ARidgeHasTwoLowSidesAndIsLowerWhereAnotherOneMeetsIt()
    {
        LayRoofWithWing();
        AssertThat(FindAt(new Vector3I(-3, 1, 0))).ContainsExactly(new Slope(Forward | Back));
        AssertThat(FindAt(new Vector3I(0, 1, 3))).ContainsExactly(new Slope(Right | Left));
        AssertThat(FindAt(new Vector3I(0, 1, 0))).ContainsExactly(new Slope(Forward, IsHalf: true));
    }

    [TestCase]
    public void SlopesMeetInAValley()
    {
        LayRoofWithWing();
        AssertThat(FindAt(new Vector3I(1, 0, 1))).ContainsExactlyInAnyOrder(new Slope(Back), new Slope(Right));
        AssertThat(FindAt(new Vector3I(-1, 0, 1))).ContainsExactlyInAnyOrder(new Slope(Back), new Slope(Left));
    }

    [TestCase]
    public void ACornerIsLowOnBothItsSides()
    {
        ModelVertex[] corner = BlockRegistry.GetSlope(BlockRegistry.GetByKey("stone_steps").Id, new Slope(Forward | Left));
        ModelVertex[] top = corner.Where(vertex => vertex.Position.Y == 1.0f).ToArray();
        AssertThat(top.Min(vertex => vertex.Position.X)).IsEqual(0.75f);
        AssertThat(top.Min(vertex => vertex.Position.Z)).IsEqual(0.75f);
        AssertThat(top.Max(vertex => vertex.Position.X)).IsEqual(1.0f);
    }

    /// <summary>Builds a roof along x with its ridge at height 1, and a second roof that joins it from +z.</summary>
    private void LayRoofWithWing()
    {
        for (int along = -4; along <= 4; along++)
        {
            Lay(new Vector3I(along, 1, 0), new Vector3I(along, 0, -1));
            if (along != 0)
            {
                Lay(new Vector3I(along, 0, 1));
            }
        }
        for (int along = 1; along <= 4; along++)
        {
            Lay(new Vector3I(0, 1, along), new Vector3I(-1, 0, along), new Vector3I(1, 0, along));
        }
    }

    private void LayRing(int side, int height)
    {
        int reach = side / 2;
        IEnumerable<Vector3I> square = new BlockBox(new Vector3I(-reach, height, -reach), new Vector3I(reach, height, reach)).Cells;
        Lay(square.Where(cell => Mathf.Max(Mathf.Abs(cell.X), Mathf.Abs(cell.Z)) == reach).ToArray());
    }

    private void Lay(params Vector3I[] cells)
    {
        foreach (Vector3I cell in cells)
        {
            Put(cell, "roof_tiles");
        }
    }

    private BlockId GetBlock(Vector3I cell) => _blocks.GetValueOrDefault(cell, BlockId.Air);

    private void Put(Vector3I cell, string key) => _blocks[cell] = BlockRegistry.GetByKey(key).Id;

    private IReadOnlyList<Slope> FindAt(Vector3I cell) => SlopeRules.Find(uphill: 0, offset => GetBlock(cell + offset));
}
