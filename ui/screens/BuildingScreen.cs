using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows which rules a building meets and what is missing, who works there, and the
/// buttons to move it or take it down.
/// </summary>
public partial class BuildingScreen(Town town) : PanelScreen(new Vector2(380.0f, 0.0f))
{
    private const int FaceSize = 32;

    private Vector3I _position;
    private StringName _specialBlock = "";

    public event Action<Building>? MoveAsked;
    public event Action<Building>? SaveAsked;
    public event Action<Building>? TakeDownAsked;

    /// <summary>Chooses the building to show. Call it before opening the screen.</summary>
    public void Choose(Vector3I position, StringName specialBlock)
    {
        _position = position;
        _specialBlock = specialBlock;
    }

    protected override void Refresh()
    {
        if (town.Buildings.Inspect(_position, _specialBlock) is not BuildingReport report)
        {
            Close();
            return;
        }
        Title = report.Home is HomeReport { Name: string level } ? $"{level} home" : report.Type.Name;
        Content.Clear();
        Content.Row(
        [
            .. report.IsValid ? [] : ListMissing(report),
            .. report.IsValid && _specialBlock == Recruiter.BedKey ? [CreateBedChoice()] : Array.Empty<Control>(),
            .. (town.Workshops.Inspect(_position, _specialBlock)?.Lines ?? []).Select(line => Widgets.Paragraph(line)),
            .. _specialBlock == Arrivals.TradeCounterKey && report.IsValid ? [Widgets.Paragraph(town.Arrivals.Describe())] : Array.Empty<Control>(),
            .. report.Home != null && town.HomeLife.Inspect(_position) is Happiness happiness ? [HappinessView.Create(happiness)] : Array.Empty<Control>(),
            .. report.Home is HomeReport home ? ListHomeRules(home) : [],
            .. ListActions(),
        ]);
    }

    /// <summary>What the building is for, and every rule that it has to meet.</summary>
    private static IEnumerable<Control> ListMissing(BuildingReport report) =>
    [
        new HBoxContainer().Row(
            Widgets.Symbol(Symbols.Warning, Widgets.Bad),
            Widgets.Text($"Not in use: {Widgets.Count(report.Rules.Count(rule => !rule.IsMet), "thing")} missing", color: Widgets.Bad)),
        .. report.Rules.OrderBy(rule => rule.IsMet).Select(rule => Widgets.CheckLine(rule.Text, rule.IsMet)),
        Widgets.Paragraph(report.Type.Description, Widgets.SmallFontSize, Widgets.Muted),
    ];

    /// <summary>Shows who sleeps here, and lets the player keep the bed for themselves or give it back.</summary>
    private HBoxContainer CreateBedChoice()
    {
        if (town.Recruiter.PlayerBed == _position)
            return CreateRow(null, "Your bed", "Give away", () => town.Recruiter.PlayerBed = null);
        if (town.Recruiter.FindOwner(_position) is not Villager owner)
            return CreateRow(null, "Free bed", "Keep for me", () => town.Recruiter.KeepForPlayer(_position));
        string obstacleToMove = town.Recruiter.FindFreeBed() == null ? $"{owner.Person.Name} needs another free bed first" : "";
        return CreateRow(Wardrobe.LoadFace(owner.Person), owner.Person.Name, "Keep for me", () => town.Recruiter.KeepForPlayer(_position), obstacleToMove);

        HBoxContainer CreateRow(Texture2D? face, string text, string buttonText, Action act, string obstacle = "")
        {
            Button button = Widgets.Button(buttonText, () =>
            {
                act();
                RefreshSoon();
            });
            button.Disabled = obstacle != "";
            button.TooltipText = obstacle;
            return new HBoxContainer().Row(face == null ? Widgets.Symbol(Symbols.Bed) : Widgets.Icon(face, FaceSize), Widgets.Text(text).Expand(), button);
        }
    }

    private IEnumerable<Control> ListActions()
    {
        if (town.Sites.All.Any(site => site.Find(_position) != null))
        {
            yield return Widgets.Paragraph("Builders are taking it down", color: Widgets.Muted);
        }
        else if (town.Sites.All.Any(site => site.TakesDown?.Find(_position) != null))
        {
            yield return Widgets.Paragraph("Moving: builders take it down once the new one is ready", color: Widgets.Muted);
        }
        else if (town.Buildings.FindAround(_position) is Building building)
        {
            HBoxContainer actions = new HBoxContainer().Row(
                CreateAction("Move", () => MoveAsked?.Invoke(building)),
                CreateAction("Take down", () => TakeDownAsked?.Invoke(building)));
            if (GetParent<Screens>().IsUnlocked("toggle_designs"))
            {
                actions.Row(CreateAction("Save as design", () => SaveAsked?.Invoke(building)));
            }
            yield return new HSeparator();
            yield return actions;
        }
    }

    private Button CreateAction(string text, Action act) => Widgets.Button(text, () =>
    {
        Close();
        act();
    });

    /// <summary>Shows what the next level needs. The rules of any home are met by then, so they aren't shown.</summary>
    private static IEnumerable<Control> ListHomeRules(HomeReport home) => home.NextName == null
        ? []
        :
        [
            Widgets.Heading($"To become {home.NextName.ToLower()}"),
            .. home.NextRules.Select(rule => Widgets.CheckLine(rule.Text, rule.IsMet)),
        ];
}
