using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SaveJsonTest
{
    private const string Lamp = """{"cell":{"x":1,"y":-2,"z":3},"height":1.5,"is_lit":true,"note":null}""";

    [TestCase]
    public void ARecordComesBack() =>
        AssertThat(SaveJson.Read<SavedLamp>(Lamp) == new SavedLamp(new Vector3I(1, -2, 3), 1.5, IsLit: true)).IsTrue();

    [TestCase]
    public void GodotTypesComeBack()
    {
        SavedPlaces places = new(new Vector3(1.5f, 70.25f, -3), new Dictionary<Vector3I, StringName> { [new Vector3I(1, -2, 3)] = "bed" }, new Dictionary<StringName, int> { ["bread"] = 2 });
        SavedPlaces loaded = SaveJson.Read<SavedPlaces>(SaveJson.Write(places));
        AssertThat(loaded.Position).IsEqual(places.Position);
        AssertThat(loaded.Names.Single()).IsEqual(places.Names.Single());
        AssertThat(loaded.Counts.Single()).IsEqual(places.Counts.Single());
    }

    [TestCase("\"height\":1.5,", "", "height", TestName = "A missing value")]
    [TestCase(",\"note\":null", "", "note", TestName = "A missing value that has a default in the record")]
    [TestCase("\"note\"", "\"remark\"", "$.remark", TestName = "An unknown name")]
    [TestCase("1.5", "null", "$.height", TestName = "A null that the record doesn't allow")]
    [TestCase("1.5", "\"tall\"", "$.height", TestName = "Another type")]
    [TestCase(",\"z\":3", "", "'z'", TestName = "Half a cell")]
    public void SaysWhatIsWrong(string part, string replacement, string problem)
    {
        string message = "";
        try
        {
            SaveJson.Read<SavedLamp>(Lamp.Replace(part, replacement));
        }
        catch (JsonException exception)
        {
            message = $"{exception.Path} {exception.Message}";
        }
        AssertThat(message).Contains(problem);
    }

    private sealed record SavedLamp(Vector3I Cell, double Height, bool IsLit, string? Note = null);

    private sealed record SavedPlaces(Vector3 Position, IReadOnlyDictionary<Vector3I, StringName> Names, IReadOnlyDictionary<StringName, int> Counts);
}
