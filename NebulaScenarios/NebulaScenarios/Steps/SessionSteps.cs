using System.Numerics;
using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

[Binding]
public class SessionSteps(Cluster cluster, Game game)
{
    private static readonly TimeSpan loadTimeout = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan settleTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan startAgainDelay = TimeSpan.FromSeconds(2);
    private const int Seed = 1;
    private const int StarCount = 20;

    // Status of each client when it left, by Gherkin name
    private readonly Dictionary<string, Status> departures = [];

    // e.g. "host, client A and client B"; the host first.
    [Given("^a new game with (.+)$")]
    public async Task GivenANewGameWith(string[] peers)
    {
        // Starts those not running yet
        await Task.WhenAll(peers.Select(cluster.Get));
        // Clients first, so none sees the host go away; also those this scenario leaves out.
        foreach (var instance in (await cluster.Started()).Reverse())
        {
            await ToMainMenu(instance);
        }
        var instances = await Task.WhenAll(peers.Select(cluster.Get));
        game.Peers = instances;
        foreach (var instance in instances)
        {
            // Left over from starting, leaving or the previous scenario
            foreach (var error in await instance.Send(new TakeErrors()))
            {
                Console.WriteLine($"{instance.Name} before this scenario: {error}");
            }
        }

        var host = instances[0];
        await host.Send(new HostNewGame { Seed = Seed, StarCount = StarCount, Port = cluster.Config.HostPort });
        await host.WaitFor(s => s is { Phase: Phase.Lobby, Role: Role.Host }, loadTimeout, "host lobby");
        await host.Send(new StartGame());
        await host.WaitFor(s => s is { Phase: Phase.InGame, Role: Role.Host }, loadTimeout, "hosted game");
        foreach (var client in instances.Skip(1))
        {
            await Join(host, client, false);
        }
    }

    [Given("^(host|client [A-Z]) stands (\\d+) m (east|north|west|south)$")]
    public async Task GivenPeerStands(string peer, int meters, string direction)
    {
        var instance = game.Peer(peer);
        var from = await Settle(instance);
        var (east, north) = Compass.Offset(meters, direction);
        await instance.Send(new MovePlayer { East = east, North = north });
        var to = await Settle(instance);
        // Along the ground: a new player starts in the air.
        var moved = MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(from), Vector3.Normalize(to)), -1f, 1f)) * to.Length();
        Assert.AreEqual(meters, moved, 1f, $"distance {peer} moved");
    }

    [When("^(client [A-Z]) leaves$")]
    public async Task WhenClientLeaves(string name)
    {
        var client = game.Peer(name);
        departures[name] = await client.Send(new GetStatus());
        var connected = (await game.Host.Send(new GetStatus())).Connected;
        await client.Send(new LeaveGame());
        await client.WaitFor(s => s.Phase == Phase.Menu, loadTimeout, "main menu");
        await game.Host.WaitFor(s => s.Connected == connected - 1, loadTimeout, $"{name} gone");
    }

    [When("^(client [A-Z]) rejoins$")]
    public async Task WhenClientRejoins(string name)
    {
        await Join(game.Host, game.Peer(name), true);
    }

    // Both connect before either is in the game.
    [When("^(client [A-Z]) and (client [A-Z]) join at the same time$")]
    public async Task WhenClientsJoinAtOnce(string first, string second)
    {
        var names = new[] { first, second }.Select(Cluster.InstanceName).ToArray();
        foreach (var name in names)
        {
            await ToMainMenu(await cluster.Get(name));
        }
        var clients = await Task.WhenAll(names.Select(cluster.Get));
        var connected = (await game.Host.Send(new GetStatus())).Connected;
        game.Peers = [.. game.Peers, .. clients];
        await Task.WhenAll(clients.Select(client => Enter(client, false)));
        await game.Host.WaitFor(s => s.Joining == 0 && s.Connected == connected + clients.Length, loadTimeout,
            $"{first} and {second} connected");
    }

    [Then("^(client [A-Z]) is back where it left$")]
    public async Task ThenClientIsBackWhereItLeft(string name)
    {
        var client = game.Peer(name);
        var back = await Settle(client);
        var left = departures[name];
        Assert.AreEqual(left.LocalPlanetId, (await client.Send(new GetStatus())).LocalPlanetId, $"planet of {name}");
        Assert.AreEqual(0f, Vector3.Distance(Position(left), back), 1f, $"distance of {name} from where it left");
    }

    [StepArgumentTransformation("(.+)")]
    public static string[] Peers(string peers)
    {
        var names = peers.Replace(" and ", ", ").Split(", ").Select(Cluster.InstanceName).ToArray();
        return names[0] == "host" ? names : throw new ArgumentException($"The host comes first: {peers}");
    }

    // Joined once the host counts it as connected: until then the host sends it nothing.
    private async Task Join(Instance host, Instance client, bool known)
    {
        var connected = (await host.Send(new GetStatus())).Connected;
        await Enter(client, known);
        await host.WaitFor(s => s.Joining == 0 && s.Connected == connected + 1, loadTimeout, $"{client.Name} connected");
    }

    // Only a player new to this game passes the lobby, to pick a birth planet.
    private async Task Enter(Instance client, bool known)
    {
        await client.Send(new JoinGame { Address = $"127.0.0.1:{cluster.Config.HostPort}" });
        var status = await client.WaitFor(s => s is { Phase: Phase.Lobby or Phase.InGame, Role: Role.Client }, loadTimeout,
            "lobby or game");
        Assert.AreEqual(known ? Phase.InGame : Phase.Lobby, status.Phase,
            $"{client.Name} is {(known ? "known" : "new")} to this game");
        if (!known)
        {
            // While another player joins, the host refuses the start and the player is back in the lobby to try again.
            var until = DateTime.UtcNow + loadTimeout;
            do
            {
                await client.Send(new StartGame());
                status = await client.WaitFor(s => s is { Phase: Phase.InGame or Phase.Lobby, Role: Role.Client },
                    loadTimeout, "joined game");
                if (status.Phase == Phase.Lobby)
                {
                    await Task.Delay(startAgainDelay);
                }
            } while (status.Phase == Phase.Lobby && DateTime.UtcNow < until);
            Assert.AreEqual(Phase.InGame, status.Phase, $"{client.Name}: the host still refuses the start after {loadTimeout}");
        }
    }

    // Until the player stops moving, e.g. after a fall.
    private static async Task<Vector3> Settle(Instance instance)
    {
        var until = DateTime.UtcNow + settleTimeout;
        var last = Position(await instance.Send(new GetStatus()));
        while (true)
        {
            await Task.Delay(500);
            var now = Position(await instance.Send(new GetStatus()));
            if (Vector3.Distance(last, now) < 0.01f)
            {
                return now;
            }
            if (DateTime.UtcNow > until)
            {
                throw new TimeoutException($"{instance.Name} still moves after {settleTimeout}");
            }
            last = now;
        }
    }

    private static Vector3 Position(Status status)
    {
        return new Vector3(status.Position[0], status.Position[1], status.Position[2]);
    }

    // A process that never gets there, e.g. stuck in a join, is started anew.
    private async Task ToMainMenu(Instance instance)
    {
        Status status;
        try
        {
            status = await instance.WaitFor(s => s.Phase is Phase.Menu or Phase.Lobby or Phase.InGame, loadTimeout,
                "main menu, lobby or game");
        }
        catch (TimeoutException e)
        {
            Console.WriteLine($"{e.Message}; restarting it");
            instance = await cluster.Restart(instance.Name);
            status = await instance.WaitFor(s => s.Phase == Phase.Menu, loadTimeout, "main menu");
        }
        if (status.Phase != Phase.Menu)
        {
            await instance.Send(new LeaveGame());
            await instance.WaitFor(s => s.Phase == Phase.Menu, loadTimeout, "main menu");
        }
    }
}
