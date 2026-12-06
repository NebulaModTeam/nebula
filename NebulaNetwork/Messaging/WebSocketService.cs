using System;
using System.Collections.Concurrent;
using NebulaAPI.Networking;
using NebulaModel.Logger;
using NebulaModel.Networking;
using NebulaModel.Networking.Serialization;
using NebulaModel.Utils;
using NebulaWorld;
using WebSocketSharp;
using WebSocketSharp.Server;

namespace NebulaNetwork.Messaging;

public class WebSocketService : WebSocketBehavior
{
    public static Server Server;
    public static NebulaNetPacketProcessor PacketProcessor;
    // websocket-sharp runs each connection on a thread pool thread, so clients joining together open at once.
    private static readonly ConcurrentDictionary<int, NebulaConnection> connections = new();

    public WebSocketService() { }

    public WebSocketService(Server server, NebulaNetPacketProcessor packetProcessor)
    {
        Server = server;
        PacketProcessor = packetProcessor;
        connections.Clear();
    }

    protected override void OnOpen()
    {
        if (Multiplayer.Session.IsGameLoaded == false && Multiplayer.Session.IsInLobby == false)
        {
            // Reject any connection that occurs while the host's game is loading.
            Context.WebSocket.Close((ushort)DisconnectionReason.HostStillLoading,
                "Host still loading, please try again later.".Translate());
            return;
        }

        Log.Info($"Client connected ID: {ID}");
        var conn = new NebulaConnection(Context.WebSocket, Context.UserEndPoint, PacketProcessor);
        Server.OnSocketConnection(conn);

        if (!connections.TryAdd(Context.UserEndPoint.GetHashCode(), conn))
        {
            throw new InvalidOperationException($"Connection {conn.Id} already exists!");
        }
    }

    protected override void OnMessage(MessageEventArgs e)
    {
        // Find created NebulaConnection
        if (connections.TryGetValue(Context.UserEndPoint.GetHashCode(), out var conn))
        {
            PacketProcessor.EnqueuePacketForProcessing(e.RawData, conn);
        }
        else
        {
            Log.Warn($"Unregister socket {Context.UserEndPoint.GetHashCode()}");
        }
    }

    protected override void OnClose(CloseEventArgs e)
    {
        if (!connections.TryRemove(Context.UserEndPoint.GetHashCode(), out var connection))
        {
            return;
        }

        // If the reason of a client disconnect is because we are still loading the game,
        // we don't need to inform the other clients since the disconnected client never
        // joined the game in the first place.
        if (e.Code == (short)DisconnectionReason.HostStillLoading)
        {
            return;
        }

        Log.Info($"Client disconnected: {ID}, reason: {e.Reason}");
        UnityDispatchQueue.RunOnMainThread(() =>
        {
            // This is to make sure that we don't try to deal with player disconnection
            // if it is because we have stopped the server and are not in a multiplayer game anymore.
            if (Multiplayer.IsActive)
            {
                Server.OnSocketDisconnection(connection);
            }
        });
    }

    protected override void OnError(ErrorEventArgs e)
    {
        if (!connections.TryRemove(Context.UserEndPoint.GetHashCode(), out var connection))
        {
            return;
        }

        Log.Info($"Client disconnected because of an error: {ID}, reason: {e.Exception}");
        UnityDispatchQueue.RunOnMainThread(() =>
        {
            // This is to make sure that we don't try to deal with player disconnection
            // if it is because we have stopped the server and are not in a multiplayer game anymore.
            if (Multiplayer.IsActive)
            {
                Server.OnSocketDisconnection(connection);
            }
        });
    }
}
