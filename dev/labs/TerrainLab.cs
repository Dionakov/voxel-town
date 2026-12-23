using System.Collections.Generic;
using Godot;

namespace VoxelTown;

[Tool]
public partial class TerrainLab : Node2D
{
    [ExportToolButton("Regenerate", Icon = "Blend")]
    public Callable RegenerateButton => Callable.From(Regenerate);
    [ExportToolButton("Random seed", Icon = "RandomNumberGenerator")]
    public Callable RandomSeedButton => Callable.From(RandomSeed);
    [Export]
    public int TerrainSeed { get; set; }
    [Export]
    public Godot.Collections.Dictionary<BiomeDefinition, Color> BiomeColors { get; set; } = [];

    private void Regenerate()
    {
        Vector2I size = (Vector2I)GetNode<TextureRect>("TextureRect").Size.Floor();

        TerrainGenerator terrainGenerator = new TerrainGenerator(TerrainSeed, WorldContent.Load());
        Image terrainImage = Image.CreateEmpty((int)GetNode<TextureRect>("TextureRect").Size.X, (int)GetNode<TextureRect>("TextureRect").Size.Y, false, Image.Format.Rgba8);

        for (int x = 0; x < size.X; x++)
        {
            for (int y = 0; y < size.Y; y++)
            {
                int height = terrainGenerator.GetSurfaceHeight(x, y);
                Color color = BiomeColors.GetValueOrDefault(terrainGenerator.GetBiome(x, y));
                double heightRatio = ((double)height - Terrain.MinSurfaceHeight) / (Terrain.MaxSurfaceHeight - Terrain.MinSurfaceHeight);
                color.A = (float)heightRatio;
                terrainImage.SetPixel(x, y, color);
            }
        }

        ImageTexture imageTexture = ImageTexture.CreateFromImage(terrainImage);
        GetNode<TextureRect>("TextureRect").Texture = imageTexture;
    }

    private void RandomSeed()
    {
        TerrainSeed = (int)GD.Randi();
        Regenerate();
    }
}
