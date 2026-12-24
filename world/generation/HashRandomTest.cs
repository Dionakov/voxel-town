using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class HashRandomTest
{
    [TestCase]
    public void FractionUsesTheLowest16Bits()
    {
        AssertThat(HashRandom.GetFraction(0xABCD0000)).IsEqual(0.0);
        AssertThat(HashRandom.GetFraction(0xABCD8000)).IsEqual(0.5);
        AssertThat(HashRandom.GetFraction(0xABCDFFFF)).IsLess(1.0);
    }

    [TestCase]
    public void ByteFractionsUseOneByteEach()
    {
        const long hashValue = 0xFF_00_33_FF;
        AssertThat(HashRandom.GetByteFraction(hashValue, 0)).IsEqual(1.0);
        AssertThat(HashRandom.GetByteFraction(hashValue, 1)).IsEqualApprox(0.2, 0.0001);
        AssertThat(HashRandom.GetByteFraction(hashValue, 2)).IsEqual(0.0);
        AssertThat(HashRandom.GetByteFraction(hashValue, 3)).IsEqual(1.0);
    }

    [TestCase]
    public void HashedPositionsSpreadEvenly()
    {
        const int columnsPerSide = 100;
        double fractionSum = 0.0;
        double byteFractionSum = 0.0;
        for (int x = 0; x < columnsPerSide; x++)
        {
            for (int z = 0; z < columnsPerSide; z++)
            {
                fractionSum += HashRandom.GetFraction((uint)GD.Hash(new Vector2I(x, z)));
                byteFractionSum += HashRandom.GetByteFraction((uint)GD.Hash(new Vector2I(x, z)), 1);
            }
        }
        const double columnCount = columnsPerSide * columnsPerSide;
        AssertThat(fractionSum / columnCount).IsEqualApprox(0.5, 0.02);
        AssertThat(byteFractionSum / columnCount).IsEqualApprox(0.5, 0.02);
    }
}
