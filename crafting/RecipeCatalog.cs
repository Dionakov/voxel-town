using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Every recipe of the game, in the order to show them.</summary>
public class RecipeCatalog(IEnumerable<Recipe> recipes)
{
    private const string DataDir = "res://crafting/data";

    public IReadOnlyList<Recipe> All { get; } = recipes.OrderBy(recipe => recipe.Order).ToList();

    public static RecipeCatalog Load() => new(ResourceLoader.ListDirectory(DataDir)
        .Where(file => file.EndsWith(".tres"))
        .Select(file => GD.Load<Recipe>($"{DataDir}/{file}")));
}
