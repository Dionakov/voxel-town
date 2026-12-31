using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows the saved designs, the materials of the selected one, and the construction sites.</summary>
public partial class DesignsScreen : PanelScreen
{
    private const int IconSize = 32;
    private const float ProgressHeight = 8.0f;

    private readonly DesignBook _designs;
    private readonly Town _town;
    private readonly Inventory _inventory;
    private readonly ItemCatalog _items;
    private readonly Func<Building?> _findBuilding;
    private readonly Func<bool> _canOpen;
    private readonly VBoxContainer _list = new();
    private readonly VBoxContainer _details = new();
    private readonly LineEdit _name;
    private readonly LineEdit _category;
    private readonly HBoxContainer _actions = new();
    private readonly Button _share;
    private readonly VBoxContainer _names = new() { Visible = false };
    private readonly IReadOnlyList<BuildingType> _buildingTypes = BuildingInspector.LoadTypes();
    private MaterialChoice? _chosen;
    private bool _isCopied;
    private bool _isPasteRefused;

    public event Action<Building>? CopyAsked;
    public event Action? CopyPartAsked;
    public event Action<BuildingDesign>? PlaceAsked;
    public event Action? DigAsked;
    public event Action<ShapeKind>? ShapeAsked;

    protected override string ToggleAction => "toggle_designs";
    protected override bool CanToggle => _canOpen();

    /// <param name="findBuilding">Returns the building where the player stands or that they look at.</param>
    /// <param name="canOpen">Returns false while the key that opens this screen is used for something else.</param>
    public DesignsScreen(DesignBook designs, Town town, Inventory inventory, ItemCatalog items, Func<Building?> findBuilding, Func<bool> canOpen) : base(new Vector2(1000.0f, 540.0f))
    {
        _designs = designs;
        _town = town;
        _inventory = inventory;
        _items = items;
        _findBuilding = findBuilding;
        _canOpen = canOpen;
        Title = "Designs";
        HBoxContainer columns = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
        _name = Widgets.Field(BuildingDesign.MaxNameLength, text => Change(design => design with { Name = OrDefault(text, "No name") }));
        _category = Widgets.Field(BuildingDesign.MaxNameLength, text => Change(design => design with { Category = OrDefault(text, "Other") }));
        // The rest of the details is created again at each refresh, which would interrupt the typing.
        _names.Row(
            new HBoxContainer().Row(Widgets.Text("Name"), _name),
            new HBoxContainer().Row(Widgets.Text("Category"), _category, CreateCategoryMenu()));
        _share = Widgets.Button("", Share);
        _share.TooltipText = "Copy the design as text, to paste it in a message";
        _actions.Row(Widgets.MainButton("Place", Place).Expand(), _share, Widgets.Button("Delete", Delete));
        ScrollContainer details = Widgets.Scroll(_details);
        details.SizeFlagsVertical = SizeFlags.ExpandFill;
        columns.Row(Widgets.Scroll(_list), new VSeparator(), new VBoxContainer().Row(_names, details, _actions).Expand());
        Content.AddChild(columns);
    }

    protected override void OnOpened()
    {
        base.OnOpened();
        _isCopied = false;
        _isPasteRefused = false;
    }

    protected override void Refresh()
    {
        _list.Clear();
        _list.Row([Widgets.Heading("Plan"), CreateTools(), new HSeparator(), .. ListDesigns(), new HSeparator(), .. ListSites()]);
        _details.Clear();
        _details.Row([.. ListDetails()]);
        _actions.Visible = _chosen != null;
        _share.Text = _isCopied ? "Copied" : "Share";
    }

    private static string OrDefault(string text, string defaultText) => string.IsNullOrWhiteSpace(text) ? defaultText : text.Trim();

    /// <summary>Changes the name or the category of the chosen design.</summary>
    private void Change(Func<BuildingDesign, BuildingDesign> change)
    {
        if (_chosen is not MaterialChoice chosen)
            return;
        BuildingDesign changed = change(chosen.Original);
        _designs.Replace(chosen.Original, changed);
        chosen.Original = changed;
        _isCopied = false;
        RefreshSoon();
    }

    /// <summary>A menu of the categories that exist, so that the player doesn't have to type them again.</summary>
    private MenuButton CreateCategoryMenu()
    {
        MenuButton menu = new() { Text = "Pick", Flat = false, ThemeTypeVariation = "Button", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        PopupMenu popup = menu.GetPopup();
        menu.AboutToPopup += () =>
        {
            popup.Clear();
            foreach (IGrouping<string, BuildingDesign> category in _designs.ByCategory)
            {
                popup.AddItem(category.Key);
            }
        };
        popup.IndexPressed += index =>
        {
            _category.Text = popup.GetItemText((int)index);
            Change(design => design with { Category = _category.Text });
        };
        return menu;
    }

    /// <summary>The buttons that plan something without a saved design.</summary>
    private HBoxContainer CreateTools()
    {
        return new HBoxContainer().Row(
        [
            .. Enum.GetValues<ShapeKind>().Select(kind => CreateTool(kind.ToString(), "Made of the block in your hand", () => ShapeAsked?.Invoke(kind))),
            CreateTool("Dig", "Flatten a zone of ground, or get its blocks", () => DigAsked?.Invoke()),
            CreateTool("Copy", "Copy a part of what is built, such as a wall", () => CopyPartAsked?.Invoke()),
        ]);

        Button CreateTool(string text, string hint, Action act)
        {
            Button button = Widgets.Button(text, () =>
            {
                Close();
                act();
            });
            button.TooltipText = hint;
            return button;
        }
    }

    private Button CreateSaveButton()
    {
        Building? building = _findBuilding();
        Button button = Widgets.Button(building == null ? "Save" : $"Save this {building.Type.Name.ToLower()}", () =>
        {
            Close();
            CopyAsked?.Invoke(building!);
        });
        button.Disabled = building == null;
        button.TooltipText = building == null ? "Look at a finished building or stand inside it, then open this screen" : "";
        return button;
    }

    private Button CreatePasteButton()
    {
        Button button = Widgets.Button("Paste", Paste);
        button.TooltipText = "Add a design that another player shared as text";
        return button;
    }

    private void Paste()
    {
        BuildingDesign? design = DesignText.Read(DisplayServer.ClipboardGet(), _items, _buildingTypes);
        _isPasteRefused = design == null;
        if (design != null)
        {
            _designs.Add(design);
            Choose(design);
        }
        RefreshSoon();
    }

    private IEnumerable<Control> ListDesigns()
    {
        yield return new HBoxContainer().Row(Widgets.Heading("Saved designs").Expand(), CreateSaveButton(), CreatePasteButton());
        if (_isPasteRefused)
        {
            yield return Wrapped("What you copied isn't a design. Copy the whole text that starts with \"VoxelTownDesign\", then paste again.", Widgets.Bad);
        }
        if (_designs.All.Count == 0)
        {
            yield return Wrapped("None yet. Look at a finished building to save it.");
        }
        foreach (IGrouping<string, BuildingDesign> category in _designs.ByCategory)
        {
            yield return Wrapped(category.Key);
            foreach (BuildingDesign design in category)
            {
                yield return CreateDesignButton(design);
            }
        }
    }

    private Button CreateDesignButton(BuildingDesign design)
    {
        Button button = Widgets.Button(design.Name, () => Choose(design));
        button.ToggleMode = true;
        button.ButtonPressed = _chosen?.Original == design;
        button.Alignment = HorizontalAlignment.Left;
        return button;
    }

    private void Choose(BuildingDesign design)
    {
        _chosen = new MaterialChoice(design);
        _name.Text = design.Name;
        _category.Text = design.Category;
        _names.Show();
        _isCopied = false;
        RefreshSoon();
    }

    private void Delete()
    {
        _designs.Remove(_chosen!.Original);
        _chosen = null;
        _names.Hide();
        RefreshSoon();
    }

    private void Place()
    {
        Close();
        PlaceAsked?.Invoke(_chosen!.Result);
    }

    private void Share()
    {
        DisplayServer.ClipboardSet(DesignText.Write(_chosen!.Result));
        _isCopied = true;
        RefreshSoon();
    }

    private IEnumerable<Control> ListSites()
    {
        yield return Widgets.Heading("Construction sites");
        if (_town.Sites.All.Count == 0)
        {
            yield return Wrapped("None");
        }
        else if (_town.Villagers.All.All(villager => !villager.Worker.Jobs.Any(job => job is Jobs.Builder or Jobs.Any)))
        {
            yield return Wrapped($"No builder. Give somebody the job in the town screen ({KeyNames.Get("toggle_town")}).", Widgets.Bad);
        }
        foreach (ConstructionSite site in _town.Sites.All.Where(site => !site.IsRoad))
        {
            yield return site.IsDemolition || site.IsDigging ? CreateClearingRow(site) : CreateSiteRow(site.Design.Name, [site]);
        }
        foreach (IGrouping<string, ConstructionSite> parts in _town.Sites.All.Where(site => site.IsRoad).GroupBy(site => site.Design.Name))
        {
            yield return CreateSiteRow(parts.Key, parts.ToList());
        }
    }

    private Control CreateSiteRow(string name, IReadOnlyList<ConstructionSite> sites)
    {
        IReadOnlyList<SiteSupply> supplies = _town.Supplies.List(sites);
        int total = sites.Sum(site => site.Design.CountBlocks().Values.Sum());
        VBoxContainer texts = new();
        int built = total - supplies.Sum(supply => supply.Count);
        ProgressBar progress = new() { ShowPercentage = false, MaxValue = total, Value = built, CustomMinimumSize = new Vector2(0.0f, ProgressHeight) };
        texts.Row([new HBoxContainer().Row(Widgets.Text(name).Expand(), Widgets.Text($"{built} / {total}")), progress, .. ListSupplies(supplies)]);
        texts.AddThemeConstantOverride("separation", 2);
        return new HBoxContainer().Row(texts.Expand(), CreateCancelButton(sites));
    }

    private static IEnumerable<Control> ListSupplies(IReadOnlyList<SiteSupply> supplies)
    {
        foreach (IGrouping<SiteSupplyState, SiteSupply> group in supplies.GroupBy(supply => supply.State))
        {
            (string title, Color color) = group.Key switch
            {
                SiteSupplyState.Ready => ("Ready", Widgets.Good),
                SiteSupplyState.CanBeMade => ("Can be made", Widgets.Good),
                SiteSupplyState.Waiting => ("On its way", Widgets.Muted),
                _ => ("Blocked", Widgets.Bad),
            };
            // What is ready needs no explanation, so it fits on one line.
            yield return Wrapped($"{title}: {string.Join(group.Key == SiteSupplyState.Ready ? ", " : "\n", group.Select(supply => supply.Describe()))}", color);
        }
    }

    private Control CreateClearingRow(ConstructionSite site)
    {
        string left = _town.Sites.FindTodo(site) is SiteTodo todo ? $"{todo.ToClear.Count} blocks left" : "too far away";
        return new HBoxContainer().Row(Widgets.Text($"{(site.IsDigging ? site.Design.Name : $"Taking down the {site.Design.Name.ToLower()}")}: {left}").Expand(), CreateCancelButton([site]));
    }

    private Button CreateCancelButton(IReadOnlyList<ConstructionSite> sites) => Widgets.Button("Cancel", () =>
    {
        foreach (ConstructionSite site in sites)
        {
            _town.Sites.Cancel(site);
        }
        RefreshSoon();
    });

    private IEnumerable<Control> ListDetails()
    {
        if (_chosen is not MaterialChoice chosen)
        {
            yield return Wrapped("Choose a design to change its materials and place it");
            yield break;
        }
        Vector3I size = chosen.Original.Size;
        yield return Widgets.Text($"{size.X} × {size.Z} blocks, {size.Y} high", color: Widgets.Muted);
        foreach ((BlockType material, int count) in chosen.Original.CountBlocks().OrderByDescending(entry => entry.Value))
        {
            yield return CreateMaterialRow(chosen, material, count);
        }
        yield return Widgets.Heading("In the town");
        foreach (Control row in ListSupplies(_town.Supplies.List(ListBlocks(chosen.Result))))
        {
            yield return row;
        }
    }

    private static IEnumerable<BlockType> ListBlocks(BuildingDesign design) =>
        design.CountBlocks().SelectMany(entry => Enumerable.Repeat(entry.Key, entry.Value));

    private Control CreateMaterialRow(MaterialChoice chosen, BlockType material, int count)
    {
        ItemDefinition item = _items.FindFor(chosen.GetReplacement(material))!;
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text($"{item.DisplayName} ×{count}"));
        texts.AddChild(Widgets.Text($"Chests {_town.Chests.CountOf(item)}, bag {_inventory.CountOf(item)}", Widgets.SmallFontSize, Widgets.Muted));
        HBoxContainer row = new HBoxContainer().Row(Widgets.Icon(item.Icon, IconSize), texts.Expand());
        return MaterialChoice.IsMaterial(material)
            ? row.Row(Widgets.Button("<", () => Swap(chosen, material, -1)), Widgets.Button(">", () => Swap(chosen, material, 1)))
            : row;
    }

    private void Swap(MaterialChoice chosen, BlockType material, int offset)
    {
        IEnumerable<ItemDefinition> owned = _inventory.ListItems().Concat(_town.Chests.All.Values.SelectMany(chest => chest.Counts.Keys));
        chosen.Change(material, offset, owned.Select(item => item.Block).OfType<BlockType>());
        _isCopied = false;
        RefreshSoon();
    }

    private static Label Wrapped(string text, Color? color = null)
    {
        Label label = Widgets.Text(text, Widgets.SmallFontSize, color ?? Widgets.Muted);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label.Expand();
    }
}
