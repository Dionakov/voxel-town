using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class WardrobeTest
{
    private readonly Wardrobe _wardrobe = new();

    [TestCase]
    public void EveryMixCanBeShown()
    {
        SeededRandom random = new(1);
        List<Outfit> outfits = Enumerable.Range(0, 300).Select(_ => _wardrobe.Pick(random)).ToList();
        foreach (Outfit outfit in outfits)
        {
            AssertThat(_wardrobe.GetParts(outfit).Hat != null).IsEqual(outfit.Hat != null);
            AssertThat(Wardrobe.LoadFace(new Person("Ada", "", outfit)).GetWidth()).IsGreater(0);
        }
        AssertThat(outfits.Distinct().Count()).AppendFailureMessage("few people look the same").IsGreater(200);
        AssertThat(outfits.Select(outfit => outfit.Hat).OfType<string>().Distinct().Count()).AppendFailureMessage("every hat").IsEqual(4);
    }

    [TestCase]
    public void TheHandsMatchTheFace()
    {
        Outfit light = new("glasses", "green_shirt", "glasses");
        Outfit dark = light with { Head = "red_hoodie" };
        AssertThat(_wardrobe.GetParts(light).Top == _wardrobe.GetParts(dark).Top).IsFalse();
        AssertThat(_wardrobe.GetParts(light).Trousers == _wardrobe.GetParts(dark).Trousers).IsTrue();
    }
}
