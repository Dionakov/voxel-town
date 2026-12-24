using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class WordsTest
{
    [TestCase("oven", "an oven")]
    [TestCase("millstone", "a millstone")]
    public void TheArticleFitsTheNoun(string noun, string expected) => AssertThat(Words.WithArticle(noun)).IsEqual(expected);
}
