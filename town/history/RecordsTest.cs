using System.Collections.Generic;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class RecordsTest
{
    private TestTown _town = null!;
    private List<string> _told = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _town = new TestTown();
        _told = [];
        _town.Town.Records.Broken += (_, item) => _told.Add(item.Id);
    }

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void OnlyTheFirstToMakeAHundredIsTold()
    {
        Worker first = _town.AddWorker("Miner").Worker;
        Worker second = _town.AddWorker("Miner").Worker;
        Make(first, 60);
        Make(second, 60);
        AssertThat(_told).IsEmpty();
        Make(first, 60);
        AssertThat(_told).ContainsExactly("coal");
        Make(first, 60);
        Make(second, 60);
        AssertThat(_told).ContainsExactly("coal");
    }

    private void Make(Worker worker, int count)
    {
        worker.AddMade("coal", count);
        _town.Town.Records.OnMade(worker, TestContent.Items.Get("coal"), count);
    }
}
