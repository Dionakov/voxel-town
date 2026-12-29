using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace VoxelTown;

/// <summary>
/// Knows the save files and their formats; nothing else does. One folder per world:
/// - world.json: the block palette and the WorldState, as SaveJson writes it. JSON: readable when something's wrong.
/// - edits.bin: the WorldEdits, with FileAccess.store_var(): chunk position -> {block index -> block id}.
/// Never objects.
/// The world is the generator plus the edits: chunks are never saved.
/// </summary>
public class WorldSave(string worldName)
{
    public const string WorldsDir = "user://worlds";
    public const string WorldFile = "world.json";
    private const string EditsFile = "edits.bin";

    private readonly string _folder = WorldsDir.PathJoin(worldName);

    public string GetFolder() => _folder;

    public bool Exists()
    {
        string worldPath = _folder.PathJoin(WorldFile);
        return FileAccess.FileExists(worldPath) || FileAccess.FileExists(worldPath + ".bak");
    }

    /// <summary>When the world was last saved, in the time zone of the player.</summary>
    public DateTime GetLastPlayed()
    {
        string worldPath = _folder.PathJoin(WorldFile);
        string path = FileAccess.FileExists(worldPath) ? worldPath : worldPath + ".bak";
        return DateTimeOffset.FromUnixTimeSeconds((long)FileAccess.GetModifiedTime(path)).LocalDateTime;
    }

    /// <summary>Returns false (and the previous save is untouched) on failure.</summary>
    public bool Write(WorldState state)
    {
        long startUsec = (long)Time.GetTicksUsec();
        Error error = DirAccess.MakeDirRecursiveAbsolute(_folder);
        if (error != Error.Ok)
        {
            GD.PushError($"Can't create {_folder}: {error}");
            return false;
        }

        string json = SaveJson.Write(new Content(GetBlockNames(), state));
        string worldPath = _folder.PathJoin(WorldFile);
        string editsPath = _folder.PathJoin(EditsFile);
        if (!WriteSafely(worldPath, file => file.StoreString(json)))
            return false;
        if (!WriteSafely(editsPath, file => file.StoreVar(ToGodotDictionary(state.Edits))))
            return false;

        GD.Print($"Saved world in {((long)Time.GetTicksUsec() - startUsec) / 1000.0:F2} ms: {WorldFile} {GetFileSize(worldPath)} B, "
            + $"{EditsFile} {GetFileSize(editsPath)} B ({state.Edits.Chunks.Count} edited chunks)");
        return true;
    }

    /// <summary>
    /// Returns null if the save can't be read (error already reported). The backup only replaces a file that is broken.
    /// It isn't used for a file with another format, because it most likely has that format too.
    /// </summary>
    public WorldState? Read()
    {
        string? json = ReadWithBackup(_folder.PathJoin(WorldFile), ReadJson);
        if (json == null)
        {
            GD.PushError($"Can't read {WorldFile} in {_folder}");
            return null;
        }
        Godot.Collections.Dictionary? edits = ReadWithBackup(_folder.PathJoin(EditsFile), ReadDictionary);
        if (edits == null)
        {
            GD.PushError($"Can't read {EditsFile} in {_folder}");
            return null;
        }

        try
        {
            Content content = SaveJson.Read<Content>(json);
            return content.World with { Edits = RemapEdits(edits, content.Blocks) };
        }
        catch (JsonException exception)
        {
            GD.PushError($"{WorldFile} in {_folder} doesn't have the format of this version of the game. At {exception.Path}: {exception.Message}");
            return null;
        }
    }

    /// <summary>Null if the file isn't JSON, for example because it was cut off.</summary>
    private static string? ReadJson(string path)
    {
        string text = FileAccess.GetFileAsString(path);
        try
        {
            using JsonDocument _ = JsonDocument.Parse(text);
            return text;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static Godot.Collections.Dictionary? ReadDictionary(string path)
    {
        using FileAccess? file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return file?.GetVar().Obj as Godot.Collections.Dictionary;
    }

    /// <summary>Saved id -> current id, by name. A block that no longer exists becomes air.</summary>
    private static WorldEdits RemapEdits(Godot.Collections.Dictionary savedEdits, IReadOnlyList<string> savedBlockNames)
    {
        Dictionary<string, BlockId> currentIdByName = [];
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            currentIdByName[type.Name + type.TurnSuffix] = type.Id;
        }
        List<BlockId> currentIds = [];
        foreach (string savedName in savedBlockNames)
        {
            if (!currentIdByName.ContainsKey(savedName))
            {
                GD.PushWarning($"Saved block '{savedName}' doesn't exist anymore: loaded as air");
            }
            currentIds.Add(currentIdByName.GetValueOrDefault(savedName, BlockId.Air));
        }

        Dictionary<Vector3I, ChunkEdits> edits = [];
        foreach (Vector3I chunkPosition in savedEdits.Keys)
        {
            Godot.Collections.Dictionary savedChunkEdits = (Godot.Collections.Dictionary)savedEdits[chunkPosition];
            Dictionary<Vector3I, BlockId> blocks = [];
            foreach (int index in savedChunkEdits.Keys)
            {
                int savedId = (int)savedChunkEdits[index];
                blocks[FromSavedIndex(index)] = savedId < currentIds.Count ? currentIds[savedId] : BlockId.Air;
            }
            edits[chunkPosition] = ChunkEdits.From(blocks);
        }
        return WorldEdits.From(edits);
    }

    private static Godot.Collections.Dictionary ToGodotDictionary(WorldEdits edits)
    {
        Godot.Collections.Dictionary saved = [];
        foreach ((Vector3I chunkPosition, ChunkEdits chunkEdits) in edits.Chunks)
        {
            Godot.Collections.Dictionary savedChunkEdits = [];
            foreach ((Vector3I localPosition, BlockId blockId) in chunkEdits.Blocks)
            {
                savedChunkEdits[ToSavedIndex(localPosition)] = (int)blockId.Value;
            }
            saved[chunkPosition] = savedChunkEdits;
        }
        return saved;
    }

    /// <summary>0..4095 over the 16³ chunk. Not ChunkData.CoordsToIndex(), which counts the padding too.</summary>
    private static int ToSavedIndex(Vector3I localPosition) =>
        localPosition.Y + localPosition.X * ChunkData.ChunkSize + localPosition.Z * ChunkData.ChunkSize * ChunkData.ChunkSize;

    private static Vector3I FromSavedIndex(int index) => new(
        index / ChunkData.ChunkSize % ChunkData.ChunkSize,
        index % ChunkData.ChunkSize,
        index / (ChunkData.ChunkSize * ChunkData.ChunkSize));

    private static List<string> GetBlockNames()
    {
        List<string> names = [];
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            names.Add(type.Name + type.TurnSuffix);
        }
        return names;
    }

    /// <summary>
    /// Writes path.tmp, then renames: path -> path.bak, path.tmp -> path. A crash while writing
    /// leaves the previous save intact.
    /// </summary>
    private static bool WriteSafely(string path, Action<FileAccess> writer)
    {
        string tmpPath = path + ".tmp";
        FileAccess file = FileAccess.Open(tmpPath, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            GD.PushError($"Can't write {tmpPath}: {FileAccess.GetOpenError()}");
            return false;
        }
        writer(file);
        Error writeError = file.GetError();
        file.Close();
        if (writeError != Error.Ok)
        {
            GD.PushError($"Can't write {tmpPath}: {writeError}");
            return false;
        }

        string backupPath = path + ".bak";
        if (FileAccess.FileExists(path))
        {
            if (FileAccess.FileExists(backupPath))
            {
                DirAccess.RemoveAbsolute(backupPath);
            }
            DirAccess.RenameAbsolute(path, backupPath);
        }
        Error error = DirAccess.RenameAbsolute(tmpPath, path);
        if (error != Error.Ok)
        {
            GD.PushError($"Can't rename {tmpPath} to {path}: {error}");
            return false;
        }
        return true;
    }

    /// <summary>Reads path with reader (path -> value, null on failure); falls back to path.bak.</summary>
    private static T? ReadWithBackup<T>(string path, Func<string, T?> reader) where T : class
    {
        foreach (string candidate in new[] { path, path + ".bak" })
        {
            if (FileAccess.FileExists(candidate) && reader(candidate) is T value)
            {
                if (candidate != path)
                {
                    GD.PushWarning($"{path} unreadable or missing: loaded {candidate}");
                }
                return value;
            }
        }
        return null;
    }

    private static int GetFileSize(string path)
    {
        FileAccess file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return file != null ? (int)(long)file.GetLength() : -1;
    }

    /// <summary>What world.json contains.</summary>
    /// <param name="Blocks">The block names in id order: ids are assigned at startup and may change, names don't.</param>
    private sealed record Content(IReadOnlyList<string> Blocks, WorldState World);
}
