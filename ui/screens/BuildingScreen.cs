using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Which rules a building meets, to fix the ones it doesn't, and who works there.</summary>
public partial class BuildingScreen(BuildingInspector inspector, Workshops workshops) : PanelScreen(new Vector2(380.0f, 0.0f))
{
    private Vector3I _position;
    private StringName _specialBlock = "";

    /// <summary>Call it before opening.</summary>
    public void Choose(Vector3I position, StringName specialBlock)
    {
        _position = position;
        _specialBlock = specialBlock;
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
            Widgets.Paragraph(report.Type.Description, color: Widgets.Muted),
            .. report.Rules.Select(rule => Widgets.CheckLine(rule.Text, rule.IsMet)),
            report.IsValid
                ? Widgets.Paragraph($"Ready to use. Press {KeyNames.Get("toggle_designs")} to save it as a design.")
                : Widgets.Paragraph("Not in use until every box above is checked.", color: Widgets.Bad),
            .. ListComforts(report),
            .. workshops.Describe(_position, _specialBlock).Select(line => Widgets.Paragraph(line)),
        ]);
    }

    private static IEnumerable<Control> ListComforts(BuildingReport report) => report.Comforts.Count == 0
        ? []
        : [Widgets.Text("For comfort", color: Widgets.Muted), .. report.Comforts.Select(comfort => Widgets.CheckLine(comfort.Text, comfort.IsMet))];
}
