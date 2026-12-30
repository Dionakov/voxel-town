using Godot;

namespace VoxelTown;

/// <summary>
/// Plays the steps and the work of one villager. Add it as a child of the villager. The sounds of a fight come from
/// the raccoon.
/// </summary>
public partial class VillagerSounds(Villager villager, IBlockSpace blocks) : Node3D
{
    private readonly BodySounds _body = new(blocks);
    private double _walkedDistance = villager.WalkedDistanceTotal;

    public override void _Ready() => AddChild(_body);

    public override void _PhysicsProcess(double delta)
    {
        double walkedDistance = villager.WalkedDistanceTotal;
        if (walkedDistance > _walkedDistance)
        {
            _body.Walk(villager.Position, walkedDistance - _walkedDistance);
        }
        else if (villager.Worker.CurrentStep is not FightStep and { IsResting: false, Target: Vector3I target })
        {
            _body.Work(target, delta);
        }
        _walkedDistance = walkedDistance;
    }
}
