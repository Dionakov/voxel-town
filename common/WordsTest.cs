using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class WordsTest
{
    [TestCase("oven", "an oven")]
    [TestCase("millstone", "a millstone")]
    public void TheArticleFitsTheNoun(string noun, string expected) => AssertThat(Words.WithArticle(noun)).IsEqual(expected);

    [TestCase(0.5, "0.5 s")]
    [TestCase(30.0, "30 s")]
    [TestCase(150.0, "2.5 min")]
    public void LongDurationsAreInMinutes(double seconds, string expected) => AssertThat(Words.FormatSeconds(seconds)).IsEqual(expected);
}
