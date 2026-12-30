using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Checks which buildings follow the rules of their type. The results are kept in memory until any block changes.
/// </summary>
public class BuildingInspector(IReadOnlyList<BuildingType> types, Fixtures fixtures, IBlockSpace blocks)
{
    /// <summary>How far from the special block the other blocks of a building without a room can be, in blocks.</summary>
    private const int MaxDistance = 5;

    private const string DataDir = "res://building/data";

    private readonly Dictionary<Vector3I, BuildingReport> _reports = [];

    public static IReadOnlyList<BuildingType> LoadTypes() => DataFolder.Load<BuildingType>(DataDir);

    public void OnBlockChanged(Vector3I position) => _reports.Clear();

    /// <summary>The type of building that this block makes. Null if it makes none.</summary>
    public BuildingType? FindType(StringName blockKey) => types.FirstOrDefault(type => type.SpecialBlock == blockKey);

    /// <summary>Whether the special block is still at that position, even if the building around it isn't valid.</summary>
    public bool IsThere(Vector3I position, StringName specialBlock) => fixtures.Find(specialBlock).Contains(position);

    /// <summary>The valid buildings of one type, given by the positions of their special blocks.</summary>
    public IEnumerable<Vector3I> ListValid(StringName specialBlock) =>
        fixtures.Find(specialBlock).Where(position => Inspect(position, specialBlock)?.IsValid ?? false);

    /// <summary>A report for every special block, including those whose building isn't valid.</summary>
    public IEnumerable<(Vector3I Position, BuildingReport Report)> ListAll() =>
        from type in types
        from position in fixtures.Find(type.SpecialBlock)
        select (position, Inspect(position, type.SpecialBlock)!);

    /// <summary>The homes that are at least comfortable, given by the positions of their beds.</summary>
    public IEnumerable<Vector3I> ListComfortable(StringName specialBlock) =>
        fixtures.Find(specialBlock).Where(position => Inspect(position, specialBlock)?.Home?.Level >= HomeLevel.Comfortable);

    /// <summary>
    /// Checks the building around a special block. Null if the block doesn't make a building. A building that isn't
    /// fully loaded counts as valid, and has no home report.
    /// </summary>
    public BuildingReport? Inspect(Vector3I position, StringName specialBlock)
    {
        if (FindType(specialBlock) is not BuildingType type)
            return null;
        if (_reports.TryGetValue(position, out BuildingReport? known))
            return known;
        if (!type.NeedsRoom)
            return new BuildingReport(type, ListNearbyRules(type, position).ToList());

        bool isFullyLoaded = blocks.IsLoaded(position);
        Room? room = Room.Find(position, GetLoadedBlock);
        if (!isFullyLoaded)
            return new BuildingReport(type, []);
        HashSet<StringName> present = room == null ? [] : room.Cells.Concat(room.Walls).Select(cell => GetType(cell).Key).ToHashSet();
        BuildingReport report = new(type, [.. ListRoomRules(room), .. ListBlockRules(type.NeededBlocks, present)]);
        if (report.IsValid && type.HomeLevels.Length > 0)
        {
            report = report with { Home = RateHome(type, room!, present) };
        }
        _reports[position] = report;
        return report;

        BlockId GetLoadedBlock(Vector3I cell)
        {
            isFullyLoaded &= blocks.IsLoaded(cell);
            return blocks.GetBlock(cell);
        }
    }

    /// <summary>The valid building that has this cell inside its room. Null if there is none.</summary>
    public Building? FindAround(Vector3I inside)
    {
        if (Room.Find(inside, blocks.GetBlock) is not Room room)
            return null;
        return room.Cells
            .Select(cell => (Cell: cell, Report: Inspect(cell, GetType(cell).Key)))
            .Where(found => found.Report is { IsValid: true })
            .Select(found => new Building(found.Report!.Type, found.Cell, room))
            .FirstOrDefault();
    }

    /// <summary>The valid buildings whose special block is in the box.</summary>
    public IEnumerable<Building> ListIn(BlockBox box) => types
        .SelectMany(type => ListValid(type.SpecialBlock))
        .Where(box.Contains)
        .Select(FindAround)
        .OfType<Building>();

    /// <summary>The valid buildings close enough to have blocks that touch this one.</summary>
    public IEnumerable<Building> ListNeighbors(Building building) =>
        ListIn(BuildingBlocks.GetRange(building)).Where(other => !building.Room.Cells.Contains(other.Position));

    private HomeReport RateHome(BuildingType type, Room room, IReadOnlySet<StringName> present)
    {
        HashSet<Vector3I> beds = room.Cells.Where(cell => GetType(cell).Key == type.SpecialBlock).ToHashSet();
        int floorPerBed = room.Floor.Count() / beds.Count;
        List<BuildingRule>[] rules = type.HomeLevels.Select(level => ListLevelRules(level).ToList()).ToArray();
        int reached = rules.TakeWhile(level => level.All(rule => rule.IsMet)).Count() - 1;
        HomeLevel? next = type.HomeLevels.ElementAtOrDefault(reached + 1);
        return new HomeReport(reached, type.HomeLevels[reached].Name, next?.Name, next == null ? [] : rules[reached + 1], beds);

        IEnumerable<BuildingRule> ListLevelRules(HomeLevel level)
        {
            if (level.FloorPerBed > 0)
            {
                yield return new BuildingRule($"{level.FloorPerBed} blocks of floor for each bed (now {floorPerBed})", floorPerBed >= level.FloorPerBed);
            }
            if (level.IsPrivate)
            {
                yield return new BuildingRule("Only one bed in the room", beds.Count == 1);
            }
            foreach (BuildingRule rule in ListBlockRules(level.NeededBlocks, present))
            {
                yield return rule;
            }
        }
    }

    private IEnumerable<BuildingRule> ListRoomRules(Room? room) =>
    [
        new("Closed by walls and a roof", room != null),
        new("No bare ground on the floor", room != null && room.Floor.All(cell => GetType(cell).Ground == GroundKind.None)),
    ];

    private IEnumerable<BuildingRule> ListNearbyRules(BuildingType type, Vector3I position) => type.NeededBlocks.Select(key => new BuildingRule(
        $"{BlockRegistry.GetByKey(key).Name}, {MaxDistance} blocks or less away",
        fixtures.Find(key).Any(other => (other - position).LengthSquared() <= MaxDistance * MaxDistance)));

    private static IEnumerable<BuildingRule> ListBlockRules(IEnumerable<StringName> keys, IReadOnlySet<StringName> present) =>
        keys.Select(key => new BuildingRule(BlockRegistry.GetByKey(key).Name, present.Contains(key)));

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
