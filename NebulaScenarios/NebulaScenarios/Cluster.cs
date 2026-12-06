using System.Diagnostics;
using NebulaScenarios.Contracts;

namespace NebulaScenarios;

// The game instances of a test run, started on first use and reused across scenarios.
public class Cluster(LauncherConfig config) : IAsyncDisposable
{
    // Fixed order, so each name keeps its agent port across runs.
    private static readonly string[] names = ["host", "clientA", "clientB"];
    private static readonly TimeSpan startTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan stopTimeout = TimeSpan.FromMinutes(2);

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
        if (config.Stop.Length == 0)
        {
            throw new InvalidOperationException($"Restarting {name} needs a stop command in launcher.json");
        }
        var old = await instances[name];
        instances.Remove(name);
        await Quit(old);
        await Stop(name);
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
            if (config.KeepRunning)
            {
                await task.Result.DisposeAsync();
            }
            else
            {
                await Quit(task.Result);
            }
        }
        if (!config.KeepRunning && config.Stop.Length > 0)
        {
            // Also those that never answered, e.g. one that did not start in time
            await Task.WhenAll(instances.Keys.Select(async name =>
            {
                try
                {
                    await Stop(name);
                }
                catch (Exception e)
                {
                    Console.WriteLine(e.Message);
                }
            }));
        }
    }

    // A stuck instance may not answer; the stop command ends it anyway.
    private static async Task Quit(Instance instance)
    {
        try
        {
            await instance.Send(new Quit());
        }
        catch (Exception e)
        {
            Console.WriteLine($"{instance.Name} did not quit: {e.Message}");
        }
        await instance.DisposeAsync();
    }

    // Returns once the instance's process is gone, see launcher.example.json.
    private async Task Stop(string name)
    {
        using var stop = Process.Start(Command(config.Stop, name))!;
        using var timeout = new CancellationTokenSource(stopTimeout);
        try
        {
            await stop.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            stop.Kill(true);
            throw new TimeoutException($"Stopping {name} took over {stopTimeout}");
        }
        if (stop.ExitCode != 0)
        {
            throw new InvalidOperationException($"Stopping {name} failed with exit code {stop.ExitCode}");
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
