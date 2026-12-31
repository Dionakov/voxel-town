using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one crew in the CrewsTab.</summary>
public partial class CrewCard : PanelContainer
{
    private const string Nobody = "Nobody";
    private const float MenuWidth = 180.0f;

    private readonly CrewType _crew;
    private readonly Crews _crews;
    private readonly Workforce _workforce;
    private readonly Label _count = Widgets.Text();
    private readonly Button _remove;
    private readonly Button _add;
    private readonly Label _staff = Widgets.Paragraph("");
    private readonly OptionButton _foreman = new() { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(MenuWidth, 0.0f) };
    private readonly PriorityList _priorities;
    private readonly Label _advice = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Idle);
    /// <summary>
    /// The villagers in the foreman menu, in the same order. The menu starts with "Nobody", which isn't in this list.
    /// </summary>
    private IReadOnlyList<Villager> _candidates = [];

    /// <param name="onStaffChanged">Called after someone joined or left the crew, because the other cards must be updated too.</param>
    public CrewCard(CrewType crew, Crews crews, Priorities priorities, Workforce workforce, ItemCatalog items, Action onStaffChanged)
    {
        _crew = crew;
        _crews = crews;
        _workforce = workforce;
        _priorities = new PriorityList(priorities, items);
        _priorities.ShowGroup(crew.Id);
        ThemeTypeVariation = "Card";
        _remove = Widgets.Button("−", () => Change(() => crews.Remove(crew)));
        _add = Widgets.Button("+", () => Change(() => crews.Add(crew)));
        _foreman.ItemSelected += index => Change(() => crews.ChooseForeman(crew, index == 0 ? null : _candidates[(int)index - 1]));
        FillMenu();
        Label title = Widgets.Heading(crew.Name);
        title.AddThemeColorOverride("font_color", Colors.White);
        AddChild(new VBoxContainer().Row(
            new HBoxContainer().Row(title.Expand(), _count, _remove, _add),
            Widgets.Paragraph(string.Join(", ", crew.Jobs), Widgets.SmallFontSize, Widgets.Muted),
            new HBoxContainer().Row(Widgets.Text("Foreman").Expand(), _foreman),
            _staff,
            _advice,
            new HSeparator(),
            _priorities));

        void Change(Action change)
        {
            change();
            onStaffChanged();
        }
    }

    /// <param name="duties">The result of Priorities.ListDuties().</param>
    public void Refresh(IReadOnlyList<Duty> duties)
    {
        _priorities.Refresh(duties);
        IReadOnlyList<Villager> members = _crews.ListMembers(_crew);
        _count.Text = Widgets.Count(members.Count, "villager");
        _count.AddThemeColorOverride("font_color", members.Count == 0 ? Widgets.Muted : Colors.White);
        _remove.Disabled = members.Count == 0;
        _add.Disabled = _workforce.Count(Jobs.None) == 0;
        _staff.Text = DescribeStaff(members);
        _staff.Visible = _staff.Text != "";
        if (!_candidates.SequenceEqual(members))
        {
            _candidates = members;
            FillMenu();
        }
        Villager? foreman = _crews.FindForeman(_crew);
        _foreman.Select(foreman == null ? 0 : _candidates.ToList().IndexOf(foreman) + 1);
        _foreman.Disabled = members.Count == 0;
        _advice.Visible = members.Count > 0 && (foreman == null || members.Count == 1);
        _advice.Text = foreman == null ? "Without a foreman, nobody changes jobs." : "The foreman has nobody to lead.";
    }

    /// <summary>A text such as "3 farmers, 1 miller. 1 has nothing to do."</summary>
    private static string DescribeStaff(IReadOnlyList<Villager> members)
    {
        List<Worker> workers = members.Select(member => member.Worker).Where(worker => worker.Job != Jobs.Foreman).ToList();
        if (workers.Count == 0)
            return "";
        string jobs = string.Join(", ", workers.GroupBy(worker => worker.Job).OrderByDescending(job => job.Count()).Select(job => Widgets.Count(job.Count(), job.Key.ToLower())));
        int idle = workers.Count(worker => worker.IsIdle);
        return idle == 0 ? jobs : $"{jobs}. Nothing to do: {idle}";
    }

    private void FillMenu()
    {
        _foreman.Clear();
        foreach (string name in _candidates.Select(villager => villager.Person.Name).Prepend(Nobody))
        {
            _foreman.AddItem(name);
        }
    }
}
