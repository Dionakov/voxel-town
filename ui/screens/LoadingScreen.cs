using System;
using Godot;

namespace VoxelTown;

/// <summary>Hides the world while it loads, and shows something useful to read.</summary>
public partial class LoadingScreen : CanvasLayer
{
    private const float TipWidth = 700.0f;
    private const int Separation = 16;
    private static readonly Color BackgroundShade = new(0.3f, 0.3f, 0.32f);

    private readonly Label _tip = Widgets.Paragraph("");

    private int LoadingStartTimeUs { get; set; }

    public override void _Ready()
    {
        TextureRect background = new()
        {
            Texture = GD.Load<Texture2D>("res://ui/title/background.jpg"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            SelfModulate = BackgroundShade,
        };
        background.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _tip.CustomMinimumSize = new Vector2(TipWidth, 0.0f);
        _tip.HorizontalAlignment = HorizontalAlignment.Center;
        Label title = Widgets.Title("Loading the world");
        title.HorizontalAlignment = HorizontalAlignment.Center;
        VBoxContainer texts = new VBoxContainer().Row(title, _tip);
        texts.AddThemeConstantOverride("separation", Separation);
        CenterContainer center = new() { Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres") };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        center.AddChild(texts);
        AddChild(background);
        AddChild(center);
        ShowTip();
    }

    /// <summary>
    /// Keeps other screens from opening while the world loads, because pausing the game would also stop the loading.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (Visible && @event is InputEventKey)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    private void OnWorldLoaded(World _)
    {
        GD.Print($"Loaded for {((long)Time.GetTicksUsec() - LoadingStartTimeUs) / 1000.0:F0}ms");
        Hide();
    }

    private void OnWorldLoading()
    {
        LoadingStartTimeUs = (int)(long)Time.GetTicksUsec();
        ShowTip();
        Show();
    }

    private void ShowTip()
    {
        string[] tips = ListTips();
        _tip.Text = tips[Random.Shared.Next(tips.Length)];
    }

    private static string[] ListTips() =>
    [
        $"Press {KeyNames.Get("toggle_keys")} to see every key.",
        "Villagers only use what is in a chest. Goods in your bag don't count.",
        "Right click a villager to see how they are, and to change their job.",
        $"Press {KeyNames.Get("toggle_town")} to see what your town makes, and what it uses.",
        "People come to live in the town when there is a free bed and enough food in the chests.",
        "Hungry or tired villagers work more slowly. Keep food in the chests.",
        $"Save a building as a design with {KeyNames.Get("toggle_designs")}, and villagers can build it again.",
        "A home is a closed room with a bed, a table, a chair and a door. Workshops can stand in the open.",
    ];
}
