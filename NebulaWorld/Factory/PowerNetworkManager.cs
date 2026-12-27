#region

using System;
using System.Collections.Generic;
using System.Linq;
using NebulaModel.Packets.Factory.PowerGrid;

#endregion

namespace NebulaWorld.Factory;

public class PowerNetworkManager : IDisposable
{
    private const int SendInterval = 30;
    private const int PacketLifetime = 300;

    private Dictionary<int, Update> updates = []; // planetId

    public void Dispose()
    {
        updates.Clear();
        updates = null;

        GC.SuppressFinalize(this);
    }

    public void GameTick()
    {
        if (GameMain.gameTick % SendInterval != 0)
        {
            return;
        }

        var starIds = new HashSet<int>(Multiplayer.Session.Server.Players.Connected.Values.Select(p => p.Data.LocalStarId));
        for (var i = 0; i < GameMain.data.factoryCount; i++)
        {
            var factory = GameMain.data.factories[i];
            var starId = factory.planet.star.id;
            if (!starIds.Contains(starId) || factory.powerSystem?.networkServes == null)
            {
                continue;
            }
            Multiplayer.Session.Network.SendPacketToStar(new PowerNetworkUpdatePacket(factory), starId);
        }
    }

    public void OnUpdate(PowerNetworkUpdatePacket packet)
    {
        var powerSystem = GameMain.galaxy.PlanetById(packet.PlanetId)?.factory?.powerSystem;
        if (powerSystem == null)
        {
            return;
        }
        var update = new Update(packet);
        updates[packet.PlanetId] = update;
        if (Multiplayer.Session.FactoryTicks.IsCatchingUp(packet.PlanetId))
        {
            return;
        }

        for (var i = 0; i < packet.NetIds.Length; i++)
        {
            if (!TryGetNetwork(powerSystem, update, i, out var network))
            {
                continue;
            }
            var maxEnergy = network.accumulators.Sum(id => powerSystem.accPool[id].maxEnergy);
            if (maxEnergy == 0)
            {
                continue;
            }
            var level = Math.Min(1.0, (double)packet.EnergyStored[i] / maxEnergy);
            foreach (var id in network.accumulators)
            {
                powerSystem.accPool[id].curEnergy = (long)(powerSystem.accPool[id].maxEnergy * level);
            }
        }
    }

    // Runs on the factory worker threads, so it must not modify shared state
    public void Apply(PowerSystem powerSystem, long time)
    {
        var planetId = powerSystem.factory.planetId;
        // A factory that catches up runs the host's past, for which the host's ratio of now is wrong
        if (!updates.TryGetValue(planetId, out var update) || time - update.ArrivalTick > PacketLifetime ||
            Multiplayer.Session.FactoryTicks.IsCatchingUp(planetId))
        {
            return;
        }

        for (var i = 0; i < update.NetIds.Length; i++)
        {
            if (!TryGetNetwork(powerSystem, update, i, out var network))
            {
                continue;
            }
            powerSystem.networkServes[network.id] = update.Serves[i];
            powerSystem.networkGenerates[network.id] = update.Generates[i];
            // 0 means no supply at all, where the game shows its own ratio
            if (update.Serves[i] > 0)
            {
                network.consumerRatio = update.Serves[i];
            }
            if (update.Generates[i] > 0)
            {
                network.generaterRatio = update.Generates[i];
            }
        }
    }

    // The client may not have the latest building yet, so the network has to look the same as on the host
    private static bool TryGetNetwork(PowerSystem powerSystem, Update update, int index,
        out PowerNetwork network)
    {
        var netId = update.NetIds[index];
        network = netId > 0 && netId < powerSystem.netCursor ? powerSystem.netPool[netId] : null;
        return network != null && network.id == netId && network.nodes.Count == update.NodeCounts[index] &&
               network.nodes[0].id == update.FirstNodeIds[index];
    }

    // The packet processor reuses the packet object for the next planet, so keep the arrays instead
    private class Update(PowerNetworkUpdatePacket packet)
    {
        public readonly long ArrivalTick = GameMain.gameTick;
        public readonly int[] NetIds = packet.NetIds;
        public readonly int[] FirstNodeIds = packet.FirstNodeIds;
        public readonly int[] NodeCounts = packet.NodeCounts;
        public readonly float[] Serves = packet.Serves;
        public readonly float[] Generates = packet.Generates;
    }
}
