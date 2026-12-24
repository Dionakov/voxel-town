using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>One straight part of a route.</summary>
/// <param name="IsOnRoad">Whether this part is paved from end to end.</param>
public readonly record struct RoutePart(Vector3 From, Vector3 To, bool IsOnRoad)
{
    public double Seconds => From.DistanceTo(To) / (WalkerSpeeds.DefaultWalk * (IsOnRoad ? RoadKind.Paved.Block.WalkSpeedRatio : 1.0));
}

/// <summary>The route between the Trade Spots of two towns.</summary>
public class TradeRoute(IReadOnlyList<RoutePart> parts)
{
    public IReadOnlyList<RoutePart> Parts => parts;
    public double Seconds { get; } = parts.Sum(part => part.Seconds);

    /// <summary>
    /// The position on the route after that many seconds of walking. Null on the parts without a road,
    /// where the carrier isn't shown.
    /// </summary>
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
