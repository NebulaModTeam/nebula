#region

using NebulaAPI.Packets;
using NebulaModel.Networking;
using NebulaModel.Packets;
using NebulaModel.Packets.Factory.PowerGrid;
using NebulaWorld;

#endregion

namespace NebulaNetwork.PacketProcessors.Factory.PowerGrid;

[RegisterPacketProcessor]
internal class PowerNetworkUpdateProcessor : PacketProcessor<PowerNetworkUpdatePacket>
{
    protected override void ProcessPacket(PowerNetworkUpdatePacket packet, NebulaConnection conn)
    {
        if (IsHost)
        {
            return;
        }
        Multiplayer.Session.PowerNetworks.OnUpdate(packet);
    }
}
