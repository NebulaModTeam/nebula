using NebulaAPI.Packets;
using NebulaModel.Networking;
using NebulaModel.Packets;
using NebulaModel.Packets.GameHistory;
using NebulaWorld;

namespace NebulaNetwork.PacketProcessors.GameHistory;

[RegisterPacketProcessor]
internal class DoodadStateProcessor : PacketProcessor<DoodadStatePacket>
{
    protected override void ProcessPacket(DoodadStatePacket packet, NebulaConnection conn)
    {
        if (IsHost)
        {
            Multiplayer.Session.Network.SendPacketExclude(packet, conn);
        }

        var manager = GameMain.gameScenario.doodadManager;
        foreach (var doodad in manager.doodadObjPool)
        {
            if (DoodadManager.GetObjKey(doodad) != packet.DoodadObjKey)
            {
                continue;
            }

            var history = GameMain.data.history;
            history.SetDoodadSavedProtoId(doodad, packet.ProtoId);
            history.SetDoodadDecorationReadyTick(doodad, packet.DecorationReadyTick);
            return;
        }
    }
}
