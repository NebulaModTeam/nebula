#region

using NebulaModel.Packets.Chat;
using NebulaModel.Utils;

#endregion

namespace NebulaWorld.Chat.Commands;

public class ServerCommandHandler : IChatCommandHandler
{
    public void Execute(ChatService chatService, string[] parameters)
    {
        if (parameters.Length < 1)
        {
            throw new ChatCommandUsageException("Not enough arguments!".Translate());
        }
        switch (parameters[0])
        {
            case "login":
                {
                    var password = parameters.Length > 1 ? parameters[1] : "";
                    var playerData = Multiplayer.Session.LocalPlayer.Data;
                    var salt = playerData.Username + playerData.PlayerId;
                    var hash = CryptoUtils.Hash(password + salt);
                    Multiplayer.Session.Network.SendPacket(new RemoteServerCommandPacket(RemoteServerCommand.Login, hash));
                    break;
                }
            case "list":
                {
                    var saveNum = parameters.Length > 1 ? parameters[1] : "";
                    Multiplayer.Session.Network.SendPacket(new RemoteServerCommandPacket(RemoteServerCommand.ServerList,
                        saveNum));
                    break;
                }
            case "save":
                {
                    var saveName = parameters.Length > 1 ? parameters[1] : "";
                    Multiplayer.Session.Network.SendPacket(new RemoteServerCommandPacket(RemoteServerCommand.ServerSave,
                        saveName));
                    break;
                }
            case "load" when parameters.Length < 2:
                throw new ChatCommandUsageException("Need to specify a save!".Translate());
            case "load":
                {
                    var saveName = parameters.Length > 1 ? parameters[1] : "";
                    Multiplayer.Session.Network.SendPacket(new RemoteServerCommandPacket(RemoteServerCommand.ServerLoad,
                        saveName));
                    break;
                }
            case "info":
                {
                    var parameter = parameters.Length > 1 ? parameters[1] : "";
                    Multiplayer.Session.Network.SendPacket(new RemoteServerCommandPacket(RemoteServerCommand.ServerInfo,
                        parameter));
                    break;
                }
            default:
                throw new ChatCommandUsageException(
                    string.Format("Unknown command! Available commands: {0}".Translate(), "login, list, save, load, info"));
        }
    }

    public string GetDescription()
    {
        return "Tell remote server to save/load".Translate();
    }

    public string[] GetUsage()
    {
        return ["login " + "<password>".Translate(), "list " + "[save count]".Translate(),
            "save " + "[save name]".Translate(), "load " + "<save name>".Translate(), "info"];
    }
}
