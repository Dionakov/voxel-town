using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System;
using Godot;

namespace VoxelTown;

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

    public static string BaseDir { get; set; } = "res://blocks/data";

    /// <summary>Indexed by id.</summary>
    public static BlockType[] BlockTypes { get; set; } = [];
    private static Dictionary<StringName, BlockType> _typesByKey = [];
    /// <summary>Properties per block id (1 or 0), so hot loops (mesher, enclosed check) skip the resource lookup.</summary>
    private static byte[] _opaqueById = [];
    private static byte[] _chunkMeshedById = [];
    private static byte[] _nodePartById = [];
    private static byte[] _shapeById = [];
    private static int[][] _plantLayersById = [];
    /// <summary>Texture layer per block id and face (BlockId * FaceCount + face), same reason.</summary>
    private static int[] _faceLayers = [];

    public const int FaceCount = 6;
    /// <summary>Added to the texture layers of glowing blocks. Same number in chunk.gdshader.</summary>
    public const int GlowFlag = 1024;

    static BlockRegistry()
    {
        List<string> files = ResourceLoader.ListDirectory(BaseDir)
            .Where(file => file.EndsWith(".tres")).ToList();
        files.Sort();
        Debug.Assert(files.Count <= MaxBlockTypes, $"{files.Count} block types, chunks store at most {MaxBlockTypes}");

        BlockTypes = new BlockType[files.Count];
        _typesByKey = [];
        int nextId = FixedIds.Count;
        foreach (string file in files)
        {
            BlockType type = GD.Load<BlockType>(BaseDir.PathJoin(file));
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
            Debug.Assert(_typesByKey.ContainsKey(key), $"Missing block file {BaseDir}/{key}.tres");
        }
        EnrichBlocks();

        _opaqueById = new byte[BlockTypes.Length];
        _chunkMeshedById = new byte[BlockTypes.Length];
        _nodePartById = new byte[BlockTypes.Length];
        _shapeById = new byte[BlockTypes.Length];
        _plantLayersById = new int[BlockTypes.Length][];
        _faceLayers = new int[BlockTypes.Length * FaceCount];
        foreach (BlockType type in BlockTypes)
        {
            _opaqueById[type.Id] = (byte)(type.IsOpaque ? 1 : 0);
            _chunkMeshedById[type.Id] = (byte)(type.IsChunkMeshed ? 1 : 0);
            _nodePartById[type.Id] = (byte)(type.ResourceNode != null || type.Id == NodeFillerId ? 1 : 0);
            _shapeById[type.Id] = (byte)type.Shape;
            List<int> plantLayers = type.PlantTextureLayers.ToList();
            if (plantLayers.Count == 0)
            {
                plantLayers.Add(type.FaceTextureLayers[BlockFace.Top]);
            }
            _plantLayersById[type.Id] = plantLayers.ToArray();
            foreach (BlockFace face in type.FaceTextureLayers.Keys)
            {
                _faceLayers[type.Id * FaceCount + (int)face] = type.FaceTextureLayers[face] + (type.Glows ? GlowFlag : 0);
            }
        }
    }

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

    public static bool IsOpaque(int id) => GetOpaqueTable()[id] == 1;

    public static bool IsNodePart(int id) => GetNodePartTable()[id] == 1;

    /// <summary>
    /// Hot loops (mesher): index it with the block id. 1 = opaque. Packed arrays are copy-on-write,
    /// so returning it costs nothing.
    /// </summary>
    public static byte[] GetOpaqueTable() => _opaqueById;

    public static byte[] GetChunkMeshedTable() => _chunkMeshedById;

    public static byte[] GetNodePartTable() => _nodePartById;

    public static bool IsPlant(int id) => GetShapeTable()[id] == (int)BlockShape.Cross;

    /// <summary>Hot loops (mesher): index it with the block id, values are BlockType.Shape.</summary>
    public static byte[] GetShapeTable() => _shapeById;

    /// <summary>The texture layers a CROSS block picks from. Never empty.</summary>
    public static int[] GetPlantLayers(int id) => _plantLayersById[id];

    /// <summary>Hot loops (mesher): index it with BlockId * FaceCount + face.</summary>
    public static int[] GetFaceLayerTable() => _faceLayers;
}
