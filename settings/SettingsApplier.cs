using System;
using Godot;

namespace VoxelTown;

/// <summary>Applies the settings to the camera, the window and the world.</summary>
public class SettingsApplier
{
    /// <summary>The view distance set in the scene, in chunks.</summary>
    public int SceneViewDistance { get; }

    private readonly World _world;
    private readonly FirstPersonCamera _camera;
    private readonly Window _window;
    private readonly Action _viewDistanceChanged;
    /// <summary>
    /// The settings that the game has now. Only settings that differ from them are applied. A playtest can thus turn
    /// V-Sync off without this class turning it on again.
    /// </summary>
    private GameSettings _applied;

    /// <summary>Applies the settings for the first time. Create it before the world starts.</summary>
    /// <param name="viewDistanceChanged">Called when the player changes the view distance, but not for the value that the game starts with.</param>
    public SettingsApplier(SettingsStore store, World world, FirstPersonCamera camera, Window window, Action viewDistanceChanged)
    {
        _world = world;
        _camera = camera;
        _window = window;
        _viewDistanceChanged = viewDistanceChanged;
        _applied = new GameSettings();
        SceneViewDistance = world.LoadRadius;
        world.LoadRadius = store.Current.ViewDistance ?? SceneViewDistance;
        Apply(store.Current with { ViewDistance = null });
        _applied = store.Current;
        store.Changed += Apply;
    }

    private void Apply(GameSettings settings)
    {
        _camera.MouseSpeed = settings.MouseSpeed;
        _window.ContentScaleFactor = (float)settings.InterfaceScale;
        if (settings.FieldOfView != _applied.FieldOfView)
        {
            _camera.ChangeFov(settings.FieldOfView);
        }
        if (settings.IsFullscreen != _applied.IsFullscreen)
        {
            _window.Mode = settings.IsFullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
        }
        if (settings.IsVsyncOn != _applied.IsVsyncOn)
        {
            DisplayServer.WindowSetVsyncMode(settings.IsVsyncOn ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        }
        if (settings.ViewDistance != _applied.ViewDistance)
        {
            _world.ChangeLoadRadius(settings.ViewDistance ?? SceneViewDistance);
            _viewDistanceChanged();
        }
        _applied = settings;
    }
}
