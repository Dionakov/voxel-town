using System;
using Godot;

namespace VoxelTown;

/// <summary>Stops the game, to save it, leave it or change a setting.</summary>
public partial class PauseScreen : PanelScreen
{
    private readonly Label _saved = Widgets.Text(fontSize: Widgets.SmallFontSize);

    protected override string ToggleAction => "ui_cancel";

    /// <param name="save">Returns false if the world couldn't be saved.</param>
    /// <param name="quit">Also saves.</param>
    public PauseScreen(SettingsScreen settings, KeysScreen keys, Func<bool> save, Action quit) : base(new Vector2(320.0f, 0.0f), hasCloseButton: false)
    {
        Title = "Paused";
        ProcessMode = ProcessModeEnum.Always;
        _saved.HorizontalAlignment = HorizontalAlignment.Center;
        Content.Row(
            Widgets.MenuButton("Back to the game", Close),
            Widgets.MenuButton("Settings", () => settings.OpenOver(this)),
            Widgets.MenuButton("Keys", () => keys.OpenOver(this)),
            Widgets.MenuButton("Save", () => ShowSaved(save())),
            Widgets.MenuButton("Save and quit", quit),
            _saved);
    }

    protected override void OnOpened()
    {
        _saved.Text = "";
        GetTree().Paused = true;
    }

    protected override void OnClosed() => GetTree().Paused = false;

    private void ShowSaved(bool isSaved)
    {
        _saved.Text = isSaved ? "Your world is saved." : "Your world couldn't be saved.";
        _saved.AddThemeColorOverride("font_color", isSaved ? Widgets.Good : Widgets.Bad);
    }
}
