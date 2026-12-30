using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Takes care of the villagers who are hurt: they rest, others help them up, and those who
/// die get a gravestone.
/// </summary>
public class Casualties
{
    public const string GravestoneKey = "gravestone";
    private const double SecondsToHelp = 3.0;
    private const int GraveRadius = 2;

    private readonly Villagers _villagers;
    private readonly Chests _chests;
    private readonly IBlockSpace _blocks;
    private readonly Dictionary<Vector3I, string> _graves = [];
    /// <summary>The villagers who were already announced as knocked down.</summary>
    private readonly HashSet<Villager> _known = [];

    public Casualties(Villagers villagers, Chests chests, Fixtures fixtures, IBlockSpace blocks)
    {
        _villagers = villagers;
        _chests = chests;
        _blocks = blocks;
        fixtures.Removed += position => _graves.Remove(position);
    }

    /// <summary>Raised with a text to show the player.</summary>
    public event Action<string>? Said;

    /// <summary>What is written on each gravestone.</summary>
    public IReadOnlyDictionary<Vector3I, string> Graves => _graves;
    /// <summary>The villagers who are knocked down and wait for help.</summary>
    public IEnumerable<Villager> Down => _villagers.All.Where(villager => villager.Worker.Health.IsDown);

    public void Restore(IReadOnlyDictionary<Vector3I, string> graves)
    {
        foreach ((Vector3I position, string text) in graves)
        {
            _graves[position] = text;
        }
    }

    public void Tick()
    {
        _known.RemoveWhere(villager => !villager.Worker.Health.IsDown);
        foreach (Villager villager in Down.ToList())
        {
            if (villager.Worker.Health.IsDead)
            {
                Bury(villager);
            }
            else if (_known.Add(villager))
            {
                Said?.Invoke($"{villager.Person.Name} is knocked down! Somebody has to help them up within 5 minutes");
            }
        }
    }

    /// <summary>Resting for somebody who is weak, or helping the nearest person who is knocked down. Null if neither is needed.</summary>
    public Errand? FindErrand(Worker worker, TownWork work, Vector3I? bed)
    {
        if (worker.Health.NeedsRest)
        {
            return bed is Vector3I ownBed && work.IsFree(worker, ownBed)
                ? new Errand("Resting after a fight", ownBed, RestInBed(worker, work, ownBed), IsPersonal: true)
                : new Errand("Resting after a fight", worker.Walker.Cell, [new RestStep(worker.Walker.Cell)], IsShared: true, IsPersonal: true);
        }
        Villager? patient = Down
            .Where(villager => work.IsFree(worker, villager.Cell))
            .MinBy(villager => villager.Position.DistanceSquaredTo(worker.Position));
        return patient == null ? null : new Errand($"Helping {patient.Person.Name} up", patient.Cell, Help(worker, work, patient));
    }

    private static IEnumerable<Step> RestInBed(Worker worker, TownWork work, Vector3I bed)
    {
        yield return new GoStep(bed, work.ListCellsAround(bed, worker.Walker.Cell));
        yield return new RestStep(bed);
    }

    private static IEnumerable<Step> Help(Worker worker, TownWork work, Villager patient)
    {
        yield return new GoStep(patient.Cell, work.ListCellsAround(patient.Cell, worker.Walker.Cell));
        yield return new WorkStep(patient.Cell, SecondsToHelp);
        if (patient.Worker.Health.IsDown)
        {
            patient.Worker.Health.HelpUp();
        }
    }

    private void Bury(Villager villager)
    {
        Worker worker = villager.Worker;
        worker.ChangeTool(null);
        worker.ChangeCart(null);
        worker.ChangeWeapon(null);
        foreach ((ItemDefinition item, int count) in worker.Load.Counts)
        {
            _chests.Add(item, count);
        }
        _villagers.Remove(villager);
        if (FindGrave(villager.Cell) is Vector3I grave && _blocks.SetBlock(grave, BlockRegistry.GetByKey(GravestoneKey).Id))
        {
            _graves[grave] = $"Here lies {villager.NameWithTitle}";
        }
        Said?.Invoke($"{villager.Person.Name} has died. Nobody came to help");
    }

    /// <summary>The nearest empty cell on solid ground. Null if there is none around.</summary>
    private Vector3I? FindGrave(Vector3I cell) => new BlockBox(cell - GraveRadius * Vector3I.One, cell + GraveRadius * Vector3I.One).Cells
        .Where(position => _blocks.GetBlock(position) == BlockId.Air && BlockRegistry.GetType(_blocks.GetBlock(position + Vector3I.Down)).IsSolid)
        .OrderBy(position => (position - cell).LengthSquared())
        .Cast<Vector3I?>()
        .FirstOrDefault();
}
