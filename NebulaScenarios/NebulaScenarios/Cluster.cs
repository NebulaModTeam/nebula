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
    // A start may start Steam; two at once can leave it never logged in.
    private readonly SemaphoreSlim starting = new(1, 1);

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
        // One that crashed is started anew, instead of failing every scenario after it.
        if (instances.TryGetValue(name, out var known) && known.IsCompletedSuccessfully && !known.Result.IsOpen &&
            config.Stop.Length > 0)
        {
            instances[name] = Revive(known.Result);
        }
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

    private async Task<Instance> Revive(Instance old)
    {
        await old.DisposeAsync();
        await Stop(old.Name);
        return await Connect(old.Name);
    }

    private async Task<Instance> Connect(string name)
    {
        var instance = new Instance(name, Port(name));
        if (!await instance.TryConnect())
        {
            await Launch(name, Port(name));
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
        starting.Dispose();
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
    private Task Stop(string name)
    {
        return Run(Command(config.Stop, name), $"Stopping {name}", stopTimeout);
    }

    private int Port(string name)
    {
        return config.AgentPort + Array.IndexOf(names, name);
    }

    // One at a time, each until its start command returned, see launcher.example.json.
    private async Task Launch(string name, int agentPort)
    {
        var start = Command(config.Start, name);
        foreach (var arg in new[] { "-scenario-agent", agentPort.ToString(), "-scenario-name", name })
        {
            start.ArgumentList.Add(arg);
        }
        await starting.WaitAsync();
        try
        {
            await Run(start, $"Starting {name}", startTimeout);
        }
        finally
        {
            starting.Release();
        }
    }

    // what: "Starting host", for errors
    private static async Task Run(ProcessStartInfo command, string what, TimeSpan timeout)
    {
        using var process = Process.Start(command)!;
        using var cancel = new CancellationTokenSource(timeout);
        try
        {
            await process.WaitForExitAsync(cancel.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill();
            throw new TimeoutException($"{what} took over {timeout}");
        }
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"{what} failed with exit code {process.ExitCode}");
        }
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
