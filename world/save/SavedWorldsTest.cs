using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class SavedWorldsTest
{
    [TestCase]
    public void ANameThatIsFreeStaysAsItIs() => AssertThat(SavedWorlds.MakeName("Little Rock", ["Home"])).IsEqual("Little Rock");

    [TestCase]
    public void ANameThatIsTakenGetsANumber()
    {
        AssertThat(SavedWorlds.MakeName("home", ["Home"])).IsEqual("home 2");
        AssertThat(SavedWorlds.MakeName("Home", ["Home", "Home 2"])).IsEqual("Home 3");
    }

    [TestCase]
    public void AnEmptyNameGetsADefault() => AssertThat(SavedWorlds.MakeName("  ", [])).IsEqual("New world");

    [TestCase]
    public void ANameNeverLeavesTheFolderOfTheWorlds()
    {
        AssertThat(SavedWorlds.MakeName("..", [])).IsEqual("New world");
        AssertThat(SavedWorlds.MakeName("../../Documents", [])).IsEqual("_.._Documents");
        AssertThat(SavedWorlds.MakeName("a\\b:c", [])).IsEqual("a_b_c");
    }
}
