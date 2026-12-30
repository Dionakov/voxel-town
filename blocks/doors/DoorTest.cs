using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DoorTest
{
    private static readonly Vector3I Position = new(4, 0, -7);

    [TestCase(true, false, 1.0f)]
    [TestCase(true, false, -1.0f)]
    [TestCase(false, false, 1.0f)]
    [TestCase(false, false, -1.0f)]
    [TestCase(true, true, 1.0f)]
    [TestCase(false, true, -1.0f)]
    public void ADoorOpensAwayFromThePerson(bool isAlongX, bool isMirrored, float side)
    {
        Door door = CreateDoor();
        Vector3 toPerson = (isAlongX ? Vector3.Back : Vector3.Right) * side;

        door.Update(isAlongX, isMirrored, isOpen: true, door.Center + toPerson);
        FinishTurning(door);

        AssertThat((double)GetEdge(door).Dot(toPerson)).IsLess(-0.9);
    }

    [TestCase]
    public void ADoorKeepsItsDirectionWhileSomeoneWalksThrough()
    {
        Door door = CreateDoor();
        door.Update(isAlongX: true, isMirrored: false, isOpen: true, door.Center + Vector3.Back);
        door.Update(isAlongX: true, isMirrored: false, isOpen: true, door.Center + Vector3.Forward);
        FinishTurning(door);
        AssertThat((double)GetEdge(door).Z).IsLess(-0.9);

        door.Update(isAlongX: true, isMirrored: false, isOpen: false, door.Center + Vector3.Forward * 2.0f);
        FinishTurning(door);
        AssertThat((double)GetEdge(door).Z).IsEqualApprox(0.0, 0.001);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void AMirroredDoorFillsTheSameBlockFromTheOtherSide(bool isAlongX)
    {
        Door door = CreateDoor();
        Door mirrored = CreateDoor();
        door.Update(isAlongX, isMirrored: false, isOpen: false, Vector3.Zero);
        mirrored.Update(isAlongX, isMirrored: true, isOpen: false, Vector3.Zero);
        FinishTurning(door);
        FinishTurning(mirrored);

        AssertThat(mirrored.Position.IsEqualApprox(door.Position + GetEdge(door))).IsTrue();
        AssertThat(GetEdge(mirrored).IsEqualApprox(-GetEdge(door))).IsTrue();
    }

    private static Door CreateDoor() => AutoFree(new Door(Position, BlockRegistry.GetByKey("door"), BlockRegistry.GetByKey("door_top")));

    private static void FinishTurning(Door door) => door._Process(delta: 1.0);

    /// <summary>The direction from the hinge to the edge of the door that moves.</summary>
    private static Vector3 GetEdge(Door door) => door.Basis.X;
}
