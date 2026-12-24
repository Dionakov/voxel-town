using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Which machines run, and how much faster people work beside them. Several around one station are not better than the best one.</summary>
public class Machines(IReadOnlyList<MachineType> types, Fixtures fixtures, IBlockSpace blocks)
{
    private const string DataDir = "res://machines/data";

    public static IReadOnlyList<MachineType> LoadTypes() => ResourceLoader.ListDirectory(DataDir)
        .Where(file => file.EndsWith(".tres"))
        .Select(file => GD.Load<MachineType>($"{DataDir}/{file}"))
        .ToList();

    /// <summary>1 without a machine.</summary>
    public double GetSpeedRatio(Vector3I station, StringName stationKey) => types
        .Where(type => type.Stations.Contains(stationKey) && fixtures.Find(type.Block).Any(machine => machine.DistanceTo(station) <= type.Reach && IsRunning(machine, type)))
        .Select(type => type.SpeedRatio)
        .DefaultIfEmpty(1.0)
        .Max();

    /// <summary>What the machine does or needs, to tell the player. Null if the block isn't a machine.</summary>
    public string? Describe(Vector3I position, StringName blockKey)
    {
        if (types.FirstOrDefault(type => type.Block == blockKey) is not MachineType type)
            return null;
        string stations = string.Join(" or ", type.Stations.Select(key => Words.WithArticle(BlockRegistry.GetByKey(key).Name.ToLower())));
        return IsRunning(position, type)
            ? $"{type.Name}: work at {stations} up to {type.Reach:0} blocks away is {type.SpeedRatio:0.#} times as fast"
            : $"{type.Name}: it stands still, because it needs water beside it";
    }

    public bool IsRunning(Vector3I position, StringName blockKey) =>
        types.Any(type => type.Block == blockKey && IsRunning(position, type));

    private bool IsRunning(Vector3I position, MachineType type) =>
        !type.NeedsWater || new BlockBox(position - Vector3I.One, position + Vector3I.One).Cells.Any(cell => blocks.GetBlock(cell) == BlockId.Water);
}
