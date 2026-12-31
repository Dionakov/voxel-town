using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class RoofShapeTest
{
    private static readonly Vector2I[] Sides = [Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down];

    [TestCase]
    public void ItRisesFromAllSides() => AssertThat(Draw(MakeArea(5, 4), RoofStyle.AllSides)).ContainsExactly("00000", "01110", "01110", "00000");

    [TestCase]
    public void ATentRisesFromTwoSides()
    {
        AssertThat(Draw(MakeArea(5, 4), RoofStyle.TentAlongX)).ContainsExactly("00000", "11111", "11111", "00000");
        AssertThat(Draw(MakeArea(5, 4), RoofStyle.TentAlongZ)).ContainsExactly("01210", "01210", "01210", "01210");
    }

    [TestCase]
    public void AnLShapeHasAnInnerCorner()
    {
        HashSet<Vector2I> area = MakeArea(6, 6);
        area.RemoveWhere(column => column.X >= 3 && column.Y >= 3);
        AssertThat(Draw(area, RoofStyle.AllSides)).ContainsExactly("000000", "011110", "010000", "010   ", "010   ", "000   ");
    }

    [TestCase]
    public void TheTopIsFlatWithFewerLevels() =>
        AssertThat(Draw(MakeArea(7, 5), RoofStyle.AllSides, levels: 2)).ContainsExactly("0000000", "0111110", "0111110", "0111110", "0000000");

    [TestCase(RoofStyle.AllSides)]
    [TestCase(RoofStyle.TentAlongX)]
    [TestCase(RoofStyle.TentAlongZ)]
    public void ItHasNoHoles(RoofStyle style)
    {
        HashSet<Vector2I> area = MakeArea(9, 8);
        area.RemoveWhere(column => column.X >= 5 && column.Y >= 4);
        RoofShape roof = new(area, style);
        HashSet<Vector3I> blocks = [.. roof.ListBlocks(roof.MaxLevels).Select(block => block.Cell)];
        // The air under each top block must not touch the air outside.
        foreach (Vector2I column in area)
        {
            int top = blocks.Where(block => block.X == column.X && block.Z == column.Y).Max(block => block.Y);
            foreach (Vector3I air in Enumerable.Range(0, top).Select(level => new Vector3I(column.X, level, column.Y)).Where(cell => !blocks.Contains(cell)))
            {
                AssertThat(Sides.All(side => IsUnderRoof(air + new Vector3I(side.X, 0, side.Y)))).OverrideFailureMessage($"{air} is open").IsTrue();
            }
        }

        bool IsUnderRoof(Vector3I cell) => blocks.Any(block => block.X == cell.X && block.Z == cell.Z && block.Y >= cell.Y);
    }

    [TestCase]
    public void TheEndOfATentIsClosedBehindALowerRoof()
    {
        HashSet<Vector2I> area = MakeArea(5, 4);
        area.ExceptWith([new Vector2I(3, 3), new Vector2I(4, 3)]);
        RoofShape roof = new(area, RoofStyle.TentAlongZ);
        AssertThat(Draw(area, RoofStyle.TentAlongZ)).ContainsExactly("01210", "01210", "01210", "010  ");
        AssertThat(roof.ListBlocks(roof.MaxLevels).Contains((new Vector3I(2, 1, 2), null))).IsTrue();
        AssertThat(roof.ListBlocks(roof.MaxLevels).Contains((new Vector3I(2, 1, 1), null))).IsFalse();
    }

    private static HashSet<Vector2I> MakeArea(int width, int depth) =>
        [.. from x in Enumerable.Range(0, width) from y in Enumerable.Range(0, depth) select new Vector2I(x, y)];

    /// <summary>The level of the top block of each column, one text for each row.</summary>
    private static string[] Draw(HashSet<Vector2I> area, RoofStyle style, int? levels = null)
    {
        RoofShape roof = new(area, style);
        Dictionary<Vector2I, int> tops = roof.ListBlocks(levels ?? roof.MaxLevels)
            .GroupBy(block => new Vector2I(block.Cell.X, block.Cell.Z), block => block.Cell.Y)
            .ToDictionary(column => column.Key, column => column.Max());
        return Enumerable.Range(0, area.Max(column => column.Y) + 1)
            .Select(y => string.Concat(Enumerable.Range(0, area.Max(column => column.X) + 1).Select(x => tops.TryGetValue(new Vector2I(x, y), out int top) ? top.ToString() : " ")))
            .ToArray();
    }
}
