using Godot;

namespace VoxelTown;

/// <summary>Turns some items into others. The player and the villagers use the same recipes.</summary>
[Tool]
[GlobalClass]
public partial class Recipe : Resource
{
    [Export]
    public StringName OutputItemId { get; set; } = null!;
    [Export]
    public int OutputCount { get; set; } = 1;
    [Export]
    public Ingredient[] Ingredients { get; set; } = [];
    /// <summary>The key of the block to craft at. Empty for a recipe that needs no station.</summary>
    [Export]
    public StringName Station { get; set; } = "";
    /// <summary>How long the player or a villager works on it.</summary>
    [Export]
    public double Seconds { get; set; } = 5.0;
    /// <summary>The position in the list of recipes, lowest first.</summary>
    [Export]
    public int Order { get; set; }
    /// <summary>The filter that shows it in the list of recipes.</summary>
    [Export]
    public RecipeCategory Category { get; set; }

    /// <summary>
    /// Only for a better recipe, which the player learns from old plans: the usual recipe that it
    /// improves. Null for a usual recipe.
    /// </summary>
    [Export]
    public Recipe? Improves { get; set; }

    /// <summary>How many times to use the recipe to get at least that many items.</summary>
    public int CountBatchesFor(int count) => Mathf.CeilToInt((double)count / OutputCount);

    /// <summary>The file name without extension.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();
}

/// <summary>What a recipe is for. The .tres files store the number, so add new ones at the end.</summary>
// ReSharper disable UnusedMember.Global : the .tres files of crafting/data have them.
public enum RecipeCategory
{
    // Food and materials, such as bread, planks or nails.
    Goods,
    Workstations,
    // What walls, roofs and paths are made of.
    Building,
    // Furniture and decoration.
    Furniture,
    // Tools and transport.
    Tools,
}
