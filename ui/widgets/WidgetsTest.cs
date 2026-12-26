using GdUnit4;

using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class WidgetsTest
{
    [TestCase]
    public void FormatDistanceSwitchesToKmWhenDistanceGreaterThan1Km()
    {
        string justBelow1Km = Widgets.FormatDistance(999.4999);
        AssertThat(justBelow1Km).IsEqual("999 m");

        string roundsUpTo1Km = Widgets.FormatDistance(999.5);
        AssertThat(roundsUpTo1Km).IsEqual("1.0 km");

        string above1Km = Widgets.FormatDistance(3400.0);
        AssertThat(above1Km).IsEqual("3.4 km");
    }
}
