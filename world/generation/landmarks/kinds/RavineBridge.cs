using System;
using Godot;

namespace VoxelTown;

/// <summary>A wooden bridge that sags across a ravine, with a few planks missing.</summary>
[Tool]
[GlobalClass]
public partial class RavineBridge : Landmark
{
    public static readonly BlockType Planks = GD.Load<BlockType>("res://blocks/data/planks.tres");
    public static readonly Vector2I[] Axes = [Vector2I.Right, Vector2I.Down];
    public const int SearchStep = 4;
    public const double LostPlankChance = 0.12;
    public const double MaxSag = 2.0;

    /// <summary>How far around the picked spot it looks for a ravine.</summary>
    [Export]
    public int SearchDistance { get; set; } = 48;
    [Export]
    public int MinDepth { get; set; } = 9;
    [Export]
    public int MaxBankDifference { get; set; } = 3;

    /// <summary>
    /// ToStart and ToEnd are the numbers of blocks from the center to the first ground at the
    /// height of the deck, on each side.
    /// </summary>
    private record Crossing(Vector2I Axis, int ToStart, int ToEnd, int DeckY);

    public override Vector2I FindCenter(Vector2I column, TerrainShape shape)
    {
        foreach (Vector2I axis in Axes)
        {
            for (int distance = -SearchDistance; distance < SearchDistance + 1; distance += SearchStep)
            {
                Vector2I spot = column + axis * distance;
                if (shape.IsInRavine(spot.X, spot.Y) && FindCrossingOrNull(spot, shape) != null)
                    return spot;
            }
        }
        return column;
    }

    public override bool Fits(Vector2I column, TerrainShape shape) => FindCrossingOrNull(column, shape) != null;

    public override void Draw(LandmarkPlan plan, SeededRandom rng, TerrainShape shape)
    {
        Crossing? crossing = FindCrossingOrNull(new Vector2I(plan.Origin.X, plan.Origin.Z), shape);
        if (crossing == null)
            return;
        Vector2I across = new Vector2I(crossing.Axis.Y, crossing.Axis.X);
        int length = crossing.ToStart + crossing.ToEnd;
        for (int along = -crossing.ToStart; along < crossing.ToEnd + 1; along++)
        {
            double progress = (along + crossing.ToStart) / (double)length;
            int deckY = crossing.DeckY - Rounding.RoundToInt(MaxSag * Mathf.Sin(progress * Math.PI)) - 1 - plan.Origin.Y;
            bool isEnd = along == -crossing.ToStart || along == crossing.ToEnd;
            for (int side = -2; side < 3; side++)
            {
                Vector2I column = crossing.Axis * along + across * side;
                Vector3I deck = new Vector3I(column.X, deckY, column.Y);
                if (Mathf.Abs(side) < 2)
                {
                    plan.PutBox(deck + Vector3I.Up, deck + Vector3I.Up * 3, BlockId.Air);
                    if (isEnd || rng.NextFraction() > LostPlankChance)
                    {
                        plan.Put(deck, Planks.Id);
                    }
                }
                else if (isEnd)
                {
                    plan.PutSupport(deck + Vector3I.Up, BlockId.Log, shape);
                    plan.PutBox(deck, deck + Vector3I.Up * 3, BlockId.Log);
                }
                else
                {
                    plan.Put(deck + Vector3I.Up, BlockId.Log);
                }
            }
        }
    }

    private Crossing? FindCrossingOrNull(Vector2I center, TerrainShape shape)
    {
        int floorY = shape.GetSurfaceHeight(center.X, center.Y);
        if (floorY <= Terrain.WaterLevel)
            return null;
        foreach (Vector2I axis in Axes)
        {
            int toStart = GetBankDistance(center, -axis, floorY, shape);
            int toEnd = GetBankDistance(center, axis, floorY, shape);
            if (Mathf.Max(toStart, toEnd) >= Reach)
                continue;
            Vector2I start = center - axis * toStart;
            Vector2I end = center + axis * toEnd;
            int startY = shape.GetSurfaceHeight(start.X, start.Y);
            int endY = shape.GetSurfaceHeight(end.X, end.Y);
            if (Mathf.Abs(startY - endY) <= MaxBankDifference)
                return new Crossing(axis, toStart, toEnd, Mathf.Min(startY, endY));
        }
        return null;
    }

    /// <summary>
    /// How many blocks away the top of the ravine's wall is. The top is where the ground is high
    /// enough and stops climbing fast.
    /// </summary>
    private int GetBankDistance(Vector2I center, Vector2I direction, int floorY, TerrainShape shape)
    {
        for (int distance = 2; distance < Reach; distance++)
        {
            Vector2I here = center + direction * distance;
            Vector2I next = here + direction;
            int height = shape.GetSurfaceHeight(here.X, here.Y);
            if (height >= floorY + MinDepth && shape.GetSurfaceHeight(next.X, next.Y) <= height + 1)
                return distance;
        }
        return Reach;
    }
}
