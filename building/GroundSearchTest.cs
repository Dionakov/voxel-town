using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class GroundSearchTest
{
    [TestCase]
    public void FindsTheGroundUnderATree()
    {
        BlockSketch blocks = new();
        blocks.Fill(new Vector3I(0, 0, 0), new Vector3I(1, 0, 0), "grass");
        blocks.Fill(new Vector3I(0, 1, 0), new Vector3I(0, 4, 0), "log");
        blocks.Fill(new Vector3I(0, 5, 0), new Vector3I(1, 5, 0), "leaves");
        AssertThat(GroundSearch.FindBelow(blocks, new Vector3I(0, 5, 0)) == Vector3I.Zero).IsTrue();
        AssertThat(GroundSearch.FindBelow(blocks, new Vector3I(1, 5, 0)) == Vector3I.Right).IsTrue();
        AssertThat(GroundSearch.FindBelow(blocks, new Vector3I(5, 5, 0)) == null).IsTrue();
    }
}
