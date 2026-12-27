#region

using System;
using NebulaAPI.Networking;
using NebulaAPI.Packets;
using NebulaModel.Logger;
using NebulaModel.Networking;
using NebulaModel.Packets;
using NebulaModel.Packets.Session;
using NebulaWorld;

#endregion

namespace NebulaNetwork.PacketProcessors.Session;

[RegisterPacketProcessor]
internal class StartGameMessageProcessor : PacketProcessor<StartGameMessage>
{
    public StartGameMessageProcessor()
    {
    }

    protected override void ProcessPacket(StartGameMessage packet, NebulaConnection conn)
    {
        if (IsHost)
        {
            if (Multiplayer.Session.IsGameLoaded && !GameMain.isFullscreenPaused)
            {
                var player = Players.Get(conn, EConnectionStatus.Pending);
                if (player is null)
                {
                    Multiplayer.Session.Server.Disconnect(conn, DisconnectionReason.InvalidData);
                    Log.Warn("WARNING: Player tried to enter the game without being in the pending list");
                    return;
                }

                byte[] modsSettings;
                int modSettingCount;
                try
                {
                    modsSettings = Multiplayer.Session.Mods.ExportSettings(out modSettingCount);
                }
                catch (Exception ex)
                {
                    LobbyRequestProcessor.RefuseHandshake(conn, ex);
                    return;
                }
                LobbyRequestProcessor.JoinRunningGame(player, true, modsSettings, modSettingCount);
            }
            else
            {
                conn.SendPacket(new StartGameMessage());
            }
        }
        else
        {
            // Back in the lobby, which the start button left: outside it, the menu's background game requests its
            // factories from the host.
            Multiplayer.Session.IsInLobby = true;
            InGamePopup.ShowInfo("Unavailable".Translate(), "The host is not ready to let you in, please wait!".Translate(),
                "OK".Translate());
        }
    }
}
