using System;
using Godot;

namespace VoxelTown;

/// <summary>Shows the AimHint of the aimed block under the crosshair.</summary>
public partial class AimHintPanel : VBoxContainer
{
    private const float DistanceToCrosshair = 28.0f;

    private readonly Func<AimHint?> _getHint;
    private AimHint? _shown;

    public AimHintPanel(Func<AimHint?> getHint)
    {
        _getHint = getHint;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.End;
        OffsetTop = DistanceToCrosshair;
        AddThemeConstantOverride("separation", 2);
    }

    public override void _Process(double delta)
    {
        AimHint? hint = _getHint();
        if (hint == _shown)
            return;
        _shown = hint;
        this.Clear();
        if (hint == null)
            return;
        VBoxContainer lines = new();
        lines.AddThemeConstantOverride("separation", 2);
        lines.AddChild(CreateLine(hint.Name));
        if (hint.Detail != "")
        {
            lines.AddChild(CreateLine(hint.Detail, Widgets.Muted));
        }
        AddAction("place_block", hint.UseText);
        AddAction("break_block", hint.BreakText);
        if (hint.Problem != "")
        {
            lines.AddChild(CreateLine(hint.Problem, Widgets.Bad));
        }
        AddChild(Widgets.Note(lines));

        void AddAction(string action, string text)
        {
            if (text != "")
            {
                lines.AddChild(new HBoxContainer { Alignment = AlignmentMode.Center }.Row(Widgets.KeyCap(KeyNames.Get(action)), Widgets.Text(text)));
            }
        }
    }

    private static Label CreateLine(string text, Color? color = null)
    {
        Label line = Widgets.Text(text, color: color);
        line.HorizontalAlignment = HorizontalAlignment.Center;
        return line;
    }
}
