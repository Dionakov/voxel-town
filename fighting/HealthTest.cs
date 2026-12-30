using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class HealthTest
{
    private readonly Health _health = new();

    [TestCase]
    public void AWeakPersonRestsUntilTheyAreHalfwayWell()
    {
        _health.Hit(60.0);
        AssertThat(_health.NeedsRest).IsFalse();
        _health.Hit(15.0);
        AssertThat(_health.NeedsRest).IsTrue();
        _health.Heal(20.0);
        AssertThat(_health.NeedsRest).IsTrue();
        _health.Heal(10.0);
        AssertThat(_health.NeedsRest).IsFalse();
    }

    [TestCase]
    public void SomebodyKnockedDownOnlyGetsUpWithHelp()
    {
        _health.Hit(200.0);
        _health.Heal(50.0);
        AssertThat(_health.IsDown).IsTrue();
        _health.HelpUp();
        AssertThat(_health.IsDown).IsFalse();
        AssertThat(_health.NeedsRest).IsTrue();
    }

    [TestCase]
    public void SomebodyKnockedDownDiesWithoutHelp()
    {
        _health.TickDown(Health.SecondsUntilDeath);
        AssertThat(_health.IsDead).AppendFailureMessage("still standing").IsFalse();
        _health.Hit(200.0);
        _health.TickDown(Health.SecondsUntilDeath - 1.0);
        AssertThat(_health.IsDead).IsFalse();
        _health.TickDown(1.0);
        AssertThat(_health.IsDead).IsTrue();
    }

    [TestCase]
    public void TheStateIsRestored()
    {
        _health.Hit(80.0);
        Health restored = new();
        restored.Restore(_health.GetState());
        AssertThat(restored.GetState()).IsEqual(_health.GetState());
    }
}
