using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class SkillsTest
{
    private const string Baker = "Baker";
    private const string Miner = "Miner";

    [TestCase]
    public void WorkEarnsStarsUpToTheLast()
    {
        Skills skills = new(new Dictionary<string, int>());
        AssertThat(skills.GetStars(Baker)).IsEqual(0);
        AssertThat(skills.GetSpeedRatio(Baker)).IsEqual(1.0);
        skills.Practice(Baker, Skills.SecondsPerStar - 1.0);
        AssertThat(skills.GetStars(Baker)).IsEqual(0);
        skills.Practice(Baker, 1.0);
        AssertThat(skills.GetStars(Baker)).IsEqual(1);
        AssertThat(skills.GetSpeedRatio(Baker)).IsEqualApprox(1.1, 0.001);
        AssertThat(skills.GetStars(Miner)).AppendFailureMessage("another job").IsEqual(0);
        skills.Practice(Baker, 100.0 * Skills.SecondsPerStar);
        AssertThat(skills.GetStars(Baker)).IsEqual(Skills.MaxStars);
        AssertThat(skills.GetSpeedRatio(Baker)).IsEqualApprox(1.7, 0.001);
    }

    [TestCase]
    public void TheLastStarMakesAMasterOnce()
    {
        Skills skills = new(new Dictionary<string, int> { [Baker] = 4 });
        List<string> mastered = [];
        skills.BecameMaster += mastered.Add;
        AssertThat(skills.MasteredJob).IsNull();
        skills.Practice(Baker, Skills.SecondsPerStar);
        skills.Practice(Baker, Skills.SecondsPerStar);
        AssertThat(mastered.Single()).IsEqual(Baker);
        AssertThat(skills.MasteredJob).IsEqual(Baker);
    }

    [TestCase]
    public void SomebodyCanArriveAsAMaster() =>
        AssertThat(new Skills(new Dictionary<string, int> { [Miner] = 4, [Baker] = Skills.MaxStars }).MasteredJob).IsEqual(Baker);

    [TestCase]
    public void TheBestJobComesFirst()
    {
        Skills skills = new(new Dictionary<string, int> { [Miner] = 1, [Baker] = 3, ["Smith"] = 0 });
        AssertThat(skills.ListJobs().ToArray()).ContainsExactly(Baker, Miner);
    }

    [TestCase]
    public void ASaveKeepsWhatTheyLearned()
    {
        Dictionary<string, int> onArrival = new() { [Baker] = 4 };
        Skills skills = new(onArrival);
        skills.Practice(Baker, Skills.SecondsPerStar);
        skills.Practice(Miner, 1.5 * Skills.SecondsPerStar);
        Skills loaded = new(onArrival);
        loaded.Restore(skills.GetState());
        AssertThat(loaded.GetStars(Miner)).IsEqual(1);
        AssertThat(loaded.MasteredJob).IsEqual(Baker);
        loaded.Practice(Miner, 0.5 * Skills.SecondsPerStar);
        AssertThat(loaded.GetStars(Miner)).IsEqual(2);
    }
}
