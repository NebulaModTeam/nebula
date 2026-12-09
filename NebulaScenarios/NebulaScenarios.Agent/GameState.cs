#region

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NebulaModel.DataStructures;
using NebulaScenarios.Contracts;
using NebulaWorld;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

// What peers must agree on, per area. Leaves out what legitimately differs (positions of moving things,
// research progress between syncs).
public static class GameState
{
    public static Snapshot Capture()
    {
        var snapshot = new Snapshot();
        AddGalaxy(snapshot);
        AddPlayers(snapshot);
        AddResearch(snapshot);
        AddMecha(snapshot);
        AddRoutes(snapshot);
        foreach (var planet in GameMain.galaxy.stars.SelectMany(star => star.planets))
        {
            if (planet.factory != null && planet.factoryLoaded)
            {
                AddFactory(snapshot, planet.factory);
            }
        }
        return snapshot;
    }

    public static Dictionary<int, int> Inventory()
    {
        var player = GameMain.mainPlayer;
        var counts = new Dictionary<int, int>();
        foreach (var grid in player.package.grids)
        {
            Count(counts, grid.itemId, grid.count);
        }
        foreach (var grid in player.deliveryPackage.grids)
        {
            Count(counts, grid.itemId, grid.count);
        }
        foreach (var grid in player.mecha.warpStorage.grids)
        {
            Count(counts, grid.itemId, grid.count);
        }
        Count(counts, player.inhandItemId, player.inhandItemCount);
        return counts;
    }

    public static Dictionary<int, int> Buildings()
    {
        var counts = new Dictionary<int, int>();
        var factory = GameMain.localPlanet?.factory;
        for (var i = 1; i < (factory?.entityCursor ?? 0); i++)
        {
            ref var entity = ref factory.entityPool[i];
            if (entity.id == i)
            {
                Count(counts, entity.protoId, 1);
            }
        }
        return counts;
    }

    private static void Count(Dictionary<int, int> counts, int itemId, int count)
    {
        if (itemId != 0 && count != 0)
        {
            counts[itemId] = (counts.TryGetValue(itemId, out var known) ? known : 0) + count;
        }
    }

    private static void AddGalaxy(Snapshot snapshot)
    {
        var area = Area(snapshot, "galaxy");
        var desc = GameMain.data.gameDesc;
        area["seed"] = desc.galaxySeed.ToString();
        area["stars"] = desc.starCount.ToString();
        area["resources"] = desc.resourceMultiplier.ToString("F1", CultureInfo.InvariantCulture);
        area["combat"] = desc.isCombatMode.ToString();
        area["sandbox"] = $"{desc.isSandboxMode} {GameMain.sandboxToolsEnabled}";
    }

    private static void AddPlayers(Snapshot snapshot)
    {
        var area = Area(snapshot, "players");
        area[Multiplayer.Session.LocalPlayer.Data.Username] = "present";
        using (Multiplayer.Session.World.GetRemotePlayersModels(out var models))
        {
            foreach (var model in models.Values)
            {
                area[model.Username] = "present";
            }
        }
    }

    private static void AddResearch(Snapshot snapshot)
    {
        var area = Area(snapshot, "research");
        var history = GameMain.history;
        foreach (var pair in history.techStates.Where(pair => pair.Value.unlocked))
        {
            area[$"tech {pair.Key}"] = $"unlocked level {pair.Value.curLevel}";
        }
        area["queue"] = string.Join(" ", history.techQueue.Where(id => id != 0));
    }

    // The local player's tech bonuses as Nebula syncs them; all players share the research.
    private static void AddMecha(Snapshot snapshot)
    {
        var area = Area(snapshot, "mecha");
        var bonuses = new PlayerTechBonuses(GameMain.mainPlayer.mecha);
        foreach (var property in typeof(PlayerTechBonuses).GetProperties())
        {
            area[property.Name] = Convert.ToString(property.GetValue(bonuses, null), CultureInfo.InvariantCulture);
        }
    }

    // Galaxy wide, so on every peer
    private static void AddRoutes(Snapshot snapshot)
    {
        var area = Area(snapshot, "routes");
        foreach (var pair in GameMain.data.galacticTransport.astro2astroRoutes)
        {
            // Packed by GalacticTransport.CalculateAstro2AstroKey
            var key = pair.Key;
            area[$"astro {key & 0x3FFFFF} - astro {(key >> 22) & 0x3FFFFF} item {key >> 44}"] =
                $"{(pair.Value.enable ? "on" : "off")} {pair.Value.comment}".TrimEnd();
        }
    }

    private static void AddFactory(Snapshot snapshot, PlanetFactory factory)
    {
        var area = Area(snapshot, $"planet {factory.planetId}");
        area["terrain"] = TerrainHash(factory.planet.data.modData);
        for (var i = 1; i < factory.entityCursor; i++)
        {
            ref var entity = ref factory.entityPool[i];
            if (entity.id == i)
            {
                area[$"entity {i}"] = $"proto {entity.protoId} at {Format(entity.pos)}";
            }
        }
        for (var i = 1; i < factory.prebuildCursor; i++)
        {
            ref var prebuild = ref factory.prebuildPool[i];
            if (prebuild.id == i)
            {
                area[$"prebuild {i}"] = $"proto {prebuild.protoId} at {Format(prebuild.pos)}";
            }
        }
        foreach (var station in factory.transport.stationPool.Where(station => station != null && station.id > 0))
        {
            foreach (var setting in Stations.Read(factory, station))
            {
                area[$"station {station.id} {setting.Key}"] = setting.Value;
            }
        }
    }

    // The reform of the ground, as foundations and the sandbox's reform tools leave it.
    private static string TerrainHash(byte[] modData)
    {
        if (modData == null)
        {
            return "none";
        }
        var hash = 17;
        foreach (var value in modData)
        {
            hash = unchecked(hash * 31 + value);
        }
        return hash.ToString(CultureInfo.InvariantCulture);
    }

    private static SortedDictionary<string, string> Area(Snapshot snapshot, string name)
    {
        return snapshot.Areas[name] = [];
    }

    private static string Format(Vector3 pos)
    {
        return string.Format(CultureInfo.InvariantCulture, "({0:F2}, {1:F2}, {2:F2})", pos.x, pos.y, pos.z);
    }
}
