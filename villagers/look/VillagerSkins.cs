using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>All the skins that a villager can have: one for each picture in the data folder.</summary>
public class VillagerSkins(IReadOnlyList<VillagerSkin> skins)
{
    private const string DataDir = "res://villagers/look/data";

    /// <summary>Where the front of the head is in the pictures, as shares of their size.</summary>
    private static readonly Rect2 Face = new(0.131f, 0.13f, 0.113f, 0.113f);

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

    /// <summary>The face of somebody, for the screens. Null if their skin doesn't exist.</summary>
    public static Texture2D? LoadFace(Person person)
    {
        string path = $"{DataDir}/{person.SkinName}.png";
        if (!ResourceLoader.Exists(path))
            return null;
        Texture2D skin = GD.Load<Texture2D>(path);
        return new AtlasTexture { Atlas = skin, Region = new Rect2(Face.Position * skin.GetSize(), Face.Size * skin.GetSize()) };
    }

    /// <summary>Replaces the model's own material, which ignores light: villagers would look bright at night.</summary>
    private static Material CreateMaterial(Texture2D texture) => new StandardMaterial3D
    {
        AlbedoTexture = texture,
        Roughness = 1.0f,
        MetallicSpecular = 0.0f,
    };
}
