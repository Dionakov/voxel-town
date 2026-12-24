using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// A JSON file of case name -> hash, committed next to its test.
/// UPDATE_SNAPSHOTS=1 (make snapshots) rewrites it instead of comparing.
/// </summary>
public static class SnapshotBaseline
{
    /// <summary>
    /// The cases whose hash differs from the baseline, and those that only one of the two
    /// contains. Empty if everything matches.
    /// </summary>
    public static List<string> Mismatches(string path, Godot.Collections.Dictionary hashes)
    {
        if (OS.GetEnvironment("UPDATE_SNAPSHOTS") == "1")
        {
            FileAccess file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
            file.StoreString(Json.Stringify(hashes, "\t", true) + "\n");
            GD.Print($"Snapshot baseline recorded: {path} ({hashes.Count} cases)");
            return [];
        }
        if (!FileAccess.FileExists(path))
            return [$"no baseline at {path}, record one with: make snapshots"];
        Godot.Collections.Dictionary baseline = (Godot.Collections.Dictionary)Json.ParseString(FileAccess.GetFileAsString(path));
        List<string> result = [];
        foreach (string key in hashes.Keys)
        {
            if (!baseline.ContainsKey(key))
            {
                result.Add($"{key} (not in the baseline)");
            }
            else if (baseline[key].AsString() != hashes[key].AsString())
            {
                result.Add(key);
            }
        }
        foreach (string key in baseline.Keys)
        {
            if (!hashes.ContainsKey(key))
            {
                result.Add($"{key} (in the baseline, no longer generated)");
            }
        }
        return result;
    }
}
