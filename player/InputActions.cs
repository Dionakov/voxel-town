using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The actions that are read on every tick. A string literal would create an engine object each time, and
/// thousands of them make the garbage collector stop the game.
/// </summary>
public static class InputActions
{
    public static readonly StringName MoveLeft = "move_left";
    public static readonly StringName MoveRight = "move_right";
    public static readonly StringName MoveForward = "move_forward";
    public static readonly StringName MoveBack = "move_back";
    public static readonly StringName Jump = "jump";
    public static readonly StringName Sprint = "sprint";
    public static readonly StringName FlyLower = "fly_lower";
    public static readonly StringName FlyHigher = "fly_higher";
    public static readonly StringName BreakBlock = "break_block";
    public static readonly StringName PlaceBlock = "place_block";
    public static readonly StringName PickBlock = "pick_block";
    public static readonly StringName Turn = "turn";
    public static readonly StringName RaiseDesign = "raise_design";
    public static readonly StringName LowerDesign = "lower_design";
    public static readonly StringName ToggleDesigns = "toggle_designs";
    public static readonly StringName HotbarNext = "hotbar_next";
    public static readonly StringName HotbarPrevious = "hotbar_previous";
    public static readonly StringName DebugSpeedUpTime = "debug_speed_up_time";
    /// <summary>The actions of the hotbar keys, one for each slot.</summary>
    public static readonly StringName[] Hotbar = [.. Enumerable.Range(1, Inventory.HotbarSize).Select(slot => new StringName($"hotbar_{slot}"))];
}
