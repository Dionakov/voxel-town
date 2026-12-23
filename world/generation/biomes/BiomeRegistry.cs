using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

public static class BiomeRegistry
{
    public static string BaseDir { get; set; } = "res://world/generation/biomes/data";

    public static List<BiomeDefinition> Biomes { get; set; } = [];
    /// <summary>Indexed by id: null where no biome has that id.</summary>
    private static BiomeDefinition[] _biomesById = [];

    static BiomeRegistry()
    {
        BlockRegistry.EnsureLoaded();
        Biomes = ResourceLoader.ListDirectory(BaseDir)
            .Where(file => file.EndsWith(".tres"))
            .Select(file => GD.Load<BiomeDefinition>(BaseDir + "/" + file)).ToList();
        Biomes.Sort((a, b) => a.Id.CompareTo(b.Id));

        _biomesById = new BiomeDefinition[Biomes[^1].Id + 1];
        foreach (BiomeDefinition biome in Biomes)
        {
            Debug.Assert(_biomesById[biome.Id] == null, $"Cannot register biome {biome.Name} because id {biome.Id} is already taken");
            _biomesById[biome.Id] = biome;
        }
    }

    public static BiomeDefinition GetBiome(int id) => _biomesById[id];

    /// <summary>Biome ids by landform * climateCount + climate.</summary>
    public static int[] BuildGrid(int landformCount, int climateCount)
    {
        int[] grid = new int[landformCount * climateCount];
        Array.Fill(grid, -1);
        foreach (BiomeDefinition biome in Biomes)
        {
            foreach (int climate in biome.Climates)
            {
                Debug.Assert(grid[biome.Landform * climateCount + climate] == -1, $"Biome {biome.Name} claims a taken cell");
                grid[biome.Landform * climateCount + climate] = biome.Id;
            }
        }
        foreach (BiomeDefinition biome in Biomes)
        {
            if (biome.Climates.Length > 0)
                continue;
            for (int climate = 0; climate < climateCount; climate++)
            {
                int cell = biome.Landform * climateCount + climate;
                if (grid[cell] == -1)
                {
                    grid[cell] = biome.Id;
                }
            }
        }
        Debug.Assert(!grid.Contains(-1), "Each landform needs a biome with no climates, to fill the gaps");
        return grid;
    }
}
