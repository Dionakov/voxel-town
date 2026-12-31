using Godot;

namespace VoxelTown;

/// <summary>An arrow above a villager in the world, to show who a screen is about.</summary>
public partial class VillagerMarker : Control
{
    private const float Height = 2.5f;
    private static readonly Vector2[] Arrow = [new(-13.0f, -16.0f), new(13.0f, -16.0f), Vector2.Zero];

    public VillagerMarker()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Hide();
    }

    public void Follow(Villager villager)
    {
        Vector3 place = villager.GlobalPosition + Height * Vector3.Up;
        Visible = GetViewport().GetCamera3D() is Camera3D camera && !camera.IsPositionBehind(place);
        if (Visible)
        {
            Position = GetViewport().GetCamera3D()!.UnprojectPosition(place);
        }
    }

    public override void _Draw() => DrawColoredPolygon(Arrow, Widgets.Accent);
}
