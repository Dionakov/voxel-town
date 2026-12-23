using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class ChunkMesherTest
{
    public static readonly BlockId Stone = BlockId.Stone;

    /// <summary>[side1, side2, corner] -> AO level.</summary>
    [TestCase(false, false, false, 3)]
    [TestCase(true, false, false, 2)]
    [TestCase(false, true, false, 2)]
    [TestCase(false, false, true, 2)]
    [TestCase(true, false, true, 1)]
    [TestCase(false, true, true, 1)]
    [TestCase(true, true, false, 0)]
    [TestCase(true, true, true, 0)]
    public void VertexAo(bool side1, bool side2, bool corner, int expected)
    {
        AssertThat(FaceAo.VertexAo(side1, side2, corner)).IsEqual(expected);
    }

    [TestCase]
    public void EnclosedChunkHasNoFaces()
    {
        AssertThat(FaceCount(ChunkData.FilledWith(Stone))).IsZero();
    }

    [TestCase]
    public void EmptyChunkHasNoFaces()
    {
        AssertThat(FaceCount(ChunkData.FilledWith(BlockId.Air))).IsZero();
    }

    [TestCase]
    public void FullChunkWithoutNeighborsShowsIts6Sides()
    {
        AssertThat(FaceCount(FullChunk())).IsEqual(6 * 16 * 16);
    }

    [TestCase]
    public void FullNeighborHidesTheSideItTouches()
    {
        ChunkData data = FullChunk();
        for (int y = 0; y < ChunkData.ChunkSize; y++)
        {
            for (int z = 0; z < ChunkData.ChunkSize; z++)
            {
                data.SetBlock(new Vector3I(ChunkData.ChunkSize, y, z), Stone);
            }
        }
        AssertThat(FaceCount(data)).IsEqual(5 * 16 * 16);
    }

    [TestCase]
    public void BlockAgainstANeighborBlockHidesThatFace()
    {
        ChunkData data = ChunkData.FilledWith(BlockId.Air);
        data.SetBlock(new Vector3I(15, 5, 5), Stone);
        data.SetBlock(new Vector3I(16, 5, 5), Stone);
        AssertThat(FaceCount(data)).IsEqual(5);
    }

    [TestCase]
    public void TwoLeafBlocksShareTheFaceBetweenThem()
    {
        ChunkData data = ChunkData.FilledWith(BlockId.Air);
        data.SetBlock(new Vector3I(4, 4, 4), BlockId.Leaves);
        foreach (Vector3I direction in new Vector3I[] { Vector3I.Right, Vector3I.Up, Vector3I.Back })
        {
            data.SetBlock(new Vector3I(4, 4, 4) + direction, BlockId.Leaves);
            AssertThat(FaceCount(data)).AppendFailureMessage(direction.ToString()).IsEqual(11);
            data.SetBlock(new Vector3I(4, 4, 4) + direction, BlockId.Air);
        }
    }

    [TestCase]
    public void FurnitureDrawsEveryFaceOfItsBoxesEvenAgainstAWall()
    {
        ChunkData data = ChunkData.FilledWith(BlockId.Air);
        BlockType chair = BlockRegistry.GetByKey("chair");
        data.SetBlock(new Vector3I(4, 4, 4), chair.Id);
        AssertThat(FaceCount(data)).IsEqual(chair.ModelBoxes.Length * CubeFaces.Count);
        data.SetBlock(new Vector3I(5, 4, 4), Stone);
        AssertThat(FaceCount(data)).AppendFailureMessage("the wall keeps its face too").IsEqual((chair.ModelBoxes.Length + 1) * CubeFaces.Count);
    }

    private ChunkData FullChunk()
    {
        ChunkData data = ChunkData.FilledWith(BlockId.Air);
        for (int x = 0; x < ChunkData.ChunkSize; x++)
        {
            for (int y = 0; y < ChunkData.ChunkSize; y++)
            {
                for (int z = 0; z < ChunkData.ChunkSize; z++)
                {
                    data.SetBlock(new Vector3I(x, y, z), Stone);
                }
            }
        }
        return data;
    }

    private int FaceCount(ChunkData data)
    {
        Godot.Collections.Array blockArrays = ChunkMesher.Build(data).Blocks;
        if (blockArrays.Count == 0)
            return 0;
        Vector3[] vertices = (Vector3[])blockArrays[(int)Mesh.ArrayType.Vertex];
        return vertices.Length / 6;
    }

    [TestCase]
    public void WaterDrawsItsSurfaceAndHidesFacesBetweenWaterBlocks()
    {
        ChunkData data = ChunkData.FilledWith(BlockId.Air);
        data.SetBlock(new Vector3I(4, 4, 4), BlockId.Water);
        data.SetBlock(new Vector3I(5, 4, 4), BlockId.Water);
        ChunkSurfaces surfaces = ChunkMesher.Build(data);
        AssertThat(surfaces.Blocks).IsEmpty();
        Vector3[] vertices = (Vector3[])surfaces.Water[(int)Mesh.ArrayType.Vertex];
        AssertThat(vertices.Length).IsEqual(10 * 6);
        foreach (Vector3 vertex in vertices)
        {
            AssertThat((double)vertex.Y).IsLessEqual(4.0 + WaterEmitter.SurfaceHeight + 0.001);
        }
    }
}
