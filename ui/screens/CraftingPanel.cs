using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The recipes, above the bag.</summary>
[GlobalClass]
public partial class CraftingPanel : PanelContainer
{
    private readonly List<(Recipe Recipe, RecipeRow Row)> _rows = [];
    private bool _isStale;
    private Progression _progression = null!;

    /// <summary>Call once.</summary>
    public void Setup(RecipeCatalog recipes, Crafter crafter, Inventory inventory, ItemCatalog items, Progression progression)
    {
        _progression = progression;
        GridContainer grid = new() { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 24);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (Recipe recipe in recipes.All)
        {
            RecipeRow row = new(recipe, crafter, inventory, items);
            _rows.Add((recipe, row));
            grid.AddChild(row);
        }
        ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(grid.Expand());
        AddChild(scroll);

        inventory.SlotChanged += _ => _isStale = true;
        VisibilityChanged += () => _isStale = true;
    }

    public override void _Process(double _delta)
    {
        if (!_isStale || !IsVisibleInTree())
            return;
        _isStale = false;
        foreach ((Recipe recipe, RecipeRow row) in _rows)
        {
            row.Visible = _progression.IsUnlocked(recipe);
            row.Refresh();
        }
    }
}
