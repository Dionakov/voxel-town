using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// A screen that covers the game. It must be a child of Screens. While it is open, the mouse is
/// free and the player can't act.
/// </summary>
[Tool]
[GlobalClass]
public partial class GameScreen : Control
{
    private static readonly string[] CloseActions = ["ui_cancel", "toggle_inventory", "toggle_town", "toggle_designs", "toggle_map", "toggle_progress", "toggle_keys"];

    private GameScreen? _previous;

    /// <summary>
    /// The action of the key that opens the screen. Empty for a screen without a key, such
    /// as one that opens from a block.
    /// </summary>
    protected virtual string ToggleAction => "";

    /// <summary>Whether the key can open this screen now. False while the key is used for something else.</summary>
    protected virtual bool CanToggle => true;

    protected virtual void OnOpened() { }

    protected virtual void OnClosed() { }

    public override void _Input(InputEvent @event)
    {
        // While the player types in a text field, the keys are letters.
        if (Engine.IsEditorHint() || GetViewport().GuiGetFocusOwner() is LineEdit field && field.IsEditing())
            return;
        // Any key that opens a screen also closes the one that is open.
        bool isCloseKey = CloseActions.Any(action => @event.IsActionPressed(action));
        if (Visible && isCloseKey)
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
        else if (!Visible && ToggleAction != "" && @event.IsActionPressed(ToggleAction) && CanToggle && CanOpenIn(GetParent<Screens>()))
        {
            Open();
            GetViewport().SetInputAsHandled();
        }
    }

    private bool CanOpenIn(Screens screens) => !screens.IsAnyOpen && screens.IsUnlocked(ToggleAction);

    public void Open()
    {
        Show();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        OnOpened();
    }

    /// <summary>
    /// Opens this screen on top of another one, which is hidden. Closing this screen shows the previous one again.
    /// </summary>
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
