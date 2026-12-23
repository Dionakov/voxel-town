using System.Linq;
using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class VillagerSkinsTest
{
    private readonly VillagerSkins _skins = VillagerSkins.Load();

    [TestCase]
    public void TheFirstVillagersLookDifferent()
    {
        AssertThat(Enumerable.Range(0, 8).Select(_skins.Pick).Distinct().Count()).IsEqual(8);
        AssertThat(_skins.Pick(8)).IsEqual(_skins.Pick(0));
    }

    [TestCase]
    public void SkinsAreFoundByName()
    {
        VillagerSkin skin = _skins.Pick(3);
        AssertThat(_skins.Find(skin.Name)).IsEqual(skin);
        AssertThat(_skins.Find("unknown") == null).IsTrue();
        AssertThat(_skins.Find(null) == null).IsTrue();
    }
}
