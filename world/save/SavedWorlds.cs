using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The worlds that the player saved. The name of a world is the name of its folder.</summary>
public static class SavedWorlds
{
    /// <summary>The longest name of a new world, in letters.</summary>
    public const int MaxNameLength = 30;
    private const string DefaultName = "New world";
    /// <summary>What at least one of macOS, Windows and Linux refuses in the name of a folder.</summary>
    private const string RefusedInNames = ":/\\?*\"|%<>";

    public sealed record SavedWorld(string Name, DateTime LastPlayed);

    /// <summary>The last played one comes first.</summary>
    public static IReadOnlyList<SavedWorld> List() => ListFolders()
        .Where(name => new WorldSave(name).Exists())
        .Select(name => new SavedWorld(name, new WorldSave(name).GetLastPlayed()))
        .OrderByDescending(world => world.LastPlayed)
        .ToList();

    /// <summary>A name for a new world that can be a folder and isn't used yet, as close as possible to what the player typed.</summary>
    public static string MakeName(string typed) => MakeName(typed, ListFolders());

    public static string MakeName(string typed, IReadOnlyCollection<string> taken)
    {
        // A name that starts with a dot is a hidden folder, and Windows refuses a dot at the end.
        string cleaned = string.Concat(typed.Select(letter => char.IsControl(letter) || RefusedInNames.Contains(letter) ? '_' : letter)).Trim(' ', '.');
        string name = cleaned == "" ? DefaultName : cleaned;
        // macOS and Windows see "Home" and "home" as the same folder.
        return Enumerable.Range(2, taken.Count + 1)
            .Select(number => $"{name} {number}")
            .Prepend(name)
            .First(candidate => !taken.Contains(candidate, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Moves the world to the trash of the computer. Returns false if that failed.</summary>
    public static bool Delete(string name) =>
        OS.MoveToTrash(ProjectSettings.GlobalizePath(new WorldSave(name).GetFolder())) == Error.Ok;

    private static string[] ListFolders() => DirAccess.DirExistsAbsolute(WorldSave.WorldsDir) ? DirAccess.GetDirectoriesAt(WorldSave.WorldsDir) : [];
}
