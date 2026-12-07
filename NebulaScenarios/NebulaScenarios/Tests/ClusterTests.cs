using System.Net;
using System.Net.WebSockets;
using System.Text;
using NebulaScenarios.Contracts;

namespace NebulaScenarios.Tests;

// The stop contract of launcher.json, with fake agents; they and the stop command log what reaches them.
[TestClass]
[OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
public class ClusterTests
{
    private const int agentPort = 18601;
    private string log = null!;

    [TestInitialize]
    public void Init()
    {
        log = Path.GetTempFileName();
    }

    [TestCleanup]
    public void Cleanup()
    {
        File.Delete(log);
    }

    [TestMethod]
    public async Task Restart_QuitsStopsAndReconnects()
    {
        await using var agent = new FakeAgent(agentPort, log);
        var cluster = new Cluster(Config(log));
        await cluster.Get("host");

        var restarted = await cluster.Restart("host");

        CollectionAssert.AreEqual(new[] { "quit", "stop host" }, File.ReadAllLines(log));
        Assert.AreSame(restarted, await cluster.Get("host"));
    }

    [TestMethod]
    public async Task Dispose_StopsEachStartedInstance()
    {
        await using var host = new FakeAgent(agentPort, log);
        await using var client = new FakeAgent(agentPort + 1, log);
        var cluster = new Cluster(Config(log));
        await cluster.Get("host");
        await cluster.Get("clientA");

        await cluster.DisposeAsync();

        var lines = File.ReadAllLines(log);
        CollectionAssert.AreEqual(new[] { "quit", "quit" }, lines[..2]);
        CollectionAssert.AreEquivalent(new[] { "stop host", "stop clientA" }, lines[2..]);
    }

    [TestMethod]
    public async Task Restart_FailedStopThrows()
    {
        await using var agent = new FakeAgent(agentPort, log);
        var cluster = new Cluster(new LauncherConfig { Stop = ["sh", "-c", "exit 3"], AgentPort = agentPort });
        await cluster.Get("host");

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => cluster.Restart("host"));
    }

    [TestMethod]
    public async Task Get_StartsOneAtATimeAndFailsAtOnce()
    {
        // No agents; each start logs around a pause and fails.
        var script = $"echo begin $0 >> '{log}'; sleep 1; echo end $0 >> '{log}'; exit 3";
        var cluster = new Cluster(new LauncherConfig { Start = ["sh", "-c", script, "{name}"], AgentPort = agentPort });

        var host = cluster.Get("host");
        var client = cluster.Get("clientA");
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => host);
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => client);

        var lines = File.ReadAllLines(log).Select(line => line.Split(' ')).ToArray();
        CollectionAssert.AreEqual(new[] { "begin", "end", "begin", "end" }, lines.Select(words => words[0]).ToArray());
        Assert.AreEqual(lines[0][1], lines[1][1]);
    }

    [TestMethod]
    public async Task Restart_NeedsStopCommand()
    {
        var cluster = new Cluster(new LauncherConfig { AgentPort = agentPort });

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => cluster.Restart("host"));
    }

    // {name} becomes $0 of the script
    private static LauncherConfig Config(string log)
    {
        return new LauncherConfig { Stop = ["sh", "-c", $"echo stop $0 >> '{log}'", "{name}"], AgentPort = agentPort };
    }

    // Answers every command with Done, on as many connections as the runner opens.
    private sealed class FakeAgent : IAsyncDisposable
    {
        private readonly HttpListener listener = new();
        private readonly string log;
        private readonly Task serving;

        public FakeAgent(int port, string log)
        {
            this.log = log;
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            listener.Start();
            serving = Serve();
        }

        public async ValueTask DisposeAsync()
        {
            listener.Stop();
            await serving;
        }

        private async Task Serve()
        {
            while (true)
            {
                HttpListenerContext context;
                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (Exception e) when (e is HttpListenerException or ObjectDisposedException)
                {
                    return;
                }
                _ = Answer((await context.AcceptWebSocketAsync(null)).WebSocket);
            }
        }

        private async Task Answer(WebSocket socket)
        {
            var buffer = new byte[8192];
            while (true)
            {
                var received = await socket.ReceiveAsync(buffer, CancellationToken.None);
                if (received.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
                    return;
                }
                var (id, command) = Wire.ReadRequest(Encoding.UTF8.GetString(buffer, 0, received.Count));
                if (command is Quit)
                {
                    File.AppendAllText(log, "quit\n");
                }
                var reply = Encoding.UTF8.GetBytes(Wire.WriteReply(id, new Done()));
                await socket.SendAsync(reply, WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
    }
}
