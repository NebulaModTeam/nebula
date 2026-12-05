#region

using NebulaAPI.Packets;
using NebulaModel.Networking;
using NebulaModel.Packets;
using NebulaModel.Packets.Trash;
using NebulaWorld;

#endregion

namespace NebulaNetwork.PacketProcessors.Trash;

[RegisterPacketProcessor]
internal class TrashSystemLootFilterProcessor : PacketProcessor<TrashSystemLootFilterPacket>
{
    protected override void ProcessPacket(TrashSystemLootFilterPacket packet, NebulaConnection conn)
    {
        if (IsHost)
        {
            Multiplayer.Session.Network.SendPacketExclude(packet, conn);
        }

        using var reader = new BinaryUtils.Reader(packet.EnemyDropBansData);
        var trashSystem = GameMain.data.trashSystem;
        trashSystem.globalEnemyDropBans.Clear();
        var count = reader.BinaryReader.ReadInt32();
        for (var i = 0; i < count; i++)
        {
            trashSystem.globalEnemyDropBans.Add(reader.BinaryReader.ReadInt32());
        }

        trashSystem.customEnemyDropSettings.Clear();
        count = reader.BinaryReader.ReadInt32();
        for (var i = 0; i < count; i++)
        {
            var key = reader.BinaryReader.ReadInt64();
            var value = reader.BinaryReader.ReadInt32();
            trashSystem.customEnemyDropSettings.Add(key, value);
        }
    }
}
