using Godot;

namespace VoxelTown;

/// <summary>Shows the face of a villager, the way to them, and what they are doing.</summary>
public partial class PinnedVillagerRow : HBoxContainer
{
    private const int FaceSize = 32;
    /// <summary>A longer text is cut, so that the panel keeps its width while the villager works.</summary>
    private const float StatusWidth = 220.0f;

    private readonly Villager _villager;
    private readonly WayRow _way = new();
    private readonly Label _status = Widgets.Text(fontSize: Widgets.SmallFontSize, color: Widgets.Muted);

    public PinnedVillagerRow(Villager villager)
    {
        _villager = villager;
        _status.CustomMinimumSize = new Vector2(StatusWidth, 0.0f);
        _status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        this.Row(Widgets.Icon(VillagerSkins.LoadFace(villager.Person), FaceSize), texts.Row(_way, _status));
    }

    public void Update(Vector3 from, Vector3 lookDirection)
    {
        _way.Update(_villager.Person.Name, _villager.Position - from, lookDirection);
        _status.Text = _villager.Worker.StatusText;
    }
}
