using System.Diagnostics;
using System.Collections.Generic;
using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// The model of a resource node: one rock shape shared by every node, crystals per anchor type.
/// Origin at the center of the model's base; the base covers the 2×2 footprint at y = GroundY.
/// </summary>
public static class BoulderMesher
{
    public static readonly ShaderMaterial RockMaterial = GD.Load<ShaderMaterial>("res://world/chunks/chunk_material.tres");
    public const int RockSeed = 11;
    public const int CrystalSeed = 23;
    public const double GroundY = 0.5;
    public const int Sectors = 8;
    /// <summary>Rock vertices fade from AO level 0 at the base to 3 at this height: a contact shadow.</summary>
    public const double ContactShadowHeight = 0.8;
    public const double MaxAoLevel = 3.0;
    public const double CrystalSink = 0.2;
    public const double CrystalShoulder = 0.65;
    public const double GoldenAngle = 2.39996;
    public const double PureGlowEnergy = 0.6;

    /// <summary>
    /// The rock is a lathe: rings of Sectors points, bottom to top, closed by an apex.
    /// radius = lerp(round_radius, the footprint's square, squareness), then jittered.
    /// The rings up to GroundY never shrink below the square (jitter only pushes them out):
    /// the rock must cover the whole footprint at ground level, or the pit left by the bottom
    /// fillers shows.
    /// </summary>
    private readonly record struct Ring(double Y, double RoundRadius, double Squareness, double Scale, Vector2 Shift, bool CoversGround);

    private static readonly Ring[] Rings = [
        new(Y: 0.0, RoundRadius: 0.0, Squareness: 1.0, Scale: 1.08, Shift: Vector2.Zero, CoversGround: true),
        new(Y: GroundY, RoundRadius: 0.0, Squareness: 1.0, Scale: 1.02, Shift: Vector2.Zero, CoversGround: true),
        new(Y: 0.95, RoundRadius: 1.0, Squareness: 0.6, Scale: 1.0, Shift: new Vector2(-0.1f, 0.05f), CoversGround: false),
        new(Y: 1.3, RoundRadius: 0.75, Squareness: 0.2, Scale: 1.0, Shift: new Vector2(0.05f, -0.05f), CoversGround: false),
    ];
    /// <summary>The skirt fills the gap under the rock where the ground beside the node is lower.</summary>
    public const double SkirtBottomY = -0.5;
    public static readonly Vector3 Apex = new Vector3(0.15f, 1.6f, -0.1f);
    public const double RadiusJitter = 0.1;
    public const double HeightJitter = 0.07;

    public static readonly IReadOnlyDictionary<NodePurity, int> CrystalCounts = new Dictionary<NodePurity, int>
    {
        [NodePurity.Impure] = 2,
        [NodePurity.Normal] = 4,
        [NodePurity.Pure] = 7,
    };

    private static readonly Dictionary<BlockId, ArrayMesh> _meshesById = [];

    public static ArrayMesh MeshBoulder(BlockType block)
    {
        if (!_meshesById.ContainsKey(block.Id))
        {
            Debug.Assert(block.ResourceNode != null, $"{block.Name} isn't a resource node");
            _meshesById[block.Id] = Build(block.ResourceNode);
        }
        return _meshesById[block.Id];
    }

    private static ArrayMesh Build(ResourceNodeType nodeType)
    {
        ArrayMesh mesh = new();
        Vector3[] rockTriangles = RockTriangles();

        SurfaceTool rock = new();
        rock.Begin(Mesh.PrimitiveType.Triangles);
        rock.SetMaterial(RockMaterial);
        for (int i = 0; i < rockTriangles.Length; i += 3)
        {
            Vector3 normal = (rockTriangles[i + 2] - rockTriangles[i]).Cross(rockTriangles[i + 1] - rockTriangles[i]).Normalized();
            for (int corner = 0; corner < 3; corner++)
            {
                Vector3 point = rockTriangles[i + corner];
                rock.SetNormal(normal);
                rock.SetUV(PlanarUV(point, normal));
                rock.SetUV2(new Vector2(nodeType.RockLayer, (float)(Mathf.Clamp(point.Y / ContactShadowHeight, 0.0, 1.0) * MaxAoLevel)));
                rock.AddVertex(point);
            }
        }
        rock.Commit(mesh);

        SurfaceTool crystals = new();
        crystals.Begin(Mesh.PrimitiveType.Triangles);
        crystals.SetMaterial(CrystalMaterial(nodeType));
        Vector3[] crystalTriangles = CrystalTriangles(rockTriangles, CrystalCounts[nodeType.Purity]);
        for (int i = 0; i < crystalTriangles.Length; i += 3)
        {
            Vector3 normal = (crystalTriangles[i + 2] - crystalTriangles[i]).Cross(crystalTriangles[i + 1] - crystalTriangles[i]).Normalized();
            for (int corner = 0; corner < 3; corner++)
            {
                crystals.SetNormal(normal);
                crystals.AddVertex(crystalTriangles[i + corner]);
            }
        }
        crystals.Commit(mesh);
        return mesh;
    }

    /// <summary>Triangles in Godot's front-face winding (clockwise seen from outside).</summary>
    private static Vector3[] RockTriangles()
    {
        SeededRandom rng = new((ulong)RockSeed);
        List<Vector3[]> rings = [];
        foreach (Ring ring in Rings)
        {
            List<Vector3> points = [];
            for (int sector = 0; sector < Sectors; sector++)
            {
                double angle = Math.Tau * sector / Sectors;
                Vector2 direction = new Vector2((float)Mathf.Cos(angle), (float)Mathf.Sin(angle));
                double radius = Mathf.Lerp(ring.RoundRadius, SquareRadius(direction), ring.Squareness) * ring.Scale;
                double y = ring.Y;
                if (ring.CoversGround)
                {
                    radius *= 1.0 + rng.NextFloat(0.0f, (float)(RadiusJitter * 0.5));
                }
                else
                {
                    radius *= 1.0 + rng.NextFloat((float)-RadiusJitter, (float)RadiusJitter);
                    y += rng.NextFloat((float)-HeightJitter, (float)HeightJitter);
                }
                Vector2 horizontal = ring.Shift + direction * (float)radius;
                points.Add(new Vector3(horizontal.X, (float)y, horizontal.Y));
            }
            rings.Add(points.ToArray());
        }

        List<Vector3> triangles = [];
        Vector3 skirtDrop = new Vector3(0.0f, (float)(SkirtBottomY - Rings[0].Y), 0.0f);
        for (int sector = 0; sector < Sectors; sector++)
        {
            int next = (sector + 1) % Sectors;
            AddQuad(triangles, rings[0][sector] + skirtDrop, rings[0][next] + skirtDrop, rings[0][next], rings[0][sector], RingCenter(0) + skirtDrop / 2.0f);
        }
        for (int ring = 0; ring < rings.Count - 1; ring++)
        {
            Vector3 inside = RingCenter(ring).Lerp(RingCenter(ring + 1), 0.5f);
            for (int sector = 0; sector < Sectors; sector++)
            {
                int next = (sector + 1) % Sectors;
                AddQuad(triangles, rings[ring][sector], rings[ring][next], rings[ring + 1][next], rings[ring + 1][sector], inside);
            }
        }
        Vector3 topInside = RingCenter(rings.Count - 1).Lerp(Apex, 0.3f);
        for (int sector = 0; sector < Sectors; sector++)
        {
            AddTriangle(triangles, rings[^1][sector], rings[^1][(sector + 1) % Sectors], Apex, topInside);
        }
        return triangles.ToArray();
    }

    /// <summary>How far the footprint's 2×2 square reaches in this direction from its center.</summary>
    private static double SquareRadius(Vector2 direction)
    {
        double halfSize = NodeFootprint.Size.X / 2.0;
        return halfSize / Mathf.Max(Mathf.Abs((double)direction.X), Mathf.Abs((double)direction.Y));
    }

    private static Vector3 RingCenter(int ring)
    {
        Vector2 shift = Rings[ring].Shift;
        return new Vector3(shift.X, (float)Rings[ring].Y, shift.Y);
    }

    /// <summary>
    /// Each crystal: a square prism sunk into the rock, its top pulled to a point, tilted outwards.
    /// The same rng sequence for every purity, so a pure node has the crystals of a normal one plus more.
    /// </summary>
    private static Vector3[] CrystalTriangles(Vector3[] rockTriangles, int count)
    {
        SeededRandom rng = new((ulong)CrystalSeed);
        List<Vector3> triangles = [];
        for (int i = 0; i < count; i++)
        {
            double angle = i * GoldenAngle + rng.NextFloat(-0.3f, 0.3f);
            double radius = rng.NextFloat(0.1f, 0.6f);
            double height = rng.NextFloat(0.4f, 0.65f) * (1.0 - 0.04 * i);
            double halfWidth = rng.NextFloat(0.05f, 0.09f);
            double yaw = rng.NextFloat(0.0f, (float)Math.Tau);
            double tilt = 0.15 + radius * 0.9 + rng.NextFloat(-0.1f, 0.1f);

            Vector3 outward = new Vector3((float)Mathf.Cos(angle), 0.0f, (float)Mathf.Sin(angle));
            Vector3 @base = SurfacePoint(rockTriangles, outward * (float)radius);
            Vector3 tiltAxis = Vector3.Up.Cross(outward).Normalized();
            Basis basis = new Basis(tiltAxis, (float)tilt) * new Basis(Vector3.Up, (float)yaw);

            List<Vector3> bottom = [];
            List<Vector3> shoulder = [];
            foreach (Vector2 corner in new Vector2[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
            {
                Vector3 offset = new Vector3((float)(corner.X * halfWidth), 0.0f, (float)(corner.Y * halfWidth));
                bottom.Add(@base + basis * (offset + new Vector3(0.0f, (float)-CrystalSink, 0.0f)));
                shoulder.Add(@base + basis * (offset + new Vector3(0.0f, (float)(height * CrystalShoulder), 0.0f)));
            }
            Vector3 tip = @base + basis * new Vector3(0.0f, (float)height, 0.0f);
            Vector3 inside = @base + basis * new Vector3(0.0f, (float)(height * 0.4), 0.0f);
            for (int side = 0; side < 4; side++)
            {
                int next = (side + 1) % 4;
                AddQuad(triangles, bottom[side], bottom[next], shoulder[next], shoulder[side], inside);
                AddTriangle(triangles, shoulder[side], shoulder[next], tip, inside);
            }
        }
        return triangles.ToArray();
    }

    /// <summary>The highest point of the rock above (x, z), found by casting a ray down through its triangles.</summary>
    private static Vector3 SurfacePoint(Vector3[] rockTriangles, Vector3 horizontal)
    {
        Vector3 from = new Vector3(horizontal.X, 10.0f, horizontal.Z);
        Vector3 best = new Vector3(horizontal.X, (float)GroundY, horizontal.Z);
        for (int i = 0; i < rockTriangles.Length; i += 3)
        {
            Variant hit = Geometry3D.RayIntersectsTriangle(from, Vector3.Down, rockTriangles[i], rockTriangles[i + 1], rockTriangles[i + 2]);
            if (hit.VariantType != Variant.Type.Nil && hit.AsVector3().Y > best.Y)
            {
                best = (Vector3)hit;
            }
        }
        return best;
    }

    private static void AddQuad(List<Vector3> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
    {
        AddTriangle(triangles, a, b, c, inside);
        AddTriangle(triangles, a, c, d, inside);
    }

    private static void AddTriangle(List<Vector3> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
    {
        Vector3 outward = (a + b + c) / 3.0f - inside;
        if ((b - a).Cross(c - a).Dot(outward) > 0.0f)
        {
            triangles.AddRange([a, c, b]);
        }
        else
        {
            triangles.AddRange([a, b, c]);
        }
    }

    /// <summary>
    /// In meters, 1 UV unit per meter: the same texel size as the blocks. Projected on the plane
    /// the face looks at most.
    /// </summary>
    private static Vector2 PlanarUV(Vector3 point, Vector3 normal)
    {
        Vector3 axis = normal.Abs();
        if (axis.Y >= axis.X && axis.Y >= axis.Z)
            return new Vector2(point.X, point.Z);
        if (axis.X >= axis.Z)
            return new Vector2(point.Z, -point.Y);
        return new Vector2(point.X, -point.Y);
    }

    private static StandardMaterial3D CrystalMaterial(ResourceNodeType nodeType)
    {
        StandardMaterial3D material = new();
        material.AlbedoColor = nodeType.CrystalColor;
        material.Roughness = 0.3f;
        if (nodeType.Purity == NodePurity.Pure)
        {
            material.EmissionEnabled = true;
            material.Emission = nodeType.CrystalColor;
            material.EmissionEnergyMultiplier = (float)PureGlowEnergy;
        }
        return material;
    }
}
