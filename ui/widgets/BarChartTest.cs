using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class BarChartTest
{
    [TestCase(1, 1)]
    [TestCase(3, 5)]
    [TestCase(10, 10)]
    [TestCase(11, 20)]
    [TestCase(5839, 10000)]
    [TestCase(1500000000, 2000000000)]
    public void TheScaleEndsAtARoundNumber(int value, int rounded) => AssertThat(BarChart.RoundUp(value)).IsEqual(rounded);
}
