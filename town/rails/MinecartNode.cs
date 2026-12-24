using Godot;

namespace VoxelTown;

/// <summary>Draws a minecart, with a heap of goods in it when it carries something.</summary>
public partial class MinecartNode : Node3D
{
    private static readonly StringName HeapBlock = "gravel";
    private static readonly Vector3 HeapSize = new(0.55f, 0.35f, 0.75f);

    private readonly MeshInstance3D _heap;

    public MinecartNode(BlockType type)
    {
        AddChild(new MeshInstance3D { Mesh = BlockMesher.MeshBlock(type), Position = Vector3.Up / 2.0f });
        _heap = new MeshInstance3D { Mesh = BlockMesher.MeshBlock(BlockRegistry.GetByKey(HeapBlock)), Scale = HeapSize, Position = Vector3.Up / 2.0f };
        AddChild(_heap);
    }

    public void Show(Minecart minecart)
    {
        _heap.Visible = !minecart.Load.IsEmpty;
        Position = minecart.Position;
        Vector3 direction = minecart.Direction;
        if (!direction.IsZeroApprox())
        {
            Basis = Basis.LookingAt(direction, Vector3.Up);
        }
    }
}
