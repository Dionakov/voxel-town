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
    /// <summary>
    /// The direction of its front, as an index in FacingRules.Fronts. A block that turns has four types, one for each
    /// direction. They have the same key. See BlockRegistry.GetTurned().
    /// </summary>
    public int Turns { get; set; }
    /// <summary>Added to the key or to the name in saves, to tell apart the types of a block that turns.</summary>
    public string TurnSuffix => Turns == 0 ? "" : $":{Turns}";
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
    /// <summary>Whether it is drawn as bright at night as during the day. It doesn't light the blocks around it.</summary>
    [Export]
    public bool Glows { get; set; }
    [Export]
    public Drop[] Drops { get; set; } = [];
    /// <summary>
    /// Whether it is the trunk of a tree. If enough leaves touch the trunk, breaking one block fells the whole tree.
    /// </summary>
    [Export]
    public bool IsTrunk { get; set; }
    /// <summary>Only for leaves: what the whole tree gives when it is felled.</summary>
    [Export]
    public TreeLoot? TreeLoot { get; set; }
    [Export]
    public GroundKind Ground { get; set; }
    /// <summary>
    /// Whether it is the rock that hills are made of. Roads can go through it with a
    /// tunnel, except where someone built.
    /// </summary>
    [Export]
    public bool IsRock { get; set; }
    /// <summary>How fast people walk on it. 1 is the normal speed.</summary>
    [Export]
    public double WalkSpeedRatio { get; set; } = 1.0;
    /// <summary>Whether it is placed in the ground, in place of the block there, instead of on top of it.</summary>
    [Export]
    public bool ReplacesGround { get; set; }
    /// <summary>Can only be placed on soil.</summary>
    [Export]
    public bool NeedsSoil { get; set; }
    /// <summary>Can only be placed on farmland.</summary>
    [Export]
    public bool NeedsFarmland { get; set; }
    /// <summary>Whether it is soil that somebody prepared with a hoe. See Farmland.</summary>
    [Export]
    public bool IsFarmland { get; set; }
    /// <summary>Only for farmland: the id of the seeds that villagers plant there. Empty if they plant nothing.</summary>
    [Export]
    public StringName Crop { get; set; } = "";

    /// <summary>
    /// Whether it is something that people place and the game must be able to find again, such as furniture, doors,
    /// stations and crops. See Fixtures.
    /// </summary>
    [Export]
    public bool IsFixture { get; set; }
    /// <summary>
    /// Whether the use button does something with it, such as opening a screen. If not, the
    /// button places a block against it.
    /// </summary>
    [Export]
    public bool IsUsable { get; set; }
    /// <summary>The name of what the use button does, shown to the player, such as "Open".</summary>
    [Export]
    public string UseText { get; set; } = "";
    /// <summary>Whether it closes a room although people can walk through it, such as a door.</summary>
    [Export]
    public bool IsBarrier { get; set; }
    /// <summary>The key of the other half, for something two blocks large. See PairedBlocks.</summary>
    [Export]
    public StringName OtherHalf { get; set; } = "";
    /// <summary>Whether it is the half that never counts by itself, such as the upper half of a door.</summary>
    [Export]
    public bool IsSecondHalf { get; set; }

    /// <summary>
    /// Whether the player goes up and down inside it, like scaffolding. It must not be solid. It only helps to build, so it never
    /// belongs to a building.
    /// </summary>
    [Export]
    public bool IsClimbable { get; set; }

    /// <summary>What the player gets by picking it with the use button. The block then changes to PickedBlock.</summary>
    [ExportGroup("Picking")]
    [Export]
    public Drop[] PickDrops { get; set; } = [];
    /// <summary>The key of the block that is left after picking.</summary>
    [Export]
    public StringName PickedBlock { get; set; } = "";

    /// <summary>How long it takes to grow into the next stage. 0 for a block that doesn't grow.</summary>
    [ExportGroup("Growing")]
    [Export]
    public double GrowSeconds { get; set; }
    /// <summary>
    /// The key of the next stage. It is a key and not a BlockType because two resources that refer
    /// to each other can't be loaded.
    /// </summary>
    [Export]
    public StringName GrowsInto { get; set; } = "";
    /// <summary>The tree that it grows into. Replaces GrowsInto.</summary>
    [Export]
    public TreeSpecies? GrowsIntoTree { get; set; }

    /// <summary>The sound of someone who works there. Null for the sound of what the block is made of. See BlockSounds.</summary>
    [ExportGroup("Sound")]
    [Export]
    public AudioStream? WorkSound { get; set; }
    /// <summary>The sound of the use button, such as the ring of a bell. Null for silence.</summary>
    [Export]
    public AudioStream? UseSound { get; set; }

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
    /// <summary>MODEL only. The front of the model is towards -z.</summary>
    [Export]
    public ModelBox[] ModelBoxes { get; set; } = [];
    /// <summary>MODEL only: which direction it gets when it is placed.</summary>
    [Export]
    public Facing Facing { get; set; }
    /// <summary>
    /// MODEL only: whether it connects to walls and to other blocks with this property, like a fence. If not, it only
    /// connects to blocks of its own type.
    /// </summary>
    [Export]
    public bool JoinsWalls { get; set; }
    /// <summary>Placing a block while aiming at this one replaces it instead of placing next to it.</summary>
    [Export]
    public bool IsReplaceable { get; set; }

    public bool IsTreePart => IsTrunk || TreeLoot != null;

    public double GetHardness() => ResourceNode?.Hardness() ?? Hardness;
}

public enum GroundKind
{
    // Not ground: a block that was built or dug out, such as stone or planks.
    None,
    // Ground where nothing grows, such as sand or gravel. It isn't accepted as the floor of a home.
    // ReSharper disable once UnusedMember.Global : some .tres files of blocks/data have it.
    Bare,
    // Ground where seeds can grow, such as dirt or grass. It isn't accepted as the floor of a home.
    Soil,
}

public enum BlockShape
{
    Cube,
    // Two crossed quads (tall grass): no collision, sways in the wind.
    Cross,
    // Water: no collision, drawn see-through, with a surface a little below the block's top.
    Liquid,
    // Made of boxes, such as furniture. Nobody can walk into the block or build in it, even where the model leaves space.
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
