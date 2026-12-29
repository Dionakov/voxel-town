using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Builds a DebugRoom that looks like a workshop: timber walls on stone, windows and a tiled roof.</summary>
public static class DebugWorkshop
{
    private const int Last = DebugRoom.Side - 1;
    private const int Middle = Last / 2;

    /// <inheritdoc cref="DebugRoom.Build"/>
    public static void Build(IBlockSpace blocks, Vector3I origin, IReadOnlyList<string> content, bool isTurned = false)
    {
        DebugRoom.Build(blocks, origin, content, isTurned);
        foreach (Vector3I wall in ListWalls().Where(wall => BlockRegistry.GetType(blocks.GetBlock(origin + wall)).Key == "planks"))
        {
            Set(wall, wall.Y == 1 ? "stone_bricks" : "timber_wall");
        }
        Set(new Vector3I(0, 2, Middle), "shuttered_window", Vector3I.Right);
        Set(new Vector3I(Last, 2, Middle), "shuttered_window", Vector3I.Left);
        BuildRoof((cell, key) => Set(cell, key));
        int street = isTurned ? DebugRoom.Side : -1;
        Set(new Vector3I(1, 1, street), "flower_box", isTurned ? Vector3I.Forward : Vector3I.Back);
        Set(new Vector3I(Last - 1, 1, street), "barrel");

        void Set(Vector3I cell, string key, Vector3 look = default) => DebugRoom.Set(blocks, origin + cell, key, look);
    }

    private static IEnumerable<Vector3I> ListWalls() =>
        new BlockBox(new Vector3I(0, 1, 0), new Vector3I(Last, Last - 1, Last)).Cells
            .Where(cell => cell.X is 0 or Last || cell.Z is 0 or Last);

    /// <summary>
    /// Builds a roof on top of the flat ceiling. It starts one block outside the walls and goes up to the ridge.
    /// </summary>
    private static void BuildRoof(Action<Vector3I, string> set)
    {
        for (int row = 0; row <= Middle + 1; row++)
        {
            int height = Last + row;
            for (int x = 0; x <= Last; x++)
            {
                set(new Vector3I(x, height, row - 1), "roof_tiles");
                set(new Vector3I(x, height, DebugRoom.Side - row), "roof_tiles");
            }
            for (int z = row; row > 0 && z < DebugRoom.Side - row; z++)
            {
                set(new Vector3I(0, height, z), "braced_timber_wall");
                set(new Vector3I(Last, height, z), "braced_timber_wall");
            }
        }
    }
}
