using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using Godot;

namespace VoxelTown;

/// <summary>
/// Turns a design into one line of text that players can share, and back. It is the same JSON as in a save,
/// compressed so that it fits in a chat message.
/// </summary>
public static class DesignText
{
    private const string Start = "VoxelTownDesign:";
    /// <summary>In bytes. A design of 60 x 60 x 40 blocks fits. A small text could otherwise unpack into gigabytes.</summary>
    private const int MaxJsonSize = 4_000_000;

    public static string Write(BuildingDesign design)
    {
        using MemoryStream packed = new();
        using (GZipStream zip = new(packed, CompressionLevel.SmallestSize))
        {
            zip.Write(Encoding.UTF8.GetBytes(SaveJson.Write(design)));
        }
        return Start + Convert.ToBase64String(packed.ToArray());
    }

    /// <summary>Null if the text isn't a design that villagers can build. It may come from anybody, so everything is checked.</summary>
    public static BuildingDesign? Read(string text, ItemCatalog items, IEnumerable<BuildingType> buildingTypes)
    {
        string trimmed = text.Trim();
        if (!trimmed.StartsWith(Start, StringComparison.Ordinal))
            return null;
        try
        {
            BuildingDesign design = SaveJson.Read<BuildingDesign>(Unpack(Convert.FromBase64String(trimmed[Start.Length..])));
            return IsValid(design, items, buildingTypes) ? design : null;
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException or JsonException)
        {
            return null;
        }
    }

    private static string Unpack(byte[] packed)
    {
        using GZipStream zip = new(new MemoryStream(packed), CompressionMode.Decompress);
        byte[] json = new byte[MaxJsonSize];
        int size = zip.ReadAtLeast(json, MaxJsonSize, throwOnEndOfStream: false);
        return size < MaxJsonSize ? Encoding.UTF8.GetString(json, 0, size) : throw new InvalidDataException("The design is too large.");
    }

    private static bool IsValid(BuildingDesign design, ItemCatalog items, IEnumerable<BuildingType> buildingTypes) =>
        design.Name.Length <= BuildingDesign.MaxNameLength
        && design.Category.Length <= BuildingDesign.MaxNameLength
        && design.Depth >= 0
        && design.Depth <= design.Size.Y
        && (design.SpecialBlock == BuildingDesign.PartKey ? design.CountBlocks().Count > 0 : IsBuilding(design, buildingTypes))
        && design.Blocks.Values.All(type => type.Id == BlockId.Air || DesignCopier.CanCopy(type, items))
        && design.Blocks.All(entry => IsWhole(design, entry.Key, entry.Value));

    private static bool IsBuilding(BuildingDesign design, IEnumerable<BuildingType> buildingTypes) =>
        buildingTypes.Any(type => type.SpecialBlock == design.SpecialBlock) && design.Blocks.Values.Any(type => type.Key == design.SpecialBlock);

    /// <summary>Whether the other half is there too, for a block that is part of a pair.</summary>
    private static bool IsWhole(BuildingDesign design, Vector3I cell, BlockType type) =>
        PairedBlocks.FindOtherHalf(cell, type) is not Vector3I otherHalf || design.Blocks.GetValueOrDefault(otherHalf) == PairedBlocks.GetOtherType(type);
}
