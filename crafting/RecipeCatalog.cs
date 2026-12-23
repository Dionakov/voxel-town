using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Every recipe of the game, in the order to show them.</summary>
public class RecipeCatalog(IEnumerable<Recipe> recipes)
{
    private const string DataDir = "res://crafting/data";

    public IReadOnlyList<Recipe> All { get; } = recipes.OrderBy(recipe => recipe.Order).ToList();

    public static RecipeCatalog Load() => new(DataFolder.Load<Recipe>(DataDir));
}
