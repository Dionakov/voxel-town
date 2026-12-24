using Godot;

namespace VoxelTown;

/// <summary>Lets the player change what the villagers with a certain job do first.</summary>
public partial class PrioritiesScreen : PanelScreen
{
    private readonly Priorities _priorities;
    private readonly PriorityList _list;

    public PrioritiesScreen(Priorities priorities, ItemCatalog items) : base(new Vector2(560.0f, 0.0f))
    {
        _priorities = priorities;
        _list = new PriorityList(priorities, items);
        Content.Row(_list, Widgets.Paragraph("People in a crew follow the order of the crew instead.", Widgets.SmallFontSize, Widgets.Muted));
    }

    /// <summary>Chooses the job to show. Call it before opening the screen.</summary>
    public void Choose(string job)
    {
        Title = $"{job}: what comes first";
        _list.ShowGroup(job);
    }

    protected override void Refresh() => _list.Refresh(_priorities.ListDuties());
}
