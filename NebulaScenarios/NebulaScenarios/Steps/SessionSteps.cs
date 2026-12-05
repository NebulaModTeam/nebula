using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

[Binding]
public class SessionSteps(Cluster cluster, Game game)
{
    private static readonly TimeSpan loadTimeout = TimeSpan.FromMinutes(3);
    private const int Seed = 1;
    private const int StarCount = 20;

    // e.g. "host, client A and client B"; the host first.
    [Given("^a new game with (.+)$")]
    public async Task GivenANewGameWith(string[] peers)
    {
        var instances = await Task.WhenAll(peers.Select(cluster.Get));
        game.Peers = instances;
        foreach (var instance in instances)
        {
            // Left over from starting or the previous scenario
            foreach (var error in await instance.Send(new TakeErrors()))
            {
                Console.WriteLine($"{instance.Name} before this scenario: {error}");
            }
        }
        // Clients first, so none sees the host go away.
        foreach (var instance in instances.Reverse())
        {
            await ToMainMenu(instance);
        }

        var host = instances[0];
        await host.Send(new HostNewGame { Seed = Seed, StarCount = StarCount, Port = cluster.Config.HostPort });
        await host.WaitFor(s => s is { Phase: Phase.Lobby, Role: Role.Host }, loadTimeout, "host lobby");
        await host.Send(new StartGame());
        await host.WaitFor(s => s is { Phase: Phase.InGame, Role: Role.Host }, loadTimeout, "hosted game");
        foreach (var client in instances.Skip(1))
        {
            await Join(host, client);
        }
    }

    [StepArgumentTransformation("(.+)")]
    public static string[] Peers(string peers)
    {
        var names = peers.Replace(" and ", ", ").Split(", ").Select(Cluster.InstanceName).ToArray();
        return names[0] == "host" ? names : throw new ArgumentException($"The host comes first: {peers}");
    }

    // Only a player new to this game passes the lobby, to pick a birth planet. Joined once the host counts it
    // as connected: until then the host sends it nothing.
    private async Task Join(Instance host, Instance client)
    {
        var connected = (await host.Send(new GetStatus())).Connected;
        await client.Send(new JoinGame { Address = $"127.0.0.1:{cluster.Config.HostPort}" });
        var status = await client.WaitFor(s => s is { Phase: Phase.Lobby or Phase.InGame, Role: Role.Client }, loadTimeout,
            "lobby or game");
        if (status.Phase == Phase.Lobby)
        {
            await client.Send(new StartGame());
            await client.WaitFor(s => s is { Phase: Phase.InGame, Role: Role.Client }, loadTimeout, "joined game");
        }
        await host.WaitFor(s => s.Joining == 0 && s.Connected == connected + 1, loadTimeout, $"{client.Name} connected");
    }

    private static async Task ToMainMenu(Instance instance)
    {
        var status = await instance.WaitFor(s => s.Phase is Phase.Menu or Phase.Lobby or Phase.InGame, loadTimeout,
            "main menu, lobby or game");
        if (status.Phase != Phase.Menu)
        {
            await instance.Send(new LeaveGame());
            await instance.WaitFor(s => s.Phase == Phase.Menu, loadTimeout, "main menu");
        }
    }
}
