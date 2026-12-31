using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows everything about one villager, at the side of the world: first what keeps them from working, then their needs, their
/// speed and what they carry. The rest is folded.
/// </summary>
public partial class VillagerScreen : PanelScreen
{
    private const int FaceSize = 52;
    /// <summary>How many kinds of goods to list, starting with those that the villager made most.</summary>
    private const int ShownGoods = 6;
    private const int IconSize = 24;

    private readonly Town _town;
    private readonly ItemCatalog _items;
    private readonly BuildingScreen _buildingScreen;
    private readonly TextureRect _face = Widgets.Icon(null, FaceSize);
    private readonly Label _job = Widgets.Text(fontSize: Widgets.SmallFontSize);
    private readonly TextureRect _stars = Stars.Create(0);
    private readonly Button _pin;
    private readonly TextureRect _warning = Widgets.Symbol(Symbols.Warning, Widgets.Idle);
    private readonly Label _status = Widgets.Heading();
    private readonly HBoxContainer _actions = new HBoxContainer().Row();
    private readonly Button _setGoal;
    private readonly LevelRow _food = new(Symbols.Food, "Food");
    private readonly LevelRow _rest = new(Symbols.Bed, "Rest");
    private readonly LevelRow _health = new(Symbols.Health, "Health");
    private readonly LevelRow _happiness = new(Symbols.Happiness, "Happiness", Happiness.Max);
    private readonly Label _speed = Widgets.Heading();
    private readonly Label _speedFactors = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    private readonly TimeUseBar _timeUse = new();
    private readonly HBoxContainer _gear = new HBoxContainer().Row();
    private readonly Label _loadTitle = Widgets.Heading();
    private readonly HBoxContainer _load = new HBoxContainer().Row();
    private readonly Label _home = Widgets.Paragraph("", Widgets.SmallFontSize);
    private readonly Button _showHome;
    private readonly PriorityList _priorities;
    private readonly FoldableContainer _prioritiesFold;
    private readonly VBoxContainer _skills = new();
    private readonly VBoxContainer _past = new();
    private readonly VillagerMarker _marker = new();
    private Villager? _villager;
    private JobMenu? _jobMenu;

    public VillagerScreen(Town town, ItemCatalog items, BuildingScreen buildingScreen) : base(new Vector2(380.0f, 600.0f), isAtSide: true)
    {
        _town = town;
        _items = items;
        _buildingScreen = buildingScreen;
        _pin = Widgets.Button("", TogglePin).WithSymbol(Symbols.Pin);
        Header.AddChild(_face);
        Header.MoveChild(_face, 0);
        Titles.AddChild(new HBoxContainer().Row(_job, _stars));
        Header.AddChild(_pin);
        _stars.TooltipText = "Each star makes them 10% faster, and the fifth one 20% more. About 30 minutes of work earn a star.";

        _status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _setGoal = Widgets.MainButton("", SetGoal);
        _speed.AddThemeColorOverride("font_color", Colors.White);
        PanelContainer now = new() { ThemeTypeVariation = "Card" };
        now.AddChild(new VBoxContainer().Row(new HBoxContainer().Row(_warning, _status.Expand()), _actions));
        _actions.AddChild(_setGoal);

        _showHome = Widgets.Button("Show", OpenHome);
        _priorities = new PriorityList(town.Priorities, items);
        FoldableGroup oneOpen = new() { AllowFoldingAll = true };
        _prioritiesFold = CreateFold("What comes first", _priorities);
        HBoxContainer slots = new();
        slots.AddThemeConstantOverride("separation", 28);
        slots.AddChild(new VBoxContainer().Row(Widgets.Heading("Uses"), _gear));
        slots.AddChild(new VBoxContainer().Row(_loadTitle, _load));
        ScrollContainer scroll = Widgets.Scroll(new VBoxContainer().Row(
            now,
            _food,
            _rest,
            _health,
            _happiness,
            new HSeparator(),
            new HBoxContainer().Row(Widgets.Heading("Work speed").Expand(), _speed),
            _speedFactors,
            _timeUse,
            new HSeparator(),
            slots,
            new HSeparator(),
            new HBoxContainer().Row(Widgets.Symbol(Symbols.Home), _home, _showHome),
            _prioritiesFold,
            CreateFold("All skills", _skills),
            CreateFold("Life so far", _past)));
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        Content.AddChild(scroll);
        AddChild(_marker);
        MoveChild(_marker, 0);

        FoldableContainer CreateFold(string title, Control content)
        {
            FoldableContainer fold = new() { Title = title, Folded = true, FoldableGroup = oneOpen, FocusMode = FocusModeEnum.None };
            fold.AddChild(content);
            return fold;
        }
    }

    /// <summary>Chooses the villager to show. Call it before opening the screen.</summary>
    public void Choose(Villager villager)
    {
        _villager = villager;
        _face.Texture = Wardrobe.LoadFace(villager.Person);
        _jobMenu?.QueueFree();
        _jobMenu = new JobMenu(villager.Worker, _town.Goals, _town.Crews, new Workforce(_town.Villagers), "Change job");
        _actions.AddChild(_jobMenu);
        _priorities.ShowVillager(villager);
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (Visible && _villager != null)
        {
            _marker.Follow(_villager);
        }
    }

    protected override void Refresh()
    {
        if (_villager == null)
        {
            Close();
            return;
        }
        Worker worker = _villager.Worker;
        Title = _villager.NameWithTitle;
        _pin.Text = _villager.IsPinned ? "Unpin" : "Pin";
        _job.Text = JobMenu.Describe(worker, _town.Crews);
        _stars.Visible = JobMenu.IsTrade(worker.Job);
        _stars.Texture = Stars.GetPicture(worker.Skills.GetStars(worker.Job));
        ShowStatus(worker);
        ShowNeeds(worker);
        ShowSpeed(worker);
        ShowGear(worker);
        ShowLoad(worker.Load);
        ShowHome(_villager);
        _priorities.Refresh(_town.Priorities.ListDuties());
        _prioritiesFold.Visible = _priorities.Visible;
        ShowSkills(worker.Skills);
        ShowPast(_villager);
    }

    private void ShowStatus(Worker worker)
    {
        _jobMenu?.Update();
        WorkTask? task = _town.Goals.FindTaskWithoutGoal(worker.Jobs);
        bool isStuck = !worker.IsBusy && worker.Status != TownWork.GoalsReached;
        _warning.Visible = isStuck;
        _status.Text = isStuck && task != null ? $"No work: {task.Name.ToLower()} has no stock goal" : worker.StatusText;
        _status.AddThemeColorOverride("font_color", isStuck ? Widgets.Idle : Colors.White);
        _setGoal.Visible = isStuck && task != null;
        _setGoal.Text = task == null ? "" : $"Keep {task.FirstGoal} {task.Name.ToLower()}";
    }

    private void SetGoal()
    {
        if (_villager != null && _town.Goals.FindTaskWithoutGoal(_villager.Worker.Jobs) is WorkTask task)
        {
            _town.Goals.SetGoal(task, task.FirstGoal);
            RefreshSoon();
        }
    }

    private void ShowNeeds(Worker worker)
    {
        _food.Update(worker.Needs.Food / Needs.Max, LevelText.ForFood(worker.Needs));
        _rest.Update(worker.Needs.Rest / Needs.Max, LevelText.ForRest(worker.Needs));
        _health.Update(worker.Health.Points / Health.Max, LevelText.ForHealth(worker.Health));
        _happiness.Visible = worker.Happiness != null;
        if (worker.Happiness is Happiness happiness)
        {
            _happiness.Update((double)happiness.Points / Happiness.Max, LevelText.ForHappiness(happiness));
            _happiness.TooltipText = HappinessView.Describe(happiness);
        }
    }

    private void ShowSpeed(Worker worker)
    {
        _speed.Text = Percent(worker.MeasureWorkSpeed(worker.Job));
        Trait trait = _town.Recruiter.GetTrait(_villager!.Person);
        IEnumerable<string> factors = worker.ListSpeedFactors(worker.Job).Select(factor => $"{factor.Name} {(factor.Ratio - 1.0) * 100.0:+0;-0}%");
        // The other traits don't change the work speed, but this is where one looks for them.
        IEnumerable<string> otherTrait = trait.Kind != TraitKind.Ordinary && trait.WorkSpeedRatio == 1.0 ? [$"{trait.Name}: {trait.Description.TrimEnd('.').ToLower()}"] : [];
        _speedFactors.Text = string.Join(",  ", factors.Concat(otherTrait));
        _speedFactors.Visible = _speedFactors.Text != "";
        _timeUse.Update(worker.TimeUse);
    }

    private static string Percent(double ratio) => $"{ratio * 100.0:0}%";

    private void ShowGear(Worker worker)
    {
        _gear.Clear();
        AddSlot(worker.Tool, "Tool", "No tool. They take one from a chest if their job has one.");
        AddSlot(worker.Weapon, "Weapon", "No weapon. They take one from a chest.");
        AddSlot(worker.Cart, "Cart", "No cart. They take one from a chest, to carry more.");

        void AddSlot(ItemDefinition? item, string caption, string hint) => _gear.AddChild(GearSlot.Create(item, caption, hint: hint));
    }

    private void ShowLoad(Load load)
    {
        _loadTitle.Text = $"Carries {load.Counts.Values.Sum()} of {load.Capacity}";
        _load.Clear();
        foreach ((ItemDefinition item, int count) in load.Counts.OrderBy(entry => entry.Key.DisplayName))
        {
            _load.AddChild(GearSlot.Create(item, item.DisplayName, count));
        }
    }

    private void ShowHome(Villager villager)
    {
        HomeReport? home = villager.Bed is Vector3I bed ? _town.Buildings.Inspect(bed, Recruiter.BedKey)?.Home : null;
        _showHome.Visible = villager.Bed != null;
        _home.Text = villager.Bed == null ? "No home. Build one with a bed for each person." : home == null ? "Home" : $"{home.Name} home";
        _home.AddThemeColorOverride("font_color", villager.Bed == null ? Widgets.Bad : Colors.White);
    }

    private void OpenHome()
    {
        if (_villager?.Bed is Vector3I bed)
        {
            _buildingScreen.Choose(bed, Recruiter.BedKey);
            _buildingScreen.OpenOver(this);
        }
    }

    private void ShowSkills(Skills skills)
    {
        _skills.Clear();
        foreach (string job in skills.ListJobs())
        {
            _skills.AddChild(new HBoxContainer().Row(Widgets.Text(job, Widgets.SmallFontSize).Expand(), Stars.Create(skills.GetStars(job))));
        }
        if (_skills.GetChildCount() == 0)
        {
            _skills.AddChild(Widgets.Text("New to every job", Widgets.SmallFontSize, Widgets.Muted));
        }
    }

    private void ShowPast(Villager villager)
    {
        _past.Clear();
        IEnumerable<(ItemDefinition Item, int Count)> goods = villager.Worker.Made
            .Where(made => _items.Find(made.Key) != null)
            .Select(made => (_items.Get(made.Key), made.Value))
            .OrderByDescending(made => made.Value)
            .Take(ShownGoods);
        foreach ((ItemDefinition item, int count) in goods)
        {
            AddLine($"{item.DisplayName} made", Widgets.Format(count), item.Icon);
        }
        AddLine("Blocks built", Widgets.Format(villager.Worker.BlocksBuilt));
        AddLine("Walked", Widgets.FormatDistance(villager.WalkedDistanceTotal));

        void AddLine(string name, string value, Texture2D? icon = null) =>
            _past.AddChild(new HBoxContainer().Row(Widgets.Icon(icon, IconSize), Widgets.Text(name, Widgets.SmallFontSize).Expand(), Widgets.Text(value, Widgets.SmallFontSize)));
    }

    private void TogglePin()
    {
        _villager?.IsPinned = !_villager.IsPinned;
        RefreshSoon();
    }
}
