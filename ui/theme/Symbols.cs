using Godot;

namespace VoxelTown;

/// <summary>The white pictures that go beside a text or on a button. Give them a color with Modulate, or use Widgets.Symbol().</summary>
public static class Symbols
{
    public static readonly Texture2D Bed = Load("bed");
    public static readonly Texture2D Close = Load("x");
    public static readonly Texture2D Done = Load("check-square");
    public static readonly Texture2D Food = Load("fork-knife");
    public static readonly Texture2D Happiness = Load("smiley");
    public static readonly Texture2D Health = Load("heart");
    public static readonly Texture2D Home = Load("house-simple");
    public static readonly Texture2D Job = Load("briefcase");
    public static readonly Texture2D Order = Load("list-numbers");
    public static readonly Texture2D People = Load("users");
    public static readonly Texture2D Pin = Load("push-pin-simple");
    public static readonly Texture2D Star = Load("star");
    public static readonly Texture2D ToDo = Load("square");
    public static readonly Texture2D Warning = Load("warning");

    private static Texture2D Load(string name) => GD.Load<Texture2D>($"res://ui/theme/icons/{name}.svg");
}
