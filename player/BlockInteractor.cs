using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds the block that the player aims at, and lets them break it, use it, turn it or place another one.</summary>
[GlobalClass]
public partial class BlockInteractor : Node
{
    public static readonly ToolStats ToolHand = GD.Load<ToolStats>("res://items/tools/tool_hand.tres");

    public event Action<VoxelRaycast.Hit?>? TargetChanged;
    /// <summary>Raised when the player uses a block that reacts to it, such as a chest.</summary>
    public event Action<Vector3I, BlockType>? BlockUsed;
    public event Action<Villager>? VillagerUsed;
    /// <summary>Raised when the player talks to a settler who doesn't live in the town yet.</summary>
    public event Action<Villager>? SettlerUsed;
    public event Action? TreeFelled;
    public event Action? Ate;
    public event Action<BlockType>? Placed;
    /// <summary>Raised when the player starts to place scaffolding, with the lowest cell of the column.</summary>
    public event Action<Vector3I, ItemDefinition>? ScaffoldingStarted;
    /// <summary>Raised with a message for the player.</summary>
    public event Action<string>? Said;
    /// <summary>Raised when items go into the bag, with the place where the player broke or picked the block.</summary>
    public event Action<ItemDefinition, int, Vector3>? Collected;
    [Signal]
    public delegate void BreakProgressChangedEventHandler(Vector3I position, double progress, BlockType? blockType);
    [Signal]
    public delegate void NodeGaveOreEventHandler(ResourceNodeType node);

    private const double ShakeSeconds = 3.0;
    private const double EatSeconds = 2.0;
    private const double TakeDownSeconds = 1.5;
    private const double SecondsBetweenStrikes = 0.5;

    [Export]
    public Player Player { get; set; } = null!;
    [Export]
    public World World { get; set; } = null!;
    [Export]
    public double Reach { get; set; } = 5.0;

    /// <summary>
    /// Whether the player holds the break button and is allowed to act. It is true even if they don't aim at a block.
    /// </summary>
    public bool IsBreaking { get; set; }

    public bool IsEating => _heldUse is { IsEating: true };

    /// <summary>True while something else uses the mouse buttons, such as placing a design.</summary>
    public bool IsPaused { get; set; }

    /// <summary>The block that the player aims at. Null if there is none in reach.</summary>
    private VoxelRaycast.Hit? _target;
    /// <summary>Whether that block is the trunk of a tree. It is kept because searching for a tree is slow.</summary>
    private bool _isTreeAimed;
    private Town _town = null!;
    private Settlers _settlers = null!;
    private Raccoons _raccoons = null!;
    private double _secondsToStrike;
    private BlockDigger _digger = null!;
    private ItemCatalog _items = null!;
    private readonly SeededRandom _random = new(GD.Randi());
    private Boulder? _shakenBoulder;
    private readonly TreeShake _treeShake = new();
    /// <summary>What the player does by holding the use button. Null if nothing.</summary>
    private HeldUse? _heldUse;

    /// <summary>Call once, before the first frame.</summary>
    public void Setup(ItemCatalog items, Town town, Settlers settlers, Raccoons raccoons)
    {
        _items = items;
        _town = town;
        _settlers = settlers;
        _raccoons = raccoons;
        BlockBreaker breaker = new();
        breaker.ProgressChanged += (position, progress, blockType) =>
            EmitSignal(SignalName.BreakProgressChanged, position, progress, blockType!); // Godot signals take null.
        _digger = new BlockDigger(breaker, items, _random, World.GetBlock);
    }

    public override void _PhysicsProcess(double delta)
    {
        UpdateTarget();
        bool canAct = Player.CanAct() && !IsPaused;
        IsBreaking = canAct && Input.IsActionPressed(InputActions.BreakBlock);
        _secondsToStrike -= delta;
        if (IsBreaking && FindRaccoon() is Raccoon raccoon)
        {
            StopBreaking();
            Strike(raccoon);
        }
        else if (IsBreaking && _target is VoxelRaycast.Hit target)
        {
            Dig(delta, target);
        }
        else
        {
            StopBreaking();
        }
        bool isHoldingUse = canAct && !IsBreaking && Input.IsActionPressed(InputActions.PlaceBlock);
        if (!isHoldingUse || _heldUse?.Tick(delta) == false)
        {
            _heldUse = null;
        }
        if (canAct && Input.IsActionJustPressed(InputActions.PlaceBlock))
        {
            Use();
        }
        if (canAct && Input.IsActionJustPressed(InputActions.Turn) && _target is VoxelRaycast.Hit hit)
        {
            Turn(hit.Position);
        }
        if (canAct && Input.IsActionJustPressed(InputActions.PickBlock) && _target is VoxelRaycast.Hit aimed)
        {
            SelectSameBlock(aimed.Position);
        }
    }

    private void Strike(Raccoon raccoon)
    {
        if (_secondsToStrike > 0.0)
            return;
        _secondsToStrike = SecondsBetweenStrikes;
        raccoon.TakeHit(FightStep.GetDamage(Player.SelectedItem()), Player);
    }

    private void SelectSameBlock(Vector3I position)
    {
        BlockType type = GetBlockType(PairedBlocks.FindFirstHalf(position, GetBlockType(position)));
        if (_items.FindFor(type) is ItemDefinition item && !Player.Inventory.TrySelect(item))
        {
            Said?.Invoke($"You have no {item.DisplayName.ToLower()} in your bag");
        }
    }

    private void Turn(Vector3I position)
    {
        BlockType type = GetBlockType(position);
        if (!type.OtherHalf.IsEmpty)
        {
            TurnPair(PairedBlocks.FindFirstHalf(position, type));
        }
        else if (type.Facing == Facing.Uphill && SlopeRules.FindAmongOthers(offset => World.GetBlock(position + offset)) != null)
        {
            Said?.Invoke($"{type.Name}: the ones above or below decide the direction");
        }
        else if (type.Facing != Facing.Static)
        {
            World.SetBlock(position, BlockRegistry.GetTurned(type, FacingRules.TurnRight(type.Turns)).Id);
        }
    }

    /// <summary>Turns something two blocks large around its first half, to the next direction that has room for the other one.</summary>
    private void TurnPair(Vector3I position)
    {
        BlockType type = GetBlockType(position);
        if (type.Facing == Facing.Static)
            return;
        BlockType? turned = Enumerable.Range(1, FacingRules.Fronts.Length - 1)
            .Select(quarterTurns => BlockRegistry.GetTurned(type, (type.Turns + quarterTurns) % FacingRules.Fronts.Length))
            .FirstOrDefault(turned => PlaceRules.CanStandThere(turned, position, World.GetBlock) && !IsSomebodyIn(PairedBlocks.FindOtherHalf(position, turned)!.Value));
        if (turned == null)
        {
            Said?.Invoke($"{type.Name}: no room to turn it");
            return;
        }
        World.RemoveBlock(PairedBlocks.FindOtherHalf(position, type)!.Value);
        PairedBlocks.Place(World, position, turned);
    }

    private bool IsSomebodyIn(Vector3I cell) => Player.OverlapsBlock(cell) || _town.Villagers.OverlapsBlock(cell) || _settlers.Met.OverlapsBlock(cell);

    private void Use()
    {
        if (FindPerson(_settlers.Met) is Villager settler)
        {
            SettlerUsed?.Invoke(settler);
            return;
        }
        if (FindPerson(_town.Villagers) is Villager villager)
        {
            if (villager.Worker.Health.IsDown)
            {
                villager.Worker.Health.HelpUp();
                return;
            }
            VillagerUsed?.Invoke(villager);
            return;
        }
        if (_target is VoxelRaycast.Hit hit && UseBlock(hit))
            return;
        if (Player.SelectedItem() is ItemDefinition { Food: > 0.0 } meal)
        {
            StartEating(meal);
            return;
        }
        if (GetSelectedTool().Kind == ToolKind.Hoe && _target is VoxelRaycast.Hit aimed)
        {
            // Aiming at a wild plant means the ground below it.
            Farmland.Till(World, GetBlockType(aimed.Position).IsReplaceable ? aimed.Position + Vector3I.Down : aimed.Position);
            return;
        }
        PlaceBlock();
    }

    private void StartEating(ItemDefinition meal)
    {
        if (Player.Hunger.IsFull)
        {
            Said?.Invoke("You aren't hungry");
            return;
        }
        _heldUse = new HeldUse(EatSeconds, () => Player.SelectedItem() == meal, (_, _) => { }, () => Eat(meal)) { IsEating = true };
    }

    private void Eat(ItemDefinition meal)
    {
        Player.Hunger.Eat(meal.Food);
        Player.Inventory.RemoveFromSlot(Player.Inventory.SelectedSlot, 1);
        Ate?.Invoke();
    }

    /// <summary>Returns false if the block doesn't react to being used.</summary>
    private bool UseBlock(VoxelRaycast.Hit hit)
    {
        Vector3I position = PairedBlocks.FindFirstHalf(hit.Position, GetBlockType(hit.Position));
        BlockType type = GetBlockType(position);
        if (type.IsUsable)
        {
            BlockUsed?.Invoke(position, type);
        }
        else if (type.IsTreePart && Tree.FindAround(hit.Position, World.GetBlock) is Tree tree && ListRipeLeaves(tree).Count > 0)
        {
            _heldUse = new HeldUse(ShakeSeconds, () => IsAimingAt(tree), (ratio, delta) => _treeShake.Shake(tree, ratio, delta), () => PickAll(tree, hit));
        }
        else if (type.IsClimbable)
        {
            IReadOnlyList<Vector3I> column = Scaffolding.FindColumn(World, position);
            _heldUse = new HeldUse(TakeDownSeconds, () => _target is VoxelRaycast.Hit aimed && column.Contains(aimed.Position), (_, _) => { }, () => TakeDown(column, type, hit));
        }
        else if (type.PickDrops.Length > 0)
        {
            CollectDrops(BreakRules.RollDrops(type.PickDrops, _items, _random), hit);
            ShowAsPicked(hit.Position);
        }
        else
        {
            return false;
        }
        return true;
    }

    /// <summary>Removes the whole column of scaffolding, and puts it in the bag.</summary>
    /// <param name="aimed">A face of the column.</param>
    private void TakeDown(IReadOnlyList<Vector3I> column, BlockType scaffolding, VoxelRaycast.Hit aimed)
    {
        // Builders may have removed some of it meanwhile.
        List<Vector3I> left = column.Where(cell => GetBlockType(cell) == scaffolding).ToList();
        foreach (Vector3I cell in left)
        {
            World.RemoveBlock(cell);
        }
        CollectDrops(ItemStack.Split(_items.FindFor(scaffolding)!, left.Count).ToList(), aimed);
    }

    private bool IsAimingAt(Tree tree) => _target is VoxelRaycast.Hit hit && tree.Blocks.Contains(hit.Position);

    private List<Vector3I> ListRipeLeaves(Tree tree) => tree.Leaves.Where(leaf => GetBlockType(leaf).PickDrops.Length > 0).ToList();

    private BlockType GetBlockType(Vector3I position) => BlockRegistry.GetType(World.GetBlock(position));

    /// <param name="source">The face that the items come from.</param>
    private void PickAll(Tree tree, VoxelRaycast.Hit source)
    {
        CollectDrops(BreakRules.RollDrops(tree.Loot.ShakeDrops, _items, _random), source);
        ListRipeLeaves(tree).ForEach(ShowAsPicked);
    }

    private void ShowAsPicked(Vector3I plant) => World.SetBlock(plant, BlockRegistry.GetByKey(GetBlockType(plant).PickedBlock).Id);

    private void UpdateTarget()
    {
        Camera3D camera = Player.Camera;
        VoxelRaycast.Hit? target = IsPaused ? null : VoxelRaycast.Raycast(camera.GlobalPosition, -camera.GlobalBasis.Z, Reach, World.IsTargetable);
        if (_target != target)
        {
            _target = target;
            _isTreeAimed = target is VoxelRaycast.Hit hit && Tree.Find(hit.Position, World.GetBlock) != null;
            TargetChanged?.Invoke(target);
        }
    }

    /// <summary>
    /// The one of these people that the player aims at, in reach and not behind a wall. Plants in
    /// front of a person are ignored.
    /// </summary>
    private Villager? FindPerson(Villagers people)
    {
        if (IsPaused)
            return null;
        (Vector3 eyes, Vector3 end) = GetSight();
        return people.FindOnLine(eyes, end);
    }

    private Raccoon? FindRaccoon()
    {
        if (IsPaused || _raccoons.All.Count == 0)
            return null;
        (Vector3 eyes, Vector3 end) = GetSight();
        return _raccoons.FindOnLine(eyes, end);
    }

    /// <summary>The line from the player's eyes to the first wall, or as far as they can reach.</summary>
    private (Vector3 Eyes, Vector3 End) GetSight()
    {
        Vector3 eyes = Player.Camera.GlobalPosition;
        Vector3 direction = -Player.Camera.GlobalBasis.Z;
        double distance = VoxelRaycast.Raycast(eyes, direction, Reach, World.IsSolid)?.Distance ?? Reach;
        return (eyes, eyes + direction * (float)distance);
    }

    /// <summary>What to tell the player about the block they aim at. Null if there is nothing to say.</summary>
    public AimHint? GetAimHint()
    {
        if (FindRaccoon() != null)
            return new AimHint("Raccoon", BreakText: "Hit");
        if (FindPerson(_settlers.Met) is Villager settler)
            return new AimHint(settler.Person.Name, UseText: "Talk");
        if (FindPerson(_town.Villagers) is Villager villager)
            return new AimHint(villager.Person.Name, UseText: villager.Worker.Health.IsDown ? "Help up" : "Job and needs");
        if (_target is not VoxelRaycast.Hit target)
            return null;
        Vector3I position = NodeFootprint.FindAnchor(target.Position, World.GetBlock) ?? target.Position;
        return AimHint.Describe(GetBlockType(PairedBlocks.FindFirstHalf(position, GetBlockType(position))), GetSelectedTool(), _isTreeAimed);
    }

    private ToolStats GetSelectedTool()
    {
        ItemDefinition? item = Player.SelectedItem();
        if (item?.Tool == null)
            return ToolHand;
        return item.Tool;
    }

    private void Dig(double delta, VoxelRaycast.Hit target)
    {
        if (_town.ExplainProtection(target.Position) is string explanation)
        {
            Said?.Invoke(explanation);
            StopBreaking();
            return;
        }
        BlockDigger.Progress progress = _digger.Dig(delta, target.Position, GetSelectedTool());
        Boulder? boulder = progress.NodeAnchor is Vector3I anchor ? World.FindBoulder(anchor) : null;
        ShakeBoulder(boulder, progress.Ratio);
        ShakeTree(progress, delta);
        if (progress.Finished is not BlockDigger.DugBlock dug)
            return;
        CollectDrops(dug.Drops, target);
        foreach (Vector3I removed in dug.ToRemove)
        {
            World.RemoveBlock(removed);
        }
        if (dug.Type.IsTrunk && dug.ToRemove.Count > 1)
        {
            TreeFelled?.Invoke();
        }
        if (progress.NodeAnchor != null && dug.Drops.Count > 0)
        {
            EmitSignal(SignalName.NodeGaveOre, dug.Type.ResourceNode!);
            boulder?.Pop();
        }
    }

    private void StopBreaking()
    {
        _digger.Stop();
        StopShakingBoulder();
        // The use button can shake a tree too.
        if (_heldUse == null)
        {
            _treeShake.Stop();
        }
    }

    private void ShakeTree(BlockDigger.Progress progress, double delta)
    {
        if (progress.Tree is Tree tree && progress.Finished == null)
        {
            _treeShake.Shake(tree, progress.Ratio, delta);
        }
        else
        {
            _treeShake.Stop();
        }
    }

    private void ShakeBoulder(Boulder? boulder, double progressRatio)
    {
        if (boulder != _shakenBoulder)
        {
            StopShakingBoulder();
        }
        _shakenBoulder = boulder;
        boulder?.Shake(progressRatio);
    }

    private void StopShakingBoulder()
    {
        if (IsInstanceValid(_shakenBoulder))
        {
            _shakenBoulder.StopShaking();
        }
        _shakenBoulder = null;
    }

    /// <param name="source">The face of the block that gives the items.</param>
    private void CollectDrops(IReadOnlyList<ItemStack> stacks, VoxelRaycast.Hit source)
    {
        Vector3 from = source.Position + (Vector3.One + source.Normal) / 2.0f;
        foreach (ItemStack stack in stacks)
        {
            int lost = Player.Inventory.Add(stack.Item, stack.Count);
            if (lost < stack.Count)
            {
                Collected?.Invoke(stack.Item, stack.Count - lost, from);
            }
            if (lost > 0)
            {
                Said?.Invoke($"Your bag is full: {lost} {stack.Item.DisplayName} lost");
            }
        }
    }

    private void PlaceBlock()
    {
        if (_target is not VoxelRaycast.Hit hit)
            return;
        ItemDefinition? item = Player.SelectedItem();
        if (item?.Block == null)
            return;

        Vector3I target = PlaceRules.ChoosePosition(item.Block, hit, World.GetBlock);
        if (item.Block.IsClimbable)
        {
            ScaffoldingStarted?.Invoke(target, item);
            return;
        }
        if (item.Block.NeedsFarmland && !GetBlockType(target + Vector3I.Down).IsFarmland)
        {
            Said?.Invoke($"{item.DisplayName}: use a hoe on grass or dirt first");
            return;
        }
        BlockType block = FacingRules.Face(item.Block, -Player.Camera.GlobalBasis.Z);
        if (!PlaceRules.CanStandThere(block, target, World.GetBlock))
        {
            if (block.Facing != Facing.Static && !block.OtherHalf.IsEmpty)
            {
                Said?.Invoke($"{block.Name}: needs 2 free blocks in a row");
            }
            return;
        }
        if (PairedBlocks.ListHalves(target, block).Any(IsSomebodyIn))
            return;
        if (PairedBlocks.Place(World, target, block))
        {
            Vector3I above = target + Vector3I.Up;
            if (item.Block.ReplacesGround && BlockRegistry.IsPlant(World.GetBlock(above)))
            {
                World.RemoveBlock(above);
            }
            Farmland.ChooseCrop(World, target + Vector3I.Down, item.Id);
            Player.Inventory.RemoveFromSlot(Player.Inventory.SelectedSlot, 1);
            Placed?.Invoke(item.Block);
        }
    }
}
