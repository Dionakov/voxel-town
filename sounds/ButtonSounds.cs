using Godot;

namespace VoxelTown;

/// <summary>Plays a click for every button that is pressed. Buttons that were in the scene before it stay silent.</summary>
public partial class ButtonSounds : AudioStreamPlayer
{
    public ButtonSounds()
    {
        Stream = GD.Load<AudioStream>("res://sounds/click.tres");
        VolumeDb = -14.0f;
        // The game is paused behind some menus.
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _EnterTree() => GetTree().NodeAdded += FollowButton;

    public override void _ExitTree() => GetTree().NodeAdded -= FollowButton;

    private void FollowButton(Node node)
    {
        // A node that is moved in the tree is added again.
        Callable click = new(this, AudioStreamPlayer.MethodName.Play);
        if (node is BaseButton button && !button.IsConnected(BaseButton.SignalName.Pressed, click))
        {
            button.Connect(BaseButton.SignalName.Pressed, click);
        }
    }
}
