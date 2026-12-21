using System.Numerics;
using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

[Binding]
public class SessionSteps(Cluster cluster, Game game)
{
    private static readonly TimeSpan loadTimeout = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan startAgainDelay = TimeSpan.FromSeconds(2);
    // Nebula's refusal of a connection while the host lets another player in
    private const string BusyTitle = "Server Busy";
    private const int Seed = 1;
    private const int StarCount = 20;

    // Status of each client when it left, by Gherkin name
    private readonly Dictionary<string, Status> departures = [];

    // e.g. "host, client A and client B"; the host first.
    [Given("^a new game with (.+)$")]
    public async Task GivenANewGameWith(string[] peers)
    {
        await NewGame(peers, false, StarCount);
    }

    // The star count and every setting the menu opens with, e.g. a mod's own; only the seed is fixed.
    [Given("^a new default game with (.+)$")]
    public async Task GivenANewDefaultGameWith(string[] peers)
    {
        await NewGame(peers, false, null);
    }

    // With the sandbox tools on, as the lobby's sandbox toggle does.
    [Given("^a new sandbox game with (.+)$")]
    public async Task GivenANewSandboxGameWith(string[] peers)
    {
        await NewGame(peers, true, StarCount);
    }

    private async Task NewGame(string[] peers, bool sandbox, int? starCount)
    {
        var instances = await Prepare(peers);
        var host = instances[0];
        await host.Send(new HostNewGame { Seed = Seed, StarCount = starCount, Port = cluster.Config.HostPort, Sandbox = sandbox });
        await host.WaitFor(s => s is { Phase: Phase.Lobby, Role: Role.Host }, loadTimeout, "host lobby");
        await host.Send(new StartGame());
        await host.WaitFor(s => s is { Phase: Phase.InGame, Role: Role.Host }, loadTimeout, "hosted game");
        foreach (var client in instances.Skip(1))
        {
            await Join(host, client, false);
        }
    }

    // Every instance in the main menu with its errors and chat of earlier scenarios taken; the peers are this scenario's.
    // Public: the steps of other test projects start their games with it.
    public async Task<Instance[]> Prepare(string[] peers)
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
            // Chat of the previous scenario
            await instance.Send(new TakeChat());
        }

        return instances;
    }

    // Given, not When: the inventory hook of a When step needs a multiplayer session.
    [Given("^the host saves the game as \"(.+)\"$")]
    public async Task GivenHostSaves(string name)
    {
        Assert.IsTrue(await game.Host.Send(new SaveGame { Name = name }), "the save succeeded");
    }

    [Given("^the host hosts the saved game \"(.+)\"$")]
    public async Task GivenHostHostsSave(string name)
    {
        var host = game.Host;
        await host.Send(new LeaveGame());
        await host.WaitFor(s => s.Phase == Phase.Menu, loadTimeout, "main menu");
        await host.Send(new HostSavedGame { Name = name, Port = cluster.Config.HostPort });
        await host.WaitFor(s => s is { Phase: Phase.InGame, Role: Role.Host }, loadTimeout, "hosted save");
        await host.Settle();
    }

    [Given("^the peers wait (\\d+) seconds$")]
    [When("^the peers wait (\\d+) seconds$")]
    public async Task WhenPeersWait(int seconds)
    {
        await Task.Delay(TimeSpan.FromSeconds(seconds));
    }

    [Given("^(host|client [A-Z]) stands (\\d+) m (east|north|west|south)$")]
    public async Task GivenPeerStands(string peer, int meters, string direction)
    {
        var instance = game.Peer(peer);
        var from = await instance.Settle();
        var (east, north) = Compass.Offset(meters, direction);
        await instance.Send(new MovePlayer { East = east, North = north });
        var to = await instance.Settle();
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

    // A player new to this game, after the host started it.
    [When("^(client [A-Z]) joins$")]
    public async Task WhenClientJoins(string name)
    {
        var client = await cluster.Get(Cluster.InstanceName(name));
        await ToMainMenu(client);
        game.Peers = [.. game.Peers, client];
        await Join(game.Host, client, false);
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

    // The second connects once the first has left the lobby for the game: the host refuses it until the first is in.
    [When("^(client [A-Z]) joins while the host lets (client [A-Z]) in$")]
    public async Task WhenClientJoinsWhileAnother(string second, string first)
    {
        var names = new[] { first, second }.Select(Cluster.InstanceName).ToArray();
        foreach (var name in names)
        {
            await ToMainMenu(await cluster.Get(name));
        }
        var clients = await Task.WhenAll(names.Select(cluster.Get));
        var connected = (await game.Host.Send(new GetStatus())).Connected;
        game.Peers = [.. game.Peers, .. clients];
        Assert.AreEqual(Phase.Lobby, (await Connect(clients[0])).Phase, $"{first} is new to this game");
        await clients[0].Send(new StartGame());
        await clients[0].WaitFor(s => s.Phase is Phase.Loading or Phase.InGame, loadTimeout, "loading the host's game");
        await Enter(clients[1], false);
        await clients[0].WaitFor(s => s.Phase == Phase.InGame, loadTimeout, "the host's game");
        await game.Host.WaitFor(s => s.Joining == 0 && s.Connected == connected + clients.Length, loadTimeout,
            $"{first} and {second} connected");
    }

    [Then("^(client [A-Z]) is back where it left$")]
    public async Task ThenClientIsBackWhereItLeft(string name)
    {
        var client = game.Peer(name);
        var back = await client.Settle();
        var left = departures[name];
        Assert.AreEqual(left.LocalPlanetId, (await client.Send(new GetStatus())).LocalPlanetId, $"planet of {name}");
        Assert.AreEqual(0f, Vector3.Distance(Movement.Position(left), back), 1f, $"distance of {name} from where it left");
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
        var status = await Connect(client);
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

    // While another player joins, the host refuses the connection: the player confirms and joins again, until it gets in.
    private async Task<Status> Connect(Instance client)
    {
        var until = DateTime.UtcNow + loadTimeout;
        while (true)
        {
            await client.Send(new JoinGame { Address = $"127.0.0.1:{cluster.Config.HostPort}" });
            // Other boxes while loading, e.g. Nebula's "Loading", are no refusal.
            var status = await client.WaitFor(
                s => s is { Phase: Phase.Lobby or Phase.InGame, Role: Role.Client } || s is { Phase: Phase.Loading, Popup: BusyTitle },
                loadTimeout, "lobby, game or a refusal");
            if (status.Phase != Phase.Loading)
            {
                return status;
            }
            Assert.IsLessThan(until, DateTime.UtcNow, $"{client.Name}: the host is still busy after {loadTimeout}");
            Console.WriteLine($"{client.Name}: {BusyTitle}, joining again");
            // Confirming leads back to Nebula's join menu, which hides the main menu.
            await client.Send(new ClosePopup());
            await client.WaitFor(s => s is { Role: Role.None, Popup: null }, loadTimeout, "join menu");
            await Task.Delay(startAgainDelay);
        }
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
