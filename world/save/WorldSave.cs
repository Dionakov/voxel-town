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
    private const string SeedKey = "seed";
    private const string BlocksKey = "blocks";
    private const string PlayerKey = "player";
    private const string CameraKey = "camera";
    private const string TimeKey = "time";
    private const string InventoryKey = "inventory";
    private const string VillagersKey = "villagers";
    private const string GrowthKey = "growth";
    private const string TownKey = "town";
    private const string ProgressionKey = "progression";
    private const string DesignsKey = "designs";
    private const string NewTownsKey = "new_towns";
    private const string OldMapKey = "old_map";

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
    public bool Write(WorldState state)
    {
        long startUsec = (long)Time.GetTicksUsec();
        Error error = DirAccess.MakeDirRecursiveAbsolute(_folder);
        if (error != Error.Ok)
        {
            GD.PushError($"Can't create {_folder}: {error}");
            return false;
        }

        Godot.Collections.Dictionary world = Export(state);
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
    public WorldState? Read()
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
        return Import(world, edits.AsGodotDictionary());
    }

    /// <summary>The contents of world.json, which is everything except the edits.</summary>
    private static Godot.Collections.Dictionary Export(WorldState state)
    {
        Godot.Collections.Dictionary world = new()
        {
            [SeedKey] = state.TerrainSeed,
            // Block names in id order: ids are assigned at startup and may change, names don't.
            [BlocksKey] = GetBlockNames().ToArray(),
        };
        AddSection(PlayerKey, state.Player?.Export());
        AddSection(CameraKey, state.Camera?.Export());
        AddSection(TimeKey, state.Time?.Export());
        AddSection(InventoryKey, state.Inventory?.Export());
        AddSection(VillagersKey, state.Villagers?.Export());
        AddSection(GrowthKey, state.Growth?.Export());
        AddSection(TownKey, state.Town?.Export());
        AddSection(ProgressionKey, state.Progression?.Export());
        AddSection(DesignsKey, state.Designs?.Export());
        AddSection(NewTownsKey, state.NewTowns?.Export());
        AddSection(OldMapKey, state.OldMap?.Export());
        return world;

        void AddSection(string key, Godot.Collections.Dictionary? section)
        {
            if (section != null)
            {
                world[key] = section;
            }
        }
    }

    private static WorldState Import(Godot.Collections.Dictionary world, Godot.Collections.Dictionary edits)
    {
        return new WorldState(
            // JSON numbers are all floats. Older saves hold seeds up to 2^32, which wrap around to the same terrain.
            unchecked((int)(long)world.GetValueOrDefault(SeedKey, 0.0)),
            RemapEdits(edits, world.GetValueOrDefault(BlocksKey, new Godot.Collections.Array())),
            ImportSection(PlayerKey, PlayerState.Import),
            ImportSection(CameraKey, CameraState.Import),
            ImportSection(TimeKey, TimeState.Import),
            ImportSection(InventoryKey, InventoryState.Import),
            ImportSection(VillagersKey, VillagersState.Import),
            ImportSection(GrowthKey, GrowthState.Import),
            ImportSection(TownKey, TownState.Import),
            ImportSection(ProgressionKey, ProgressionState.Import),
            ImportSection(DesignsKey, DesignBookState.Import),
            ImportSection(NewTownsKey, NewTownsState.Import),
            ImportSection(OldMapKey, MapMark.Import));

        T? ImportSection<T>(string key, Func<Godot.Collections.Dictionary, T?> import) where T : class
        {
            Variant section = world.GetValueOrDefault(key);
            return section.VariantType == Variant.Type.Dictionary ? import(section.AsGodotDictionary()) : null;
        }
    }

    /// <summary>Saves from before sections kept the time at the top level and the camera angles in "player".</summary>
    private static void MoveToSections(Godot.Collections.Dictionary world)
    {
        if (world.ContainsKey(TimeKey))
            return;
        world[TimeKey] = new Godot.Collections.Dictionary { ["day"] = world.GetValueOrDefault("day", 1), ["time_of_day"] = world.GetValueOrDefault("time_of_day", 0.0) };
        if (world.GetValueOrDefault(PlayerKey).Obj is Godot.Collections.Dictionary player)
        {
            world[CameraKey] = new Godot.Collections.Dictionary { ["horizontal_angle"] = player.GetValueOrDefault("horizontal_angle", 0.0), ["vertical_angle"] = player.GetValueOrDefault("vertical_angle", 0.0) };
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
