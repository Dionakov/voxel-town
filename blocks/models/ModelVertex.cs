using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A corner of a triangle, relative to the lowest corner of the block.</summary>
public readonly record struct ModelVertex(Vector3 Position, Vector3 Normal, Vector2 Uv, int TextureLayer)
{
    /// <summary>
    /// The triangles of a model made of boxes. Each face shows the part of the texture that is at
    /// the same place on the full block.
    /// </summary>
    public static ModelVertex[] ListFrom(IEnumerable<ModelBox> boxes) => ListFrom(boxes.Select(box => box.Shape));

    public static ModelVertex[] ListFrom(IEnumerable<BoxShape> boxes) =>
        (from box in boxes
         from face in Enumerable.Range(0, CubeFaces.Count)
         from corner in CubeFaces.TrianglesDiagonal02
         select FromCorner(box, face, corner)).ToArray();

    /// <summary>Turns the vertex around the middle of the block. The turns are the same as in FacingRules.Fronts.</summary>
    public ModelVertex Turn(int turns)
    {
        ModelVertex turned = this;
        for (int turn = 0; turn < turns; turn++)
        {
            (Vector3 position, Vector3 normal) = (turned.Position, turned.Normal);
            turned = turned with { Position = new Vector3(1.0f - position.Z, position.Y, position.X), Normal = new Vector3(-normal.Z, normal.Y, normal.X) };
        }
        return turned;
    }

    private static ModelVertex FromCorner(BoxShape box, int face, int corner)
    {
        Vector3[] cubeCorners = CubeFaces.CornerPositions[face];
        Vector3 from = box.From / ModelBox.UnitsPerBlock;
        Vector3 to = box.To / ModelBox.UnitsPerBlock;
        Vector3 position = from + cubeCorners[corner] * (to - from);
        // Corner 0 is the bottom left of the tile, corner 1 the top left, corner 3 the bottom right.
        Vector3 fromBottomLeft = position - cubeCorners[0];
        Vector2 uv = new(
            fromBottomLeft.Dot(cubeCorners[3] - cubeCorners[0]),
            1.0f - fromBottomLeft.Dot(cubeCorners[1] - cubeCorners[0]));
        return new ModelVertex(position, CubeFaces.NormalVectors[face], uv, box.TextureLayer + (box.Glows ? BlockRegistry.GlowFlag : 0));
    }
}
