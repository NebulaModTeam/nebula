#region

using NebulaAPI.Packets;
using NebulaModel.Networking;
using NebulaModel.Packets;
using NebulaModel.Packets.Planet;

#endregion

namespace NebulaNetwork.PacketProcessors.Planet;

[RegisterPacketProcessor]
internal class PlanetShieldRequestProcessor : PacketProcessor<PlanetShieldRequest>
{
    protected override void ProcessPacket(PlanetShieldRequest packet, NebulaConnection conn)
    {
        if (IsClient)
        {
            return;
        }

        // Only read factories that already exist, looking at a planet must not create one
        var response = new PlanetShieldResponse(packet.PlanetID);
        var factory = GameMain.galaxy.PlanetById(packet.PlanetID)?.factory;
        var field = factory?.planetATField;
        if (field == null || field.generatorCount == 0)
        {
            conn.SendPacket(response);
            return;
        }

        // Same sum as the shield panel does: spare power of the networks that charge the shield
        long surplus = 0;
        var powerSystem = factory.powerSystem;
        for (var i = 1; i < powerSystem.netCursor; i++)
        {
            var net = powerSystem.netPool[i];
            if (net != null && net.id == i && net.energyExport > 0)
            {
                surplus += net.energyCapacity - net.energyRequired + net.energyExchangedOutputTotal;
            }
        }

        response.GeneratorCount = field.generatorCount;
        response.Energy = field.energy;
        response.EnergyMax = field.energyMax;
        response.Coverage = field.physicsArgs?[0] ?? 0;
        response.Protection = field.physicsArgs?[1] ?? 0;
        response.SurplusPerTick = surplus;
        conn.SendPacket(response);
    }
}
