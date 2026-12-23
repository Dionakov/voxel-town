using System.Collections.Generic;
using System;
using Godot;

namespace VoxelTown;

/// <summary>What the player aims at, and breaking and placing blocks there.</summary>
[GlobalClass]
public partial class BlockInteractor : Node
{
    public static readonly ToolStats ToolHand = GD.Load<ToolStats>("res://items/tools/tool_hand.tres");

    public event Action<VoxelRaycast.Hit?>? TargetChanged;
    [Signal]
    public delegate void BreakProgressChangedEventHandler(Vector3I position, double progress, BlockType? blockType);
    [Signal]
    public delegate void NodeGaveOreEventHandler(ResourceNodeType node);

    [Export]
    public Player Player { get; set; } = null!;
    [Export]
    public World World { get; set; } = null!;
    [Export]
    public double Reach { get; set; } = 5.0;

    /// <summary>The break button is held and the player can act, whether or not it aims at a block.</summary>
    public bool IsBreaking { get; set; }

    /// <summary>Null when no block is in reach.</summary>
    private VoxelRaycast.Hit? _target;
    private Villagers _villagers = null!;
    private BlockDigger _digger = null!;
    private Boulder? _shakenBoulder;

    /// <summary>Call once, before the first frame.</summary>
    public void Setup(ItemCatalog items, Villagers villagers)
    {
        _villagers = villagers;
        BlockBreaker breaker = new();
        breaker.ProgressChanged += (position, progress, blockType) =>
            EmitSignal(SignalName.BreakProgressChanged, position, progress, blockType!); // Godot signals take null.
        _digger = new BlockDigger(breaker, items, new SeededRandom(GD.Randi()), World.GetBlock);
    }

    public override void _PhysicsProcess(double delta)
    {
        UpdateTarget();
        bool canAct = Player.CanAct();
        IsBreaking = canAct && Input.IsActionPressed("break_block");
        if (IsBreaking && _target is VoxelRaycast.Hit target)
        {
            Dig(delta, target.Position);
        }
        else
        {
            StopBreaking();
        }
        if (canAct && Input.IsActionJustPressed("place_block"))
        {
            PlaceBlock();
        }
    }

    private void UpdateTarget()
    {
        Camera3D camera = Player.Camera;
        VoxelRaycast.Hit? target = VoxelRaycast.Raycast(camera.GlobalPosition, -camera.GlobalBasis.Z, Reach, World.IsTargetable);
        if (_target != target)
        {
            _target = target;
            TargetChanged?.Invoke(target);
        }
    }

    private ToolStats GetSelectedTool()
    {
        ItemDefinition? item = Player.SelectedItem();
        if (item == null || item.Tool == null)
            return ToolHand;
        return item.Tool;
    }

    private void Dig(double delta, Vector3I position)
    {
        BlockDigger.Progress progress = _digger.Dig(delta, position, GetSelectedTool());
        Boulder? boulder = progress.NodeAnchor is Vector3I anchor ? World.FindBoulder(anchor) : null;
        ShakeBoulder(boulder, progress.Ratio);
        if (progress.Finished is not BlockDigger.DugBlock dug)
            return;
        CollectDrops(dug.Drops);
        if (progress.NodeAnchor == null)
        {
            World.RemoveBlock(dug.Position);
        }
        else if (dug.Drops.Count > 0)
        {
            EmitSignal(SignalName.NodeGaveOre, dug.Type.ResourceNode!);
            boulder?.Pop();
        }
    }

    private void StopBreaking()
    {
        _digger.Stop();
        StopShakingBoulder();
    }

    private void ShakeBoulder(Boulder? boulder, double progressRatio)
    {
        if (boulder != _shakenBoulder)
        {
            StopShakingBoulder();
        }
        _shakenBoulder = boulder;
        if (boulder != null)
        {
            boulder.Shake(progressRatio);
        }
    }

    private void StopShakingBoulder()
    {
        if (IsInstanceValid(_shakenBoulder))
        {
            _shakenBoulder.StopShaking();
        }
        _shakenBoulder = null;
    }

    private void CollectDrops(IReadOnlyList<ItemStack> stacks)
    {
        foreach (ItemStack stack in stacks)
        {
            int lost = Player.Inventory.Add(stack.Item, stack.Count);
            if (lost > 0)
            {
                GD.Print($"Inventory full: {lost} {stack.Item.DisplayName} lost");
            }
        }
    }

    private void PlaceBlock()
    {
        if (_target is not VoxelRaycast.Hit hit)
            return;
        ItemDefinition? item = Player.SelectedItem();
        if (item == null || item.Block == null)
            return;

        Vector3I target = hit.GetNeighborPosition();
        if (BlockRegistry.GetType(World.GetBlock(hit.Position)).IsReplaceable)
        {
            target = hit.Position;
        }
        if (Player.OverlapsBlock(target) || _villagers.OverlapsBlock(target))
            return;
        if (World.SetBlock(target, item.Block.Id))
        {
            Player.Inventory.RemoveFromSlot(Player.Inventory.SelectedSlot, 1);
        }
    }
}
