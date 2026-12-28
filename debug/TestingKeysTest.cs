using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

/// <summary>Checks the input map of the project, where the testing keys are the actions whose name starts with "debug_".</summary>
[TestSuite]
[RequireGodotRuntime]
public class TestingKeysTest
{
    [TestCase]
    public void EveryTestingKeyNeedsCtrl()
    {
        foreach (StringName action in InputMap.GetActions().Where(IsTestingAction))
        {
            AssertThat(ListKeys(action).All(key => key.CtrlPressed)).OverrideFailureMessage($"{action} works without Ctrl").IsTrue();
        }
    }

    /// <summary>An ordinary key also works while Ctrl is held, so one key would do two things at once.</summary>
    [TestCase]
    public void NoTestingKeyIsAlsoAnOrdinaryKey()
    {
        HashSet<Key> ordinary = InputMap.GetActions()
            .Where(action => !IsTestingAction(action) && !action.ToString().StartsWith("ui_"))
            .SelectMany(ListKeys)
            .Select(key => key.PhysicalKeycode)
            .ToHashSet();
        foreach (StringName action in InputMap.GetActions().Where(IsTestingAction))
        {
            AssertThat(ListKeys(action).Any(key => ordinary.Contains(key.PhysicalKeycode))).OverrideFailureMessage($"The key of {action} does something else too").IsFalse();
        }
    }

    private static bool IsTestingAction(StringName action) => action.ToString().StartsWith("debug_");

    private static IEnumerable<InputEventKey> ListKeys(StringName action) => InputMap.ActionGetEvents(action).OfType<InputEventKey>();
}
