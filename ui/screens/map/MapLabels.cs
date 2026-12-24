using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Writes on the map: the buildings, the construction sites, the people, the flags and the player.</summary>
public partial class MapLabels(Towns towns, Camera3D camera, Func<Vector3> getPlayerPosition) : Control
{
    private const int FontSize = 16;
    private const int OutlineSize = 6;
    private const float PersonRadius = 4.0f;
    private const float PlayerRadius = 7.0f;
    /// <summary>In blocks from the top to the bottom of the window. The names of the people only fit on a closer view.</summary>
    private const float NamesView = 45.0f;

    private readonly List<Rect2> _written = [];
    private Font _font = null!;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _font = GetThemeDefaultFont();
    }

    public override void _Process(double _delta)
    {
        if (IsVisibleInTree())
        {
            QueueRedraw();
        }
    }

    /// <summary>The names that matter most come first: a name that would cover another one is left out.</summary>
    public override void _Draw()
    {
        _written.Clear();
        Vector2 player = Project(getPlayerPosition());
        DrawCircle(player, PlayerRadius, Widgets.Good);
        WriteAt(player + PlayerRadius * 3.0f * Vector2.Down, "You", Widgets.Good);
        foreach (Town town in towns.All.Where(town => town.Flag != null))
        {
            Write(town.Flag!.Value, town.Name, Widgets.Good);
        }
        foreach (Town town in towns.All)
        {
            foreach ((Vector3I position, BuildingReport report) in town.Buildings.ListAll())
            {
                Write(position, report.IsValid ? report.Type.Name : $"{report.Type.Name}, not finished", report.IsValid ? Colors.White : Widgets.Bad);
            }
            foreach (ConstructionSite site in town.Sites.All.Where(site => !site.IsRoad))
            {
                Write(site.Origin + site.Design.Size / 2, $"{site.Design.Name}, being {(site.IsDemolition ? "taken down" : "built")}", Widgets.Idle);
            }
            foreach (Villager villager in town.Villagers.All)
            {
                DrawPerson(villager);
            }
        }
    }

    private void DrawPerson(Villager villager)
    {
        Vector2 place = Project(villager.Position);
        Color color = villager.Worker.IsBusy ? Colors.White : Widgets.Idle;
        DrawCircle(place, PersonRadius + 1.0f, Colors.Black);
        DrawCircle(place, PersonRadius, color);
        if (camera.Size <= NamesView)
        {
            WriteAt(place + 2.0f * FontSize * Vector2.Down, villager.Person.Name, color);
        }
    }

    private void Write(Vector3I position, string text, Color color) => WriteAt(Project(position + Vector3.One / 2.0f), text, color);

    /// <summary>The middle of the text goes there.</summary>
    private void WriteAt(Vector2 place, string text, Color color)
    {
        Vector2 size = _font.GetStringSize(text, fontSize: FontSize);
        Rect2 area = new(place - size / 2.0f, size);
        if (_written.Any(other => other.Intersects(area)))
            return;
        _written.Add(area);
        Vector2 start = place + new Vector2(-size.X / 2.0f, size.Y / 4.0f);
        DrawStringOutline(_font, start, text, fontSize: FontSize, size: OutlineSize, modulate: Colors.Black);
        DrawString(_font, start, text, fontSize: FontSize, modulate: color);
    }

    private Vector2 Project(Vector3 position) => camera.UnprojectPosition(position);
}
