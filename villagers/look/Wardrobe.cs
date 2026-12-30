using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Every head, top, pair of trousers and hat that a villager can have. Tops show hands and necks, so there is a picture
/// of each top for each skin tone.
/// </summary>
public class Wardrobe
{
    private const string HeadsDir = "res://villagers/look/heads";
    private const string TopsDir = "res://villagers/look/tops";
    private const string HatsDir = "res://villagers/look/hats/data";
    /// <summary>How many newcomers in a hundred wear a hat.</summary>
    private const int HatChance = 35;
    /// <summary>Where the front of the head is in the pictures, as shares of their size.</summary>
    private static readonly Rect2 Face = new(0.131f, 0.13f, 0.113f, 0.113f);

    /// <param name="Tone">The skin tone, which is the name of the folder.</param>
    private sealed record Garment(string Name, string Tone, Material Material);

    /// <summary>Each picture of a head also has the trousers of that person, so it is used for both.</summary>
    private readonly IReadOnlyList<Garment> _heads = LoadGarments(HeadsDir);
    private readonly IReadOnlyList<Garment> _tops = LoadGarments(TopsDir);
    private readonly IReadOnlyList<Hat> _hats = DataFolder.Load<Hat>(HatsDir);

    public Outfit Pick(SeededRandom random)
    {
        Garment head = PickFrom(_heads);
        return new Outfit(
            head.Name,
            PickFrom(_tops.Where(top => top.Tone == head.Tone).ToList()).Name,
            PickFrom(_heads).Name,
            random.NextInt(1, 100) <= HatChance ? PickFrom(_hats).Id : null);

        T PickFrom<T>(IReadOnlyList<T> choices) => choices[random.NextInt(0, choices.Count - 1)];
    }

    public OutfitParts GetParts(Outfit outfit)
    {
        Garment head = _heads.Single(garment => garment.Name == outfit.Head);
        return new OutfitParts(
            head.Material,
            _tops.Single(top => top.Name == outfit.Top && top.Tone == head.Tone).Material,
            _heads.Single(garment => garment.Name == outfit.Trousers).Material,
            _hats.SingleOrDefault(hat => hat.Id == outfit.Hat)?.GetMesh());
    }

    /// <summary>The face of somebody, for the screens.</summary>
    public static Texture2D LoadFace(Person person)
    {
        string path = ListPictures(HeadsDir).Single(picture => picture.GetFile().GetBaseName() == person.Outfit.Head);
        Texture2D picture = GD.Load<Texture2D>(path);
        return new AtlasTexture { Atlas = picture, Region = new Rect2(Face.Position * picture.GetSize(), Face.Size * picture.GetSize()) };
    }

    private static IReadOnlyList<Garment> LoadGarments(string folder) => ListPictures(folder)
        .Select(path => new Garment(path.GetFile().GetBaseName(), path.GetBaseDir().GetFile(), CreateMaterial(GD.Load<Texture2D>(path))))
        .ToList();

    private static IEnumerable<string> ListPictures(string folder) =>
        from tone in ResourceLoader.ListDirectory(folder).Order(StringComparer.Ordinal)
        from file in ResourceLoader.ListDirectory(folder.PathJoin(tone)).Order(StringComparer.Ordinal)
        where file.EndsWith(".png")
        select folder.PathJoin(tone).PathJoin(file);

    /// <summary>Replaces the model's own material, which ignores light: villagers would look bright at night.</summary>
    private static Material CreateMaterial(Texture2D texture) => new StandardMaterial3D
    {
        AlbedoTexture = texture,
        Roughness = 1.0f,
        MetallicSpecular = 0.0f,
    };
}
