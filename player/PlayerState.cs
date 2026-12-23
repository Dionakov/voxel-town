using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the player.</summary>
public sealed record PlayerState(Vector3 Position, bool IsFlyMode, double Food = Hunger.Max)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["position"] = new Godot.Collections.Array { Position.X, Position.Y, Position.Z },
        ["is_fly_mode"] = IsFlyMode,
        ["food"] = Food,
    };

    /// <summary>Null if the saved data doesn't say where the player is.</summary>
    public static PlayerState? Import(Godot.Collections.Dictionary data)
    {
        Variant savedPosition = data.GetValueOrDefault("position");
        if (savedPosition.VariantType != Variant.Type.Array || savedPosition.AsGodotArray() is not [var x, var y, var z]
            || !new[] { x, y, z }.All(number => number.IsNumber()))
        {
            GD.PushWarning($"Player: unreadable saved position {savedPosition}, not moved");
            return null;
        }
        return new PlayerState(
            new Vector3((float)x, (float)y, (float)z),
            data.GetValueOrDefault("is_fly_mode", false),
            data.GetValueOrDefault("food", Hunger.Max));
    }
}
