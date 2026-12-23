using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;

namespace VoxelTown;

public static class BiomeRegistry
{
    public static string BaseDir { get; set; } = "res://world/generation/biomes/data";

    public static List<BiomeDefinition> Biomes { get; set; } = [];

    static BiomeRegistry()
    {
        BlockRegistry.EnsureLoaded();
        Biomes = ResourceLoader.ListDirectory(BaseDir)
            .Where(file => file.EndsWith(".tres"))
            .Select(file => GD.Load<BiomeDefinition>(BaseDir + "/" + file)).ToList();
        Biomes.Sort((a, b) => a.Id.CompareTo(b.Id));

        foreach (BiomeDefinition biome in Biomes)
        {
            Debug.Assert(Biomes.Count(other => other.Id == biome.Id) == 1, $"Two biomes have the id {biome.Id}");
        }
    }

    /// <summary>The biomes by landform * climateCount + climate.</summary>
    public static BiomeDefinition[] BuildGrid(int landformCount, int climateCount)
    {
        BiomeDefinition[] grid = new BiomeDefinition[landformCount * climateCount];
        foreach (BiomeDefinition biome in Biomes)
        {
            foreach (int climate in biome.Climates)
            {
                Debug.Assert(grid[biome.Landform * climateCount + climate] == null, $"Biome {biome.Name} claims a taken cell");
                grid[biome.Landform * climateCount + climate] = biome;
            }
        }
        foreach (BiomeDefinition biome in Biomes)
        {
            if (biome.Climates.Length > 0)
                continue;
            for (int climate = 0; climate < climateCount; climate++)
            {
                int cell = biome.Landform * climateCount + climate;
                if (grid[cell] == null)
                {
                    grid[cell] = biome;
                }
            }
        }
        Debug.Assert(!grid.Contains(null), "Each landform needs a biome with no climates, to fill the gaps");
        return grid;
    }
}
