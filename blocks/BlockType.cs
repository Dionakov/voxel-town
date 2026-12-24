using System;
using Godot;

namespace VoxelTown;

[Tool]
[GlobalClass]
public partial class BlockType : Resource
{
    private BlockId? _id;
    /// <summary>Assigned by BlockRegistry at startup, never saved: saves name blocks, not ids.</summary>
    public BlockId Id
    {
        get => _id ?? throw new InvalidOperationException($"{ResourcePath} has no id yet: call BlockRegistry.EnsureLoaded() first");
        set => _id = value;
    }
    /// <summary>The file name without extension, assigned by BlockRegistry. Stable, unlike id.</summary>
    public StringName Key { get; set; } = null!;
    /// <summary>The average color of the faces, computed by BlockRegistry.</summary>
    public Color ParticleColor { get; set; } = Colors.Gray;

    [Export]
    public string Name { get; set; } = null!;
    [Export]
    public bool IsSolid { get; set; }
    [Export]
    public bool IsOpaque { get; set; }
    /// <summary>Ignored by resource nodes: their purity decides (GetHardness()).</summary>
    [Export]
    public double Hardness { get; set; }
    [Export]
    public Godot.Collections.Dictionary<BlockFace, int> FaceTextureLayers { get; set; } = new()
    {
        [BlockFace.Top] = 0,
        [BlockFace.Bottom] = 0,
        [BlockFace.Front] = 0,
        [BlockFace.Back] = 0,
        [BlockFace.Left] = 0,
        [BlockFace.Right] = 0,
    };
    /// <summary>Drawn as bright at night as by day. It does not light what is around it.</summary>
    [Export]
    public bool Glows { get; set; }
    [Export]
    public Drop[] Drops { get; set; } = [];
    /// <summary>Part of a tree, if there are leaves above it: breaking one fells the whole tree.</summary>
    [Export]
    public bool IsTrunk { get; set; }
    /// <summary>Leaves only: what the whole tree gives when it's felled.</summary>
    [Export]
    public TreeLoot? TreeLoot { get; set; }
    [Export]
    public GroundKind Ground { get; set; }
    /// <summary>What hills are made of under the soil. A road can go through it where nobody built.</summary>
    [Export]
    public bool IsRock { get; set; }
    /// <summary>How fast people walk on it: 1 is ordinary.</summary>
    [Export]
    public double WalkSpeedRatio { get; set; } = 1.0;
    /// <summary>Placed into the ground, instead of on top of it.</summary>
    [Export]
    public bool ReplacesGround { get; set; }
    /// <summary>Can only be placed on soil.</summary>
    [Export]
    public bool NeedsSoil { get; set; }

    /// <summary>Something people put down that the game must find again: furniture, doors, stations, crops.</summary>
    [Export]
    public bool IsFixture { get; set; }
    /// <summary>The use button does something on it, such as opening a screen, instead of placing a block.</summary>
    [Export]
    public bool IsUsable { get; set; }
    /// <summary>What the use button does, to tell the player: "Open".</summary>
    [Export]
    public string UseText { get; set; } = "";
    /// <summary>Closes a room, though people walk through it.</summary>
    [Export]
    public bool IsBarrier { get; set; }
    /// <summary>The key of the block above or below that belongs to it: see PairedBlocks.</summary>
    [Export]
    public StringName OtherHalf { get; set; } = "";
    [Export]
    public bool IsUpperHalf { get; set; }

    [ExportGroup("Picking")]
    /// <summary>What the use button gives without breaking the block. The block then becomes PickedBlock.</summary>
    [Export]
    public Drop[] PickDrops { get; set; } = [];
    /// <summary>The key of a block.</summary>
    [Export]
    public StringName PickedBlock { get; set; } = "";

    [ExportGroup("Growing")]
    /// <summary>0 for a block that doesn't grow.</summary>
    [Export]
    public double GrowSeconds { get; set; }
    /// <summary>The key of a block: two blocks that grow into each other can't load each other.</summary>
    [Export]
    public StringName GrowsInto { get; set; } = "";
    /// <summary>Instead of GrowsInto.</summary>
    [Export]
    public TreeSpecies? GrowsIntoTree { get; set; }

    [ExportGroup("Breaking")]
    [Export]
    public ToolKind ToolKind { get; set; }
    [Export]
    public bool NeedsTool { get; set; }
    [Export]
    public ResourceNodeType? ResourceNode { get; set; }
    [Export]
    public bool IsChunkMeshed { get; set; } = true;
    [Export]
    public BlockShape Shape { get; set; } = BlockShape.Cube;
    /// <summary>CROSS only: one is picked per block from its position. Empty = the TOP face layer.</summary>
    [Export]
    public int[] PlantTextureLayers { get; set; } = [];
    /// <summary>MODEL only. The front is towards -z.</summary>
    [Export]
    public ModelBox[] ModelBoxes { get; set; } = [];
    /// <summary>MODEL only: how it turns to what is beside it.</summary>
    [Export]
    public Facing Facing { get; set; }
    /// <summary>MODEL only: it joins walls, and the other blocks that do. Without it, a block only joins its own kind.</summary>
    [Export]
    public bool JoinsWalls { get; set; }
    /// <summary>Placing a block while aiming at this one replaces it instead of placing next to it.</summary>
    [Export]
    public bool IsReplaceable { get; set; }

    public bool IsTreePart => IsTrunk || TreeLoot != null;

    public double GetHardness() => ResourceNode != null ? ResourceNode.Hardness() : Hardness;
}

public enum GroundKind
{
    // Built or dug: stone, planks...
    None,
    // Not a floor for a home, and nothing grows on it: sand, gravel...
    Bare,
    // Not a floor either, but seeds grow on it: dirt, grass...
    Soil,
}

public enum BlockShape
{
    Cube,
    // Two crossed quads (tall grass): no collision, sways in the wind.
    Cross,
    // Water: no collision, drawn see-through, with a surface a little below the block's top.
    Liquid,
    // Made of boxes: furniture. Takes the whole block for walking and building.
    Model,
}

public enum BlockFace
{
    Top,
    Bottom,
    Front,
    Back,
    Left,
    Right,
}
