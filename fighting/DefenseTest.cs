using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class DefenseTest
{
    private const double TickSeconds = 1.0 / 60.0;
    private static readonly Vector3I Den = new(20, 1, 0);

    private TestTown _town = null!;
    private Raccoons _raccoons = null!;
    private Defense _defense = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _town.Give("planks", 100);
        _raccoons = new Raccoons(_town.Blocks, _town.Town.Chests, () => _town.Villagers.All.Select(villager => villager.Worker), new SeededRandom(1));
        _defense = new Defense(_town.Villagers, _raccoons);
    }

    [AfterTest]
    public void AfterTest()
    {
        _town.Free();
        _raccoons.Free();
    }

    [TestCase]
    public void VillagersWithClubsBeatARaccoonAndKeepTheirGoods()
    {
        Villager first = AddArmed("club");
        Villager second = AddArmed("club");
        _raccoons.Send(Den, 1);
        TickFor(60.0);
        AssertThat(_raccoons.All).IsEmpty();
        AssertThat(_town.CountStock("planks")).IsEqual(100);
        AssertThat(first.Worker.Health.Points + second.Worker.Health.Points).AppendFailureMessage("it bites").IsBetween(100.0, 199.0);
        AssertThat(first.Worker.CurrentStep).IsNull();
    }

    [TestCase]
    public void SomebodyAloneIsNotKnockedDownByOneRaccoon()
    {
        Villager villager = _town.AddWorker(Jobs.None);
        _raccoons.Send(Den, 1);
        TickFor(60.0);
        AssertThat(villager.Worker.Health.NeedsRest).IsFalse();
    }

    [TestCase]
    public void ADaggerMakesAFightShort()
    {
        Villager villager = AddArmed("dagger");
        _raccoons.Send(Den, 1);
        TickFor(60.0);
        AssertThat(villager.Worker.Health.Points).AppendFailureMessage("bitten four times at most").IsGreaterEqual(76.0);
        AssertThat(_town.CountStock("planks")).IsEqual(100);
    }

    [TestCase]
    public void AWeakVillagerDoesNotFight()
    {
        Villager villager = _town.AddWorker(Jobs.None);
        villager.Worker.Health.Hit(80.0);
        _raccoons.Send(Den, 1);
        TickFor(60.0);
        AssertThat(_town.CountStock("planks")).IsEqual(100 - Raccoon.Armful);
        AssertThat(villager.Worker.Health.Points).IsGreaterEqual(20.0);
    }

    [TestCase]
    public void AVillagerStopsFightingARaccoonThatIsGone()
    {
        Villager villager = _town.AddWorker(Jobs.None);
        _raccoons.Send(Den, 1);
        Raccoon raccoon = _raccoons.All.Single();
        for (int second = 0; second < 30 && villager.Worker.CurrentStep is not FightStep; second++)
        {
            TickFor(1.0);
        }
        AssertThat(villager.Worker.CurrentStep is FightStep).IsTrue();
        _raccoons.SendAway();
        raccoon.Free();
        TickFor(TickSeconds);
        AssertThat(villager.Worker.CurrentStep).IsNull();
    }

    [TestCase]
    public void SeveralRaccoonsAttackSomebodyWhenThereIsNothingToSteal()
    {
        _town.Blocks.Set(TestTown.ChestCell, "air");
        Villager villager = _town.AddWorker(Jobs.None);
        _raccoons.Send(Den, 6);
        TickFor(60.0);
        AssertThat(villager.Worker.Health.IsDown).AppendFailureMessage("one against six").IsTrue();
        AssertThat(_raccoons.All).IsEmpty();
    }

    [TestCase]
    public void ARaccoonAloneAttacksNobody()
    {
        _town.Blocks.Set(TestTown.ChestCell, "air");
        Villager villager = _town.AddWorker(Jobs.None);
        villager.Worker.Health.Hit(80.0);
        _raccoons.Send(Den, 1);
        TickFor(60.0);
        AssertThat(villager.Worker.Health.Points).IsGreaterEqual(20.0);
    }

    private Villager AddArmed(string weapon)
    {
        Villager villager = _town.AddWorker(Jobs.None);
        villager.Worker.ChangeWeapon(TestContent.Items.Get(weapon));
        return villager;
    }

    private void TickFor(double seconds)
    {
        for (int tick = 0; tick < seconds / TickSeconds; tick++)
        {
            _raccoons.Tick(TickSeconds);
            _defense.Tick();
            _town.Villagers.Tick(TickSeconds);
        }
    }
}
