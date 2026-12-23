using Godot;

namespace VoxelTown;

public partial class LoadingScreen : CanvasLayer
{
    public int LoadingStartTimeUs { get; set; }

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
