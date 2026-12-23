using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class FeedTest
{
    private readonly Feed<string> _feed = new(maxEntries: 2, secondsShown: 4.0);

    [TestCase]
    public void TheSameThingCountsUpAndStaysLonger()
    {
        _feed.Add("log", 3);
        _feed.Tick(3.0);
        _feed.Add("log", 2);
        _feed.Tick(3.0);
        AssertThat(_feed.Entries.Single().Count).IsEqual(5);
    }

    [TestCase]
    public void LinesGoAwayOneByOne()
    {
        _feed.Add("log");
        _feed.Tick(2.0);
        _feed.Add("apple");
        _feed.Tick(2.5);
        AssertThat(_feed.Entries.Single().Subject).IsEqual("apple");
        _feed.Tick(2.0);
        AssertThat(_feed.Entries.Count).IsEqual(0);
    }

    [TestCase]
    public void TheOldestMakesRoom()
    {
        _feed.Add("log");
        _feed.Add("apple");
        _feed.Add("fiber");
        AssertThat(string.Join(",", _feed.Entries.Select(entry => entry.Subject))).IsEqual("apple,fiber");
    }
}
