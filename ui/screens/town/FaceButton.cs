using System;
using Godot;

namespace VoxelTown;

/// <summary>The face of a villager. A click opens their screen. It can be dragged onto a job.</summary>
public partial class FaceButton : TextureButton
{
    private readonly Villager _villager;
    /// <summary>The job that they leave when their face is dragged to another job.</summary>
    private readonly string _job;

    public FaceButton(Villager villager, string job, int size, Action<Villager> showVillager)
    {
        _villager = villager;
        _job = job;
        TextureNormal = Wardrobe.LoadFace(villager.Person);
        IgnoreTextureSize = true;
        StretchMode = StretchModeEnum.KeepAspectCentered;
        CustomMinimumSize = size * Vector2.One;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        FocusMode = FocusModeEnum.None;
        TooltipText = villager.NameWithTitle;
        Pressed += () => showVillager(villager);
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        SetDragPreview(Widgets.Icon(TextureNormal, (int)Size.X));
        return this;
    }

    /// <summary>Gives another job to the villager, instead of the one of the row that the face comes from.</summary>
    public void MoveTo(string job)
    {
        if (job == _job)
            return;
        if (_job != Jobs.None)
        {
            _villager.Worker.SetJob(_job, isOn: false);
        }
        _villager.Worker.SetJob(job, isOn: true);
    }
}
