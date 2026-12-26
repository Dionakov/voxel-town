namespace VoxelTown;

/// <summary>What a save keeps about the camera. Angles in radians.</summary>
public sealed record CameraState(double HorizontalAngle, double VerticalAngle);
