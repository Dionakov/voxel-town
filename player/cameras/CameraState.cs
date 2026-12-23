namespace VoxelTown;

/// <summary>What a save keeps about the camera. Angles in radians.</summary>
public sealed record CameraState(double HorizontalAngle, double VerticalAngle)
{
    public Godot.Collections.Dictionary Export() =>
        new() { ["horizontal_angle"] = HorizontalAngle, ["vertical_angle"] = VerticalAngle };

    public static CameraState Import(Godot.Collections.Dictionary data) =>
        new(data.GetValueOrDefault("horizontal_angle", 0.0), data.GetValueOrDefault("vertical_angle", 0.0));
}
