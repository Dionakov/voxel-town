using Godot;

namespace VoxelTown;

/// <summary>The sounds that blocks make. They follow from the tool that breaks the block, which tells what it is made of.</summary>
public static class BlockSounds
{
    private static readonly AudioStream StepOnGrass = Load("step_grass");
    private static readonly AudioStream StepOnStone = Load("step_stone");
    private static readonly AudioStream StepOnWood = Load("step_wood");
    private static readonly AudioStream HitWood = Load("hit_wood");
    private static readonly AudioStream HitStone = Load("hit_stone");
    private static readonly AudioStream HitSoil = Load("hit_soil");
    private static readonly AudioStream HitPlant = Load("hit_plant");

    public static AudioStream GetStep(BlockType ground) => ground.ToolKind switch
    {
        ToolKind.Axe => StepOnWood,
        ToolKind.Pickaxe => StepOnStone,
        _ => StepOnGrass,
    };

    /// <summary>The sound of someone who breaks the block, or works at it.</summary>
    public static AudioStream GetHit(BlockType block) => block.WorkSound ?? block.ToolKind switch
    {
        ToolKind.Axe => HitWood,
        ToolKind.Pickaxe => HitStone,
        ToolKind.Shovel => HitSoil,
        _ => HitPlant,
    };

    private static AudioStream Load(string name) => GD.Load<AudioStream>($"res://sounds/{name}.tres");
}
