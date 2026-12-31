using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Writes the names and problems of the buildings on the map. Also shows the chests, construction sites, far places,
/// villagers, the player and the resource nodes they have found.
/// </summary>
public partial class MapLabels(Town town, FoundNodes foundNodes, Camera3D camera, Func<Vector3> getPlayerPosition) : Control
{
    private const int FontSize = 16;
    /// <summary>Smaller, so that many of them fit.</summary>
    private const int PersonFontSize = 13;
    private const int OutlineSize = 6;
    private const float LineHeight = 1.4f * FontSize;
    private const float PersonRadius = 6.0f;
    private const float PlayerRadius = 7.0f;
    /// <summary>
    /// The names and tasks of the villagers only appear when the view is smaller than this. In blocks, from the
    /// top to the bottom of the window.
    /// </summary>
    private const float NamesView = 80.0f;
    /// <summary>The same for the chests that still have room.</summary>
    private const float ChestsView = 45.0f;
    private const float ChestSize = 9.0f;
    private const float NodeRadius = 10.0f;
    /// <summary>How much darker a node is that miners can't reach.</summary>
    private const float FarNodeDarkening = 0.45f;
    /// <summary>A chest that is at least this full is shown as a warning.</summary>
    private const double NearlyFull = 0.9;

    /// <summary>How far from the edges of the screen the places outside of the view are written. The bar with the buttons covers the bottom.</summary>
    private static readonly Vector2 EdgeMargin = new(110.0f, 30.0f);
    private const float BarHeight = 170.0f;

    /// <summary>Places far away. Those outside of the view are written at the edge of the screen, in their direction.</summary>
    public IReadOnlyList<Place> FarPlaces { get; set; } = [];

    private readonly List<Rect2> _written = [];
    private Font _font = null!;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _font = GetThemeDefaultFont();
    }

    public override void _Process(double delta)
    {
        if (IsVisibleInTree())
        {
            QueueRedraw();
        }
    }

    /// <summary>Writes the most important names first, because a name that would cover another one is left out.</summary>
    public override void _Draw()
    {
        _written.Clear();
        Vector2 player = Project(getPlayerPosition());
        DrawCircle(player, PlayerRadius, Widgets.Good);
        WriteAt(player + PlayerRadius * 3.0f * Vector2.Down, "You", Widgets.Good);
        ILookup<bool, (Vector3I Position, BuildingReport Report)> buildings = town.Buildings.ListAll().ToLookup(building => IsFinishedHome(building.Report));
        foreach ((Vector3I position, BuildingReport report) in buildings[false])
        {
            WriteBuilding(position, report);
        }
        foreach (ConstructionSite site in town.Sites.All.Where(site => !site.IsRoad))
        {
            Write(site.Origin + site.Design.Size / 2, site.IsDigging ? site.Design.Name : $"{site.Design.Name}, being {(site.IsDemolition ? "taken down" : "built")}", Widgets.Idle);
        }
        foreach ((Vector3I position, Chest chest) in town.Chests.All)
        {
            DrawChest(position, chest);
        }
        DrawPeople();
        foreach ((Vector3I position, BuildingReport report) in buildings[true])
        {
            WriteBuilding(position, report);
        }
        List<Vector3I> chests = town.Chests.All.Keys.ToList();
        foreach ((Vector3I position, ResourceNodeType node) in foundNodes.All)
        {
            DrawNode(position, node, isInReach: MiningReach.Covers(chests, position));
        }
        foreach (Place place in FarPlaces)
        {
            DrawFarPlace(place);
        }
    }

    private void DrawFarPlace(Place place)
    {
        Rect2 view = new(EdgeMargin, GetViewportRect().Size - 2.0f * EdgeMargin - BarHeight * Vector2.Down);
        Vector2 center = view.GetCenter();
        Vector2 way = Project(place.Position) - center;
        float shown = Mathf.Min(1.0f, Mathf.Min(view.Size.X / 2.0f / Mathf.Abs(way.X), view.Size.Y / 2.0f / Mathf.Abs(way.Y)));
        string text = shown < 1.0f ? $"{place.Name}, {Widgets.FormatDistance(getPlayerPosition().DistanceTo(place.Position))}" : place.Name;
        WriteAt(center + shown * way, text, Widgets.Accent);
    }

    /// <summary>Draws a diamond in the color of the ore. A node far from every chest is darker, and says so.</summary>
    private void DrawNode(Vector3I position, ResourceNodeType node, bool isInReach)
    {
        Vector2 place = Project(position + (Vector3)NodeFootprint.Size / 2.0f);
        DrawDiamond(place, NodeRadius + 5.0f, Colors.Black);
        DrawDiamond(place, NodeRadius + 3.0f, isInReach ? Colors.White : Widgets.Muted);
        DrawDiamond(place, NodeRadius, isInReach ? node.CrystalColor : node.CrystalColor.Darkened(FarNodeDarkening));
        string text = isInReach ? node.Describe() : $"{node.Describe()}: no chest near";
        WriteAt(place + 1.7f * FontSize * Vector2.Down, text, isInReach ? Colors.White : Widgets.Muted);
    }

    private void DrawDiamond(Vector2 center, float radius, Color color) =>
        DrawColoredPolygon([center + radius * Vector2.Up, center + radius * Vector2.Right, center + radius * Vector2.Down, center + radius * Vector2.Left], color);

    private void WriteBuilding(Vector3I position, BuildingReport report)
    {
        if (!report.IsValid)
        {
            Write(position, $"{report.Type.Name}, not finished", Widgets.Bad);
            return;
        }
        WorkshopState? state = town.Workshops.Inspect(position, report.Type.SpecialBlock);
        Color color = state?.Activity switch
        {
            WorkshopActivity.Working => Widgets.Good,
            WorkshopActivity.Waiting => Widgets.Idle,
            WorkshopActivity.Empty => Widgets.Bad,
            _ => Colors.White,
        };
        Write(position, report.Type.Name, color);
        if (state?.Problem != null)
        {
            WriteAt(Project(position + Vector3.One / 2.0f) + LineHeight * Vector2.Down, state.Problem, color);
        }
    }

    private void DrawChest(Vector3I position, Chest chest)
    {
        double fullness = 1.0 - (double)chest.FreeSpace / Chest.Capacity;
        Color color = chest.FreeSpace == 0 ? Widgets.Bad : fullness >= NearlyFull ? Widgets.Idle : Colors.White;
        Vector2 place = Project(position + Vector3.One / 2.0f);
        Rect2 square = new(place - ChestSize / 2.0f * Vector2.One, ChestSize * Vector2.One);
        DrawRect(square.Grow(1.0f), Colors.Black);
        DrawRect(square, color);
        if (fullness >= NearlyFull || camera.Size <= ChestsView)
        {
            WriteAt(place + 1.5f * FontSize * Vector2.Up, chest.FreeSpace == 0 ? "Chest is full" : $"Chest, {fullness * 100.0:0}% full", color);
        }
    }

    private static bool IsFinishedHome(BuildingReport report) => report.IsValid && report.Type.SpecialBlock == Recruiter.BedKey;

    /// <summary>
    /// Starts with whoever is closest to the mouse. In a crowd, not every text has room, so the player can point at somebody to read theirs.
    /// </summary>
    private void DrawPeople()
    {
        Vector2 mouse = GetLocalMousePosition();
        foreach (Villager villager in town.Villagers.All.Where(villager => villager.Visible).OrderBy(villager => Project(villager.Position).DistanceSquaredTo(mouse)))
        {
            DrawPerson(villager);
        }
    }

    private void DrawPerson(Villager villager)
    {
        Vector2 place = Project(villager.Position);
        DrawCircle(place, PersonRadius + 1.0f, Colors.Black);
        DrawCircle(place, PersonRadius, town.Crews.FindFor(villager.Worker)?.Color ?? Colors.White);
        if (camera.Size <= NamesView)
        {
            Color color = villager.Worker.IsBusy ? Colors.White : Widgets.Idle;
            string text = villager.Worker.Status == "" ? villager.Person.Name : $"{villager.Person.Name}: {villager.Worker.Status}";
            float width = _font.GetStringSize(text, fontSize: PersonFontSize).X;
            WriteAt(place + (width / 2.0f + 2.0f * PersonRadius) * Vector2.Right, text, color, PersonFontSize);
        }
    }

    private void Write(Vector3I position, string text, Color color) => WriteAt(Project(position + Vector3.One / 2.0f), text, color);

    /// <summary>Writes a text centered on that point.</summary>
    private void WriteAt(Vector2 place, string text, Color color, int fontSize = FontSize)
    {
        Vector2 size = _font.GetStringSize(text, fontSize: fontSize);
        Rect2 area = new(place - size / 2.0f, size);
        if (_written.Any(other => other.Intersects(area)))
            return;
        _written.Add(area);
        Vector2 start = place + new Vector2(-size.X / 2.0f, size.Y / 4.0f);
        DrawStringOutline(_font, start, text, fontSize: fontSize, size: OutlineSize, modulate: Colors.Black);
        DrawString(_font, start, text, fontSize: fontSize, modulate: color);
    }

    private Vector2 Project(Vector3 position) => camera.UnprojectPosition(position);
}
