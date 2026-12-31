using System;
using Godot;

namespace VoxelTown;

/// <summary>Shows one problem of the town, with a button to fix it or to see where it is.</summary>
public partial class ProblemCard : PanelContainer
{
    private const int IconSize = 24;

    private readonly Label _title = Widgets.Text();
    private readonly Label _detail = Widgets.Text(fontSize: Widgets.SmallFontSize, color: Widgets.Muted);
    private readonly TextureRect _symbol = Widgets.Symbol(Symbols.Warning, size: IconSize);
    private readonly Button _button;
    private Action _solve = () => { };

    public ProblemCard()
    {
        ThemeTypeVariation = "Card";
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _button = Widgets.Button("", () => _solve());
        _title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _detail.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(_title);
        texts.AddChild(_detail);
        AddChild(new HBoxContainer().Row(_symbol, texts.Expand(), _button));
    }

    /// <param name="buttonText">Empty for no button.</param>
    /// <param name="isFix">Whether the button solves the problem at once. Otherwise it shows more about it.</param>
    public void Update(Problem problem, string buttonText, bool isFix, Action solve)
    {
        _title.Text = problem.Title;
        _detail.Text = problem.Detail;
        TooltipText = $"{problem.Title}\n{problem.Detail}";
        _symbol.Texture = problem.Kind == ProblemKind.NoBed ? Symbols.Bed : Symbols.Warning;
        _symbol.Modulate = problem.Kind is ProblemKind.Starving or ProblemKind.RanOut ? Widgets.Bad : Widgets.Idle;
        _button.Text = buttonText;
        _button.Visible = buttonText != "";
        _button.ThemeTypeVariation = isFix ? "MainButton" : "";
        _solve = solve;
    }
}
