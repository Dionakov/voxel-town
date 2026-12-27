using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace VoxelTown;

/// <summary>
/// Writes a cell as {"x": 1, "y": 2, "z": 3}, or as "1,2,3" where it is the key of a dictionary, which can only be a text.
/// </summary>
public class CellConverter : JsonConverter<Vector3I>
{
    public override Vector3I Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        Content saved = JsonSerializer.Deserialize<Content>(ref reader, options);
        return new Vector3I(saved.X, saved.Y, saved.Z);
    }

    public override void Write(Utf8JsonWriter writer, Vector3I cell, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, new Content(cell.X, cell.Y, cell.Z), options);

    public override Vector3I ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string key = reader.GetString()!;
        int?[] numbers = key.Split(',').Select(text => int.TryParse(text, out int number) ? number : (int?)null).ToArray();
        return numbers is [int x, int y, int z]
            ? new Vector3I(x, y, z)
            : throw new JsonException($"'{key}' isn't a cell, which needs three whole numbers.");
    }

    public override void WriteAsPropertyName(Utf8JsonWriter writer, Vector3I cell, JsonSerializerOptions options) =>
        writer.WritePropertyName($"{cell.X},{cell.Y},{cell.Z}");

    private readonly record struct Content(int X, int Y, int Z);
}
