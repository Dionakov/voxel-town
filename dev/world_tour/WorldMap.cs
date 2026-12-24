using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Draws a world seen from above, without a window. Started by world_tour.sh map.
/// Arguments: seed, blocks per side, output .png, blocks per pixel (default 2).
/// </summary>
public partial class WorldMap : SceneTree
{
    private const string TilesPath = "res://blocks/textures/spritesheet_tiles.png";
    private const int TilesPerRow = 9;
    private const double ShadePerBlockOfSlope = 0.12;
    private const double LeavesTint = 0.7;
    private const int MarkerRadiusPixels = 4;

    private Color _waterColor;
    private Color _iceColor;
    private readonly Dictionary<int, Color> _colorByBiomeId = [];

    public override void _Initialize()
    {
        string[] arguments = OS.GetCmdlineUserArgs();
        int blocksPerSide = arguments[1].ToInt();
        int blocksPerPixel = arguments.Length > 3 ? arguments[3].ToInt() : 2;
        WorldContent content = WorldContent.Load();
        TerrainGenerator generator = new(arguments[0].ToInt(), content);
        ReadBiomeColors(content.Biomes);
        int pixelsPerSide = blocksPerSide / blocksPerPixel;
        Image image = Image.CreateEmpty(pixelsPerSide, pixelsPerSide, false, Image.Format.Rgb8);
        Dictionary<string, int> columnCountByBiome = [];
        for (int pixelY = 0; pixelY < pixelsPerSide; pixelY++)
        {
            int heightToTheWest = -1;
            for (int pixelX = 0; pixelX < pixelsPerSide; pixelX++)
            {
                Vector2I column = new Vector2I(pixelX, pixelY) * blocksPerPixel - Vector2I.One * (blocksPerSide / 2);
                int height = generator.GetSurfaceHeight(column.X, column.Y);
                BiomeDefinition biome = generator.GetBiome(column.X, column.Y);
                columnCountByBiome[biome.Name] = columnCountByBiome.GetValueOrDefault(biome.Name, 0) + 1;
                int slope = heightToTheWest < 0 ? 0 : height - heightToTheWest;
                heightToTheWest = height;
                double light = Mathf.Clamp(1.0 + slope * ShadePerBlockOfSlope, 0.5, 1.4);
                Color color = _colorByBiomeId[biome.Id] * (float)light * (float)Mathf.Remap(height, 60.0, 128.0, 0.85, 1.25);
                if (height < Terrain.WaterLevel)
                {
                    color = biome.IsFrozen ? _iceColor : _waterColor;
                }
                image.SetPixel(pixelX, pixelY, color);
            }
        }
        Vector2I center = Vector2I.One * (pixelsPerSide / 2);
        image.FillRect(new Rect2I(center - Vector2I.One * MarkerRadiusPixels, Vector2I.One * MarkerRadiusPixels * 2), Colors.Red);
        image.SavePng(arguments[2]);

        foreach (string biomeName in columnCountByBiome.Keys)
        {
            GD.Print($"{100.0 * columnCountByBiome[biomeName] / (pixelsPerSide * pixelsPerSide),5:F1}% {biomeName}");
        }
        Quit();
    }

    /// <summary>The surface, tinted by the leaves of wooded biomes.</summary>
    private void ReadBiomeColors(BiomeCatalog biomes)
    {
        // Read the colors from the .png file, because a headless run has no texture data.
        Image sheet = Image.LoadFromFile(ProjectSettings.GlobalizePath(TilesPath));
        _waterColor = GetTileColor(sheet, BlockRegistry.GetType(BlockId.Water)).Darkened(0.35f);
        _iceColor = GetTileColor(sheet, BlockRegistry.GetType(BlockId.Ice));
        foreach (BiomeDefinition biome in biomes.All)
        {
            Color color = GetTileColor(sheet, biome.SurfaceBlock);
            BlockType? leaves = biome.TreeSpecies[0].LeavesBlock;
            if (leaves != null)
            {
                color = color.Lerp(GetTileColor(sheet, leaves), (float)(biome.TreeDensity * LeavesTint));
            }
            _colorByBiomeId[biome.Id] = color;
        }
    }

    private static Color GetTileColor(Image sheet, BlockType block)
    {
        int tileSize = sheet.GetWidth() / TilesPerRow;
        int layer = block.FaceTextureLayers[BlockFace.Top];
        Image tile = sheet.GetRegion(new Rect2I(new Vector2I(layer % TilesPerRow, layer / TilesPerRow) * tileSize, Vector2I.One * tileSize));
        Color sum = Colors.Black;
        int opaqueCount = 0;
        for (int y = 0; y < tileSize; y += 4)
        {
            for (int x = 0; x < tileSize; x += 4)
            {
                Color pixel = tile.GetPixel(x, y);
                if (pixel.A > 0.5f)
                {
                    sum += pixel;
                    opaqueCount += 1;
                }
            }
        }
        return new Color(sum.R / opaqueCount, sum.G / opaqueCount, sum.B / opaqueCount);
    }
}
