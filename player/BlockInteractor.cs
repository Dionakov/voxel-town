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
    private ItemCatalog _items = null!;
    private Villagers _villagers = null!;
    private readonly BlockBreaker _breaker = new();
    private Boulder? _shakenBoulder;
    private readonly SeededRandom _dropRng = new(GD.Randi());

    /// <summary>Call once, before the first frame.</summary>
    public void Setup(ItemCatalog items, Villagers villagers)
    {
        _items = items;
        _villagers = villagers;
    }

    public override void _Ready()
    {
        _breaker.ProgressChanged += (position, progress, blockType) =>
            EmitSignal(SignalName.BreakProgressChanged, position, progress, blockType!); // Godot signals take null.
    }

    public override void _PhysicsProcess(double delta)
    {
        UpdateTarget();
        bool canAct = Player.CanAct();
        IsBreaking = canAct && Input.IsActionPressed("break_block");
        if (IsBreaking && _target is VoxelRaycast.Hit target)
        {
            Vector3I? nodeAnchor = World.FindNodeAnchor(target.Position);
            if (nodeAnchor != null)
            {
                MineNode(delta, nodeAnchor.Value);
            }
            else
            {
                BreakBlock(delta, target.Position);
            }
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

    private void BreakBlock(double delta, Vector3I position)
    {
        StopShakingBoulder();
        BlockType blockType = BlockRegistry.GetType(World.GetBlock(position));
        if (!_breaker.Update(delta, position, blockType, GetSelectedTool()))
            return;
        CollectDrops(blockType);
        World.RemoveBlock(position);
        _breaker.Reset();
    }

    /// <summary>Breaks the anchor rather than the aimed block: sweeping across the boulder must not restart the cycle.</summary>
    private void MineNode(double delta, Vector3I anchor)
    {
        BlockType blockType = BlockRegistry.GetType(World.GetBlock(anchor));
        Boulder? boulder = World.FindBoulder(anchor);
        bool isCycleDone = _breaker.Update(delta, anchor, blockType, GetSelectedTool());
        ShakeBoulder(boulder, _breaker.GetProgressRatio());
        if (!isCycleDone)
            return;
        _breaker.StartNextCycle();
        bool gaveOre = CollectDrops(blockType);
        if (gaveOre)
        {
            EmitSignal(SignalName.NodeGaveOre, blockType.ResourceNode!);
            if (boulder != null)
            {
                boulder.Pop();
            }
        }
    }

    private void StopBreaking()
    {
        _breaker.Reset();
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

    private bool CollectDrops(BlockType blockType)
    {
        IReadOnlyList<ItemStack> stacks = BreakRules.RollDrops(blockType, GetSelectedTool(), _items, _dropRng);
        foreach (ItemStack stack in stacks)
        {
            int lost = Player.Inventory.Add(stack.Item, stack.Count);
            if (lost > 0)
            {
                GD.Print($"Inventory full: {lost} {stack.Item.DisplayName} lost");
            }
        }
        return stacks.Count > 0;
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
