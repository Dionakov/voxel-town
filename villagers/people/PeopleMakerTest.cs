using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class PeopleMakerTest
{
    [TestCase]
    public void NewcomersKnowALittleAndAFewKnowALot()
    {
        PeopleMaker maker = new(Traits.Load(), VillagerSkins.Load(), new SeededRandom(1));
        List<int> stars = Enumerable.Range(0, 200).SelectMany(_ => maker.Make(TraitKind.Ordinary, []).Stars!.Values).ToList();
        AssertThat(stars.Max()).AppendFailureMessage("nobody comes as a master").IsEqual(Skills.MaxStars - 1);
        AssertThat(stars.Count(count => count == 0)).IsGreater(stars.Count / 2);
        AssertThat(stars.Count(count => count > 2)).IsLess(stars.Count / 10);
    }
}
