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

    /// <summary>Blocks the code names directly get these ids; the others follow in file name order.</summary>
    public const int AirId = 0;
    public const int StoneId = 1;
    public const int DirtId = 2;
    public const int GrassId = 3;
    public const int LogId = 4;
    public const int LeavesId = 5;
    public const int NodeFillerId = 6;
    public const int WaterId = 7;
    public const int IceId = 8;
    private static readonly Dictionary<StringName, int> FixedIds = new()
    {
        ["air"] = AirId,
        ["stone"] = StoneId,
        ["dirt"] = DirtId,
        ["grass"] = GrassId,
        ["log"] = LogId,
        ["leaves"] = LeavesId,
        ["node_filler"] = NodeFillerId,
        ["water"] = WaterId,
        ["ice"] = IceId,
    };
    /// <summary>Chunks store ids in bytes.</summary>
    public const int MaxBlockTypes = 256;

    private const string DataDir = "res://blocks/data";

    /// <summary>Indexed by id.</summary>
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
            if (FixedIds.ContainsKey(type.Key))
            {
                type.Id = FixedIds[type.Key];
            }
            else
            {
                type.Id = nextId;
                nextId += 1;
            }
            BlockTypes[type.Id] = type;
            _typesByKey[type.Key] = type;
        }
        foreach (StringName key in FixedIds.Keys)
        {
            Debug.Assert(_typesByKey.ContainsKey(key), $"Missing block file {DataDir}/{key}.tres");
        }
        EnrichBlocks();

        _isOpaqueById = BlockTypes.Select(type => type.IsOpaque).ToArray();
        _isChunkMeshedById = BlockTypes.Select(type => type.IsChunkMeshed).ToArray();
        _isNodePartById = BlockTypes.Select(type => type.ResourceNode != null || type.Id == NodeFillerId).ToArray();
        _shapeById = BlockTypes.Select(type => type.Shape).ToArray();
        _plantLayersById = BlockTypes.Select(ListPlantLayers).ToArray();
        _faceLayers = BlockTypes.SelectMany(ListFaceLayers).ToArray();
    }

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
            Image image = Tiles.GetLayerData(block.FaceTextureLayers[(BlockFace)face]);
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

    public static BlockType GetType(int id) => BlockTypes[id];

    /// <summary>key: the file name without extension, e.g. &amp;"node_copper_pure". Null if there's no such block.</summary>
    public static BlockType GetByKey(StringName key) => _typesByKey.GetValueOrDefault(key);

    /// <summary>The anchor block of a resource node. Null if there's no such node.</summary>
    public static BlockType GetNodeBlock(StringName kind, NodePurity purity)
    {
        foreach (BlockType type in BlockTypes)
        {
            if (type.ResourceNode != null && type.ResourceNode.Kind == kind && type.ResourceNode.Purity == purity)
                return type;
        }
        return null;
    }

    public static bool IsOpaque(int id) => _isOpaqueById[id];

    /// <summary>Drawn in the mesh of its chunk. Resource nodes have their own model instead.</summary>
    public static bool IsChunkMeshed(int id) => _isChunkMeshedById[id];

    public static bool IsNodePart(int id) => _isNodePartById[id];

    public static BlockShape GetShape(int id) => _shapeById[id];

    public static bool IsPlant(int id) => GetShape(id) == BlockShape.Cross;

    /// <summary>The texture layers a CROSS block picks from. Never empty.</summary>
    public static int[] GetPlantLayers(int id) => _plantLayersById[id];

    public static int GetFaceLayer(int id, int face) => _faceLayers[id * CubeFaces.Count + face];
}
