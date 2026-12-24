using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// The properties of every block, by id. Global on purpose, unlike the items and the biomes: it never
/// changes, and the hot loops of the chunks read it for every block.
/// </summary>
public static class BlockRegistry
{
    public static readonly CompressedTexture2DArray Tiles = GD.Load<CompressedTexture2DArray>("res://blocks/textures/spritesheet_tiles.png");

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
    public const int MaxBlockTypes = 256;

    private const string DataDir = "res://blocks/data";

    /// <summary>The block types, by id.</summary>
    public static readonly BlockType[] BlockTypes;
    private static readonly Dictionary<StringName, BlockType> _typesByKey = [];
    /// <summary>
    /// The chunk code asks these questions for every block of every chunk. An array of plain values answers
    /// much faster than the BlockType resource.
    /// </summary>
    private static readonly bool[] _isOpaqueById;
    private static readonly bool[] _isChunkMeshedById;
    private static readonly bool[] _isNodePartById;
    private static readonly BlockShape[] _shapeById;
    private static readonly int[][] _plantLayersById;
    /// <summary>[block][part][quarter turns]</summary>
    private static readonly ModelVertex[][][][] _modelsById;
    /// <summary>[block][Slope.Index], empty for blocks that aren't slopes.</summary>
    private static readonly ModelVertex[][][] _slopesById;
    private static readonly Facing[] _facingById;
    private static readonly bool[] _joinsWallsById;
    /// <summary>Indexed by id * CubeFaces.Count + face.</summary>
    private static readonly int[] _faceLayers;

    /// <summary>Added to the texture layers of glowing blocks. Same number in chunk.gdshader.</summary>
    public const int GlowFlag = 1024;

    static BlockRegistry()
    {
        List<string> files = ResourceLoader.ListDirectory(DataDir)
            .Where(file => file.EndsWith(".tres"))
            .Order(StringComparer.Ordinal)
            .ToList();
        Debug.Assert(files.Count <= MaxBlockTypes, $"{files.Count} block types, chunks store at most {MaxBlockTypes}");

        BlockTypes = new BlockType[files.Count];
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
            BlockTypes[type.Id.Value] = type;
            _typesByKey[type.Key] = type;
        }
        foreach (StringName key in FixedIds.Keys)
        {
            Debug.Assert(_typesByKey.ContainsKey(key), $"Missing block file {DataDir}/{key}.tres");
        }
        EnrichBlocks();

        _isOpaqueById = BlockTypes.Select(type => type.IsOpaque).ToArray();
        _isChunkMeshedById = BlockTypes.Select(type => type.IsChunkMeshed).ToArray();
        _isNodePartById = BlockTypes.Select(type => type.ResourceNode != null || type.Id == BlockId.NodeFiller).ToArray();
        _shapeById = BlockTypes.Select(type => type.Shape).ToArray();
        _plantLayersById = BlockTypes.Select(ListPlantLayers).ToArray();
        _modelsById = BlockTypes.Select(ListParts).ToArray();
        _slopesById = BlockTypes.Select(ListSlopes).ToArray();
        _facingById = BlockTypes.Select(type => type.Facing).ToArray();
        _joinsWallsById = BlockTypes.Select(type => type.JoinsWalls).ToArray();
        _faceLayers = BlockTypes.SelectMany(ListFaceLayers).ToArray();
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
        Enum.GetValues<BlockFace>().Select(face => type.FaceTextureLayers[face] + (type.Glows ? GlowFlag : 0));

    /// <summary>
    /// C# runs a static constructor at the first use of its class, maybe in the middle of a chunk job.
    /// Blocks get their ids there, so call this before reading BlockType.Id from another resource.
    /// </summary>
    public static void EnsureLoaded()
    {
    }

    private static void EnrichBlocks()
    {
        long startTime = (long)Time.GetTicksUsec();
        foreach (BlockType block in BlockTypes)
        {
            block.ParticleColor = ComputeAvgColor(block);
        }
        long duration = (long)Time.GetTicksUsec() - startTime;
        GD.Print($"Enriched blocks in {(duration / 1000.0):F2}ms");
    }

    private static Color ComputeAvgColor(BlockType block)
    {
        Vector2I size = new Vector2I(Tiles.GetWidth(), Tiles.GetHeight());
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
    public static BlockType GetByKey(StringName key) => _typesByKey[key];

    /// <summary>Finds a block by a key from a save. Null if the game no longer has this block.</summary>
    public static BlockType? Find(StringName key) => _typesByKey.GetValueOrDefault(key);

    public static bool IsOpaque(BlockId id) => _isOpaqueById[id.Value];

    /// <summary>
    /// Whether the block is drawn as part of the mesh of its chunk. Resource nodes aren't, because
    /// they have a model of their own.
    /// </summary>
    public static bool IsChunkMeshed(BlockId id) => _isChunkMeshedById[id.Value];

    public static bool IsNodePart(BlockId id) => _isNodePartById[id.Value];

    public static BlockShape GetShape(BlockId id) => _shapeById[id.Value];

    public static bool IsPlant(BlockId id) => GetShape(id) == BlockShape.Cross;

    /// <summary>The texture layers a CROSS block picks from. Never empty.</summary>
    public static int[] GetPlantLayers(BlockId id) => _plantLayersById[id.Value];

    /// <summary>The triangles of a MODEL block, relative to its lowest corner.</summary>
    /// <param name="turns">How many quarter turns to rotate it, from FacingRules.</param>
    public static ModelVertex[] GetModel(BlockId id, int turns = 0, ModelPart part = ModelPart.Always) => _modelsById[id.Value][(int)part][turns];

    /// <summary>The triangles of a MODEL block that faces uphill, such as steps, for the given slope.</summary>
    public static ModelVertex[] GetSlope(BlockId id, Slope slope) => _slopesById[id.Value][slope.Index];

    public static bool JoinsWalls(BlockId id) => _joinsWallsById[id.Value];

    public static Facing GetFacing(BlockId id) => _facingById[id.Value];

    public static int GetFaceLayer(BlockId id, int face) => _faceLayers[id.Value * CubeFaces.Count + face];
}
