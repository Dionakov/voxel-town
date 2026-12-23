using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class DaySkyTest
{
    [TestCase]
    public void ATintChangesTheColorButNotTheBrightness()
    {
        DaySky sky = AutoFree(new DaySky());
        sky.Tint = new Color(1.0f, 0.5f, 0.25f);
        Color night = sky.ApplyTint(new Color(0.0f, 0.0f, 0.1f), 1.0);
        AssertThat((double)night.R).IsEqualApprox(0.1, 0.001);
        AssertThat((double)night.G).IsEqualApprox(0.05, 0.001);
        AssertThat(sky.ApplyTint(Colors.SkyBlue, 0.0).IsEqualApprox(Colors.SkyBlue)).IsTrue();
    }
}
