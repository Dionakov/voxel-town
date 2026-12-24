using System.Collections.Generic;
using Godot;

namespace VoxelTown;

public static class ViewmodelMaterials
{
    /// <summary>
    /// Pulls the held item close enough to the camera to stay in front of a wall the player is pressed against
    /// (collision box half-width 0.3), while staying past the camera's near plane.
    /// </summary>
    private const double ZClipScale = 0.3;

    private static readonly Dictionary<Material, Material> Copies = [];
    private static StandardMaterial3D? _default;

    /// <summary>The source material is shared with the world or the icons, so the held item gets its own copy.</summary>
    public static Material ForMaterial(Material? source)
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
        if (!Copies.TryGetValue(source, out Material? copy))
        {
            copy = (Material)source.Duplicate();
            Configure(copy);
            Copies[source] = copy;
        }
        return copy;
    }

    private static void Configure(Material material)
    {
        if (material is BaseMaterial3D standardMaterial)
        {
            standardMaterial.UseZClipScale = true;
            standardMaterial.ZClipScale = (float)ZClipScale;
        }
        else if (material is ShaderMaterial shaderMaterial)
        {
            shaderMaterial.SetShaderParameter("z_clip_scale", ZClipScale);
        }
        else
        {
            GD.PushWarning($"ViewmodelMaterials: {material} can't be drawn in front of walls");
        }
    }
}
