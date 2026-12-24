using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// What a save keeps about a villager's work. The current errand isn't saved: after loading,
/// the villager looks for a new one.
/// </summary>
public sealed record WorkerState(string Job, double Food, double Rest, IReadOnlyList<SavedStack> Load, string? ToolId = null, string? CartId = null, string? CrewId = null, IReadOnlyDictionary<StringName, int>? Made = null, int BlocksBuilt = 0, IReadOnlyList<string>? OwnOrder = null)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["job"] = Job,
        ["food"] = Food,
        ["rest"] = Rest,
        ["load"] = new Godot.Collections.Array(Load.Select(SavedStack.Export)),
        ["tool"] = ToolId ?? "",
        ["cart"] = CartId ?? "",
        ["crew"] = CrewId ?? "",
        ["made"] = SavedCounts.Export(Made ?? new Dictionary<StringName, int>()),
        ["built"] = BlocksBuilt,
        ["order"] = OwnOrder?.ToArray() ?? [],
    };

    /// <summary>Null in saves from before villagers could work.</summary>
    public static WorkerState? Import(Variant data)
    {
        if (data.VariantType != Variant.Type.Dictionary)
            return null;
        Godot.Collections.Dictionary worker = data.AsGodotDictionary();
        return new WorkerState(
            worker.GetValueOrDefault("job", Jobs.None),
            worker.GetValueOrDefault("food", Needs.Max),
            worker.GetValueOrDefault("rest", Needs.Max),
            worker.GetValueOrDefault("load", new Godot.Collections.Array()).Select(SavedStack.Import).OfType<SavedStack>().ToList(),
            ReadId("tool"),
            ReadId("cart"),
            ReadId("crew"),
            SavedCounts.Import(worker.GetValueOrDefault("made")),
            worker.GetValueOrDefault("built", 0),
            worker.GetValueOrDefault("order").AsStringArray() is { Length: > 0 } order ? order.Distinct().ToList() : null);

        string? ReadId(string key) => worker.GetValueOrDefault(key, "") is { Length: > 0 } id ? id : null;
    }
}
