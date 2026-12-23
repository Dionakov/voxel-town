using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace VoxelTown;

/// <summary>Every biome of a world, and where each one goes on the grid of landforms and climates.</summary>
public class BiomeCatalog
{
    /// <summary>In id order.</summary>
    public IReadOnlyList<BiomeDefinition> All { get; }

    public BiomeCatalog(IEnumerable<BiomeDefinition> biomes)
    {
        All = biomes.OrderBy(biome => biome.Id).ToList();
        Debug.Assert(All.DistinctBy(biome => biome.Id).Count() == All.Count, "Two biomes have the same id");
    }

    /// <summary>
    /// The biomes by landform * climateCount + climate. A biome without climates fills the cells of its
    /// landform that no other biome claims.
    /// </summary>
    public BiomeDefinition[] BuildGrid(int landformCount, int climateCount) =>
        Enumerable.Range(0, landformCount * climateCount)
            .Select(cell => PickForCell(cell / climateCount, cell % climateCount))
            .ToArray();

    private BiomeDefinition PickForCell(int landform, int climate)
    {
        List<BiomeDefinition> ofLandform = All.Where(biome => biome.Landform == landform).ToList();
        List<BiomeDefinition> claiming = ofLandform.Where(biome => biome.Climates.Contains(climate)).ToList();
        Debug.Assert(claiming.Count <= 1, $"Several biomes claim landform {landform}, climate {climate}");
        BiomeDefinition? picked = claiming.FirstOrDefault() ?? ofLandform.FirstOrDefault(biome => biome.Climates.Length == 0);
        Debug.Assert(picked != null, $"Landform {landform} needs a biome with no climates, to fill the gaps");
        return picked;
    }
}
