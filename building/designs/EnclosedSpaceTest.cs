using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class EnclosedSpaceTest
{
    [TestCase]
    public void FindsEveryClosedRoomButNotAPorch()
    {
        HashSet<Vector3I> walls = [.. BuildRoom(Vector3I.Zero), .. BuildRoom(new Vector3I(2, 0, 0))];
        Vector3I porchRoof = new(1, 2, -2);
        AssertThat(EnclosedSpace.Find([.. walls, porchRoof], walls.Contains)).ContainsExactlyInAnyOrder(new Vector3I(1, 1, 1), new Vector3I(3, 1, 1));
    }

    [TestCase]
    public void AHoleInTheWallOpensTheRoom()
    {
        HashSet<Vector3I> walls = [.. BuildRoom(Vector3I.Zero)];
        walls.Remove(new Vector3I(1, 1, 0));
        AssertThat(EnclosedSpace.Find(walls, walls.Contains)).IsEmpty();
    }

    /// <summary>One empty cell with walls around it.</summary>
    private static IEnumerable<Vector3I> BuildRoom(Vector3I corner) =>
        new BlockBox(corner, corner + 2 * Vector3I.One).Cells.Where(cell => cell != corner + Vector3I.One);
}
