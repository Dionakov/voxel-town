using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class AwayReportTest
{
    [TestCase]
    public void NamesTheLargestChanges()
    {
        Dictionary<string, int> changes = new() { ["log"] = 1, ["bread"] = 40, ["wheat"] = -12, ["flour"] = 5, ["planks"] = 3 };
        string report = AwayReport.Describe(changes.ToDictionary(change => TestContent.Items.Get(change.Key), change => change.Value));
        AssertThat(report).IsEqual("While you were away: 40 more Bread, 12 fewer Wheat, 5 more Flour, 3 more Planks");
    }
}
