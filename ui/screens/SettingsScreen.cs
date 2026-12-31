using System;
using Godot;

namespace VoxelTown;

/// <summary>Lets the player change the settings. Each change applies at once.</summary>
public partial class SettingsScreen : PanelScreen
{
    private const int MetersPerChunk = ChunkData.ChunkSize;

    private readonly SettingsStore _store;

    /// <param name="sceneViewDistance">The view distance used until the player chooses one, in chunks.</param>
    public SettingsScreen(SettingsStore store, int sceneViewDistance) : base(new Vector2(620.0f, 0.0f))
    {
        _store = store;
        Title = "Settings";
        ProcessMode = ProcessModeEnum.Always;
        GameSettings current = store.Current;
        VBoxContainer rows = new VBoxContainer().Row(
            Widgets.Heading("Controls"),
            CreateSlider("Mouse speed", GameSettings.MouseSpeedRange, current.MouseSpeed, FormatPercent, (settings, value) => settings with { MouseSpeed = value }),
            Widgets.Heading("Picture"),
            CreateSlider("Field of view", GameSettings.FieldOfViewRange, current.FieldOfView, value => $"{value:0}°", (settings, value) => settings with { FieldOfView = value }),
            CreateSlider(
                "View distance",
                GameSettings.ViewDistanceRange,
                current.ViewDistance ?? sceneViewDistance,
                value => $"{value * MetersPerChunk:0} m",
                (settings, value) => settings with { ViewDistance = (int)value },
                "Shorter is smoother"),
            CreateSlider("Text and button size", GameSettings.InterfaceScaleRange, current.InterfaceScale, FormatPercent, (settings, value) => settings with { InterfaceScale = value }),
            CreateSwitch("Full screen", current.IsFullscreen, (settings, isOn) => settings with { IsFullscreen = isOn }),
            CreateSwitch("V-Sync", current.IsVsyncOn, (settings, isOn) => settings with { IsVsyncOn = isOn }, "Follow the frame rate of the screen"),
            Widgets.Heading("Sound"),
            CreateSlider("Volume", GameSettings.SoundVolumeRange, current.SoundVolume, FormatPercent, (settings, value) => settings with { SoundVolume = value }));
        rows.AddThemeConstantOverride("separation", 12);
        Content.AddChild(rows);
    }

    protected override void OnClosed() => _store.Save();

    private Control CreateSlider(string name, NumberRange range, double value, Func<double, string> format, Func<GameSettings, double, GameSettings> change, string hint = "")
    {
        Label shown = Widgets.Text(format(value));
        shown.CustomMinimumSize = new Vector2(64.0f, 0.0f);
        shown.HorizontalAlignment = HorizontalAlignment.Right;
        HSlider slider = Widgets.Slider(range, value, newValue => shown.Text = format(newValue));
        // Only apply the value when the slider is released, because the interface would change size under the mouse.
        slider.DragEnded += _ => Apply();
        slider.ValueChanged += _ =>
        {
            if (!Input.IsMouseButtonPressed(MouseButton.Left))
            {
                Apply();
            }
        };
        return new HBoxContainer { TooltipText = hint }.Row(Widgets.Text(name).Expand(), slider, shown);

        void Apply() => _store.Change(change(_store.Current, slider.Value));
    }

    private Control CreateSwitch(string name, bool isOn, Func<GameSettings, bool, GameSettings> change, string hint = "")
    {
        CheckButton button = new() { ButtonPressed = isOn, FocusMode = FocusModeEnum.None };
        button.Toggled += isPressed => _store.Change(change(_store.Current, isPressed));
        return new HBoxContainer { TooltipText = hint }.Row(Widgets.Text(name).Expand(), button);
    }

    private static string FormatPercent(double value) => $"{value * 100.0:0}%";
}
