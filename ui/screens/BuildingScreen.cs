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
    private Vector3I _position;
    private StringName _specialBlock = "";

    public event Action<Building>? MoveAsked;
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
        Title = report.Type.Name;
        Content.Clear();
        Content.Row(
        [
            Widgets.Paragraph(report.Type.Description, color: Widgets.Muted),
            .. report.Home == null ? report.Rules.Select(rule => Widgets.CheckLine(rule.Text, rule.IsMet)) : [],
            report.IsValid
                ? Widgets.Paragraph(DescribeReady())
                : Widgets.Paragraph("Not in use until every box above is checked.", color: Widgets.Bad),
            .. _specialBlock == Recruiter.BedKey && town.HomeLife.Inspect(_position) is Happiness happiness ? [HappinessView.Create(happiness)] : Array.Empty<Control>(),
            .. report.Home is HomeReport home ? ListHomeRules(home) : [],
            .. (town.Workshops.Inspect(_position, _specialBlock)?.Lines ?? []).Select(line => Widgets.Paragraph(line)),
            .. _specialBlock == Arrivals.TradeCounterKey ? [Widgets.Paragraph(town.Arrivals.Describe())] : Array.Empty<Control>(),
            .. report.IsValid && _specialBlock == Recruiter.BedKey ? [CreateBedChoice()] : Array.Empty<Control>(),
            .. ListActions(),
        ]);
    }

    private string DescribeReady() => GetParent<Screens>().IsUnlocked("toggle_designs") && town.Buildings.FindAround(_position) != null
        ? $"Ready to use. Press {KeyNames.Get("toggle_designs")} to save it as a design."
        : "Ready to use.";

    /// <summary>Lets the player keep the bed for themselves, or give it back.</summary>
    private Control CreateBedChoice()
    {
        if (town.Recruiter.PlayerBed == _position)
            return CreateButton("Leave this bed to somebody else", () => town.Recruiter.PlayerBed = null);
        return town.Recruiter.FindOwner(_position) is Villager owner && town.Recruiter.FindFreeBed() == null
            ? Widgets.Paragraph($"{owner.Person.Name} sleeps here. Build another bed for them if you want this one.", color: Widgets.Muted)
            : CreateButton("This is my bed", () => town.Recruiter.KeepForPlayer(_position));

        Button CreateButton(string text, Action act) => Widgets.Button(text, () =>
        {
            act();
            RefreshSoon();
        });
    }

    private IEnumerable<Control> ListActions()
    {
        if (town.Sites.All.Any(site => site.Find(_position) != null))
        {
            yield return Widgets.Paragraph("Builders are taking it down.", color: Widgets.Muted);
        }
        else if (town.Sites.All.Any(site => site.TakesDown?.Find(_position) != null))
        {
            yield return Widgets.Paragraph("It's moving: builders take it down once the new one is ready.", color: Widgets.Muted);
        }
        else if (town.Buildings.FindAround(_position) is Building building)
        {
            yield return new HBoxContainer().Row(
                CreateAction("Move it", () => MoveAsked?.Invoke(building)),
                CreateAction("Take it down", () => TakeDownAsked?.Invoke(building)));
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
            Widgets.Text($"Next level: {home.NextName.ToLower()}", color: Widgets.Muted),
            .. home.NextRules.Select(rule => Widgets.CheckLine(rule.Text, rule.IsMet)),
        ];
}
