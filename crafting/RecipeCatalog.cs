using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Every recipe of the game, in the order to show them.</summary>
public class RecipeCatalog(IEnumerable<Recipe> recipes)
{
    private const string DataDir = "res://crafting/data";

    public IReadOnlyList<Recipe> All { get; } = recipes.OrderBy(recipe => recipe.Order).ToList();

    /// <summary>The ones that are only found in old plans, those that help early first.</summary>
    public IReadOnlyList<Recipe> Better => All.Where(recipe => recipe.Improves != null).ToList();

    public static RecipeCatalog Load() => new(DataFolder.Load<Recipe>(DataDir));
}
