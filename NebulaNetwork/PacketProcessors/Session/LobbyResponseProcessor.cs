#region

using System;
using NebulaAPI.Packets;
using NebulaModel.Networking;
using NebulaModel.Packets;
using NebulaModel.Packets.Session;
using NebulaWorld;
using NebulaWorld.SocialIntegration;

#endregion

namespace NebulaNetwork.PacketProcessors.Session;

[RegisterPacketProcessor]
internal class LobbyResponseProcessor : PacketProcessor<LobbyResponse>
{
    protected override void ProcessPacket(LobbyResponse packet, NebulaConnection conn)
    {
        using (var p = new BinaryUtils.Reader(packet.ModsSettings))
        {
            Multiplayer.Session.Mods.ImportSettings(p.BinaryReader, packet.ModsSettingsCount);
        }
        ((LocalPlayer)Multiplayer.Session.LocalPlayer).IsHost = false;
        Multiplayer.Session.NumPlayers = packet.NumPlayers;
        Multiplayer.Session.IsInLobby = true;
        DiscordManager.UpdateRichPresence(partyId: packet.DiscordPartyId);

        UIRoot.instance.galaxySelect._Open();
        UIRoot.instance.uiMainMenu._Close();

        var gameDesc = new GameDesc();
        gameDesc.SetForNewGame(packet.GalaxyAlgo, packet.GalaxySeed, packet.StarCount, 1, packet.ResourceMultiplier);
        gameDesc.isPeaceMode = packet.IsPeaceMode;
        gameDesc.isSandboxMode = packet.IsSandboxMode;
        gameDesc.isEnvDamageMode = packet.IsEnvDamageMode;
        gameDesc.savedThemeIds = new int[packet.SavedThemeIds.Length];
        Array.Copy(packet.SavedThemeIds, gameDesc.savedThemeIds, packet.SavedThemeIds.Length);
        using (var p = new BinaryUtils.Reader(packet.CombatSettingsData))
        {
            gameDesc.combatSettings.Import(p.BinaryReader);
        }

        UIRoot.instance.galaxySelect.gameDesc = gameDesc;
        UIRoot.instance.galaxySelect.SetStarmapGalaxy();
        UIRoot.instance.galaxySelect.sandboxToggle.isOn = gameDesc.isSandboxMode;
    }
}
