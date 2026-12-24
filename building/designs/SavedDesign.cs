using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Converts a design to and from the format of the save file: a list of block keys, then one index into that
/// list for each cell of the box.
/// </summary>
public static class SavedDesign
{
    /// <summary>The number for a cell that keeps the block it has.</summary>
    private const int NoBlock = -1;

    public static Godot.Collections.Dictionary Export(BuildingDesign design)
    {
        List<BlockType> palette = design.Blocks.Values.Distinct().ToList();
        return new Godot.Collections.Dictionary
        {
            ["name"] = design.Name,
            ["special_block"] = design.SpecialBlock.ToString(),
            ["size"] = SavedCells.Export(design.Size),
            ["depth"] = design.Depth,
            ["palette"] = palette.Select(type => type.Key.ToString()).ToArray(),
            ["blocks"] = GetBox(design.Size).Cells
                .Select(cell => design.Blocks.TryGetValue(cell, out BlockType? type) ? palette.IndexOf(type) : NoBlock)
                .ToArray(),
        };
    }

    /// <summary>Null if the data can't be read. Blocks that no longer exist in the game are left out.</summary>
    public static BuildingDesign? Import(Variant saved)
    {
        if (saved.VariantType != Variant.Type.Dictionary)
            return null;
        Godot.Collections.Dictionary data = saved.AsGodotDictionary();
        if (SavedCells.Import(data.GetValueOrDefault("size")) is not Vector3I size)
            return null;
        List<BlockType?> palette = data.GetValueOrDefault("palette", new Godot.Collections.Array()).Select(key => BlockRegistry.Find(key.AsString())).ToList();
        IEnumerable<int> blocks = data.GetValueOrDefault("blocks", new Godot.Collections.Array()).Select(index => index.AsInt32());
        Dictionary<Vector3I, BlockType> blocksByCell = [];
        foreach ((Vector3I cell, int index) in GetBox(size).Cells.Zip(blocks))
        {
            if (index != NoBlock && palette.ElementAtOrDefault(index) is BlockType type)
            {
                blocksByCell[cell] = type;
            }
        }
        return new BuildingDesign(data.GetValueOrDefault("name", "Building"), data.GetValueOrDefault("special_block", ""), size, data.GetValueOrDefault("depth", 0), blocksByCell);
    }

    private static BlockBox GetBox(Vector3I size) => new(Vector3I.Zero, size - Vector3I.One);
}
