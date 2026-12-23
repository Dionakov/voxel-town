using System;
using Godot;

namespace VoxelTown;

/// <summary>Makes the game follow the settings.</summary>
public class SettingsApplier
{
    /// <summary>In chunks. The world reads it when it starts.</summary>
    public int SceneViewDistance { get; }

    private readonly World _world;
    private readonly FirstPersonCamera _camera;
    private readonly Window _window;
    private readonly Action _viewDistanceChanged;
    /// <summary>What the scene and the project already do: only differences are applied, so a playtest can turn V-Sync off.</summary>
    private GameSettings _applied = new();

    /// <summary>Before the world starts.</summary>
    /// <param name="viewDistanceChanged">Not called for the settings the game starts with.</param>
    public SettingsApplier(SettingsStore store, World world, FirstPersonCamera camera, Window window, Action viewDistanceChanged)
    {
        _world = world;
        _camera = camera;
        _window = window;
        _viewDistanceChanged = viewDistanceChanged;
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
