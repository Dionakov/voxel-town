using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class RightHand : MeshInstance3D
{
    private static readonly Mesh HandMesh = GD.Load<Mesh>("res://player/hand_mesh.tres");

    [Export]
    public Player Player { get; set; } = null!;
    [Export]
    public BlockInteractor BlockInteractor { get; set; } = null!;

    private static readonly Vector3 SwingOffset = new(-0.1f, 0.0f, -0.1f);
    private const double SwingRollDegrees = -10.0;
    private const double SwingHalfDuration = 0.125;
    private const double ReturnDuration = 0.08;
    private const double BlockScale = 0.35;

    private Tween? _swing;
    private Vector3 _restPosition;
    private Vector3 _restRotationDegrees;

    public override void _Ready()
    {
        // Remember the pose set in the scene so every swing starts and ends there.
        _restPosition = Position;
        _restRotationDegrees = RotationDegrees;
    }

    public override void _Process(double delta)
    {
        if (BlockInteractor.IsBreaking)
        {
            // Start a new swing each time the previous one finishes, as long as the button is held.
            if (_swing == null || !_swing.IsRunning())
            {
                StartSwing();
            }
        }
        else if (_swing != null && _swing.IsRunning())
        {
            ReturnToRest();
        }
    }

    private void StartSwing()
    {
        Vector3 swungPosition = _restPosition + SwingOffset;
        Vector3 swungRotation = _restRotationDegrees + new Vector3(0.0f, 0.0f, (float)SwingRollDegrees);
        _swing = CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Sine);
        _swing.TweenProperty(this, "position", swungPosition, SwingHalfDuration);
        _swing.Parallel().TweenProperty(this, "rotation_degrees", swungRotation, SwingHalfDuration);
        _swing.TweenProperty(this, "position", _restPosition, SwingHalfDuration);
        _swing.Parallel().TweenProperty(this, "rotation_degrees", _restRotationDegrees, SwingHalfDuration);
    }

    private void ReturnToRest()
    {
        // Button released mid-swing: go back to rest quickly instead of snapping.
        _swing?.Kill();
        _swing = CreateTween().SetEase(Tween.EaseType.Out);
        _swing.TweenProperty(this, "position", _restPosition, ReturnDuration);
        _swing.Parallel().TweenProperty(this, "rotation_degrees", _restRotationDegrees, ReturnDuration);
    }

    /// <summary>
    /// Shows the item of the slot again if it is the selected one. It can change without the
    /// player selecting another slot.
    /// </summary>
    public void OnInventorySlotChanged(int slot)
    {
        if (slot == Player.Inventory.SelectedSlot)
        {
            ShowSelectedItem();
        }
    }

    public void OnInventorySelectedSlotChanged(int old, int @new) => ShowSelectedItem();

    private void ShowSelectedItem()
    {
        ItemDefinition? selectedItem = Player.SelectedItem();
        Scale = Vector3.One * (float)(selectedItem != null && selectedItem.LooksLikeBlock ? BlockScale : 1.0);
        Mesh = selectedItem == null ? HandMesh : selectedItem.Mesh;
        UseViewmodelMaterials();
    }

    private void UseViewmodelMaterials()
    {
        if (Mesh == null)
            return;
        for (int surface = 0; surface < Mesh.GetSurfaceCount(); surface++)
        {
            SetSurfaceOverrideMaterial(surface, ViewmodelMaterials.ForMaterial(Mesh.SurfaceGetMaterial(surface)));
        }
    }
}
