using System;
using Godot;

namespace VoxelTown;

/// <summary>Brings the player home when they are knocked down. They wake up at dawn, and lose nothing but the night.</summary>
public partial class KnockOut(Player player, Town town, WalkGrid grid, Raccoons raccoons, TimeOfDay clock) : Node
{
    private const double Dawn = 6.0 / 24.0;

    private readonly WaysHome _waysHome = new(town);

    /// <summary>Raised with a text to show the player.</summary>
    public event Action<string>? Said;

    public override void _PhysicsProcess(double delta) => Tick();

    public void Tick()
    {
        if (!player.Health.IsDown)
            return;
        raccoons.SendAway();
        clock.Advance(Mathf.PosMod(Dawn - clock.DayProgress, 1.0));
        player.Health.Restore(new Health().GetState());
        if (FindBedside() is Vector3I cell)
        {
            player.Respawn(new Vector3(cell.X + 0.5f, cell.Y, cell.Z + 0.5f));
        }
        Said?.Invoke("The raccoons knocked you out. You wake up at dawn, with everything you had");
    }

    /// <summary>A place beside the player's bed, or in the middle of the town. Null if they have neither.</summary>
    private Vector3I? FindBedside() => (town.Recruiter.PlayerBed ?? _waysHome.FindCenter()) is Vector3I home ? grid.FindCellBeside(home) : null;
}
