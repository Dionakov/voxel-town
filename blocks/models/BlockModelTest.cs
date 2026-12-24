using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class BlockModelTest
{
    private readonly Dictionary<Vector3I, BlockId> _neighbors = [];

    [BeforeTest]
    public void BeforeTest() => _neighbors.Clear();

    [TestCase]
    public void AFenceReachesWallsAndOtherFences()
    {
        AssertThat(ListReachedSides("garden_fence")).IsEmpty();
        Put(Vector3I.Right, "garden_fence");
        Put(Vector3I.Back, "low_wall");
        Put(Vector3I.Left, "planks");
        AssertThat(ListReachedSides("garden_fence")).ContainsExactlyInAnyOrder(Vector3I.Right, Vector3I.Back, Vector3I.Left);
    }

    [TestCase]
    public void AFenceDoesNotReachFurniture()
    {
        Put(Vector3I.Right, "chair");
        AssertThat(ListReachedSides("garden_fence")).IsEmpty();
    }

    [TestCase]
    public void CarpetsOfOneColorShareTheirBorder()
    {
        int alone = CountVertices("red_carpet");
        Put(Vector3I.Right, "blue_carpet");
        Put(Vector3I.Left, "planks");
        AssertThat(CountVertices("red_carpet")).IsEqual(alone);
        Put(Vector3I.Right, "red_carpet");
        AssertThat(CountVertices("red_carpet")).IsLess(alone);
    }

    private void Put(Vector3I side, string key) => _neighbors[side] = BlockRegistry.GetByKey(key).Id;

    private int CountVertices(string key) => List(key).Count();

    private List<Vector3I> ListReachedSides(string key) =>
        FacingRules.Fronts.Where(side => List(key).Any(vertex => (vertex.Position - 0.5f * Vector3.One).Dot(side) > 0.49f)).ToList();

    private IEnumerable<ModelVertex> List(string key) =>
        BlockModel.ListVertices(BlockRegistry.GetByKey(key).Id, side => _neighbors.GetValueOrDefault(side, BlockId.Air));
}
