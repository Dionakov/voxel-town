using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DesignRowsTest
{
    private static readonly Vector3I Size = new(5, 5, 4);

    private BlockSketch _blocks = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _blocks.FillNaturally(new Vector3I(-40, 0, -40), new Vector3I(40, 0, 40), "grass");
    }

    [TestCase]
    public void OnePlaceIsOneCopy()
    {
        AssertThat(List(new Vector3I(3, 0, 2))).ContainsExactly(Vector3I.Zero);
    }

    [TestCase]
    public void CopiesFillTheAreaWithStreetsBetweenThem()
    {
        AssertThat(List(new Vector3I(-15, 0, 7))).ContainsExactly(
            Vector3I.Zero, new Vector3I(-7, 0, 0), new Vector3I(-14, 0, 0),
            new Vector3I(0, 0, 6), new Vector3I(-7, 0, 6), new Vector3I(-14, 0, 6));
    }

    [TestCase]
    public void EachCopyStandsOnItsOwnGround()
    {
        _blocks.Fill(new Vector3I(5, 1, 0), new Vector3I(8, 2, 0), "dirt");
        _blocks.Fill(new Vector3I(12, 1, 0), new Vector3I(16, 20, 0), "stone");
        AssertThat(List(new Vector3I(21, 0, 0))).ContainsExactly(Vector3I.Zero, new Vector3I(7, 2, 0), new Vector3I(21, 0, 0));
    }

    [TestCase]
    public void AHugeAreaIsCutShort()
    {
        AssertThat(List(new Vector3I(40, 0, 40)).Count).IsLessEqual(DesignRows.MaxCopies);
        AssertThat(List(new Vector3I(40, 0, 40)).Max(cell => cell.X)).IsEqual(35);
    }

    private IReadOnlyList<Vector3I> List(Vector3I last) => DesignRows.ListGrounds(_blocks, Vector3I.Zero, last, Size);
}
