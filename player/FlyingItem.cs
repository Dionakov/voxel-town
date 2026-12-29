using Godot;

namespace VoxelTown;

/// <summary>A small copy of an item that hops out of its start, flies to the camera and disappears there.</summary>
public partial class FlyingItem : MeshInstance3D
{
    private const double FlightSeconds = 0.45;
    private const float HopHeight = 0.25f;
    private const float SpriteSize = 0.35f;
    private const float BlockSize = 0.22f;
    /// <summary>The share of its size that is left at the end, so that it doesn't hide the view.</summary>
    private const float SizeAtArrival = 0.2f;
    private const float TurnsPerSecond = 1.0f;
    /// <summary>Where it arrives, relative to the camera: below the middle of the screen, as if it went into the bag.</summary>
    private static readonly Vector3 Arrival = new(0.0f, -0.35f, -0.5f);

    private readonly Vector3 _from;
    private readonly Camera3D _camera;
    private readonly float _startSize;
    /// <summary>Negative while it waits for its turn.</summary>
    private double _elapsedSeconds;

    public FlyingItem(ItemDefinition item, Vector3 from, double delaySeconds, Camera3D camera)
    {
        _from = from;
        _camera = camera;
        _startSize = item.LooksLikeBlock ? BlockSize : SpriteSize;
        _elapsedSeconds = -delaySeconds;
        Mesh = item.Mesh;
        CastShadow = ShadowCastingSetting.Off;
        // It moves in _Process(), so interpolating it between physics ticks would make it lag.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        TopLevel = true;
        Visible = false;
    }

    public override void _Process(double delta)
    {
        _elapsedSeconds += delta;
        if (_elapsedSeconds >= FlightSeconds)
        {
            QueueFree();
            return;
        }
        Visible = _elapsedSeconds >= 0.0;
        float progress = (float)Mathf.Max(_elapsedSeconds / FlightSeconds, 0.0);
        // Squared, so that it starts slowly and speeds up towards the player.
        Position = _from.Lerp(_camera.GlobalTransform * Arrival, progress * progress) + Mathf.Sin(progress * Mathf.Pi) * HopHeight * Vector3.Up;
        Rotation = new Vector3(0.0f, (float)_elapsedSeconds * TurnsPerSecond * Mathf.Tau, 0.0f);
        Scale = Vector3.One * _startSize * Mathf.Lerp(1.0f, SizeAtArrival, progress);
    }
}
