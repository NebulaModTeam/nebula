using NebulaAPI.Packets;
using NebulaModel.Networking;
using NebulaModel.Packets;
using NebulaModel.Packets.GameHistory;
using NebulaWorld;

namespace NebulaNetwork.PacketProcessors.GameHistory;

[RegisterPacketProcessor]
internal class DoodadPinProcessor : PacketProcessor<DoodadPinPacket>
{
    protected override void ProcessPacket(DoodadPinPacket packet, NebulaConnection conn)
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

            using (Multiplayer.Session.History.IsIncomingRequest.On())
            {
                GameMain.data.history.SetDoodadObjPin(doodad, (EPin)packet.Pin);
            }
            return;
        }
    }
}
