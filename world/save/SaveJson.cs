using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace VoxelTown;

/// <summary>
/// Turns state records into JSON and back. The records are the format: a value that is missing, unknown, null or of
/// another type than in the record throws a JsonException that says where it is.
/// </summary>
public static class SaveJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // The coordinates of Godot's vectors are fields.
        IncludeFields = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { KeepOnlyRequiredProperties } },
        Converters = { new CellConverter(), new StringNameConverter(), new DesignConverter() },
    };

    public static string Write<T>(T state) => JsonSerializer.Serialize(state, Options);

    /// <summary>Throws a JsonException if the text doesn't have the format of the record.</summary>
    public static T Read<T>(string json) where T : class =>
        JsonSerializer.Deserialize<T>(json, Options) ?? throw new JsonException($"There is no {typeof(T).Name}, only null.");

    /// <summary>
    /// Leaves out what a record computes, such as ConstructionSite.Center. Everything else is required, even if it has
    /// a default value in the record.
    /// </summary>
    private static void KeepOnlyRequiredProperties(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object)
            return;
        foreach (JsonPropertyInfo property in type.Properties.ToList())
        {
            if (property.Set == null)
            {
                type.Properties.Remove(property);
            }
            else
            {
                property.IsRequired = true;
            }
        }
    }
}
