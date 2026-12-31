using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The pictures of 0 to 5 stars in a row, to show how good somebody is at a job.</summary>
public static class Stars
{
    private const int Height = 14;
    /// <summary>The size of one star in the pictures, in pixels.</summary>
    private const int StarSize = 48;
    private static readonly Color Empty = new(0.298f, 0.329f, 0.353f);

    private static readonly Texture2D[] Pictures = Enumerable.Range(0, Skills.MaxStars + 1).Select(Draw).ToArray();

    /// <param name="count">How many of the stars are full.</param>
    public static Texture2D GetPicture(int count) => Pictures[count];

    public static TextureRect Create(int count)
    {
        TextureRect picture = Widgets.Icon(GetPicture(count), Height);
        picture.CustomMinimumSize = new Vector2((float)Pictures[count].GetWidth() / Pictures[count].GetHeight() * Height, Height);
        return picture;
    }

    private static Texture2D Draw(int count)
    {
        Image star = Symbols.Star.GetImage();
        star.Resize(StarSize, StarSize, Image.Interpolation.Lanczos);
        Image image = Image.CreateEmpty(StarSize * Skills.MaxStars, StarSize, false, Image.Format.Rgba8);
        for (int x = 0; x < image.GetWidth(); x++)
        {
            for (int y = 0; y < StarSize; y++)
            {
                Color color = x / StarSize < count ? Widgets.Accent : Empty;
                image.SetPixel(x, y, color with { A = star.GetPixel(x % StarSize, y).A });
            }
        }
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}
