using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class BreakCrackTest
{
    [TestCase("stone", true)]
    [TestCase("leaves", true)]
    [TestCase("wooden_steps", true)]
    [TestCase("tall_grass", false)]
    [TestCase("ripe_wheat", false)]
    [TestCase("door", false)]
    [TestCase("node_iron_pure", false)]
    public void OnlySolidBlocksThatStayStillCrack(string blockKey, bool isCracking) =>
        AssertThat(BreakCrack.CanCrack(BlockRegistry.GetByKey(blockKey))).IsEqual(isCracking);
}
