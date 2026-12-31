using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The work of builders. For each construction site, they clear the ground, bring blocks from a chest and
/// place them, the lowest ones first. When no block is left that they can place, they make one that is missing.
/// </summary>
public class BuildWork(ConstructionSites sites, Chests chests, IBlockSpace blocks, WalkGrid grid, Func<Vector3I, bool> isOccupied, Villagers villagers, ItemCatalog items)
{
    /// <summary>The status of a builder when there is no construction site.</summary>
    public const string NothingToBuild = "Nothing to build";
    public const ToolKind ToolKind = VoxelTown.ToolKind.Hammer;
    private const int CellsPerClearing = 12;
    private const double SecondsPerBlock = 0.5;
    private const double ToolSpeed = 2.0;
    // Kept for good: Godot can crash when the garbage collector lets go of one of its resources.
    private static readonly Dictionary<ToolKind, ToolStats> Tools = Enum.GetValues<ToolKind>().ToDictionary(kind => kind, kind => new ToolStats { Kind = kind, Speed = ToolSpeed });
    /// <summary>
    /// How far from their feet builders can place blocks, sideways and in blocks. Their reach has no limit in height,
    /// because the game has no ladders yet.
    /// </summary>
    private const int Reach = 3;
    private static readonly Vector3I[] Sides = [Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward, Vector3I.Up, Vector3I.Down];

    /// <summary>What villagers are making right now, for the sites or for the stock.</summary>
    public Making Making { get; } = new();

    private readonly Claims _claims = villagers.Claims;

    public ErrandChoice FindErrand(Worker worker, TownWork work)
    {
        List<ErrandChoice> choices = [];
        List<ConstructionSite> nearestFirst = sites.All.OrderBy(site => (site.Center - worker.Walker.Cell).LengthSquared()).ToList();
        foreach (ConstructionSite site in nearestFirst)
        {
            ErrandChoice choice = FindErrand(worker, work, site);
            if (choice.Errand != null)
                return choice;
            choices.Add(choice);
        }
        foreach (ConstructionSite site in nearestFirst)
        {
            ErrandChoice choice = FindCrafting(worker, work, site);
            if (choice.Errand != null)
                return choice;
            // Say why the missing piece can't be made, which helps the player more than the name of the piece alone.
            if (choice.Reason != "" && site == nearestFirst[0])
            {
                choices[0] = choice;
            }
        }
        return choices.Count > 0 ? choices[0] : ErrandChoice.None(NothingToBuild);
    }

    /// <summary>
    /// Makes a piece that the site is missing, if a single recipe is enough. The piece goes to a chest first, so that
    /// any builder can place it. The reason is empty if there is nothing to make.
    /// </summary>
    private ErrandChoice FindCrafting(Worker worker, TownWork work, ConstructionSite site)
    {
        if (sites.FindTodo(site) is not SiteTodo todo || (!site.IsRoad && !IsChestNear(chests, site)))
            return ErrandChoice.None("");
        string reason = "";
        IEnumerable<ItemDefinition> missing = todo.ToPlace
            .Where(cell => site.Find(cell)!.Ground == GroundKind.None)
            .OrderBy(cell => GetStage(site.Find(cell)!))
            .Select(cell => GetItem(site, cell))
            .Distinct();
        foreach (ItemDefinition item in missing)
        {
            int count = CountToMake(item);
            if (count == 0 || work.FindCraftTask(item) is not CraftTask task)
                continue;
            ErrandChoice choice = task.FindErrand(worker, work, count);
            if (choice.Errand != null)
                return choice;
            reason = reason == "" ? $"{choice.Reason} to make {item.DisplayName.ToLower()} for {site.Design.Name}" : reason;
        }
        return ErrandChoice.None(reason);
    }

    /// <summary>
    /// Whether a chest is near enough for builders to work on the site. Roads are built without
    /// this check, as far as they go.
    /// </summary>
    public static bool IsChestNear(Chests chests, ConstructionSite site) => IsChestNear(chests, site.Center);

    public static bool IsChestNear(Chests chests, Vector3I center) => chests.All.Keys.Any(chest => chest.DistanceTo(center) <= TownWork.WorkDistance);

    /// <summary>
    /// The items that the sites still need, without those that a villager is carrying or making. The ones in the
    /// chests are not subtracted.
    /// </summary>
    public IReadOnlyDictionary<ItemDefinition, int> CountMissing() => sites.CountMissing(sites.All)
        .Select(entry => KeyValuePair.Create(entry.Key, entry.Value - CountOnTheWay(entry.Key)))
        .Where(entry => entry.Value > 0)
        .ToDictionary();

    /// <summary>How many of an item villagers are carrying in this town or making.</summary>
    public int CountOnTheWay(ItemDefinition item) =>
        Making.CountOf(item) + villagers.All.Sum(villager => villager.Worker.Load.CountOf(item));

    /// <summary>How many of an item somebody has to make for the sites. 0 if there are enough in the chests.</summary>
    public int CountToMake(ItemDefinition item) => Math.Max(CountMissing().GetValueOrDefault(item) - chests.CountOf(item), 0);

    private ErrandChoice FindErrand(Worker worker, TownWork work, ConstructionSite site)
    {
        string name = site.Design.Name;
        if (!site.IsRoad && !IsChestNear(chests, site))
            return ErrandChoice.None($"No chest near {name}");
        if (sites.FindTodo(site) is not SiteTodo todo)
            return ErrandChoice.None($"{name} is too far away");

        if (todo.ToClear.Count > 0)
        {
            IEnumerable<Vector3I> toClear = ListFree(worker, todo.ToClear).OrderByDescending(cell => cell.Y).ThenBy(DistanceToWorker);
            List<Vector3I> next = (site.IsRoad ? OrderFromOutside(site, toClear) : toClear).Take(CellsPerClearing).ToList();
            return next.Count > 0
                ? new Errand(DescribeClearing(site), next[0], Clear(worker, work, site, next), IsShared: true)
                : ErrandChoice.None($"Waiting for the ground of {name}");
        }

        List<Vector3I> toPlace = ListNextToPlace(site, todo);
        List<Vector3I> free = ListFree(worker, toPlace).OrderBy(cell => cell.Y).ThenBy(DistanceToWorker).ToList();
        if (free.Count == 0)
            return ErrandChoice.None($"Others are finishing {name}");
        if (free.Any(IsInWater))
        {
            // A block of a bridge can only be placed from the ground or from the part already built, so
            // start with one that can be reached.
            if (free.Where(cell => !IsInWater(cell) || ListCellsToStand(site, cell, cell).Count > 0).Cast<Vector3I?>().FirstOrDefault() is not Vector3I first)
                return ErrandChoice.None("Waiting for the rest of the bridge");
            free = free.OrderBy(cell => (cell - first).LengthSquared()).ToList();
        }
        List<Vector3I> toFill = free.Where(cell => site.Find(cell)!.Ground != GroundKind.None).Take(CellsPerClearing).ToList();
        if (toFill.Count > 0)
            return new Errand($"Filling the ground of {name}", toFill[0], Fill(worker, site, toFill), IsShared: true);
        foreach (ItemDefinition item in free.Select(cell => GetItem(site, cell)).Distinct())
        {
            if (work.FindChest(worker, content => content.CountOf(item) > 0) is Vector3I source)
            {
                List<Vector3I> next = TakeWhatIsThere(site, free, chests.Find(source)!, worker.Load.Capacity);
                return new Errand($"Building {name}", next[0], Build(worker, work, site, next, source), IsShared: true);
            }
        }
        string missing = string.Join(" and ", free.Select(cell => GetItem(site, cell).DisplayName.ToLower()).Distinct());
        return ErrandChoice.None($"No {missing} in the chests for {name}");

        float DistanceToWorker(Vector3I cell) => (cell - worker.Walker.Cell).LengthSquared();
    }

    /// <summary>
    /// Orders the cells of a tunnel from an end that is open, because nobody can stand inside the hill yet.
    /// Empty if no end can be reached.
    /// </summary>
    private IEnumerable<Vector3I> OrderFromOutside(ConstructionSite site, IEnumerable<Vector3I> cells)
    {
        List<Vector3I> all = cells.ToList();
        return all.Where(cell => HasOpenSide(cell) && ListCellsToStand(site, cell, cell).Count > 0).Cast<Vector3I?>().FirstOrDefault() is Vector3I first
            ? all.OrderBy(cell => (cell - first).LengthSquared())
            : [];
    }

    private bool HasOpenSide(Vector3I cell) => Sides.Any(side => !grid.IsSolid(cell + side));

    private bool IsInWater(Vector3I cell) => blocks.GetBlock(cell) == BlockId.Water;

    /// <summary>
    /// The next blocks to place: walls first, then furniture, and doors last. Until the doors are placed, builders
    /// can walk in and out through the openings.
    /// </summary>
    public static List<Vector3I> ListNextToPlace(ConstructionSite site, SiteTodo todo) => todo.ToPlace
        .GroupBy(cell => GetStage(site.Find(cell)!))
        .MinBy(stage => stage.Key)?.ToList() ?? [];

    /// <summary>Blocks of a lower stage are placed first.</summary>
    public static int GetStage(BlockType type) => type switch { { IsBarrier: true } => 2, { IsFixture: true } => 1, _ => 0 };

    private IEnumerable<Vector3I> ListFree(Worker worker, IEnumerable<Vector3I> cells) =>
        cells.Where(cell => !_claims.IsTaken(cell) && !worker.OutOfReach.Contains(cell));

    private List<Vector3I> TakeWhatIsThere(ConstructionSite site, IEnumerable<Vector3I> cells, Chest chest, int capacity)
    {
        Dictionary<ItemDefinition, int> left = chest.Counts.ToDictionary();
        List<Vector3I> taken = [];
        foreach (Vector3I cell in cells)
        {
            ItemDefinition item = GetItem(site, cell);
            if (left.GetValueOrDefault(item) > 0 && taken.Count < capacity)
            {
                left[item] -= 1;
                taken.Add(cell);
            }
        }
        return taken;
    }

    private IEnumerable<Step> Clear(Worker worker, TownWork work, ConstructionSite site, List<Vector3I> cells)
    {
        using Claims.Hold hold = _claims.TakeAll(cells);
        foreach (Vector3I cell in cells)
        {
            // The cell may have been cleared already: one felled tree can clear several cells, and
            // another villager may have felled it.
            if (!IsStillPlanned(site) || !site.NeedsClearing(cell, blocks.GetBlock))
                continue;
            if (!IsInReach(site, worker.Walker.Cell, cell))
            {
                yield return new GoStep(cell, ListCellsToStand(site, cell, worker.Walker.Cell));
            }
            BlockType type = BlockRegistry.GetType(blocks.GetBlock(cell));
            yield return work.Dig(cell, Tools[type.ToolKind], keepsDrops: site.IsDigging ? HasRoomFor(type) : type.Ground == GroundKind.None && !type.IsRock);
        }
    }

    private static string DescribeClearing(ConstructionSite site) => site switch
    {
        { IsDigging: true } => "Digging",
        { IsDemolition: true } => $"Taking down the {site.Design.Name.ToLower()}",
        _ => $"Clearing the ground for {site.Design.Name}",
    };

    /// <summary>Whether the town wants more of what a dug block gives. Without a limit, a hill would fill every chest.</summary>
    private bool HasRoomFor(BlockType type) => type.IsTreePart || type.Drops.Any(drop => chests.CountOf(items.Get(drop.ItemId)) < StockGoals.MaxByproducts);

    /// <summary>
    /// Puts ground where the design wants it. Builders don't need to bring any: the ground they clear is thrown
    /// away, so placing it is free too.
    /// </summary>
    private IEnumerable<Step> Fill(Worker worker, ConstructionSite site, List<Vector3I> cells)
    {
        using Claims.Hold hold = _claims.TakeAll(cells);
        foreach (Vector3I cell in cells.Where(cell => IsMissing(site, cell)))
        {
            if (!IsInReach(site, worker.Walker.Cell, cell))
            {
                yield return new GoStep(cell, ListCellsToStand(site, cell, worker.Walker.Cell));
            }
            yield return new WorkStep(cell, SecondsPerBlock / worker.GetToolSpeed(ToolKind));
            if (IsMissing(site, cell) && !IsAnybodyIn(site, cell))
            {
                PairedBlocks.Place(blocks, cell, site.Find(cell)!);
            }
        }
    }

    private IEnumerable<Step> Build(Worker worker, TownWork work, ConstructionSite site, List<Vector3I> cells, Vector3I source)
    {
        using Claims.Hold hold = _claims.TakeAll(cells);
        yield return new GoStep(source, work.ListCellsAround(source, worker.Walker.Cell));
        if (chests.Find(source) is not Chest chest)
            yield break;
        foreach (ItemDefinition item in cells.Select(cell => GetItem(site, cell)))
        {
            worker.Load.Add(item, chest.Take(item, 1));
        }
        foreach (Vector3I cell in cells)
        {
            if (!CanPlace(worker, site, cell))
                continue;
            if (!IsInReach(site, worker.Walker.Cell, cell))
            {
                yield return new GoStep(cell, ListCellsToStand(site, cell, worker.Walker.Cell));
            }
            yield return new WorkStep(cell, SecondsPerBlock / worker.GetToolSpeed(ToolKind));
            if (CanPlace(worker, site, cell) && !IsAnybodyIn(site, cell))
            {
                worker.Load.Remove(GetItem(site, cell), 1);
                work.Production.AddUsed(GetItem(site, cell).Id, 1);
                worker.AddBuilt();
                PairedBlocks.Place(blocks, cell, site.Find(cell)!);
            }
        }
    }

    private bool CanPlace(Worker worker, ConstructionSite site, Vector3I cell) =>
        IsMissing(site, cell) && worker.Load.CountOf(GetItem(site, cell)) > 0;

    private bool IsMissing(ConstructionSite site, Vector3I cell) => IsStillPlanned(site) && site.NeedsBlock(cell, blocks.GetBlock);

    private bool IsStillPlanned(ConstructionSite site) => sites.All.Contains(site);

    private bool IsAnybodyIn(ConstructionSite site, Vector3I cell) =>
        site.Find(cell) is { IsSolid: true } type && PairedBlocks.ListHalves(cell, type).Any(isOccupied);

    private ItemDefinition GetItem(ConstructionSite site, Vector3I cell) => items.FindFor(site.Find(cell)!)!;

    /// <summary>Whether a builder can place the block from there, without standing where the block or its other half goes.</summary>
    private static bool IsInReach(ConstructionSite site, Vector3I feet, Vector3I target)
    {
        Vector3I offset = (target - feet) with { Y = 0 };
        return offset.LengthSquared() <= Reach * Reach && !PairedBlocks.ListHalves(target, site.Find(target)!).Any(half => IsInBody(feet, half));
    }

    private static bool IsInBody(Vector3I feet, Vector3I target) => target == feet || target == feet + Vector3I.Up;

    /// <summary>
    /// The cells where a builder can stand to reach the target, best first. Cells close to the builder and at the
    /// same height are better, and cells where a wall will be placed come last. The second cell is the lowest one with
    /// a way out: the best cell can be on a roof that nobody can climb, or in a corner closed off by furniture.
    /// </summary>
    private List<Vector3I> ListCellsToStand(ConstructionSite site, Vector3I target, Vector3I from)
    {
        // A roof is built from the ground where the builder is, far below it.
        int lowest = Math.Min(site.Origin.Y, from.Y) - 2;
        BlockBox around = new(target with { Y = lowest } - new Vector3I(Reach, 0, Reach), target with { Y = site.Box.Last.Y + 1 } + new Vector3I(Reach, 0, Reach));
        List<Vector3I> cells = around.Cells
            .Where(cell => IsInReach(site, cell, target) && grid.CanStand(cell) && !grid.IsWater(cell))
            .OrderBy(WillBeWall)
            .ThenBy(cell => ((cell - from) with { Y = 0 }).Length() + 4 * Math.Abs(cell.Y - from.Y))
            .ToList();
        IEnumerable<Vector3I> lowestFirst = cells.Skip(1).OrderBy(WillBeWall).ThenBy(cell => cell.Y);
        if (lowestFirst.Where(grid.HasWayOut).Cast<Vector3I?>().FirstOrDefault() is Vector3I second)
        {
            cells.Insert(1, second);
        }
        return cells;

        bool WillBeWall(Vector3I cell) => site.Find(cell) is { IsSolid: true } || site.Find(cell + Vector3I.Up) is { IsSolid: true };
    }
}
