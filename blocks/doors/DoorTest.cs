using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DoorTest
{
    private static readonly Vector3I Position = new(4, 0, -7);

    [TestCase(true, 1.0f)]
    [TestCase(true, -1.0f)]
    [TestCase(false, 1.0f)]
    [TestCase(false, -1.0f)]
    public void ADoorOpensAwayFromThePerson(bool isAlongX, float side)
    {
        Door door = CreateDoor();
        Vector3 toPerson = (isAlongX ? Vector3.Back : Vector3.Right) * side;

        door.Update(isAlongX, isOpen: true, door.Center + toPerson);
        FinishTurning(door);

        AssertThat((double)GetEdge(door).Dot(toPerson)).IsLess(-0.9);
    }

    [TestCase]
    public void ADoorKeepsItsDirectionWhileSomeoneWalksThrough()
    {
        Door door = CreateDoor();
        door.Update(isAlongX: true, isOpen: true, door.Center + Vector3.Back);
        door.Update(isAlongX: true, isOpen: true, door.Center + Vector3.Forward);
        FinishTurning(door);
        AssertThat((double)GetEdge(door).Z).IsLess(-0.9);

        door.Update(isAlongX: true, isOpen: false, door.Center + Vector3.Forward * 2.0f);
        FinishTurning(door);
        AssertThat((double)GetEdge(door).Z).IsEqualApprox(0.0, 0.001);
    }

    private static Door CreateDoor() => AutoFree(new Door(Position, BlockRegistry.GetByKey("door"), BlockRegistry.GetByKey("door_top")));

    private static void FinishTurning(Door door) => door._Process(delta: 1.0);

    /// <summary>The direction from the hinge to the edge of the door that moves.</summary>
    private static Vector3 GetEdge(Door door) => door.Basis.X;
}
