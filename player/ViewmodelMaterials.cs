using System.Collections.Generic;
using Godot;

namespace VoxelTown;

public static class ViewmodelMaterials
{
    /// <summary>
    /// Pulls the held item close enough to the camera to stay in front of a wall the player is pressed against
    /// (collision box half-width 0.3), while staying past the camera's near plane.
    /// </summary>
    public const double ZClipScale = 0.3;

    private static readonly Dictionary<Material, Material> _copies = [];
    private static StandardMaterial3D _default;

    /// <summary>The source material is shared with the world or the icons, so the held item gets its own copy.</summary>
    public static Material ForMaterial(Material source)
    {
        if (source == null)
        {
            if (_default == null)
            {
                _default = new StandardMaterial3D();
                Configure(_default);
            }
            return _default;
        }
        if (!_copies.ContainsKey(source))
        {
            Material copy = (Material)source.Duplicate();
            Configure(copy);
            _copies[source] = copy;
        }
        return _copies[source];
    }

    private static void Configure(Material material)
    {
        if (material is BaseMaterial3D)
        {
            BaseMaterial3D @base = material as BaseMaterial3D;
            @base.UseZClipScale = true;
            @base.ZClipScale = (float)ZClipScale;
        }
        else if (material is ShaderMaterial)
        {
            (material as ShaderMaterial).SetShaderParameter("z_clip_scale", ZClipScale);
        }
        else
        {
            GD.PushWarning($"ViewmodelMaterials: {material} can't be drawn in front of walls");
        }
    }
}
