using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Everything villagers can look like: one skin per picture in the data folder.</summary>
public class VillagerSkins(IReadOnlyList<VillagerSkin> skins)
{
    private const string DataDir = "res://villagers/look/data";

    public int Count => skins.Count;

    /// <summary>Every skin is worn once before one comes back.</summary>
    public VillagerSkin Pick(int villagerIndex) => skins[villagerIndex % skins.Count];

    /// <summary>Null if there's no such skin.</summary>
    public VillagerSkin? Find(string? name) => skins.FirstOrDefault(skin => skin.Name == name);

    public static VillagerSkins Load() => new(ResourceLoader.ListDirectory(DataDir)
        .Where(file => file.EndsWith(".png"))
        .Order(StringComparer.Ordinal)
        .Select(file => new VillagerSkin(file.GetBaseName(), CreateMaterial(GD.Load<Texture2D>($"{DataDir}/{file}"))))
        .ToList());

    /// <summary>The model's own material ignores light: villagers would shine at night.</summary>
    private static Material CreateMaterial(Texture2D texture) => new StandardMaterial3D
    {
        AlbedoTexture = texture,
        Roughness = 1.0f,
        MetallicSpecular = 0.0f,
    };
}
