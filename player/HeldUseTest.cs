using GdUnit4;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class HeldUseTest
{
    private bool _canContinue;
    private double _shownRatio;
    private int _finishCount;

    [BeforeTest]
    public void BeforeTest()
    {
        _canContinue = true;
        _shownRatio = 0.0;
        _finishCount = 0;
    }

    [TestCase]
    public void ItTakesEffectOnceAtTheEnd()
    {
        HeldUse use = Create();
        AssertThat(use.Tick(1.5)).IsTrue();
        AssertThat(_shownRatio).IsEqual(0.75);
        AssertThat(_finishCount).IsEqual(0);
        AssertThat(use.Tick(0.5)).IsFalse();
        AssertThat(_finishCount).IsEqual(1);
    }

    [TestCase]
    public void ItStopsWithoutEffectWhenItCantContinue()
    {
        HeldUse use = Create();
        use.Tick(1.5);
        _canContinue = false;
        AssertThat(use.Tick(1.5)).IsFalse();
        AssertThat(_finishCount).IsEqual(0);
    }

    private HeldUse Create() => new(seconds: 2.0, () => _canContinue, (ratio, _) => _shownRatio = ratio, () => _finishCount++);
}
