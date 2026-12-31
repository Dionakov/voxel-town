using System;
using Godot;

namespace VoxelTown;

/// <summary>Pauses the game, and lets the player save, quit or change the settings.</summary>
public partial class PauseScreen : PanelScreen
{
    private readonly Label _saved = Widgets.Text(fontSize: Widgets.SmallFontSize);

    protected override string ToggleAction => "ui_cancel";

    /// <param name="save">Saves the world. Returns false if that fails.</param>
    /// <param name="leave">Saves the world and goes back to the title screen.</param>
    /// <param name="quit">Saves the world and quits the game.</param>
    public PauseScreen(SettingsScreen settings, KeysScreen keys, Func<bool> save, Action leave, Action quit) : base(new Vector2(320.0f, 0.0f), hasCloseButton: false)
    {
        Title = "Paused";
        ProcessMode = ProcessModeEnum.Always;
        _saved.HorizontalAlignment = HorizontalAlignment.Center;
        Button resume = Widgets.MenuButton("Resume", Close);
        resume.ThemeTypeVariation = "MainButton";
        Content.Row(
            resume,
            Widgets.MenuButton("Settings", () => settings.OpenOver(this)),
            Widgets.MenuButton("Keys", () => keys.OpenOver(this)),
            Widgets.MenuButton("Save", () => ShowSaved(save())),
            Widgets.MenuButton("Save and exit to title", leave),
            Widgets.MenuButton("Save and quit", quit),
            _saved);
    }

    protected override void OnOpened()
    {
        _saved.Hide();
        GetTree().Paused = true;
    }

    protected override void OnClosed() => GetTree().Paused = false;

    private void ShowSaved(bool isSaved)
    {
        _saved.Show();
        _saved.Text = isSaved ? "Saved" : "The world couldn't be saved";
        _saved.AddThemeColorOverride("font_color", isSaved ? Widgets.Good : Widgets.Bad);
    }
}
