#region

using System.Collections.Generic;
using NebulaAPI.Packets;

#endregion

namespace NebulaModel.Packets.Factory.PowerGrid;

[HidePacketInDebugLogs]
public class PowerNetworkUpdatePacket
{
    public PowerNetworkUpdatePacket() { }

    public PowerNetworkUpdatePacket(PlanetFactory factory)
    {
        var powerSystem = factory.powerSystem;
        var netIds = new List<int>();
        var firstNodeIds = new List<int>();
        var nodeCounts = new List<int>();
        var serves = new List<float>();
        var generates = new List<float>();
        var energyStored = new List<long>();

        // networkServes is only resized in the game tick, so it can lag behind netCursor
        for (var i = 1; i < powerSystem.netCursor && i < powerSystem.networkServes.Length; i++)
        {
            var network = powerSystem.netPool[i];
            if (network == null || network.id != i || network.nodes.Count == 0)
            {
                continue;
            }
            netIds.Add(i);
            firstNodeIds.Add(network.nodes[0].id);
            nodeCounts.Add(network.nodes.Count);
            serves.Add(powerSystem.networkServes[i]);
            generates.Add(powerSystem.networkGenerates[i]);
            energyStored.Add(network.energyStored);
        }

        PlanetId = factory.planetId;
        NetIds = netIds.ToArray();
        FirstNodeIds = firstNodeIds.ToArray();
        NodeCounts = nodeCounts.ToArray();
        Serves = serves.ToArray();
        Generates = generates.ToArray();
        EnergyStored = energyStored.ToArray();
    }

    public int PlanetId { get; set; }
    public int[] NetIds { get; set; }
    public int[] FirstNodeIds { get; set; }
    public int[] NodeCounts { get; set; }
    public float[] Serves { get; set; }
    public float[] Generates { get; set; }
    public long[] EnergyStored { get; set; }
}
