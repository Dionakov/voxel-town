using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Godot;

namespace VoxelTown;

/// <summary>The first screen of the game: play a saved world, delete one or create one.</summary>
public partial class TitleScreen : PanelScreen
{
    public const string ScenePath = "res://ui/title/title.tscn";
    private const int MaxSeedLength = 20;
    private const float ListHeight = 230.0f;

    private readonly VBoxContainer _worlds = new();
    private readonly LineEdit _name = Widgets.Field(SavedWorlds.MaxNameLength, _ => { });
    private readonly LineEdit _seed = Widgets.Field(MaxSeedLength, _ => { });
    private readonly CheckBox _peaceful = new() { Text = "Peaceful nights: no raccoons come to steal", FocusMode = FocusModeEnum.None };
    /// <summary>The world that the player asked to delete, until they confirm it. Null if there is none.</summary>
    private string? _toDelete;
    private string _problem = "";

    public TitleScreen() : base(new Vector2(620.0f, 0.0f), hasCloseButton: false)
    {
        Title = "Voxel Town";
        TextureRect background = new()
        {
            Texture = GD.Load<Texture2D>("res://ui/title/background.jpg"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
        };
        background.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(background);
        MoveChild(background, 0);
        // It has to enter the tree before the buttons.
        ButtonSounds sounds = new();
        AddChild(sounds);
        MoveChild(sounds, 0);

        ScrollContainer list = Widgets.Scroll(_worlds);
        list.CustomMinimumSize = new Vector2(0.0f, ListHeight);
        _name.PlaceholderText = "Name";
        _seed.PlaceholderText = "Seed (optional)";
        _name.TextSubmitted += _ => Create();
        _seed.TextSubmitted += _ => Create();
        Content.Row(
            Widgets.Text("Your worlds", color: Widgets.Muted),
            list,
            new HSeparator(),
            Widgets.Text("New world", color: Widgets.Muted),
            new HBoxContainer().Row(_name, _seed, Widgets.Button("Create", Create)),
            _peaceful,
            new HSeparator(),
            Widgets.MenuButton("Quit", () => GetTree().Quit()));
    }

    public override void _Ready()
    {
        SettingsApplier.ApplyWithoutWorld(new SettingsStore().Current, new GameSettings(), GetWindow());
        ShowWorlds();
        Open();
    }

    /// <summary>Unlike the screens of the game, no key closes this one.</summary>
    public override void _Input(InputEvent @event) { }

    private void ShowWorlds()
    {
        _worlds.Clear();
        _worlds.Row([.. ListRows()]);
    }

    private IEnumerable<Control> ListRows()
    {
        if (_problem != "")
        {
            yield return Widgets.Paragraph(_problem, Widgets.SmallFontSize, Widgets.Bad);
        }
        IReadOnlyList<SavedWorlds.SavedWorld> worlds = SavedWorlds.List();
        if (worlds.Count == 0)
        {
            yield return Widgets.Paragraph("None yet. Create your first world below.", Widgets.SmallFontSize);
        }
        foreach (SavedWorlds.SavedWorld world in worlds)
        {
            yield return world.Name == _toDelete ? CreateConfirmRow(world.Name) : CreateWorldRow(world);
        }
    }

    private Control CreateWorldRow(SavedWorlds.SavedWorld world)
    {
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text(world.Name));
        string date = world.LastPlayed.ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture);
        texts.AddChild(Widgets.Text($"Last played on {date}", Widgets.SmallFontSize, Widgets.Muted));
        return new HBoxContainer().Row(
            texts.Expand(),
            Widgets.Button("Delete", () => AskToDelete(world.Name)),
            Widgets.Button("Play", () => Play(world.Name)));
    }

    private Control CreateConfirmRow(string name) => new HBoxContainer().Row(
        Widgets.Paragraph($"Move \"{name}\" to the trash?"),
        Widgets.Button("Keep it", () => AskToDelete(null)),
        Widgets.Button("Delete it", () => Delete(name)));

    private void AskToDelete(string? name)
    {
        _toDelete = name;
        _problem = "";
        ShowWorlds();
    }

    private void Delete(string name)
    {
        _toDelete = null;
        _problem = SavedWorlds.Delete(name) ? "" : $"\"{name}\" couldn't be moved to the trash.";
        ShowWorlds();
    }

    private void Create() => Play(SavedWorlds.MakeName(_name.Text), ReadSeed(_seed.Text));

    /// <summary>The seed of a text that isn't a number is made from its letters. 0 for a random seed.</summary>
    public static int ReadSeed(string text)
    {
        string trimmed = text.Trim();
        return int.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number)
            ? number
            : trimmed == "" ? 0 : (int)trimmed.Hash();
    }

    private void Play(string worldName, int newWorldSeed = 0) => _ = StartGame(worldName, newWorldSeed);

    private async Task StartGame(string worldName, int newWorldSeed)
    {
        // Creating the game takes a moment, so the loading screen must be drawn before.
        AddChild(new LoadingScreen());
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Main game = GD.Load<PackedScene>("res://main.tscn").Instantiate<Main>();
        game.WorldName = worldName;
        game.NewWorldSeed = newWorldSeed;
        game.HasPeacefulNights = _peaceful.ButtonPressed;
        GetTree().ChangeSceneToNode(game);
    }
}
