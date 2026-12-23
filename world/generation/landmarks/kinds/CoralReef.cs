using System;
using Godot;

namespace VoxelTown;

/// <summary>A colorful garden on the bed of warm water.</summary>
[Tool]
[GlobalClass]
public partial class CoralReef : LakeLandmark
{
    public static readonly BlockType[] Corals = [
        GD.Load<BlockType>("res://blocks/data/coral_red.tres"),
        GD.Load<BlockType>("res://blocks/data/coral_blue.tres"),
        GD.Load<BlockType>("res://blocks/data/coral_orange.tres"),
    ];

    [Export]
    public int CoralCount { get; set; } = 34;

    public override void Draw(LandmarkPlan plan, RandomNumberGenerator rng, TerrainShape shape)
    {
        for (int coralIndex = 0; coralIndex < CoralCount; coralIndex++)
        {
            Vector2I spot = (Vector2I)(Vector2.FromAngle((float)(rng.Randf() * Math.Tau)) * (Reach - 2) * (float)Mathf.Sqrt((double)rng.Randf())).RoundHalfAwayFromZero();
            int bed = shape.GetSurfaceHeight(plan.Origin.X + spot.X, plan.Origin.Z + spot.Y);
            // The top block of water stays free, for swimmers.
            int room = Terrain.WaterLevel - 1 - bed;
            if (room >= 1)
            {
                DrawCoral(plan, new Vector3I(spot.X, bed - plan.Origin.Y, spot.Y), rng.RandiRange(1, room), rng);
            }
        }
    }

    /// <summary>A trunk with short arms, or a round clump.</summary>
    private void DrawCoral(LandmarkPlan plan, Vector3I foot, int height, RandomNumberGenerator rng)
    {
        int coralId = Corals[rng.RandiRange(0, Corals.Length - 1)].GetId();
        plan.PutBox(foot, foot + Vector3I.Up * (height - 1), coralId);
        foreach (Vector3I direction in new Vector3I[] { Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back })
        {
            if (rng.Randf() < 0.5f)
            {
                plan.Put(foot + direction + Vector3I.Up * rng.RandiRange(0, height - 1), coralId);
            }
        }
    }
}
