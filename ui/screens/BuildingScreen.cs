using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Which rules a building meets, to fix the ones it doesn't, and who works there.</summary>
public partial class BuildingScreen(BuildingInspector inspector, Workshops workshops) : PanelScreen(new Vector2(380.0f, 0.0f))
{
    private Vector3I _position;
    private StringName _specialBlock = "";

    public void Show(Vector3I position, StringName specialBlock)
    {
        _position = position;
        _specialBlock = specialBlock;
        Open();
    }

    protected override void Refresh()
    {
        if (inspector.Inspect(_position, _specialBlock) is not BuildingReport report)
        {
            Close();
            return;
        }
        Title = report.Type.Name;
        Content.Clear();
        Content.Row(
        [
            Description(report.Type.Description),
            .. report.Rules.Select(rule => Widgets.Text($"{(rule.IsMet ? "OK" : "Missing")}:  {rule.Text}", color: rule.IsMet ? Widgets.Good : Widgets.Bad)),
            .. report.Comforts.Select(comfort => Widgets.Text($"{(comfort.IsMet ? "OK" : "For comfort")}:  {comfort.Text}", color: comfort.IsMet ? Widgets.Good : Widgets.Muted)),
            Widgets.Text(report.IsValid ? $"Ready to use. Press {KeyNames.Get("toggle_designs")} to save it as a design." : "Not in use until nothing is missing."),
            .. workshops.Describe(_position, _specialBlock).Select(line => Widgets.Paragraph(line)),
        ]);
    }

    private static Label Description(string text)
    {
        Label label = Widgets.Text(text, color: Widgets.Muted);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label;
    }
}
