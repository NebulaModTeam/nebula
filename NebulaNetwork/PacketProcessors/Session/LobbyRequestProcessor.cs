#region

using System;
using System.Collections.Generic;
using System.Linq;
using NebulaAPI.GameState;
using NebulaAPI.Networking;
using NebulaAPI.Packets;
using NebulaModel;
using NebulaModel.DataStructures;
using NebulaModel.Logger;
using NebulaModel.Networking;
using NebulaModel.Packets;
using NebulaModel.Packets.Players;
using NebulaModel.Packets.Session;
using NebulaModel.Packets.Universe;
using NebulaModel.Utils;
using NebulaWorld;
using NebulaWorld.SocialIntegration;

#endregion

namespace NebulaNetwork.PacketProcessors.Session;

[RegisterPacketProcessor]
public class LobbyRequestProcessor : PacketProcessor<LobbyRequest>
{
    protected override void ProcessPacket(LobbyRequest packet, NebulaConnection conn)
    {
        if (IsClient)
        {
            return;
        }

        var player = Players.Get(conn, EConnectionStatus.Pending);

        if (player is null || conn.IsPlayerCounted)
        {
            Multiplayer.Session.Server.Disconnect(conn, DisconnectionReason.InvalidData);
            Log.Warn("Unexpected or duplicate lobby request");
            return;
        }

        if (GameMain.isFullscreenPaused)
        {
            Log.Warn("Reject connection because server is still loading");
            Multiplayer.Session.Server.Disconnect(conn, DisconnectionReason.HostStillLoading);
            // pendingPlayers.Remove(conn);
            return;
        }

        byte[] modsSettings;
        int modSettingCount;
        try
        {
            if (!ModsVersionCheck(packet, out var reason, out var message))
            {
                Server.Disconnect(conn, reason, message);
                return;
            }

            // Export before counting the player or announcing a join to other clients.
            modsSettings = Multiplayer.Session.Mods.ExportSettings(out modSettingCount);
        }
        catch (Exception ex)
        {
            Log.Warn($"Failed to prepare mod handshake for connection {conn.Id}: {ex}");
            Server.Disconnect(conn, DisconnectionReason.InvalidData, ModHandshake.SettingsFailure);
            return;
        }

        var isNewUser = false;

        //TODO: some validation of client cert / generating auth challenge for the client
        // Load old data of the client
        var clientCertHash = CryptoUtils.Hash(packet.ClientCert);
        if (SaveManager.PlayerSaves.TryGetValue(clientCertHash, out var value))
        {
            var playerData = value;
            {
                foreach (var connectedPlayer in Players.Connected.Values.Where(connectedPlayer => connectedPlayer.Data == playerData))
                {
                    playerData = value.CreateCopyWithoutMechaData();
                    Log.Warn($"Copy playerData for duplicated player{playerData.PlayerId} {playerData.Username}");
                }
            }

            player.LoadUserData(playerData);
        }
        else
        {
            // store player data once he fully loaded into the game (SyncCompleteProcessor)
            isNewUser = true;
        }

        // Add the username to the player data
        player.Data.Username = !string.IsNullOrWhiteSpace(packet.Username) ? packet.Username : $"Player {player.Id}";

        conn.IsPlayerCounted = true;
        Multiplayer.Session.NumPlayers += 1;
        DiscordManager.UpdateRichPresence();

        // if user is known and host is ingame dont put him into lobby but let him join the game
        if (!isNewUser && Multiplayer.Session.IsGameLoaded)
        {
            Multiplayer.Session.Server.Players.TryUpgrade(player, EConnectionStatus.Syncing);

            Multiplayer.Session.World.OnPlayerJoining(player.Data.Username);

            // Make sure that each player that is currently in the game receives that a new player as join so they can create its RemotePlayerCharacter
            var pdata = new PlayerJoining((PlayerData)player.Data.CreateCopyWithoutMechaData(),
                Multiplayer.Session.NumPlayers); // Remove inventory from mecha data

            Server.SendPacket(pdata);

            //Add current tech bonuses to the connecting player based on the Host's mecha
            ((MechaData)player.Data.Mecha).TechBonuses = new PlayerTechBonuses(GameMain.mainPlayer.mecha);

            var gameDesc = GameMain.data.gameDesc;
            byte[] combatSettingsData;
            using (var p = new BinaryUtils.Writer())
            {
                gameDesc.combatSettings.Export(p.BinaryWriter);
                combatSettingsData = p.CloseAndGetBytes();
            }
            player.SendPacket(new HandshakeResponse(in gameDesc, combatSettingsData, false, (PlayerData)player.Data, modsSettings,
                modSettingCount, Config.Options.SyncSoil, Multiplayer.Session.NumPlayers, DiscordManager.GetPartyId()));
        }
        else
        {
            var gameDesc = Multiplayer.Session.IsGameLoaded ? GameMain.data.gameDesc : UIRoot.instance.galaxySelect.gameDesc;
            byte[] combatSettingsData;
            using (var p = new BinaryUtils.Writer())
            {
                gameDesc.combatSettings.Export(p.BinaryWriter);
                combatSettingsData = p.CloseAndGetBytes();
            }
            player.SendPacket(new LobbyResponse(in gameDesc, combatSettingsData, modsSettings, modSettingCount,
                Multiplayer.Session.NumPlayers, DiscordManager.GetPartyId()));

            // Send overriden Planet and Star names
            player.SendPacket(new NameInputPacket(GameMain.galaxy));
        }
    }

    private static bool ModsVersionCheck(in LobbyRequest packet, out DisconnectionReason reason, out string reasonString)
    {
        reason = DisconnectionReason.Normal;
        reasonString = null;
        var clientMods = new Dictionary<string, string>();

        Log.Info("Packet null: " + (packet == null));
        Log.Info("ModsVersion null: " + (packet?.ModsVersion == null));

        using (var reader = new BinaryUtils.Reader(packet.ModsVersion))
        {
            for (var i = 0; i < packet.ModsCount; i++)
            {
                var guid = reader.BinaryReader.ReadString();
                var version = reader.BinaryReader.ReadString();

                if (!Multiplayer.Session.Mods.IsInstalled(guid))
                {
                    reason = DisconnectionReason.ModIsMissingOnServer;
                    reasonString = guid;
                    return false;
                }

                clientMods.Add(guid, version);
            }
        }

        foreach (var pair in Multiplayer.Session.Mods.Entries)
        {
            if (!clientMods.TryGetValue(pair.Key, out var value))
            {
                reason = DisconnectionReason.ModIsMissing;
                reasonString = pair.Key;
                return false;
            }

            var hostVersion = pair.Value.Version;
            if (!ModHandshake.CheckVersion(pair.Value, hostVersion, value, out var detail))
            {
                reason = DisconnectionReason.ModVersionMismatch;
                Log.Warn($"Mod version mismatch for {pair.Key}, client '{value}', host '{hostVersion}'. {detail}");
                reasonString = ModHandshake.VersionMismatch(pair.Key, value, hostVersion, detail);
                return false;
            }
        }

        if (packet.GameVersionSig == GameConfig.gameVersion.sig)
        {
            return true;
        }

        reason = DisconnectionReason.GameVersionMismatch;
        reasonString = $"{packet.GameVersionSig};{GameConfig.gameVersion.sig}";
        return false;
    }
}
