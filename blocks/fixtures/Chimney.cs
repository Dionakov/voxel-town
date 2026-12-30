using Godot;

namespace VoxelTown;

/// <summary>
/// Finds where the smoke of a fire comes out. It goes straight up through floors and roofs, so that a building with a
/// fire doesn't need a real chimney. A column of blocks on the roof works as one.
/// </summary>
public static class Chimney
{
    /// <summary>The tallest building that the smoke goes through, in blocks.</summary>
    private const int MaxHeight = 24;

    /// <summary>The first cell above everything that stands over the fire.</summary>
    public static Vector3I FindTop(IBlockSpace blocks, Vector3I fire)
    {
        for (int height = MaxHeight; height > 0; height--)
        {
            Vector3I cell = fire + height * Vector3I.Up;
            if (blocks.GetBlock(cell) != BlockId.Air)
                return cell + Vector3I.Up;
        }
        return fire + Vector3I.Up;
    }
}
