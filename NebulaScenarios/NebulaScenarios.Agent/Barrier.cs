#region

using System;
using NebulaAPI;
using NebulaAPI.Networking;
using NebulaAPI.Packets;

#endregion

namespace NebulaScenarios.Agent;

// Peers process packets in order, so a peer that processed barrier n has processed everything sent before it
// on the same way: client -> host -> clients.
public static class Barrier
{
    public static int Reached { get; set; }

    public static void Send(int id)
    {
        var session = NebulaModAPI.MultiplayerSession;
        session.Network.SendPacket(new BarrierPacket { Id = id });
        if (session.LocalPlayer.IsHost)
        {
            Reach(id);
        }
    }

    public static void Reach(int id)
    {
        Reached = Math.Max(Reached, id);
    }
}

public class BarrierPacket
{
    public int Id { get; set; }
}

[RegisterPacketProcessor]
public class BarrierPacketProcessor : BasePacketProcessor<BarrierPacket>
{
    public override void ProcessPacket(BarrierPacket packet, INebulaConnection conn)
    {
        if (IsHost)
        {
            // To all clients, the sender included
            NebulaModAPI.MultiplayerSession.Network.SendPacket(packet);
        }
        Barrier.Reach(packet.Id);
    }
}
