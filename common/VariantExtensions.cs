using Godot;

namespace VoxelTown;

public static class VariantExtensions
{
    /// <summary>JSON has one type of number, but Godot has two.</summary>
    public static bool IsNumber(this Variant value) => value.VariantType is Variant.Type.Float or Variant.Type.Int;
}
