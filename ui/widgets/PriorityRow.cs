using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one duty in a PriorityList. The player drags it onto another one to put it in that place.</summary>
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
    private readonly string _dutyId;
    private readonly Action<string, int> _move;

    /// <param name="move">Moves the duty with that id to a position in the list, counted from 0.</param>
    public PriorityRow(string dutyId, Action<string, int> move)
    {
        _rank.CustomMinimumSize = new Vector2(RankWidth, 0.0f);
        _dutyId = dutyId;
        _move = move;
        MouseDefaultCursorShape = CursorShape.Drag;
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(_name);
        texts.AddChild(_note);
        this.Row(_rank, _icon, texts.Expand(), _stock);
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        PanelContainer preview = new() { ThemeTypeVariation = "KeyCap" };
        preview.AddChild(Widgets.Text(_name.Text));
        SetDragPreview(preview);
        return this;
    }

    /// <summary>Accepts only the rows of the same list.</summary>
    public override bool _CanDropData(Vector2 atPosition, Variant data) => data.Obj is PriorityRow row && row.GetParent() == GetParent();

    public override void _DropData(Vector2 atPosition, Variant data) => _move(data.As<PriorityRow>()._dutyId, GetIndex());

    public void Update(Duty duty, int index, IReadOnlyList<Villager> workers, Texture2D? icon)
    {
        _rank.Text = $"{index + 1}.";
        _icon.Texture = icon;
        _name.Text = duty.Name;
        _stock.Text = duty.Task == null ? Widgets.Count(duty.Wanted, "site") : $"{duty.Stock} of {duty.Wanted}";
        _stock.AddThemeColorOverride("font_color", duty.IsToDo ? Colors.White : Widgets.Good);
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
