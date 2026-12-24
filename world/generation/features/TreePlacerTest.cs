using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class TreePlacerTest
{
    public const string SpeciesDir = "res://world/generation/features/trees";
    /// <summary>The middle of a chunk's floor, where the largest tree fits.</summary>
    public static readonly Vector3I Base = new Vector3I(8, 0, 8);
    public const int TrunkHeight = 8;

    /// <summary>
    /// A chunk only looks for trees within these limits, so a larger tree would be cut
    /// off at the border of the chunk.
    /// </summary>
    [TestCase]
    public void NoTreeIsLargerThanTheLimits()
    {
        foreach (string file in ResourceLoader.ListDirectory(SpeciesDir))
        {
            TreeSpecies species = TestContent.Keep(GD.Load<TreeSpecies>(SpeciesDir.PathJoin(file)));
            for (int trunkHeight = species.MinTrunkHeight; trunkHeight < species.MaxTrunkHeight + 1; trunkHeight++)
            {
                List<Vector3I> cells = DrawAndGetCells(species, trunkHeight);
                AssertThat(cells).AppendFailureMessage(file).IsNotEmpty();
                foreach (Vector3I cell in cells)
                {
                    Vector3I fromBase = (cell - Base).Abs();
                    AssertThat(Mathf.Max(fromBase.X, fromBase.Z)).AppendFailureMessage($"{file}, trunk of {trunkHeight}").IsLessEqual(TreePlacer.MaxSpread);
                    AssertThat(cell.Y - Base.Y).AppendFailureMessage($"{file}, trunk of {trunkHeight}").IsLess(TreePlacer.MaxHeight);
                }
            }
        }
    }

    [TestCase]
    public void ConesAndColumnsEndInASingleLeafAboveTheTrunk()
    {
        foreach (CanopyShape canopy in new CanopyShape[] { CanopyShape.Cone, CanopyShape.Column })
        {
            List<Vector3I> highest = DrawAndGetCells(Species(canopy), TrunkHeight).Where(cell => cell.Y > Base.Y + TrunkHeight).ToList();
            AssertThat(highest).ContainsExactly(Base + Vector3I.Up * (TrunkHeight + 1));
        }
    }

    [TestCase]
    public void AFlatCanopyLeavesTheTrunkBareUnderItsTop()
    {
        List<Vector3I> cells = DrawAndGetCells(Species(CanopyShape.Flat), TrunkHeight);
        AssertThat(cells.Contains(Base + new Vector3I(2, TrunkHeight - 1, 0))).IsTrue();
        AssertThat(cells.Contains(Base + new Vector3I(1, TrunkHeight - 2, 0))).IsFalse();
    }

    [TestCase]
    public void ASpeciesWithoutACanopyIsOnlyATrunk()
    {
        AssertThat(DrawAndGetCells(Species(CanopyShape.None), TrunkHeight)).HasSize(TrunkHeight);
    }

    [TestCase]
    public void StrandsHangUnderAHangingCanopy()
    {
        List<Vector3I> cells = DrawAndGetCells(Species(CanopyShape.Hanging), TrunkHeight);
        foreach (Vector2I strand in TreePlacer.HangingStrands)
        {
            AssertThat(cells.Contains(Base + new Vector3I(strand.X, TrunkHeight - 5, strand.Y))).AppendFailureMessage(strand.ToString()).IsTrue();
        }
    }

    [TestCase]
    public void ABoulderIsHalfSunkInTheGround()
    {
        List<Vector3I> cells = DrawAndGetCells(Species(CanopyShape.Boulder), 2);
        AssertThat(cells.Contains(Base + Vector3I.Down)).IsTrue();
        AssertThat(cells.Contains(Base + Vector3I.Up)).IsTrue();
    }

    [TestCase]
    public void AFallenTrunkLiesOnTheGround()
    {
        foreach (int length in new int[] { 4, 5 })
        {
            List<Vector3I> cells = DrawAndGetCells(Species(CanopyShape.Fallen), length);
            AssertThat(cells).HasSize(length);
            foreach (Vector3I cell in cells)
            {
                AssertThat(cell.Y).IsEqual(Base.Y);
            }
        }
    }

    private static TreeSpecies Species(CanopyShape canopy)
    {
        TreeSpecies species = TestContent.Keep(new TreeSpecies());
        species.Canopy = canopy;
        species.LogBlock = BlockRegistry.GetType(BlockId.Log);
        species.LeavesBlock = BlockRegistry.GetType(BlockId.Leaves);
        return species;
    }

    private List<Vector3I> DrawAndGetCells(TreeSpecies species, int trunkHeight)
    {
        ChunkCanvas canvas = new([.. ChunkData.FilledWith(BlockId.Air).Blocks], ChunkData.ChunkBlockCount);
        TreePlacer placer = new(0, null!); // Draw() doesn't use the shape.
        placer.Draw(canvas, Vector3I.Zero, [new TreePlan(Base, species, trunkHeight)]);
        List<Vector3I> cells = [];
        foreach (int x in ChunkData.CoordsWithPadding)
        {
            foreach (int y in ChunkData.CoordsWithPadding)
            {
                foreach (int z in ChunkData.CoordsWithPadding)
                {
                    if (canvas.GetBlock(new Vector3I(x, y, z)) != BlockId.Air)
                    {
                        cells.Add(new Vector3I(x, y, z));
                    }
                }
            }
        }
        return cells;
    }
}
