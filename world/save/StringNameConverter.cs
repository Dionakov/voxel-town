using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace VoxelTown;

/// <summary>Writes a StringName as text, also where it is the key of a dictionary.</summary>
public class StringNameConverter : JsonConverter<StringName>
{
    public override StringName Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String ? new StringName(reader.GetString()!) : throw new JsonException("A name needs to be a text.");

    public override void Write(Utf8JsonWriter writer, StringName name, JsonSerializerOptions options) =>
        writer.WriteStringValue(name.ToString());

    public override StringName ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetString()!);

    public override void WriteAsPropertyName(Utf8JsonWriter writer, StringName name, JsonSerializerOptions options) =>
        writer.WritePropertyName(name.ToString());
}
