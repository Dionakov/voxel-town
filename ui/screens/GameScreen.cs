using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A screen over the game. While it's open the mouse is free, and the player can't act.</summary>
[Tool]
[GlobalClass]
public partial class GameScreen : Control
{
    /// <summary>The key that opens it. Empty for a screen that a block opens.</summary>
    protected virtual string ToggleAction => "";

    protected virtual void OnOpened() { }

    protected virtual void OnClosed() { }

    public override void _Input(InputEvent @event)
    {
        if (Engine.IsEditorHint())
            return;
        // Every key that opens a screen also closes the one in front.
        bool isCloseKey = @event.IsActionPressed("ui_cancel") || @event.IsActionPressed("toggle_inventory") || @event.IsActionPressed("toggle_town");
        if (Visible && isCloseKey)
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
        else if (!Visible && ToggleAction != "" && @event.IsActionPressed(ToggleAction) && !IsAnyOpen(GetParent()))
        {
            Open();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <param name="hud">The parent of every screen.</param>
    public static bool IsAnyOpen(Node hud) => hud.GetChildren().OfType<GameScreen>().Any(screen => screen.Visible);

    public void Open()
    {
        Show();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        OnOpened();
    }

    public void Close()
    {
        Hide();
        Input.MouseMode = Input.MouseModeEnum.Captured;
        OnClosed();
    }
}
