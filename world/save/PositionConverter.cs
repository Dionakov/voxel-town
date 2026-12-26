using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace VoxelTown;

/// <summary>Writes a position as [1.5, 2, 3].</summary>
public class PositionConverter : JsonConverter<Vector3>
{
    public override Vector3 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        JsonSerializer.Deserialize<float[]>(ref reader, options) is [var x, var y, var z]
            ? new Vector3(x, y, z)
            : throw new JsonException("A position needs three numbers.");

    public override void Write(Utf8JsonWriter writer, Vector3 position, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, new[] { position.X, position.Y, position.Z }, options);
}
