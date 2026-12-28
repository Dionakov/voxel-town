using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class FacingTest
{
    [TestCase]
    public void ACupboardLooksAtThePlayer() => AssertThat(FindFront("cupboard", new Vector3(0.9f, -0.8f, 0.3f))).IsEqual(Vector3I.Left);

    [TestCase]
    public void StepsRiseAwayFromThePlayer() => AssertThat(FindFront("wooden_steps", new Vector3(0.2f, -0.9f, 0.3f))).IsEqual(Vector3I.Back);

    [TestCase]
    public void AModelTurnsLikeItsFront()
    {
        BlockType chair = BlockRegistry.GetByKey("chair");
        for (int turns = 0; turns < FacingRules.Fronts.Length; turns++)
        {
            Vector3 highest = BlockModel.ListVertices(BlockRegistry.GetTurned(chair, turns).Id, _ => BlockId.Air)
                .Where(vertex => vertex.Position.Y > 0.9f)
                .Aggregate(Vector3.Zero, (sum, vertex) => sum + vertex.Position - 0.5f * Vector3.One);
            AssertThat(highest.Dot(FacingRules.Fronts[turns])).AppendFailureMessage("the back of a chair is behind it").IsLess(0.0f);
        }
    }

    private static Vector3I FindFront(string key, Vector3 look) => FacingRules.Fronts[FacingRules.Face(BlockRegistry.GetByKey(key), look).Turns];
}
