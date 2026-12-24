using System.Collections.Generic;
using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class BiomeDefinition : Resource
{
    /// <summary>Unique, but gaps are fine: a biome can be removed by deleting its file.</summary>
    [Export]
    public int Id { get; set; }
    /// <summary>Row of TerrainShape's biome grid, from mountains (0) to lowlands (3).</summary>
    [Export(PropertyHint.Range, "0,3")]
    public int Landform { get; set; }
    /// <summary>
    /// Columns of the grid in that row, from frozen (0) to hot (4). Empty = every column no other
    /// biome claims: exactly one biome per landform must leave it empty.
    /// </summary>
    [Export]
    public int[] Climates { get; set; } = [];
    [Export]
    public string Name { get; set; } = null!;
    /// <summary>Whether the world center can be in this biome.</summary>
    [Export]
    public bool IsGoodStart { get; set; }
    [Export]
    public Curve HeightCurve { get; set; } = null!;
    /// <summary>
    /// Optional. How much of HeightCurve applies, from the biome's border (0) to its core (1);
    /// the rest is EdgeHeight. Lets a tall biome meet a flat one without a cliff. Null = all of it.
    /// </summary>
    [Export]
    public Curve? RiseCurve { get; set; }
    [Export]
    public double EdgeHeight { get; set; }
    [Export]
    public BlockType SurfaceBlock { get; set; } = null!;
    [Export]
    public BlockType BelowBlock { get; set; } = null!;
    [Export]
    public int BelowBlockLayers { get; set; }
    /// <summary>Optional. Replaces SurfaceBlock in patches.</summary>
    [Export]
    public BlockType? PatchBlock { get; set; }
    /// <summary>A lower value gives more patches. 0 covers half the biome.</summary>
    [Export(PropertyHint.Range, "0.0,1.0")]
    public double PatchThreshold { get; set; } = 0.35;
    /// <summary>Replaces the ground under water and at its edge.</summary>
    [Export]
    public BlockType ShoreBlock { get; set; } = GD.Load<BlockType>("res://blocks/data/sand.tres");
    /// <summary>Optional. A plant that grows along the water.</summary>
    [Export]
    public BlockType? BankPlant { get; set; } = GD.Load<BlockType>("res://blocks/data/reeds.tres");
    /// <summary>Whether the water is frozen, so that its top block is ice.</summary>
    [Export]
    public bool IsFrozen { get; set; }
    [Export]
    public FastNoiseLite HeightNoise { get; set; } = GD.Load<FastNoiseLite>("res://world/generation/terrain_height_noise.tres");
    /// <summary>Chance per 8×8 block cell, 0..1.</summary>
    [Export]
    public double TreeDensity { get; set; }
    /// <summary>List one twice to make it twice as common.</summary>
    [Export]
    public TreeSpecies[] TreeSpecies { get; set; } = [GD.Load<TreeSpecies>("res://world/generation/features/trees/oak.tres")];
    /// <summary>Optional. What floats in the air of this biome.</summary>
    [Export]
    public AirEffect? AirEffect { get; set; }
    /// <summary>The color of the sky and the distance. Its alpha is the strength of the tint.</summary>
    [Export]
    public Color SkyTint { get; set; } = Colors.Transparent;
    /// <summary>
    /// How often each kind of resource node appears. Changing the order of the kinds
    /// changes the nodes of existing worlds.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<StringName, int> WeightByNodeKind { get; set; } = [];
    /// <summary>Plants on top of SurfaceBlock, where the generator leaves air: chance of each per block, 0..1.</summary>
    [Export]
    public Godot.Collections.Dictionary<BlockType, double> GroundPlants { get; set; } = [];

    /// <summary>
    /// One 18-block column (padding included) per local surface height, from -PadSize to
    /// GetAllStoneHeight(): GetColumn() copies them instead of building every column.
    /// </summary>
    public IReadOnlyList<BlockId[]> ColumnTemplates { get; private set; } = [];

    public virtual void BuildColumnTemplates()
    {
        ColumnTemplates = BuildColumnTemplatesWith(SurfaceBlock.Id, BelowBlock.Id);
    }

    protected IReadOnlyList<BlockId[]> BuildColumnTemplatesWith(BlockId surfaceId, BlockId belowId)
    {
        List<BlockId[]> templates = [];
        for (int surfaceHeight = -ChunkData.PadSize; surfaceHeight < GetAllStoneHeight() + 1; surfaceHeight++)
        {
            int surfaceBottom = Mathf.Max(surfaceHeight - 1, -ChunkData.PadSize);
            int belowBottom = Mathf.Max(surfaceBottom - BelowBlockLayers, -ChunkData.PadSize);
            BlockId[] column = new BlockId[ChunkData.DataSize];
            foreach (int y in ChunkData.CoordsWithPadding)
            {
                BlockId blockId = BlockId.Air;
                if (y < belowBottom)
                {
                    blockId = BlockId.Stone;
                }
                else if (y < surfaceBottom)
                {
                    blockId = belowId;
                }
                else if (y < surfaceHeight)
                {
                    blockId = surfaceId;
                }
                column[y + ChunkData.PadSize] = blockId;
            }
            templates.Add(column);
        }
        return templates;
    }

    /// <summary>atLandform: the column's landform value, which tells how deep inside this biome it is.</summary>
    public virtual double GetHeight(double rawHeightNoise, double atLandform)
    {
        double height = HeightCurve.Sample((float)rawHeightNoise);
        if (RiseCurve == null)
            return height;
        double core = Mathf.Clamp(1.0 - Mathf.Abs(atLandform - Landform) * 2.0, 0.0, 1.0);
        return Mathf.Lerp(EdgeHeight, height, (double)RiseCurve.Sample((float)core));
    }

    /// <summary>Everything below this y is stone.</summary>
    public virtual int GetLowestNonStone(int surfaceHeight) => surfaceHeight - 1 - BelowBlockLayers;

    public virtual bool AllowsTreeAt(int _surfaceHeight) => true;

    /// <summary>
    /// The column's 18 blocks inside the chunk starting at chunkStartY, padding included. Shared:
    /// copy it before changing it.
    /// </summary>
    public virtual BlockId[] GetColumn(int surfaceHeight, int chunkStartY, int blockX, int blockZ)
    {
        int localSurface = Mathf.Clamp(surfaceHeight - chunkStartY, -ChunkData.PadSize, GetAllStoneHeight());
        return GetColumnTemplates(surfaceHeight, blockX, blockZ)[localSurface + ChunkData.PadSize];
    }

    protected virtual IReadOnlyList<BlockId[]> GetColumnTemplates(int _surfaceHeight, int _blockX, int _blockZ) => ColumnTemplates;

    /// <summary>The lowest local surface height at which the whole column is stone.</summary>
    private int GetAllStoneHeight() => ChunkData.ChunkSize + ChunkData.PadSize + BelowBlockLayers + 1;
}
