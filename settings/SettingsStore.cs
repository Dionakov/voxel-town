using System;
using Godot;

namespace VoxelTown;

/// <summary>Holds the settings, tells when they change, and saves them in a file.</summary>
public class SettingsStore
{
    private const string DefaultPath = "user://settings.json";

    public event Action<GameSettings>? Changed;

    public GameSettings Current { get; private set; }

    private readonly string _path;

    public SettingsStore(string path = DefaultPath)
    {
        _path = path;
        Current = Read(path);
    }

    /// <summary>
    /// Changes the settings without writing the file. Call Save() at the end, because dragging a
    /// slider changes a setting many times.
    /// </summary>
    public void Change(GameSettings settings)
    {
        if (settings == Current)
            return;
        Current = settings;
        Changed?.Invoke(settings);
    }

    public void Save()
    {
        using FileAccess? file = FileAccess.Open(_path, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            GD.PushWarning($"Can't save the settings in {_path}: {FileAccess.GetOpenError()}");
            return;
        }
        file.StoreString(Json.Stringify(Current.Export(), "\t"));
    }

    private static GameSettings Read(string path)
    {
        if (!FileAccess.FileExists(path))
            return new GameSettings();
        Variant data = Json.ParseString(FileAccess.GetFileAsString(path));
        if (data.VariantType == Variant.Type.Dictionary)
            return GameSettings.Import(data.AsGodotDictionary());
        GD.PushWarning($"Can't read the settings in {path}: back to the defaults");
        return new GameSettings();
    }
}
