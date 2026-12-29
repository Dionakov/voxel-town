using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Builds a small working town instantly: homes, workshops, a farm, a mine with a minecart,
/// goods, and villagers with jobs.
/// </summary>
/// <param name="center">The middle of the town, where someone can stand. All the positions below are relative to it.</param>
public class DebugSettlement(IBlockSpace blocks, Town town, ItemCatalog items, Vector3I center)
{
    /// <summary>Two homes stay free, so that a group of newcomers can move in.</summary>
    public const int VillagerCount = 13;

    private const int ClearedHeight = 24;
    private const int FilledDepth = 3;
    private const int LoadedOre = 60;

    /// <summary>The land that is made flat, relative to the center like all the positions below.</summary>
    private static readonly BlockBox Land = new(new Vector3I(-30, 0, -18), new Vector3I(30, 0, 21));
    private static readonly BlockBox Space = Land with { Last = Land.Last + ClearedHeight * Vector3I.Up };
    private static readonly BlockBox Pond = new(new Vector3I(-28, -1, -7), new Vector3I(-25, -1, -3));
    private static readonly BlockBox Farm = new(new Vector3I(21, 0, -8), new Vector3I(28, 0, 8));
    private static readonly Vector3I WaterWheel = new(-24, 0, -5);
    private static readonly Vector3I Bench = new(6, 0, 1);
    private static readonly Vector3I MineChest = new(-20, 0, 19);
    private static readonly Vector3I MineChestInTown = new(14, 0, 19);
    private static readonly Vector3I[] TownChests = [new(-6, 0, -1), new(-6, 0, 1), new(6, 0, -1)];
    private static readonly int[] RoomColumns = [-22, -16, -10, 6, 12];

    private static readonly string[] SimpleHome = ["bed", "table", "chair"];
    private static readonly string[] ComfortableHome = [.. SimpleHome, "lamp", "cupboard", "rug"];
    /// <summary>The mill and the sawmill come first, to be near the water wheel.</summary>
    private static readonly string[][] Workshops = [["millstone"], ["saw"], ["trade_counter"], ["oven"], ["furnace", "anvil"]];

    private static readonly string[] Crops = ["ripe_wheat", "growing_wheat", "half_grown_wheat"];
    private static readonly string[] Ores = ["iron_ore", "coal", "stone"];
    private static readonly string[] GoodsForSale = ["planks", "iron"];

    /// <summary>The stock goals, by the id of the task.</summary>
    private static readonly Dictionary<string, int> Goals = new()
    {
        ["logs"] = 40,
        ["planks"] = 40,
        ["sawn_planks"] = 80,
        ["apples"] = 30,
        ["wheat"] = 40,
        ["flour"] = 20,
        ["bread"] = 60,
        ["stone"] = 40,
        ["cut_stone"] = 20,
        ["iron_ore"] = 40,
        ["coal"] = 40,
        ["iron"] = 20,
        ["nails"] = 20,
    };

    private static readonly Dictionary<string, int> Stock = new()
    {
        ["stone_axe"] = 6,
        ["stone_pickaxe"] = 6,
        ["bread"] = 60,
        ["apple"] = 40,
        ["wheat"] = 30,
        ["flour"] = 10,
        ["wheat_seeds"] = 20,
        ["log"] = 60,
        ["planks"] = 150,
        ["stone_bricks"] = 60,
        ["stone"] = 40,
        ["fiber"] = 40,
        ["iron_ore"] = 30,
        ["coal"] = 30,
        ["iron"] = 30,
        ["nails"] = 30,
        ["paving"] = 60,
        ["iron_axe"] = 2,
        ["steel_pickaxe"] = 2,
        ["iron_hammer"] = 3,
        ["iron_hoe"] = 2,
        ["hand_cart"] = 4,
    };

    /// <summary>Whether the land is loaded. Building earlier would leave out a part of the town.</summary>
    public bool IsLandLoaded => Space.Cells.All(cell => blocks.IsLoaded(center + cell));

    public void Build()
    {
        Flatten();
        BuildRooms();
        PavePaths();
        Fill(Pond, _ => "water");
        Set(WaterWheel, "water_wheel");
        Fill(new BlockBox(Farm.First + Vector3I.Down, Farm.Last + Vector3I.Down), _ => "wheat_farmland");
        Fill(Farm, cell => Crops[Math.Abs(cell.X + cell.Z) % Crops.Length]);
        Set(Bench, "carpentry_bench");
        BuildMine();
        FillChests();
        SetGoals();
        AddVillagers();
    }

    private void Flatten()
    {
        foreach (Vector3I cell in Space.Cells.Select(cell => center + cell).Where(cell => blocks.GetBlock(cell) != BlockId.Air))
        {
            blocks.RemoveBlock(cell);
        }
        Fill(new BlockBox(Land.First + FilledDepth * Vector3I.Down, Land.Last + 2 * Vector3I.Down), _ => "dirt");
        Fill(new BlockBox(Land.First + Vector3I.Down, Land.Last + Vector3I.Down), _ => "grass");
    }

    /// <summary>Builds the rooms along three streets, with the workshops along the middle one.</summary>
    private void BuildRooms()
    {
        foreach ((int x, int index) in RoomColumns.Select((x, index) => (x, index)))
        {
            DebugWorkshop.Build(blocks, center + new Vector3I(x, -1, -7), Workshops[index], isTurned: true);
            BuildRoom(new Vector3I(x, -1, 3), ComfortableHome);
            BuildRoom(new Vector3I(x, -1, -16), SimpleHome, isTurned: true);
            BuildRoom(new Vector3I(x, -1, 12), index % 2 == 0 ? ComfortableHome : SimpleHome);
        }
    }

    private void BuildRoom(Vector3I corner, string[] content, bool isTurned = false) =>
        DebugRoom.Build(blocks, center + corner, content, isTurned);

    private void PavePaths()
    {
        foreach (int z in new[] { -10, 0, 10 })
        {
            Fill(new BlockBox(new Vector3I(-22, -1, z - 1), new Vector3I(18, -1, z)), _ => "paving");
        }
        Fill(new BlockBox(new Vector3I(0, -1, -11), new Vector3I(1, -1, 18)), _ => "paving");
    }

    /// <summary>Builds a chest full of ore, and a minecart that brings the ore to a chest in town.</summary>
    private void BuildMine()
    {
        Set(MineChest, Chests.BlockKey);
        Set(MineChestInTown, Chests.BlockKey);
        Fill(new BlockBox(MineChest + 2 * Vector3I.Right, MineChestInTown + Vector3I.Left), _ => Rails.BlockKey);
        Set(MineChest + Vector3I.Right, Rails.MinecartKey);
        foreach (string itemId in Ores)
        {
            Give(MineChest, itemId, LoadedOre);
        }
    }

    private void FillChests()
    {
        foreach (Vector3I chest in TownChests)
        {
            Set(chest, Chests.BlockKey);
        }
        foreach (((string itemId, int count), int index) in Stock.Select((goods, index) => (goods, index)))
        {
            Give(TownChests[index % TownChests.Length], itemId, count);
        }
    }

    private void Give(Vector3I chest, string itemId, int count) =>
        town.Chests.Find(center + chest)?.Add(items.Get(itemId), count);

    private void SetGoals()
    {
        StockGoals goals = town.Goals;
        foreach (WorkTask task in goals.Tasks.Where(task => Goals.ContainsKey(task.Id)))
        {
            goals.SetGoal(task, Goals[task.Id]);
        }
    }

    /// <summary>Adds the villagers: a crew with a foreman for each kind of work, and a merchant.</summary>
    private void AddVillagers()
    {
        List<Villager> newcomers = Enumerable.Range(0, VillagerCount).Select(index => AddVillager(index)).ToList();
        IReadOnlyList<CrewType> crews = town.Crews.Types;
        foreach ((Villager villager, int index) in newcomers.Skip(1).Select((villager, index) => (villager, index)))
        {
            town.Crews.Join(crews[index % crews.Count], villager.Worker);
        }
        foreach (CrewType crew in crews.Where(crew => town.Crews.FindForeman(crew) == null))
        {
            town.Crews.ChooseForeman(crew, town.Crews.ListMembers(crew)[0]);
        }
        newcomers[0].Worker.ChangeJob(Jobs.Merchant);
        foreach (string itemId in GoodsForSale)
        {
            town.Sales.SetForSale(items.Get(itemId), true);
        }
    }

    /// <summary>Adds one villager, who finds a free bed by themselves.</summary>
    private Villager AddVillager(int index)
    {
        Vector3I cell = center + new Vector3I(index % 8 - 4, 0, index / 8 - 1);
        town.Villagers.Add(cell);
        return town.Villagers.All[^1];
    }


    private void Fill(BlockBox box, Func<Vector3I, string> chooseKey)
    {
        foreach (Vector3I cell in box.Cells)
        {
            Set(cell, chooseKey(cell));
        }
    }

    private void Set(Vector3I cell, string key) => DebugRoom.Set(blocks, center + cell, key);
}
