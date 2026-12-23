using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class VillagersTest
{
    private const int CrowdSize = 5;
    private static readonly Vector3I FarAway = new(30, 1, 0);

    private Villagers _villagers = null!;
    private bool _isLoaded;

    [BeforeTest]
    public void BeforeTest()
    {
        _isLoaded = true;
        _villagers = new Villagers { VillagerScene = GD.Load<PackedScene>("res://villagers/villager.tscn") };
        _villagers.Setup(new WalkGrid(cell => cell.Y == 0, _ => false), _ => _isLoaded);
        foreach (int z in Enumerable.Range(0, CrowdSize))
        {
            _villagers.Add(new Vector3I(0, 1, z));
        }
    }

    [AfterTest]
    public void AfterTest()
    {
        _villagers.Free();
    }

    [TestCase]
    public void AnOrderReachesTheWholeCrowd()
    {
        _villagers.SendAllTo(FarAway);
        TickFor(seconds: 5.0);
        AssertThat(_villagers.GetChildren().OfType<Villager>().All(villager => villager.Cell.X > 10)).IsTrue();
    }

    [TestCase]
    public void VillagersWaitWhileTheirChunkIsNotLoaded()
    {
        _isLoaded = false;
        _villagers.SendAllTo(FarAway);
        TickFor(seconds: 1.0);
        AssertThat(_villagers.GetChildren().OfType<Villager>().All(villager => villager.Cell.X == 0)).IsTrue();
    }

    private void TickFor(double seconds)
    {
        const double tick = 1.0 / 60.0;
        for (int index = 0; index < seconds / tick; index++)
        {
            _villagers.Tick(tick);
        }
    }
}
