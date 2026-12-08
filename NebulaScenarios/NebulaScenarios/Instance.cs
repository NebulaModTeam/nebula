using System.Net.WebSockets;
using System.Text;
using NebulaScenarios.Contracts;

namespace NebulaScenarios;

// One game instance, controlled through its agent.
public class Instance(string name, int agentPort) : IAsyncDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private ClientWebSocket? socket;
    private int nextId;

    public string Name => name;

    public async Task<bool> TryConnect()
    {
        var candidate = new ClientWebSocket();
        // .NET keeps alive with unsolicited pongs, on which websocket-sharp closes the connection (processPongFrame).
        candidate.Options.KeepAliveInterval = TimeSpan.Zero;
        try
        {
            await candidate.ConnectAsync(new Uri($"ws://127.0.0.1:{agentPort}/"), CancellationToken.None);
        }
        catch (WebSocketException)
        {
            candidate.Dispose();
            return false;
        }
        socket?.Dispose();
        socket = candidate;
        return true;
    }

    public async Task<T> Send<T>(Command<T> command)
    {
        if (socket == null)
        {
            throw new InvalidOperationException($"{name} is not connected");
        }
        await gate.WaitAsync();
        try
        {
            var id = ++nextId;
            var request = Encoding.UTF8.GetBytes(Wire.WriteRequest(id, command));
            await socket.SendAsync(request, WebSocketMessageType.Text, true, CancellationToken.None);
            while (true)
            {
                var (replyId, result) = Wire.ReadReply(await Receive(socket));
                if (replyId == id)
                {
                    return (T)result(typeof(T));
                }
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<Status> WaitFor(Func<Status, bool> condition, TimeSpan timeout, string what)
    {
        var until = DateTime.UtcNow + timeout;
        while (true)
        {
            var status = await Send(new GetStatus());
            if (condition(status))
            {
                return status;
            }
            if (DateTime.UtcNow > until)
            {
                throw new TimeoutException($"{name}: {what} not reached within {timeout}, still {status.Phase} as {status.Role}");
            }
            await Task.Delay(500);
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (socket is { State: WebSocketState.Open })
            {
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
            }
        }
        catch (WebSocketException)
        {
            // Already quit
        }
        socket?.Dispose();
        gate.Dispose();
    }

    private static async Task<string> Receive(ClientWebSocket socket)
    {
        var buffer = new byte[8192];
        using var message = new MemoryStream();
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(buffer, CancellationToken.None);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                throw new WebSocketException("Agent closed the connection");
            }
            message.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);
        return Encoding.UTF8.GetString(message.ToArray());
    }
}
