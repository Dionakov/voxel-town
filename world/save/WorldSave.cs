using System.Collections.Generic;
using System.Diagnostics;
using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// Knows the save files and their formats; nothing else does. One folder per world:
/// - world.json: seed, block palette, and one section per saved system. JSON: readable when
/// something's wrong.
/// - edits.bin: the WorldEdits, with FileAccess.store_var(): chunk position -> {block index -> block id}.
/// Never objects.
/// The world is the generator plus the edits: chunks are never saved.
/// </summary>
public class WorldSave
{
    public const string WorldsDir = "user://worlds";
    public const string WorldFile = "world.json";
    public const string EditsFile = "edits.bin";
    public const string SeedKey = "seed";
    public const string BlocksKey = "blocks";

    public class State
    {
        public int TerrainSeed { get; set; }
        public WorldEdits Edits { get; set; } = WorldEdits.None;
        /// <summary>Section name -> what that system's ExportData() returned: plain data only.</summary>
        public Dictionary<string, Godot.Collections.Dictionary> Sections { get; set; } = [];
    }

    private readonly string _folder;

    public WorldSave(string worldName)
    {
        _folder = WorldsDir.PathJoin(worldName);
    }

    public string GetFolder() => _folder;

    public bool Exists()
    {
        string worldPath = _folder.PathJoin(WorldFile);
        return FileAccess.FileExists(worldPath) || FileAccess.FileExists(worldPath + ".bak");
    }

    /// <summary>Returns false (and the previous save is untouched) on failure.</summary>
    public bool Write(State state)
    {
        long startUsec = (long)Time.GetTicksUsec();
        Error error = DirAccess.MakeDirRecursiveAbsolute(_folder);
        if (error != Error.Ok)
        {
            GD.PushError($"Can't create {_folder}: {error}");
            return false;
        }

        Godot.Collections.Dictionary world = new();
        foreach (string sectionName in state.Sections.Keys)
        {
            Debug.Assert(sectionName != SeedKey && sectionName != BlocksKey, $"Reserved save key: {sectionName}");
            world[sectionName] = state.Sections[sectionName];
        }
        world[SeedKey] = state.TerrainSeed;
        // Block names in id order: ids are assigned at startup and may change, names don't.
        world[BlocksKey] = GetBlockNames().ToArray();
        string worldPath = _folder.PathJoin(WorldFile);
        string editsPath = _folder.PathJoin(EditsFile);
        if (!WriteSafely(worldPath, file => file.StoreString(Json.Stringify(world, "\t"))))
            return false;
        if (!WriteSafely(editsPath, file => file.StoreVar(ToGodotDictionary(state.Edits))))
            return false;

        GD.Print($"Saved world in {((long)Time.GetTicksUsec() - startUsec) / 1000.0:F2} ms: {WorldFile} {GetFileSize(worldPath)} B, {EditsFile} {GetFileSize(editsPath)} B ({state.Edits.Chunks.Count} edited chunks)");
        return true;
    }

    /// <summary>Returns null if the save can't be read (error already reported).</summary>
    public State? Read()
    {
        Variant parsedWorld = ReadWithBackup(_folder.PathJoin(WorldFile), path => Json.ParseString(FileAccess.GetFileAsString(path)));
        if (parsedWorld.VariantType != Variant.Type.Dictionary)
        {
            GD.PushError($"Can't read {WorldFile} in {_folder}");
            return null;
        }
        Variant edits = ReadWithBackup(_folder.PathJoin(EditsFile), path =>
        {
            FileAccess file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
            return file != null ? file.GetVar() : default;
        });
        if (edits.VariantType != Variant.Type.Dictionary)
        {
            GD.PushError($"Can't read {EditsFile} in {_folder}");
            return null;
        }

        Godot.Collections.Dictionary world = parsedWorld.AsGodotDictionary();
        MoveToSections(world);
        State state = new();
        // JSON numbers are all floats: each section's ImportData() converts its own.
        // Older saves hold seeds up to 2^32, which wrap around to the same terrain.
        state.TerrainSeed = unchecked((int)(long)world.GetValueOrDefault(SeedKey, 0.0));
        state.Edits = RemapEdits((Godot.Collections.Dictionary)edits, world.GetValueOrDefault(BlocksKey, new Godot.Collections.Array()));
        foreach (string key in world.Keys)
        {
            if (key != SeedKey && key != BlocksKey && world[key].VariantType == Variant.Type.Dictionary)
            {
                state.Sections[key] = (Godot.Collections.Dictionary)world[key];
            }
        }
        return state;
    }

    /// <summary>Saves from before sections kept the time at the top level and the camera angles in "player".</summary>
    private static void MoveToSections(Godot.Collections.Dictionary world)
    {
        if (world.ContainsKey("time"))
            return;
        world["time"] = new Godot.Collections.Dictionary { ["day"] = world.GetValueOrDefault("day", 1), ["time_of_day"] = world.GetValueOrDefault("time_of_day", 0.0) };
        if (world.GetValueOrDefault("player").Obj is Godot.Collections.Dictionary player)
        {
            world["camera"] = new Godot.Collections.Dictionary { ["horizontal_angle"] = player.GetValueOrDefault("horizontal_angle", 0.0), ["vertical_angle"] = player.GetValueOrDefault("vertical_angle", 0.0) };
        }
    }

    /// <summary>Saved id -> current id, by name. A block that no longer exists becomes air.</summary>
    private static WorldEdits RemapEdits(Godot.Collections.Dictionary savedEdits, Godot.Collections.Array savedBlockNames)
    {
        Dictionary<string, BlockId> currentIdByName = [];
        foreach (BlockType type in BlockRegistry.BlockTypes)
        {
            currentIdByName[type.Name] = type.Id;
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
            names.Add(type.Name);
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
    private static Variant ReadWithBackup(string path, Func<string, Variant> reader)
    {
        foreach (string candidate in new string[] { path, path + ".bak" })
        {
            if (!FileAccess.FileExists(candidate))
                continue;
            Variant value = reader(candidate);
            if (value.VariantType != Variant.Type.Nil)
            {
                if (candidate != path)
                {
                    GD.PushWarning($"{path} unreadable or missing: loaded {candidate}");
                }
                return value;
            }
        }
        return default;
    }

    private static int GetFileSize(string path)
    {
        FileAccess file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return file != null ? (int)(long)file.GetLength() : -1;
    }
}
