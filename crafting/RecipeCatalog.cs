using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Every recipe of the game, in the order to show them.</summary>
public class RecipeCatalog(IEnumerable<Recipe> recipes)
{
    private const string DataDir = "res://crafting/data";

    public IReadOnlyList<Recipe> All { get; } = recipes.OrderBy(recipe => recipe.Order).ToList();

    /// <summary>The recipes that the player can only learn from old plans, in the order in which they are found.</summary>
    public IReadOnlyList<Recipe> Better => All.Where(recipe => recipe.Improves != null).ToList();

    public static RecipeCatalog Load() => new(DataFolder.Load<Recipe>(DataDir));
}
