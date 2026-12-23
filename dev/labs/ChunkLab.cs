using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Test bench for one Chunk: fills it with test shapes.</summary>
[Tool]
[GlobalClass]
public partial class ChunkLab : Node3D
{
    public static readonly PackedScene ChunkScene = GD.Load<PackedScene>("res://world/chunks/chunk.scn");
    /// <summary>Chunks drawn next to the lab chunk for BORDER_CROSSING, so its seams can be checked.</summary>
    public static readonly Vector3I[] BorderNeighborOffsets = [new Vector3I(1, 0, 0), new Vector3I(0, 0, 1), new Vector3I(1, 0, 1)];

    [Export]
    public CanvasLayer DebugUi { get; set; } = null!;
    [Export]
    public ChunkTestShape TestShape
    {
        get;
        set
        {
            field = value;
            Rebuild();
        }
    } = ChunkTestShape.Full;
    /// <summary>Off = every quad is cut along the same diagonal, to compare.</summary>
    [Export]
    public bool QuadFlipEnabled
    {
        get;
        set
        {
            field = value;
            CubeEmitter.QuadFlipEnabled = value;
            Rebuild();
        }
    } = true;
    [Export]
    public Chunk? Chunk { get; set; }
    [ExportToolButton("Rebuild shapes")]
    public Callable RebuildShapes => Callable.From(BuildShapesAndRebuild);

    private readonly Dictionary<ChunkTestShape, ChunkData> _shapeData = [];
    /// <summary>Created at runtime (also in the editor), never owned: they are not saved in the scene.</summary>
    private readonly List<Chunk> _neighborChunks = [];

    public override void _Ready()
    {
        BuildShapesAndRebuild();
    }

    private void BuildShapesAndRebuild()
    {
        _shapeData[ChunkTestShape.Normal] = ChunkHelper.FillNormal(new Vector3I(0, 4, 0));
        _shapeData[ChunkTestShape.SingleBlock] = ChunkHelper.FillOneCube();
        _shapeData[ChunkTestShape.Full] = ChunkHelper.FillFull();
        _shapeData[ChunkTestShape.Checkerboard] = ChunkHelper.FillCheckerboard();
        _shapeData[ChunkTestShape.OneBlockOnFloor] = ChunkHelper.FillOneBlockOnFloor();
        _shapeData[ChunkTestShape.OneBlockStep] = ChunkHelper.FillOneBlockStep();
        _shapeData[ChunkTestShape.InsideCorner] = ChunkHelper.FillInsideCorner();
        _shapeData[ChunkTestShape.OneBlockPit] = ChunkHelper.FillOneBlockPit();
        _shapeData[ChunkTestShape.TwoBlockWideTunnel] = ChunkHelper.FillTwoBlockWideTunnel();
        _shapeData[ChunkTestShape.BorderCrossing] = ChunkHelper.FillBorderCrossing();
        Rebuild();
    }

    /// <summary>The setters run while the scene loads too, before _Ready() and maybe before chunk is set.</summary>
    private void Rebuild()
    {
        if (!IsNodeReady() || Chunk == null || !_shapeData.ContainsKey(TestShape))
            return;
        Chunk.Rebuild(_shapeData[TestShape]);

        foreach (Chunk neighbor in _neighborChunks)
        {
            neighbor.QueueFree();
        }
        _neighborChunks.Clear();
        if (TestShape != ChunkTestShape.BorderCrossing)
            return;
        foreach (Vector3I offset in BorderNeighborOffsets)
        {
            Chunk neighbor = ChunkScene.Instantiate<Chunk>();
            AddChild(neighbor);
            neighbor.Position = Chunk.Position + (Vector3)(offset * ChunkData.ChunkSize);
            neighbor.Rebuild(ChunkHelper.FillBorderCrossing(offset));
            _neighborChunks.Add(neighbor);
        }
    }
}

public enum ChunkTestShape
{
    Normal,
    SingleBlock,
    Full,
    Checkerboard,
    OneBlockOnFloor,
    OneBlockStep,
    InsideCorner,
    OneBlockPit,
    TwoBlockWideTunnel,
    BorderCrossing,
}
