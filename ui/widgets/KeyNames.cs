using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Gives the name of the key for an action, as printed on the player's keyboard.</summary>
public static class KeyNames
{
    public static string Get(StringName action) => InputMap.ActionGetEvents(action).FirstOrDefault() switch
    {
        InputEventMouseButton { ButtonIndex: MouseButton.Left } => "Left click",
        InputEventMouseButton { ButtonIndex: MouseButton.Right } => "Right click",
        InputEventMouseButton { ButtonIndex: MouseButton.Middle } => "Middle click",
        InputEventMouseButton => "Mouse wheel",
        InputEventKey { PhysicalKeycode: Key.None } key => OS.GetKeycodeString(key.Keycode),
        InputEventKey key => GetPrinted(key.PhysicalKeycode),
        _ => "?",
    };

    private static string GetPrinted(Key physicalKey)
    {
        // On a French keyboard, the key above A types "&", but everybody calls it 1.
        if (physicalKey is >= Key.Key0 and <= Key.Key9)
            return OS.GetKeycodeString(physicalKey);
        Key printed = DisplayServer.KeyboardGetKeycodeFromPhysical(physicalKey);
        return OS.GetKeycodeString(printed == Key.None ? physicalKey : printed);
    }
}
