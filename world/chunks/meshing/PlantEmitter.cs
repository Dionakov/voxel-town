using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// CROSS blocks: two quads crossed in an X, with a random texture, offset, height and twist per
/// block. UV2: x = texture layer, y = random 0..1 per plant (wind phase).
/// </summary>
public class PlantEmitter : SurfaceEmitter
{
    public const double HalfWidth = 0.6;
    public const double MaxOffset = 0.2;
    public const double MinHeight = 0.7;
    public const double MaxHeight = 1.0;
    public const double MaxTwist = Math.PI / 8.0;

    /// <summary>
    /// The random look comes from the world position, not the local one: otherwise every chunk
    /// would repeat the same pattern.
    /// </summary>
    private Vector3I _chunkOrigin;
    private readonly Vector3[] _corners = [Vector3.Zero, Vector3.Zero, Vector3.Zero, Vector3.Zero];

    public PlantEmitter(Vector3I chunkPosition)
    {
        _chunkOrigin = chunkPosition * ChunkData.ChunkSize;
    }

    public void AddPlant(Vector3I local, int blockId)
    {
        long random = (uint)GD.Hash(_chunkOrigin + local);
        int[] layers = BlockRegistry.GetPlantLayers(blockId);
        int layer = layers[(int)(random % layers.Length)];
        double offsetX = RandomSigned(random, 4) * MaxOffset;
        double offsetZ = RandomSigned(random, 12) * MaxOffset;
        double height = Mathf.Lerp(MinHeight, MaxHeight, RandomUnit(random, 20));
        double twist = RandomSigned(random, 28) * MaxTwist;
        double phase = RandomUnit(random, 36);

        Vector3 baseCenter = (Vector3)local + new Vector3((float)(0.5 + offsetX), 0.0f, (float)(0.5 + offsetZ));
        Vector3 up = new Vector3(0.0f, (float)height, 0.0f);
        for (int quad = 0; quad < 2; quad++)
        {
            double angle = Math.PI / 4.0 + twist + quad * Math.PI / 2.0;
            Vector3 halfWidth = new Vector3((float)Mathf.Cos(angle), 0.0f, (float)Mathf.Sin(angle)) * (float)HalfWidth;
            _corners[0] = baseCenter - halfWidth;
            _corners[1] = baseCenter - halfWidth + up;
            _corners[2] = baseCenter + halfWidth + up;
            _corners[3] = baseCenter + halfWidth;
            foreach (int corner in CubeFaces.TrianglesDiagonal02)
            {
                _vertices.Add(_corners[corner]);
                // Up, not the quad's own normal: lit like the ground under it, from every side.
                _normals.Add(Vector3.Up);
                _uvs.Add(CubeFaces.CornerUvs[corner]);
                _uvs2.Add(new Vector2(layer, (float)phase));
            }
        }
    }

    /// <summary>0..1 from 8 bits of a hash.</summary>
    private static double RandomUnit(long random, int shift) => ((random >> shift) & 0xFF) / 255.0;

    /// <summary>-1..1 from 8 bits of a hash.</summary>
    private static double RandomSigned(long random, int shift) => (RandomUnit(random, shift) - 0.5) * 2.0;
}
