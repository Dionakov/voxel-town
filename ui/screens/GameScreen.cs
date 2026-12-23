using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A screen over the game, child of Screens. While it's open the mouse is free, and the player can't act.</summary>
[Tool]
[GlobalClass]
public partial class GameScreen : Control
{
    private static readonly string[] CloseActions = ["ui_cancel", "toggle_inventory", "toggle_town", "toggle_designs", "toggle_map", "toggle_keys"];

    private GameScreen? _previous;

    /// <summary>The key that opens it. Empty for a screen that a block opens.</summary>
    protected virtual string ToggleAction => "";

    /// <summary>False when that key is for another screen now.</summary>
    protected virtual bool CanToggle => true;

    protected virtual void OnOpened() { }

    protected virtual void OnClosed() { }

    public override void _Input(InputEvent @event)
    {
        if (Engine.IsEditorHint())
            return;
        // Every key that opens a screen also closes the one in front.
        bool isCloseKey = CloseActions.Any(action => @event.IsActionPressed(action));
        if (Visible && isCloseKey)
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
        else if (!Visible && ToggleAction != "" && @event.IsActionPressed(ToggleAction) && CanToggle && !GetParent<Screens>().IsAnyOpen)
        {
            Open();
            GetViewport().SetInputAsHandled();
        }
    }

    public void Open()
    {
        Show();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        OnOpened();
    }

    /// <summary>Closing it goes back to the previous screen, which only hides.</summary>
    public void OpenOver(GameScreen previous)
    {
        previous.Hide();
        _previous = previous;
        Open();
    }

    public void Close()
    {
        Hide();
        OnClosed();
        GameScreen? previous = _previous;
        _previous = null;
        if (previous != null)
        {
            previous.Open();
        }
        else
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }
}
