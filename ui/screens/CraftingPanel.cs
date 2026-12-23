using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>The recipes, above the bag.</summary>
[GlobalClass]
public partial class CraftingPanel : PanelContainer
{
    private readonly List<RecipeRow> _rows = [];
    private bool _isStale;

    /// <summary>Call once.</summary>
    public void Setup(RecipeCatalog recipes, Crafter crafter, Inventory inventory, ItemCatalog items)
    {
        GridContainer grid = new() { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 24);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (Recipe recipe in recipes.All)
        {
            RecipeRow row = new(recipe, crafter, inventory, items);
            _rows.Add(row);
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
        foreach (RecipeRow row in _rows)
        {
            row.Refresh();
        }
    }
}
