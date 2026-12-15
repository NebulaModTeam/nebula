#region

using NebulaModel.Networking;

#endregion

namespace NebulaModel.Packets.Session;

public class LobbyRequest
{
    public LobbyRequest() { }

    public LobbyRequest(byte[] clientCert, string username) : this(clientCert, username, MultiplayerMods.Capture()) { }

    internal LobbyRequest(byte[] clientCert, string username, MultiplayerMods mods)
    {
        Username = username;

        using (var writer = new BinaryUtils.Writer())
        {
            mods.WriteVersions(writer.BinaryWriter);
            ModsVersion = writer.CloseAndGetBytes();
            ModsCount = mods.Entries.Count;
        }

        GameVersionSig = GameConfig.gameVersion.sig;
        ClientCert = clientCert;
    }

    public string Username { get; set; }
    public byte[] ModsVersion { get; set; }
    public int ModsCount { get; set; }
    public int GameVersionSig { get; set; }
    public byte[] ClientCert { get; set; }
}
