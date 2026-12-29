using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds which blocks a column of scaffolding takes.</summary>
public static class Scaffolding
{
    private const int MaxHeight = 32;
    /// <summary>
    /// The player counts as this far from the column or farther, in blocks. Closer, a small movement of the mouse would change
    /// the height by many blocks.
    /// </summary>
    private const float MinDistance = 1.5f;

    /// <summary>The height, in blocks, of a column that reaches up to where the player looks. At least 1.</summary>
    /// <param name="foot">The lowest cell of the column.</param>
    public static int ChooseHeight(Vector3 eyes, Vector3 look, Vector3I foot)
    {
        Vector3 toColumn = foot + new Vector3(0.5f, 0.0f, 0.5f) - eyes;
        float distance = Mathf.Max(GetLength(toColumn), MinDistance);
        float slope = look.Y / Mathf.Max(GetLength(look), 0.01f);
        return Mathf.Clamp(Mathf.FloorToInt(eyes.Y + slope * distance) - foot.Y + 1, 1, MaxHeight);

        static float GetLength(Vector3 vector) => new Vector2(vector.X, vector.Z).Length();
    }

    /// <summary>The cells of a new column. It ends below the first block in the way.</summary>
    public static IReadOnlyList<Vector3I> ListFree(IBlockSpace blocks, Vector3I foot, int height) =>
        Enumerable.Range(0, height).Select(level => foot + level * Vector3I.Up).TakeWhile(cell => IsFree(blocks, cell)).ToList();

    /// <summary>The cells of the column that this block of scaffolding belongs to.</summary>
    public static IReadOnlyList<Vector3I> FindColumn(IBlockSpace blocks, Vector3I position)
    {
        return [.. Follow(position, Vector3I.Up), .. Follow(position + Vector3I.Down, Vector3I.Down)];

        IEnumerable<Vector3I> Follow(Vector3I start, Vector3I direction)
        {
            for (Vector3I cell = start; BlockRegistry.GetType(blocks.GetBlock(cell)).IsClimbable; cell += direction)
            {
                yield return cell;
            }
        }
    }

    private static bool IsFree(IBlockSpace blocks, Vector3I cell) =>
        blocks.IsLoaded(cell) && BlockRegistry.GetType(blocks.GetBlock(cell)) is { Shape: not BlockShape.Liquid } type && (type.Id == BlockId.Air || type.IsReplaceable);
}
