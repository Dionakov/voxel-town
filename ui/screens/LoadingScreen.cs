using Godot;

namespace VoxelTown;

public partial class LoadingScreen : CanvasLayer
{
    public int LoadingStartTimeUs { get; set; }

    /// <summary>No screen opens behind it: pausing the game would stop the loading.</summary>
    public override void _Input(InputEvent @event)
    {
        if (Visible && @event is InputEventKey)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    private void OnWorldLoaded(World _world)
    {
        GD.Print($"Loaded for {(((long)Time.GetTicksUsec() - LoadingStartTimeUs) / 1000.0):F0}ms");
        Hide();
    }

    private void OnWorldLoading()
    {
        LoadingStartTimeUs = (int)(long)Time.GetTicksUsec();
        Show();
    }
}
