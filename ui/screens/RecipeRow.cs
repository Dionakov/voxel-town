using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one recipe: what it makes, what it needs, and buttons to make one or several.</summary>
public partial class RecipeRow : HBoxContainer
{
    private const int IconSize = 40;
    private const int IngredientIconSize = 22;
    private const int Several = 5;

    public Recipe Recipe { get; }

    private readonly Crafter _crafter;
    private readonly Inventory _inventory;
    private readonly ItemCatalog _items;
    private readonly TextureRect _icon;
    private readonly List<(Ingredient Ingredient, TextureRect Icon, Label Label)> _ingredients;
    private readonly Button _craftOne;
    private readonly Button _craftSeveral;

    public RecipeRow(Recipe recipe, Crafter crafter, Inventory inventory, ItemCatalog items)
    {
        Recipe = recipe;
        _crafter = crafter;
        _inventory = inventory;
        _items = items;
        ItemDefinition output = items.Get(recipe.OutputItemId);
        string count = recipe.OutputCount == 1 ? "" : $" ×{recipe.OutputCount}";
        _icon = Widgets.Icon(output.Icon, IconSize);
        _craftOne = Widgets.Button("Craft", () => crafter.Craft(recipe));
        _craftSeveral = Widgets.Button($"×{Several}", () => crafter.Craft(recipe, Several));
        _ingredients = recipe.Ingredients
            .Select(ingredient => (ingredient, Widgets.Icon(null, IngredientIconSize), Widgets.Text(fontSize: Widgets.SmallFontSize)))
            .ToList();
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(new HBoxContainer().Row(Widgets.Text(output.DisplayName + count), Widgets.Text(Words.FormatSeconds(recipe.Seconds), Widgets.SmallFontSize, Widgets.Muted)));
        HFlowContainer ingredients = new();
        foreach ((_, TextureRect icon, Label label) in _ingredients)
        {
            ingredients.AddChild(new HBoxContainer().Row(icon, label));
        }
        texts.AddChild(ingredients);
        this.Row(_icon, texts.Expand(), _craftOne, _craftSeveral).Expand();
    }

    public void Refresh()
    {
        // The icons of blocks are only ready a moment after the game starts, so set the icon at each refresh.
        _icon.Texture = _items.Get(Recipe.OutputItemId).Icon;
        bool canCraft = _crafter.CanCraft(Recipe);
        foreach ((Ingredient ingredient, TextureRect icon, Label label) in _ingredients)
        {
            ItemDefinition item = _items.Get(ingredient.ItemId);
            int owned = _inventory.CountOf(item);
            icon.Texture = item.Icon;
            bool isMadeFirst = canCraft && owned < ingredient.Count;
            label.Text = $"{owned}/{ingredient.Count} {item.DisplayName.ToLower()}{(isMadeFirst ? " (made first)" : "")}";
            label.AddThemeColorOverride("font_color", owned >= ingredient.Count ? Widgets.Muted : isMadeFirst ? Widgets.Idle : Widgets.Bad);
        }
        _craftOne.Disabled = !canCraft;
        _craftSeveral.Disabled = !_crafter.CanCraft(Recipe, Several);
    }
}
