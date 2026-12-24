using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>All the skins that a villager can have: one for each picture in the data folder.</summary>
public class VillagerSkins(IReadOnlyList<VillagerSkin> skins)
{
    private const string DataDir = "res://villagers/look/data";

    public int Count => skins.Count;

    /// <summary>
    /// The skin for the villager with that index. All the skins are used once before the first one is used again.
    /// </summary>
    public VillagerSkin Pick(int villagerIndex) => skins[villagerIndex % skins.Count];

    /// <summary>Null if there's no such skin.</summary>
    public VillagerSkin? Find(string? name) => skins.FirstOrDefault(skin => skin.Name == name);

    public static VillagerSkins Load() => new(ResourceLoader.ListDirectory(DataDir)
        .Where(file => file.EndsWith(".png"))
        .Order(StringComparer.Ordinal)
        .Select(file => new VillagerSkin(file.GetBaseName(), CreateMaterial(GD.Load<Texture2D>($"{DataDir}/{file}"))))
        .ToList());

    /// <summary>Replaces the model's own material, which ignores light: villagers would look bright at night.</summary>
    private static Material CreateMaterial(Texture2D texture) => new StandardMaterial3D
    {
        AlbedoTexture = texture,
        Roughness = 1.0f,
        MetallicSpecular = 0.0f,
    };
}
