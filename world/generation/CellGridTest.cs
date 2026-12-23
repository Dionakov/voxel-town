using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public partial class CellGridTest
{
    private static readonly CellGrid Grid = new(48);

    [TestCase]
    public void CellsOfNegativeColumnsAreNegative()
    {
        AssertThat(Grid.GetCell(new Vector2I(0, 47)) == new Vector2I(0, 0)).IsTrue();
        AssertThat(Grid.GetCell(new Vector2I(-1, 48)) == new Vector2I(-1, 1)).IsTrue();
        AssertThat(Grid.GetCell(new Vector2I(-48, -49)) == new Vector2I(-1, -2)).IsTrue();
    }

    [TestCase]
    public void ARectangleIncludesTheCellsOfBothCorners()
    {
        Vector2I[] cells = Grid.GetCells(new Vector2I(-1, 0), new Vector2I(48, 10)).ToArray();
        AssertThat(cells.SequenceEqual([new Vector2I(-1, 0), new Vector2I(0, 0), new Vector2I(1, 0)])).IsTrue();
    }
}
