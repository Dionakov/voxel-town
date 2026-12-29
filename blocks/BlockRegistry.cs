using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The properties of every block, by id. Global on purpose, unlike the items and the biomes: it never
/// changes, and the hot loops of the chunks read it for every block.
/// </summary>
public static class BlockRegistry
{
    private static readonly CompressedTexture2DArray Tiles = GD.Load<CompressedTexture2DArray>("res://blocks/textures/spritesheet_tiles.png");

    private static readonly Dictionary<StringName, BlockId> FixedIds = new()
    {
        ["air"] = BlockId.Air,
        ["stone"] = BlockId.Stone,
        ["dirt"] = BlockId.Dirt,
        ["grass"] = BlockId.Grass,
        ["log"] = BlockId.Log,
        ["leaves"] = BlockId.Leaves,
        ["node_filler"] = BlockId.NodeFiller,
        ["water"] = BlockId.Water,
        ["ice"] = BlockId.Ice,
    };
    /// <summary>Chunks store ids in bytes.</summary>
    private const int MaxBlockTypes = 256;

    private const string DataDir = "res://blocks/data";

    /// <summary>The block types, by id.</summary>
    public static readonly BlockType[] BlockTypes;
    /// <summary>By key and TurnSuffix.</summary>
    private static readonly Dictionary<StringName, BlockType> TypesByKey = [];
    /// <summary>
    /// The chunk code asks these questions for every block of every chunk. An array of plain values answers
    /// much faster than the BlockType resource.
    /// </summary>
    private static readonly bool[] IsOpaqueById;
    private static readonly bool[] IsChunkMeshedById;
    private static readonly bool[] IsNodePartById;
    private static readonly BlockShape[] ShapeById;
    private static readonly int[][] PlantLayersById;
    /// <summary>[block][part][quarter turns]</summary>
    private static readonly ModelVertex[][][][] ModelsById;
    /// <summary>[block][Slope.Index], empty for blocks that aren't slopes.</summary>
    private static readonly ModelVertex[][][] SlopesById;
    private static readonly Facing[] FacingById;
    private static readonly int[] TurnsById;
    private static readonly bool[] JoinsWallsById;
    /// <summary>Indexed by id * CubeFaces.Count + face.</summary>
    private static readonly int[] FaceLayers;

    /// <summary>Added to the texture layers of glowing blocks. Same number in chunk.gdshader.</summary>
    public const int GlowFlag = 1024;
    /// <summary>Added to the texture layers of logs and leaves, so that a tree can shake. Same number in chunk.gdshader.</summary>
    public const int TreeFlag = 2048;

    static BlockRegistry()
    {
        List<string> files = ResourceLoader.ListDirectory(DataDir)
            .Where(file => file.EndsWith(".tres"))
            .Order(StringComparer.Ordinal)
            .ToList();

        List<BlockType> types = [];
        int nextId = FixedIds.Count;
        foreach (string file in files)
        {
            BlockType type = GD.Load<BlockType>(DataDir.PathJoin(file));
            type.Key = new StringName(file.GetBaseName());
            if (FixedIds.TryGetValue(type.Key, out BlockId fixedId))
            {
                type.Id = fixedId;
            }
            else
            {
                type.Id = new BlockId((byte)nextId);
                nextId += 1;
            }
            types.Add(type);
        }
        EnrichBlocks(types);
        foreach (BlockType type in types.Where(type => type.Facing != Facing.Static).ToList())
        {
            for (int turns = 1; turns < FacingRules.Fronts.Length; turns++)
            {
                BlockType turned = (BlockType)type.Duplicate();
                turned.Key = type.Key;
                turned.Turns = turns;
                turned.ParticleColor = type.ParticleColor;
                turned.Id = new BlockId((byte)nextId);
                nextId += 1;
                types.Add(turned);
            }
        }
        Debug.Assert(types.Count <= MaxBlockTypes, $"{types.Count} block types, chunks store at most {MaxBlockTypes}");
        BlockTypes = types.OrderBy(type => type.Id.Value).ToArray();
        foreach (BlockType type in BlockTypes)
        {
            TypesByKey[type.Key + type.TurnSuffix] = type;
        }
        foreach (StringName key in FixedIds.Keys)
        {
            Debug.Assert(TypesByKey.ContainsKey(key), $"Missing block file {DataDir}/{key}.tres");
        }

        IsOpaqueById = BlockTypes.Select(type => type.IsOpaque).ToArray();
        IsChunkMeshedById = BlockTypes.Select(type => type.IsChunkMeshed).ToArray();
        IsNodePartById = BlockTypes.Select(type => type.ResourceNode != null || type.Id == BlockId.NodeFiller).ToArray();
        ShapeById = BlockTypes.Select(type => type.Shape).ToArray();
        PlantLayersById = BlockTypes.Select(ListPlantLayers).ToArray();
        ModelsById = BlockTypes.Select(ListParts).ToArray();
        SlopesById = BlockTypes.Select(ListSlopes).ToArray();
        FacingById = BlockTypes.Select(type => type.Facing).ToArray();
        TurnsById = BlockTypes.Select(type => type.Turns).ToArray();
        JoinsWallsById = BlockTypes.Select(type => type.JoinsWalls).ToArray();
        FaceLayers = BlockTypes.SelectMany(ListFaceLayers).ToArray();
    }

    private static ModelVertex[][][] ListParts(BlockType type) =>
        Enum.GetValues<ModelPart>().Select(part => ListTurned(ModelVertex.ListFrom(type.ModelBoxes.Where(box => box.Part == part)))).ToArray();

    private static ModelVertex[][] ListSlopes(BlockType type) =>
        type.Facing == Facing.Uphill
            ? Enumerable.Range(0, Slope.Count).Select(index => ListSlope(type, Slope.FromIndex(index))).ToArray()
            : [];

    private static ModelVertex[] ListSlope(BlockType type, Slope slope) =>
        slope.LowSides == 0 ? [] : ModelVertex.ListFrom(slope.Shape(type.ModelBoxes.Select(box => box.Shape)));

    private static ModelVertex[][] ListTurned(ModelVertex[] model) =>
        Enumerable.Range(0, 4).Select(turns => model.Select(vertex => vertex.Turn(turns)).ToArray()).ToArray();

    private static int[] ListPlantLayers(BlockType type) =>
        type.PlantTextureLayers.Length > 0 ? type.PlantTextureLayers : [type.FaceTextureLayers[BlockFace.Top]];

    private static IEnumerable<int> ListFaceLayers(BlockType type) =>
        Enum.GetValues<BlockFace>().Select(face => type.FaceTextureLayers[face] + (type.Glows ? GlowFlag : 0) + (type.IsTreePart ? TreeFlag : 0));

    /// <summary>
    /// C# runs a static constructor at the first use of its class, maybe in the middle of a chunk job.
    /// Blocks get their ids there, so call this before reading BlockType.Id from another resource.
    /// </summary>
    public static void EnsureLoaded()
    {
    }

    private static void EnrichBlocks(IEnumerable<BlockType> blocks)
    {
        long startTime = (long)Time.GetTicksUsec();
        foreach (BlockType block in blocks)
        {
            block.ParticleColor = ComputeAvgColor(block);
        }
        long duration = (long)Time.GetTicksUsec() - startTime;
        GD.Print($"Enriched blocks in {duration / 1000.0:F2}ms");
    }

    private static Color ComputeAvgColor(BlockType block)
    {
        Vector2I size = new(Tiles.GetWidth(), Tiles.GetHeight());
        Color avgColor = Colors.Black;
        for (int face = 0; face < Enum.GetValues<BlockFace>().Length; face++)
        {
            Image? image = Tiles.GetLayerData(block.FaceTextureLayers[(BlockFace)face]);
            // Headless runs have no texture data.
            if (image == null)
                return block.ParticleColor;
            for (int x = 0; x < size.X; x++)
            {
                for (int y = 0; y < size.Y; y++)
                {
                    avgColor += image.GetPixel(x, y);
                }
            }
        }
        avgColor /= size.X * size.Y * Enum.GetValues<BlockFace>().Length;
        return avgColor;
    }

    public static BlockType GetType(BlockId id) => BlockTypes[id.Value];

    /// <summary>key: the file name without extension, e.g. &amp;"node_copper_pure". Throws if there's no such block.</summary>
    /// <remarks>For a block that turns, it is the type with the front towards -z.</remarks>
    public static BlockType GetByKey(StringName key) => TypesByKey[key];

    /// <summary>Finds a block by a key from a save. Null if the game no longer has this block.</summary>
    public static BlockType? Find(StringName key) => TypesByKey.GetValueOrDefault(key);

    /// <summary>The same block with its front in another direction. A block that never turns stays the same.</summary>
    /// <param name="turns">The new direction, as an index in FacingRules.Fronts.</param>
    public static BlockType GetTurned(BlockType type, int turns) => type.Facing == Facing.Static ? type : BlockTypes.First(other => other.Key == type.Key && other.Turns == turns);

    public static bool IsOpaque(BlockId id) => IsOpaqueById[id.Value];

    /// <summary>
    /// Whether the block is drawn as part of the mesh of its chunk. Resource nodes aren't, because
    /// they have a model of their own.
    /// </summary>
    public static bool IsChunkMeshed(BlockId id) => IsChunkMeshedById[id.Value];

    public static bool IsNodePart(BlockId id) => IsNodePartById[id.Value];

    public static BlockShape GetShape(BlockId id) => ShapeById[id.Value];

    public static bool IsPlant(BlockId id) => GetShape(id) == BlockShape.Cross;

    /// <summary>The texture layers a CROSS block picks from. Never empty.</summary>
    public static int[] GetPlantLayers(BlockId id) => PlantLayersById[id.Value];

    /// <summary>The triangles of a MODEL block, relative to its lowest corner.</summary>
    /// <param name="turns">How many quarter turns to rotate it, as an index in FacingRules.Fronts.</param>
    public static ModelVertex[] GetModel(BlockId id, int turns = 0, ModelPart part = ModelPart.Always) => ModelsById[id.Value][(int)part][turns];

    /// <summary>The triangles of a MODEL block that faces uphill, such as steps, for the given slope.</summary>
    public static ModelVertex[] GetSlope(BlockId id, Slope slope) => SlopesById[id.Value][slope.Index];

    public static bool JoinsWalls(BlockId id) => JoinsWallsById[id.Value];

    public static Facing GetFacing(BlockId id) => FacingById[id.Value];

    /// <summary>The direction of its front, as an index in FacingRules.Fronts.</summary>
    public static int GetTurns(BlockId id) => TurnsById[id.Value];

    public static int GetFaceLayer(BlockId id, int face) => FaceLayers[id.Value * CubeFaces.Count + face];
}
