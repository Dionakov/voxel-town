using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>One recipe of the crafting panel: what it makes, what it takes, and a button.</summary>
public partial class RecipeRow : HBoxContainer
{
    private const int IconSize = 40;

    private readonly Recipe _recipe;
    private readonly Crafter _crafter;
    private readonly Inventory _inventory;
    private readonly ItemCatalog _items;
    private readonly TextureRect _icon;
    private readonly Label _ingredients = Widgets.Text(fontSize: Widgets.SmallFontSize);
    private readonly Button _craft;

    public RecipeRow(Recipe recipe, Crafter crafter, Inventory inventory, ItemCatalog items)
    {
        _recipe = recipe;
        _crafter = crafter;
        _inventory = inventory;
        _items = items;
        ItemDefinition output = items.Get(recipe.OutputItemId);
        string count = recipe.OutputCount == 1 ? "" : $" ×{recipe.OutputCount}";
        _icon = Widgets.Icon(output.Icon, IconSize);
        _craft = Widgets.Button("Craft", () => crafter.Craft(recipe));
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(output.DisplayName + count));
        texts.AddChild(_ingredients);
        this.Row(_icon, texts.Expand(), _craft).Expand();
    }

    public void Refresh()
    {
        // Block icons are drawn a moment after the game starts.
        _icon.Texture = _items.Get(_recipe.OutputItemId).Icon;
        _craft.Disabled = !_crafter.CanCraft(_recipe);
        bool isStationInReach = _crafter.IsStationInReach(_recipe);
        _ingredients.Text = isStationInReach
            ? string.Join(", ", _recipe.Ingredients.Select(Describe))
            : $"At a {BlockRegistry.GetByKey(_recipe.Station).Name.ToLower()}";
        bool isPossible = isStationInReach && _crafter.HasIngredients(_recipe);
        _ingredients.AddThemeColorOverride("font_color", isPossible ? Widgets.Good : Widgets.Muted);
    }

    private string Describe(Ingredient ingredient)
    {
        ItemDefinition item = _items.Get(ingredient.ItemId);
        return $"{item.DisplayName} {_inventory.CountOf(item)}/{ingredient.Count}";
    }
}
