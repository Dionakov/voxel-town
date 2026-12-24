using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ChatsTest
{
    private const double MaxSeconds = 60.0;

    private TestTown _town = null!;

    [BeforeTest]
    public void CreateTown() => _town = new TestTown();

    [AfterTest]
    public void FreeTown() => _town.Free();

    private bool IsAnybodyTalking => _town.Villagers.All.Any(villager => villager.Companion != null);

    [TestCase]
    public void PeopleWithNothingToDoTalkInTurns()
    {
        Villager first = _town.AddWorker(Jobs.None);
        Villager second = _town.AddWorker(Jobs.None);
        _town.TickUntil(() => IsAnybodyTalking, MaxSeconds);
        AssertThat(first.Companion == second && second.Companion == first).IsTrue();
        AssertThat(first.IsSpeaking).IsNotEqual(second.IsSpeaking);

        Vector3I cell = first.Cell;
        bool wasSpeaking = first.IsSpeaking;
        _town.TickUntil(() => first.IsSpeaking != wasSpeaking, 3.0);
        AssertThat(first.IsSpeaking).IsNotEqual(wasSpeaking);
        AssertThat(first.Cell).IsEqual(cell);

        _town.TickUntil(() => !IsAnybodyTalking, MaxSeconds);
        AssertThat(IsAnybodyTalking).IsFalse();
    }

    [TestCase]
    public void WorkEndsATalk()
    {
        Villager first = _town.AddWorker(Jobs.None);
        Villager second = _town.AddWorker(Jobs.None);
        _town.TickUntil(() => IsAnybodyTalking, MaxSeconds);
        first.SendTo(new Vector3I(10, 1, 10));
        _town.TickFor(0.1);
        AssertThat(first.Companion == null && second.Companion == null).IsTrue();
    }

    [TestCase]
    public void WhoLeavesTheTownEndsATalk()
    {
        Villager first = _town.AddWorker(Jobs.None);
        Villager second = _town.AddWorker(Jobs.None);
        _town.TickUntil(() => IsAnybodyTalking, MaxSeconds);
        _town.Villagers.Remove(first);
        AssertThat(second.Companion == null).IsTrue();
        _town.TickFor(5.0);
    }
}
