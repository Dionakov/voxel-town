using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A part of a route, straight from one place to another.</summary>
/// <param name="IsOnRoad">Paved from one end to the other.</param>
public readonly record struct RoutePart(Vector3 From, Vector3 To, bool IsOnRoad)
{
    public double Seconds => From.DistanceTo(To) / (WalkerSpeeds.DefaultWalk * (IsOnRoad ? RoadKind.Paved.Block.WalkSpeedRatio : 1.0));
}

/// <summary>The way between two Trade Spots.</summary>
public class TradeRoute(IReadOnlyList<RoutePart> parts)
{
    public IReadOnlyList<RoutePart> Parts => parts;
    public double Seconds { get; } = parts.Sum(part => part.Seconds);

    /// <summary>Where somebody is after that time. Null away from the roads, where nobody knows how they go.</summary>
    public Vector3? FindOnRoad(double seconds)
    {
        foreach (RoutePart part in parts)
        {
            if (seconds <= part.Seconds)
                return part.IsOnRoad ? part.From.Lerp(part.To, (float)(seconds / part.Seconds)) : null;
            seconds -= part.Seconds;
        }
        return null;
    }
}
