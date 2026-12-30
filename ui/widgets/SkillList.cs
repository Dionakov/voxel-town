using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Lists the jobs in which somebody has stars.</summary>
public static class SkillList
{
    /// <param name="maxCount">How many jobs to show at most, starting with the best ones.</param>
    public static HFlowContainer Create(Skills skills, int maxCount)
    {
        HFlowContainer list = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        list.AddThemeConstantOverride("h_separation", 16);
        IReadOnlyList<string> jobs = skills.ListJobs().Take(maxCount).ToList();
        if (jobs.Count == 0)
        {
            list.AddChild(Widgets.Text("New to every job", Widgets.SmallFontSize, Widgets.Muted));
        }
        foreach (string job in jobs)
        {
            list.AddChild(new HBoxContainer().Row(Widgets.Text(job, Widgets.SmallFontSize), Stars.Create(skills.GetStars(job))));
        }
        return list;
    }
}
