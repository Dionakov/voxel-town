using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class LandmarkPlanTest
{
    public static readonly Vector3I Origin = new Vector3I(100, 90, -40);

    [TestCase]
    public void PutBoxFillsBothCornersAndAllBetween()
    {
        LandmarkPlan plan = new(new StoneCircle(), Origin);
        plan.PutBox(new Vector3I(-1, 0, 0), new Vector3I(1, 1, 2), BlockRegistry.StoneId);
        AssertThat(plan.Blocks.Count).IsEqual(3 * 2 * 3);
        AssertThat(plan.Blocks.ContainsKey(Origin + new Vector3I(-1, 0, 0))).IsTrue();
        AssertThat(plan.Blocks.ContainsKey(Origin + new Vector3I(1, 1, 2))).IsTrue();
    }

    [TestCase]
    public void ASupportFillsFromTheGroundToJustUnderTheOffset()
    {
        TerrainShape shape = new(1, TestContent.World.Biomes);
        int ground = shape.GetSurfaceHeight(Origin.X, Origin.Z);
        LandmarkPlan plan = new(new StoneCircle(), new Vector3I(Origin.X, ground + 3, Origin.Z));
        plan.PutSupport(Vector3I.Zero, BlockRegistry.StoneId, shape);
        AssertThat(plan.Blocks.Keys).ContainsExactlyInAnyOrder(new Vector3I(Origin.X, ground, Origin.Z), new Vector3I(Origin.X, ground + 1, Origin.Z), new Vector3I(Origin.X, ground + 2, Origin.Z));
    }
}
