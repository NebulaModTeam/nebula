using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

// Where players are and how they get there; what the others see of them.
[Binding]
public class PlayerSteps(Game game)
{
    private static readonly TimeSpan travelTimeout = TimeSpan.FromMinutes(6);
    private static readonly TimeSpan flightTimeout = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan warpTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan respawnTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan seeTimeout = TimeSpan.FromSeconds(15);

    // Star each peer started warping from
    private readonly Dictionary<string, int> warpStars = [];

    private const string Places = "(?:the home planet|another planet|another star|its orbit|deep space)";

    [StepArgumentTransformation("(the home planet|another planet|another star|its orbit|deep space)")]
    public static Place ToPlace(string text)
    {
        return text switch
        {
            "the home planet" => Place.HomePlanet,
            "another planet" => Place.OtherPlanet,
            "another star" => Place.OtherStar,
            "its orbit" => Place.Orbit,
            "deep space" => Place.DeepSpace,
            _ => throw new ArgumentException($"Unknown place {text}")
        };
    }

    // Setup: the game's fast travel, for a peer whose position is only the starting state.
    [Given($"^(host|client [A-Z]) is at ({Places})$")]
    public async Task GivenPeerIsAt(string peer, Place place)
    {
        var instance = game.Peer(peer);
        var planet = await instance.Send(new TravelTo { Place = place });
        await Arrive(instance, place, planet, travelTimeout);
    }

    // The travel a scenario tests: flown like a player, so the game enters each star and planet on the way.
    [Given($"^(host|client [A-Z]) has flown to ({Places})$")]
    [When($"^(host|client [A-Z]) flies to ({Places})$")]
    public async Task WhenPeerFliesTo(string peer, Place place)
    {
        var instance = game.Peer(peer);
        var planet = await instance.Send(new FlyTo { Place = place });
        await Arrive(instance, place, planet, flightTimeout);
    }

    private static async Task Arrive(Instance instance, Place place, int planet, TimeSpan timeout)
    {
        try
        {
            await instance.WaitFor(s => s.Phase == Phase.InGame && !s.Travelling && s.Flight == null && Arrived(s, place, planet),
                timeout, $"arrival at {place}");
        }
        catch (TimeoutException e)
        {
            var s = await instance.Send(new GetStatus());
            throw new TimeoutException($"{e.Message}; flight {s.Flight ?? "none"}, {s.Movement}, star {s.LocalStarId}, planet {s.LocalPlanetId}", e);
        }
        await instance.Settle();
    }

    // Unlock functions of the mecha: drones, walk speed, thrusters, inventory, core energy, replicator, sail and warp speed.
    [Given("^the mecha upgrades are unlocked$")]
    [When("^the mecha upgrades are unlocked$")]
    public async Task GivenTheMechaUpgradesAreUnlocked()
    {
        await game.Host.Send(new UnlockFunctions { Functions = [1, 3, 4, 5, 6, 7, 11, 27] });
        await game.PassBarrier();
    }

    [Then("^(host|client [A-Z]) has the mecha upgrades$")]
    public async Task ThenPeerHasTheMechaUpgrades(string peer)
    {
        var mecha = (await game.Peer(peer).Send(new GetSnapshot())).Areas["mecha"];
        Assert.IsGreaterThanOrEqualTo(3, int.Parse(mecha["thrusterLevel"]), $"thruster level of {peer}");
        Assert.IsGreaterThan(0f, float.Parse(mecha["maxWarpSpeed"], System.Globalization.CultureInfo.InvariantCulture), $"warp speed of {peer}");
    }

    // The chat command that kills the player, as the hit that depletes the mecha does.
    [When("^(host|client [A-Z]) dies$")]
    public async Task WhenPeerDies(string peer)
    {
        await game.Peer(peer).Do(new SendChat { Text = "/dev self-destruct" }, $"{peer} types the command");
        await WaitAlive(peer, false);
    }

    [When("^(host|client [A-Z]) respawns$")]
    public async Task WhenPeerRespawns(string peer)
    {
        await game.Peer(peer).Do(new Respawn(), $"{peer} respawns");
        await WaitAlive(peer, true);
    }

    [Then("^every peer sees (host|client [A-Z]) (alive|dead)$")]
    public async Task ThenEveryPeerSeesAlive(string actor, string state)
    {
        var alive = state == "alive";
        await Sees(actor, (own, seen, peer) => seen.Alive == alive && own.Alive == alive
            ? []
            : [$"{peer} sees {actor} {(seen.Alive ? "alive" : "dead")}, it is {(own.Alive ? "alive" : "dead")}"]);
    }

    [Then("^every peer has the sandbox tools$")]
    public async Task ThenEveryPeerHasTheSandboxTools()
    {
        foreach (var peer in game.Peers)
        {
            Assert.IsTrue((await peer.Send(new GetStatus())).Sandbox, $"sandbox tools of {peer.Name}");
        }
    }

    [When("^(host|client [A-Z]) unlocks the (.+) in the tech tree$")]
    public async Task WhenPeerUnlocksInTheTechTree(string peer, string tech)
    {
        await game.Peer(peer).Do(new UnlockInTechTree { TechId = Protos.Techs.Id(tech) }, $"{peer} unlocks {tech}");
    }

    [Then("^the (.+) is unlocked for every peer$")]
    public async Task ThenTechIsUnlockedForEveryPeer(string tech)
    {
        await game.PassBarrier();
        foreach (var peer in game.Peers)
        {
            var research = (await peer.Send(new GetSnapshot())).Areas["research"];
            Assert.IsTrue(research.ContainsKey($"tech {Protos.Techs.Id(tech)}"), $"{tech} unlocked at {peer.Name}");
        }
    }

    // The ground must differ after, so that the checks that follow compare something.
    [When("^(host|client [A-Z]) (reforms|reverts the reform of) the planet$")]
    public async Task WhenPeerReformsThePlanet(string peer, string what)
    {
        var instance = game.Peer(peer);
        var planet = (await instance.Send(new GetStatus())).LocalPlanetId;
        var before = await Terrain(instance, planet);
        await instance.Do(new ReformPlanet { Revert = what != "reforms" }, $"{peer} {what} the planet");
        Assert.AreNotEqual(before, await Terrain(instance, planet), $"ground of planet {planet} at {peer}");
    }

    private static async Task<string> Terrain(Instance instance, int planet)
    {
        return (await instance.Send(new GetSnapshot())).Areas[$"planet {planet}"]["terrain"];
    }

    [When("^(host|client [A-Z]) applies a new mecha appearance$")]
    public async Task WhenPeerAppliesAppearance(string peer)
    {
        await game.Peer(peer).Do(new ApplyMechaAppearance(), $"{peer} applies a mecha appearance");
    }

    // Own and seen alike, and not the default.
    [Then("^every peer sees the mecha appearance of (host|client [A-Z])$")]
    public async Task ThenEveryPeerSeesTheAppearance(string actor)
    {
        await game.PassBarrier();
        var own = (await game.Peer(actor).Send(new GetPlayers())).Local.Appearance;
        Assert.AreNotEqual(await DefaultAppearance(actor), own, $"appearance of {actor} is still the default");
        await Sees(actor, (mine, seen, peer) => seen.Appearance == mine.Appearance ? [] : [$"{peer} sees appearance {seen.Appearance} of {actor}, it is {mine.Appearance}"]);
    }

    // Of a peer that applied none.
    private async Task<string> DefaultAppearance(string actor)
    {
        var untouched = game.Peers.First(p => p != game.Peer(actor));
        return (await untouched.Send(new GetPlayers())).Local.Appearance;
    }

    [Given("^the mecha can warp$")]
    public async Task GivenTheMechaCanWarp()
    {
        // Thruster level, sail speed and warp speed
        await game.Host.Send(new UnlockFunctions { Functions = [4, 11, 27] });
        await game.PassBarrier();
    }

    [Given("^(host|client [A-Z]) loads (\\d+) Space warpers? into the mecha$")]
    public async Task GivenPeerHasWarpers(string peer, int count)
    {
        var loaded = await game.Peer(peer).Send(new LoadWarpers { Count = count });
        Assert.AreEqual(count, loaded, $"warpers {peer} could load");
    }

    [When("^(host|client [A-Z]) shuts the starmap$")]
    public async Task WhenPeerShutsTheStarmap(string peer)
    {
        await game.Peer(peer).Do(new SetStarmap { Open = false }, $"{peer} shuts the starmap");
    }

    // Aims at the star, then presses the warp key: the ship leaves at warp speed.
    [When("^(host|client [A-Z]) starts warping toward (another star)$")]
    public async Task WhenPeerStartsWarping(string peer, Place place)
    {
        var instance = game.Peer(peer);
        warpStars[peer] = (await instance.Send(new GetStatus())).LocalStarId;
        await instance.Do(new AimAt { Place = place }, $"{peer} aims at {place}");
        await instance.Do(new PressWarp(), $"{peer} presses the warp key");
        await instance.WaitFor(s => s.Warping, warpTimeout, "warp");
    }

    // The warp stops with the key once the ship is in the range of a star other than where it started.
    [When("^(host|client [A-Z]) stops warping at (another star)$")]
    public async Task WhenPeerStopsWarping(string peer, Place place)
    {
        var instance = game.Peer(peer);
        var start = warpStars[peer];
        await instance.WaitFor(s => s.LocalStarId != 0 && s.LocalStarId != start, warpTimeout, $"arrival at {place}");
        await instance.Do(new PressWarp(), $"{peer} presses the warp key");
        await instance.WaitFor(s => !s.Warping, warpTimeout, "end of warp");
        await instance.Settle();
    }

    // Once the actor stands still: each peer's view of it equals the actor's own state, within the tolerance.
    [Then("^every peer sees (host|client [A-Z]) where it is$")]
    public async Task ThenEveryPeerSeesWhereItIs(string actor)
    {
        await game.PassBarrier();
        await Sees(actor, (own, seen, peer) => PlayerViewDiff.Compare(own, seen, peer),
            (own, held, peer) => PlayerViewDiff.Compare(own, held, peer, false));
    }

    // Where the game logic of each peer holds the actor, which enemies and skills read.
    [Then("^the game logic of every peer holds (host|client [A-Z]) where it is in the universe$")]
    public async Task ThenTheGameLogicHoldsWhereItIs(string actor)
    {
        await game.PassBarrier();
        await Sees(actor, (_, _, _) => [], (own, held, peer) => PlayerViewDiff.Compare(own, held, peer));
    }

    [Then("^every peer sees (host|client [A-Z]) (warping|not warping)$")]
    public async Task ThenEveryPeerSeesWarping(string actor, string state)
    {
        var warping = state == "warping";
        await Sees(actor, (own, seen, peer) => seen.Warping == warping && own.Warping == warping
            ? []
            : [$"{peer} sees {actor} {(seen.Warping ? "warping" : "not warping")}, it is {(own.Warping ? "warping" : "not warping")}"]);
    }

    // Also what each peer's game logic holds of the actor, if asked.
    private async Task Sees(string actor, Func<PlayerView, PlayerView, string, List<string>> compare,
        Func<PlayerView, PlayerView, string, List<string>>? compareLogic = null)
    {
        var instance = game.Peer(actor);
        var until = DateTime.UtcNow + seeTimeout;
        while (true)
        {
            var own = (await instance.Send(new GetPlayers())).Local;
            var diffs = new List<string>();
            foreach (var peer in game.Peers.Where(p => p != instance))
            {
                var views = await peer.Send(new GetPlayers());
                var seen = views.Others.SingleOrDefault(v => v.Name == instance.Name);
                diffs.AddRange(seen == null ? [$"{peer.Name} does not show {actor}"] : compare(own, seen, peer.Name));
                if (compareLogic != null)
                {
                    var held = views.Logic.SingleOrDefault(v => v.Name == instance.Name);
                    diffs.AddRange(held == null ? [$"{peer.Name}'s game logic does not hold {actor}"] : compareLogic(own, held, $"{peer.Name}'s game logic"));
                }
            }
            if (diffs.Count == 0)
            {
                return;
            }
            if (DateTime.UtcNow > until)
            {
                Assert.Fail(string.Join("\n", diffs));
            }
            await Task.Delay(500);
        }
    }

    private async Task WaitAlive(string peer, bool alive)
    {
        var instance = game.Peer(peer);
        var until = DateTime.UtcNow + respawnTimeout;
        while ((await instance.Send(new GetPlayers())).Local.Alive != alive)
        {
            Assert.IsLessThan(until, DateTime.UtcNow, $"{peer} is not {(alive ? "alive" : "dead")} after {respawnTimeout}");
            await Task.Delay(500);
        }
    }

    // Planets: that planet. Space: out of a planet's range, in or out of a star's.
    private static bool Arrived(Status status, Place place, int planet)
    {
        return planet != 0
            ? status.LocalPlanetId == planet
            : status.LocalPlanetId == 0 && (status.LocalStarId == 0) == (place == Place.DeepSpace);
    }
}
