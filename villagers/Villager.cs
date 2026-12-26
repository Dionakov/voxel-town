using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// A villager in the world. It connects the worker, who decides what to do, with the body that the player sees.
/// </summary>
[GlobalClass]
public partial class Villager : Node3D
{
    private const float ArmWidth = 0.15f;
    private static readonly Vector3 BodySize = new(0.6f, 1.8f, 0.6f);

    [Export]
    public VillagerLook Look { get; set; } = null!;

    private Walker _walker = null!;
    private Stroll _stroll = null!;
    private readonly VillagerTag _tag = new();
    private ItemDefinition? _shownTool;
    private ItemDefinition? _shownCart;
    private ItemDefinition? _shownGoods;

    /// <summary>Call once, before the first tick.</summary>
    public void Setup(Worker worker, Stroll stroll, Person person, VillagerSkin skin, Vector3I? bed)
    {
        Worker = worker;
        _walker = worker.Walker;
        _stroll = stroll;
        Person = person;
        Bed = bed;
        Position = _walker.Position;
        Look.Wear(skin);
        Look.Stand();
        AddChild(_tag);
    }

    public Worker Worker { get; private set; } = null!;
    public Person Person { get; private set; } = null!;
    /// <summary>The position of their bed. Null for a villager without a home.</summary>
    public Vector3I? Bed { get; set; }
    public Vector3I Cell => _walker.Cell;
    public Vector3I? Destination => _walker.Destination;
    public bool NeedsPath => _walker.NeedsPath;
    public double WalkedDistanceTotal => _walker.WalkedDistanceTotal;

    /// <summary>Whether the villager has nothing to do and nowhere to go.</summary>
    public bool IsFree => !Worker.IsBusy && Destination == null;
    /// <summary>The villager they are talking with. Null if they aren't talking.</summary>
    public Villager? Companion { get; private set; }
    public bool IsSpeaking { get; private set; }

    /// <summary>
    /// Whether the player is looking at this villager. Their tag then shows what they do. The other tags only show a
    /// name, because a crowd would be unreadable otherwise.
    /// </summary>
    public bool IsWatched { get; set; }
    /// <summary>The middle of the body.</summary>
    public Vector3 Middle => Position + BodySize.Y / 2.0f * Vector3.Up;

    public VillagerState GetState() => new(_walker.Cell, _stroll.Center, _walker.WalkedDistanceTotal, _walker.Destination, Person: Person, Bed: Bed, Worker: Worker.GetState());

    /// <summary>Makes the villager drop their work and walk to that cell. They stroll around it afterwards.</summary>
    public void SendTo(Vector3I cell)
    {
        Worker.Stop();
        _walker.GoTo(cell);
        _stroll.Center = cell;
    }

    /// <summary>Makes the villager stand still, look at the companion, and speak or listen.</summary>
    /// <param name="isSpeaking">True to speak, false to listen.</param>
    public void TalkWith(Villager companion, bool isSpeaking)
    {
        Companion = companion;
        IsSpeaking = isSpeaking;
    }

    public void StopTalking() => Companion = null;

    /// <inheritdoc cref="Walker.FindPath"/>
    public int FindPath(int maxCells = int.MaxValue) => _walker.FindPath(maxCells);

    public void Tick(double delta)
    {
        Worker.Tick(delta);
        if (Worker.IsBusy)
        {
            _stroll.Center = _walker.Cell;
        }
        else if (IsFree && Companion == null && _stroll.Tick(_walker.Cell, delta) is Vector3I destination)
        {
            _walker.GoTo(destination);
        }
        Vector3 previousPosition = _walker.Position;
        _walker.Tick(delta);
        Position = _walker.Position;
        if (!Visible)
        {
            Visible = true;
            ResetPhysicsInterpolation();
        }
        ShowMove(_walker.Position - previousPosition, delta);
        ShowGear();
        ShowTag();
    }

    /// <summary>Moves the villager along a road while they are away. Call it instead of Tick().</summary>
    /// <param name="roadPosition">Null while the villager is away from the roads, which hides them.</param>
    public void Travel(Vector3? roadPosition, double delta)
    {
        bool appears = !Visible;
        Visible = roadPosition != null;
        if (roadPosition is not Vector3 position)
            return;
        Vector3 move = (position - Position) with { Y = 0.0f };
        Position = position;
        if (appears)
        {
            ResetPhysicsInterpolation();
        }
        else if (!move.IsZeroApprox())
        {
            Look.Walk(move.Normalized(), delta);
        }
        ShowGear();
        ShowTag();
    }

    /// <summary>The item shown in the villager's arms or cart. If they carry several kinds, it is the first one.</summary>
    private ItemDefinition? Goods => Worker.Load.Counts.Keys.FirstOrDefault();

    private void ShowTag() => _tag.Update(Person.Name, IsWatched ? Worker.Status : null, Goods?.Icon);

    private void ShowGear()
    {
        if (_shownTool != Worker.Tool)
        {
            _shownTool = Worker.Tool;
            Look.Hold(_shownTool?.Mesh);
        }
        if (_shownCart == Worker.Cart && _shownGoods == Goods)
            return;
        _shownCart = Worker.Cart;
        _shownGoods = Goods;
        Look.Pull(_shownCart?.Mesh);
        Look.Carry(_shownGoods?.Mesh);
    }

    private Aabb Body => new(Position - new Vector3(BodySize.X, 0.0f, BodySize.Z) / 2.0f, BodySize);

    public bool OverlapsBlock(Vector3I blockPosition) => Body.Intersects(new Aabb(blockPosition, Vector3.One));

    /// <summary>
    /// Whether the line between the two points crosses the villager. The box used is a little wider than
    /// the body, to include the arms.
    /// </summary>
    public bool IsBetween(Vector3 start, Vector3 end) => Body.Grow(ArmWidth).IntersectsSegment(start, end);

    private void ShowMove(Vector3 move, double delta)
    {
        // The move can be vertical only: a villager who jumps up a step doesn't move forward for a moment.
        // Keep the walking animation then.
        if (!move.IsZeroApprox())
        {
            Look.Walk(_walker.Facing, delta);
        }
        else if (Worker.CurrentStep is { Target: Vector3I target } step)
        {
            Vector3 direction = (target + Vector3.One / 2.0f - _walker.Position) with { Y = 0.0f };
            if (step.IsResting)
            {
                Look.Rest(direction, delta);
            }
            else
            {
                Look.Work(direction, delta);
            }
        }
        else if (Companion != null)
        {
            Look.Talk((Companion.Position - Position) with { Y = 0.0f }, IsSpeaking, delta);
        }
        else
        {
            Look.Stand();
        }
    }
}
