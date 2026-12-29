using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace VoxelTown;

/// <summary>
/// Writes a design as a list of block keys, then one index into that list for each cell of the box. Blocks that no
/// longer exist in the game are left out when it is read.
/// </summary>
public class DesignConverter : JsonConverter<BuildingDesign>
{
    /// <summary>The number for a cell that keeps the block it has.</summary>
    private const int NoBlock = -1;
    /// <summary>The largest side of a design, in blocks. A shared text could contain any size, and a huge one would fill the memory.</summary>
    private const int MaxSide = 256;

    public override BuildingDesign Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        Content saved = JsonSerializer.Deserialize<Content>(ref reader, options)!;
        (int width, int height, int depth) = saved.Size;
        bool fillsTheBox = saved.Size == saved.Size.Clamp(1, MaxSide) && saved.Blocks.Count == width * height * depth;
        bool usesThePalette = saved.Blocks.All(index => index == NoBlock || (index >= 0 && index < saved.Palette.Count));
        if (!fillsTheBox || !usesThePalette)
            throw new JsonException($"The blocks of the design '{saved.Name}' don't match its size or its palette.");
        // Null for a block that no longer exists in the game.
        List<BlockType?> palette = saved.Palette.Select(BlockRegistry.Find).ToList();
        Dictionary<Vector3I, BlockType> blocks = [];
        foreach ((Vector3I cell, int index) in GetCells(saved.Size).Zip(saved.Blocks))
        {
            if (index != NoBlock && palette[index] is BlockType type)
            {
                blocks[cell] = type;
            }
        }
        return new BuildingDesign(saved.Name, saved.SpecialBlock, saved.Size, saved.Depth, blocks) { Category = saved.Category };
    }

    public override void Write(Utf8JsonWriter writer, BuildingDesign design, JsonSerializerOptions options)
    {
        List<BlockType> palette = design.Blocks.Values.Distinct().ToList();
        List<int> blocks = GetCells(design.Size)
            .Select(cell => design.Blocks.TryGetValue(cell, out BlockType? type) ? palette.IndexOf(type) : NoBlock)
            .ToList();
        List<StringName> paletteKeys = palette.Select(type => new StringName(type.Key + type.TurnSuffix)).ToList();
        Content content = new(design.Name, design.Category, design.SpecialBlock, design.Size, design.Depth, paletteKeys, blocks);
        JsonSerializer.Serialize(writer, content, options);
    }

    private static List<Vector3I> GetCells(Vector3I size) => new BlockBox(Vector3I.Zero, size - Vector3I.One).Cells.ToList();

    private sealed record Content(
        string Name,
        string Category,
        StringName SpecialBlock,
        Vector3I Size,
        int Depth,
        IReadOnlyList<StringName> Palette,
        IReadOnlyList<int> Blocks);
}
