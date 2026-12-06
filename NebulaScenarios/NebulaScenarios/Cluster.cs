using System.Diagnostics;
using NebulaScenarios.Contracts;

namespace NebulaScenarios;

// The game instances of a test run, started on first use and reused across scenarios.
public class Cluster(LauncherConfig config) : IAsyncDisposable
{
    // Fixed order, so each name keeps its agent port across runs.
    private static readonly string[] names = ["host", "clientA", "clientB"];
    private static readonly TimeSpan startTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan quitTimeout = TimeSpan.FromMinutes(1);

    private readonly Dictionary<string, Task<Instance>> instances = [];

    public LauncherConfig Config => config;

    // Gherkin peer name -> instance name: "client A" -> clientA.
    public static string InstanceName(string peer)
    {
        var name = peer.Replace(" ", string.Empty);
        return names.Contains(name) ? name : throw new ArgumentException($"Unknown peer {peer}");
    }

    // Host first
    public Task<Instance[]> Started()
    {
        return Task.WhenAll(names.Where(instances.ContainsKey).Select(name => instances[name]));
    }

    public Task<Instance> Get(string name)
    {
        if (!instances.TryGetValue(name, out var instance))
        {
            instances[name] = instance = Connect(name);
        }
        return instance;
    }

    // A new process for an instance that got stuck, e.g. in a join that never finishes.
    public async Task<Instance> Restart(string name)
    {
        var old = await instances[name];
        instances.Remove(name);
        await old.Send(new Quit());
        await old.DisposeAsync();
        // Until the old agent is gone, so the new connection reaches the new process
        await using var probe = new Instance(name, Port(name));
        var until = DateTime.UtcNow + quitTimeout;
        while (await probe.TryConnect())
        {
            if (DateTime.UtcNow > until)
            {
                throw new TimeoutException($"{name} did not quit within {quitTimeout}");
            }
            await Task.Delay(1000);
        }
        return await Get(name);
    }

    private async Task<Instance> Connect(string name)
    {
        var instance = new Instance(name, Port(name));
        if (!await instance.TryConnect())
        {
            Launch(name, Port(name));
            var until = DateTime.UtcNow + startTimeout;
            while (!await instance.TryConnect())
            {
                if (DateTime.UtcNow > until)
                {
                    throw new TimeoutException($"{name} did not start within {startTimeout}");
                }
                await Task.Delay(2000);
            }
        }
        return instance;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var task in instances.Values.Where(t => t.IsCompletedSuccessfully))
        {
            var instance = task.Result;
            try
            {
                if (!config.KeepRunning)
                {
                    await instance.Send(new Quit());
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"{instance.Name} did not quit: {e.Message}");
            }
            await instance.DisposeAsync();
        }
        if (!config.KeepRunning && config.Stop.Length > 0)
        {
            await Task.Delay(TimeSpan.FromSeconds(10));
            using var stop = Process.Start(Command(config.Stop, ""));
            await stop!.WaitForExitAsync();
        }
    }

    private int Port(string name)
    {
        return config.AgentPort + Array.IndexOf(names, name);
    }

    private void Launch(string name, int agentPort)
    {
        var start = Command(config.Start, name);
        foreach (var arg in new[] { "-scenario-agent", agentPort.ToString(), "-scenario-name", name })
        {
            start.ArgumentList.Add(arg);
        }
        Process.Start(start)!.Dispose();
    }

    private static ProcessStartInfo Command(string[] command, string name)
    {
        var info = new ProcessStartInfo(command[0].Replace("{name}", name)) { UseShellExecute = false };
        foreach (var arg in command.Skip(1))
        {
            info.ArgumentList.Add(arg.Replace("{name}", name));
        }
        return info;
    }
}
