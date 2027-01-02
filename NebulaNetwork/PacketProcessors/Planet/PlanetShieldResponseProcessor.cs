#region

using NebulaAPI.Packets;
using NebulaModel.Networking;
using NebulaModel.Packets;
using NebulaModel.Packets.Planet;
using NebulaWorld;

#endregion

namespace NebulaNetwork.PacketProcessors.Planet;

[RegisterPacketProcessor]
internal class PlanetShieldResponseProcessor : PacketProcessor<PlanetShieldResponse>
{
    protected override void ProcessPacket(PlanetShieldResponse packet, NebulaConnection conn)
    {
        if (IsHost)
        {
            return;
        }

        Multiplayer.Session.Planets.Shields.Store(packet);
    }
}
