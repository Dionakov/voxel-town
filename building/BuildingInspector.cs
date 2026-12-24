using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Tells which buildings follow the rules. Reports are kept until a block changes.</summary>
public class BuildingInspector(IReadOnlyList<BuildingType> types, Fixtures fixtures, IBlockSpace blocks)
{
    private const string DataDir = "res://building/data";

    private readonly Dictionary<Vector3I, BuildingReport> _reports = [];

    public static IReadOnlyList<BuildingType> LoadTypes() => DataFolder.Load<BuildingType>(DataDir);

    public void OnBlockChanged(Vector3I _position) => _reports.Clear();

    /// <summary>Null if that block doesn't make a building.</summary>
    public BuildingType? FindType(StringName blockKey) => types.FirstOrDefault(type => type.SpecialBlock == blockKey);

    /// <summary>Whether or not the building around it is finished.</summary>
    public bool IsThere(Vector3I position, StringName specialBlock) => fixtures.Find(specialBlock).Contains(position);

    /// <summary>The positions of the special blocks of valid buildings.</summary>
    public IEnumerable<Vector3I> ListValid(StringName specialBlock) =>
        fixtures.Find(specialBlock).Where(position => Inspect(position, specialBlock)?.IsValid ?? false);

    /// <summary>Every special block, whether or not its building is finished.</summary>
    public IEnumerable<(Vector3I Position, BuildingReport Report)> ListAll() =>
        from type in types
        from position in fixtures.Find(type.SpecialBlock)
        select (position, Inspect(position, type.SpecialBlock)!);

    /// <summary>The positions of the special blocks of comfortable buildings.</summary>
    public IEnumerable<Vector3I> ListComfortable(StringName specialBlock) =>
        fixtures.Find(specialBlock).Where(position => Inspect(position, specialBlock)?.IsComfortable ?? false);

    /// <summary>Null if that block doesn't make a building. A building too far to be loaded is taken as valid, but not as comfortable.</summary>
    public BuildingReport? Inspect(Vector3I position, StringName specialBlock)
    {
        if (FindType(specialBlock) is not BuildingType type)
            return null;
        if (_reports.TryGetValue(position, out BuildingReport? known))
            return known;

        bool isFullyLoaded = blocks.IsLoaded(position);
        Room? room = Room.Find(position, GetLoadedBlock);
        if (!isFullyLoaded)
            return new BuildingReport(type, [], []);
        HashSet<StringName> present = room == null ? [] : room.Cells.Concat(room.Walls).Select(cell => GetType(cell).Key).ToHashSet();
        BuildingReport report = new(type, [.. ListRoomRules(room), .. ListBlockRules(type.NeededBlocks, present)], ListBlockRules(type.ComfortBlocks, present).ToList());
        _reports[position] = report;
        return report;

        BlockId GetLoadedBlock(Vector3I cell)
        {
            isFullyLoaded &= blocks.IsLoaded(cell);
            return blocks.GetBlock(cell);
        }
    }

    /// <summary>The valid building whose room holds this cell. Null if there's none.</summary>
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

    /// <summary>The valid buildings with their special block in that box.</summary>
    public IEnumerable<Building> ListIn(BlockBox box) => types
        .SelectMany(type => ListValid(type.SpecialBlock))
        .Where(box.Contains)
        .Select(FindAround)
        .OfType<Building>();

    /// <summary>The valid buildings that this one may touch.</summary>
    public IEnumerable<Building> ListNeighbors(Building building) =>
        ListIn(BuildingBlocks.GetRange(building)).Where(other => !building.Room.Cells.Contains(other.Position));

    private IEnumerable<BuildingRule> ListRoomRules(Room? room) =>
    [
        new("Closed by walls and a roof", room != null),
        new("No bare ground on the floor", room != null && room.Floor.All(cell => GetType(cell).Ground == GroundKind.None)),
    ];

    private static IEnumerable<BuildingRule> ListBlockRules(IEnumerable<StringName> keys, IReadOnlySet<StringName> present) =>
        keys.Select(key => new BuildingRule(BlockRegistry.GetByKey(key).Name, present.Contains(key)));

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
