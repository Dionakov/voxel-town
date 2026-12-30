using System.Linq;

namespace VoxelTown;

/// <summary>Makes the villagers drop their work and fight when raccoons come close.</summary>
public class Defense(Villagers villagers, Raccoons raccoons)
{
    /// <summary>How close a raccoon comes before a villager fights it, in blocks.</summary>
    private const float AlarmDistance = 16.0f;
    /// <summary>From how far villagers come to help somebody who is already fighting.</summary>
    private const float HelpDistance = 24.0f;
    /// <summary>More villagers around one raccoon would only be in each other's way.</summary>
    private const int MaxVillagersPerRaccoon = 3;

    public void Tick()
    {
        if (raccoons.All.Count == 0)
            return;
        foreach (Villager villager in villagers.All.Where(villager => CanFight(villager.Worker)))
        {
            if (FindOpponent(villager.Worker) is Raccoon raccoon)
            {
                villager.Worker.Start(new Errand("Fighting a raccoon", raccoon.Den, [new FightStep(raccoon)], IsShared: true));
            }
        }
    }

    private static bool CanFight(Worker worker) => worker.Health is { IsDown: false, NeedsRest: false } && worker.CurrentStep is not FightStep;

    private Raccoon? FindOpponent(Worker worker) => raccoons.All
        .Where(raccoon => raccoon.IsThreat
            && worker.Position.DistanceTo(raccoon.Position) <= (raccoon.IsFighting ? HelpDistance : AlarmDistance)
            && !worker.OutOfReach.Contains(raccoon.Den)
            && CountOpponents(raccoon) < MaxVillagersPerRaccoon)
        .MinBy(raccoon => worker.Position.DistanceSquaredTo(raccoon.Position));

    private int CountOpponents(Raccoon raccoon) =>
        villagers.All.Count(villager => villager.Worker.CurrentStep is FightStep fight && fight.Raccoon == raccoon);
}
