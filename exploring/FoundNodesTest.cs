using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class FoundNodesTest
{
    private static readonly Vector3I Iron = new(40, 1, 0);

    private readonly List<string> _said = [];
    private BlockSketch _blocks = null!;
    private FoundNodes _found = null!;
    private Vector3 _player;

    [BeforeTest]
    public void BeforeTest()
    {
        _said.Clear();
        _player = Vector3.Zero;
        _blocks = new BlockSketch();
        _blocks.Set(Iron, "node_iron_pure");
        _found = new FoundNodes(_blocks, () => _player);
        _found.Found += node => _said.Add(node.Describe());
    }

    [TestCase]
    public void FindsANodeOnceWhenThePlayerComesClose()
    {
        Search();
        AssertThat(_said).IsEmpty();
        _player = new Vector3(20.0f, 1.0f, 0.0f);
        Search();
        Search();
        AssertThat(_said).ContainsExactly("Iron, pure");
    }

    [TestCase]
    public void RemembersANodeAfterThePlayerLeft()
    {
        _player = Iron;
        Search();
        _player = Vector3.Zero;
        Search();
        AssertThat(_found.All.Single().Position).IsEqual(Iron);
    }

    [TestCase]
    public void SaysNothingAboutTheNodesOfASave()
    {
        _player = Iron;
        _found.Restore(new Dictionary<Vector3I, string> { [Iron] = "node_iron_pure" });
        Search();
        AssertThat(_said).IsEmpty();
        AssertThat(_found.All.Single().Node.Kind.ToString()).IsEqual("iron");
    }

    private void Search() => _found.Tick(delta: 1.0);
}
