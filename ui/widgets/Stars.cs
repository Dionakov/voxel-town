using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The pictures of 0 to 5 stars in a row, to show how good somebody is at a job.</summary>
public static class Stars
{
    private const int Height = 14;
    private const int PixelSize = 2;
    /// <summary>One star, as rows of pixels. The space on the right separates it from the next one.</summary>
    private static readonly string[] Shape =
    [
        "....#.....",
        "...###....",
        "#########.",
        ".#######..",
        "..#####...",
        "..#####...",
        ".###.###..",
        ".#.....#..",
    ];
    private static readonly Color Full = new(1.0f, 0.8f, 0.3f);
    private static readonly Color Empty = new(1.0f, 1.0f, 1.0f, 0.18f);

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
        int width = Shape[0].Length;
        Image image = Image.CreateEmpty(width * Skills.MaxStars, Shape.Length, false, Image.Format.Rgba8);
        for (int x = 0; x < image.GetWidth(); x++)
        {
            for (int y = 0; y < Shape.Length; y++)
            {
                if (Shape[y][x % width] == '#')
                {
                    image.SetPixel(x, y, x / width < count ? Full : Empty);
                }
            }
        }
        image.Resize(PixelSize * image.GetWidth(), PixelSize * image.GetHeight(), Image.Interpolation.Nearest);
        return ImageTexture.CreateFromImage(image);
    }
}
