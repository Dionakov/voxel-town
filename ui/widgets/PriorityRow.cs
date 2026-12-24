using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one duty in a PriorityList.</summary>
public partial class PriorityRow : HBoxContainer
{
    private const int IconSize = 24;
    private const float RankWidth = 30.0f;
    private const int ShownNames = 3;

    private readonly Label _rank = Widgets.Text(color: Widgets.Muted);
    private readonly TextureRect _icon = Widgets.Icon(null, IconSize);
    private readonly Label _name = Widgets.Text();
    private readonly Label _note = Widgets.Paragraph("", Widgets.SmallFontSize);
    private readonly Label _stock = Widgets.Text();
    private readonly Button _first;
    private readonly Button _up;
    private readonly Button _down;
    private int _index;

    /// <param name="move">Moves the duty with that id to a position in the list, counted from 0.</param>
    public PriorityRow(string dutyId, Action<string, int> move)
    {
        _rank.CustomMinimumSize = new Vector2(RankWidth, 0.0f);
        _first = Widgets.Button("First", () => move(dutyId, 0));
        _up = Widgets.Button("Up", () => move(dutyId, _index - 1));
        _down = Widgets.Button("Down", () => move(dutyId, _index + 1));
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(_name);
        texts.AddChild(_note);
        this.Row(_rank, _icon, texts.Expand(), _stock, _first, _up, _down);
    }

    public void Update(Duty duty, int index, int count, IReadOnlyList<Villager> workers, Texture2D? icon)
    {
        _index = index;
        _rank.Text = $"{index + 1}.";
        _icon.Texture = icon;
        _name.Text = duty.Name;
        _stock.Text = duty.Task == null ? Widgets.Count(duty.Wanted, "site") : $"{duty.Stock} of {duty.Wanted}";
        _stock.AddThemeColorOverride("font_color", duty.IsToDo ? Colors.White : Widgets.Good);
        _first.Disabled = index == 0;
        _up.Disabled = index == 0;
        _down.Disabled = index == count - 1;
        (_note.Text, Color color) = Describe(duty, workers);
        _note.AddThemeColorOverride("font_color", color);
        _note.Visible = _note.Text != "";
    }

    /// <summary>Describes who works on the duty, or why nobody does.</summary>
    private static (string Text, Color Color) Describe(Duty duty, IReadOnlyList<Villager> workers)
    {
        List<string> names = workers.Where(villager => villager.Worker.DutyId == duty.Id).Select(villager => villager.Person.Name).ToList();
        if (names.Count > 0)
            return (names.Count > ShownNames ? $"{names.Count} people at it" : $"Now: {string.Join(", ", names)}", Widgets.Good);
        if (!duty.IsToDo)
            return ("Enough for now", Widgets.Muted);
        string? obstacle = workers.Select(villager => villager.Worker.Obstacles.GetValueOrDefault(duty.Id)).FirstOrDefault(reason => reason != null);
        return (obstacle ?? "", Widgets.Idle);
    }
}
