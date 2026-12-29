using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class FlyingItemsTest
{
    private static readonly Vector3 From = new(3.0f, 2.0f, 1.0f);

    private FlyingItems _items = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        Node3D scene = AutoFree(new Node3D());
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(scene);
        Camera3D camera = new();
        scene.AddChild(camera);
        _items = new FlyingItems(camera);
        scene.AddChild(_items);
    }

    [TestCase]
    public void EachItemFliesButNotTooMany()
    {
        _items.Show(TestContent.Items.Get("log"), 2, From);
        AssertThat(_items.GetChildCount()).IsEqual(2);
        _items.Show(TestContent.Items.Get("fiber"), 40, From);
        AssertThat(_items.GetChildCount()).IsEqual(2 + FlyingItems.MaxCopies);
    }

    [TestCase]
    public void AnItemGoesFromTheBlockToThePlayerAndDisappears()
    {
        _items.Show(TestContent.Items.Get("log"), 1, From);
        FlyingItem item = _items.GetChildren().OfType<FlyingItem>().Single();
        item._Process(0.0);
        float startDistance = item.GlobalPosition.Length();
        item._Process(0.4);
        AssertThat(item.GlobalPosition.Length()).IsLess(startDistance / 2.0f);
        AssertThat(item.IsQueuedForDeletion()).IsFalse();
        item._Process(0.4);
        AssertThat(item.IsQueuedForDeletion()).IsTrue();
    }
}
