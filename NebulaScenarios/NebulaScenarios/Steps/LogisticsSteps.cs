using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

// Station settings by the names and values the agent's GetStation uses, of the first station on the peer's planet; a slot
// item by name. Planet routes.
[Binding]
public class LogisticsSteps(Game game)
{
    private static readonly TimeSpan windowTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan syncTimeout = TimeSpan.FromSeconds(10);

    [When("^(host|client [A-Z]) sets the station's (.+?) to (.+)$")]
    public async Task WhenPeerSets(string peer, string setting, string value)
    {
        var current = (await game.Peer(peer).Send(new GetStation())).GetValueOrDefault(setting);
        Assert.AreNotEqual(Value(setting, value), current, $"{setting} is already {value}, the change would prove nothing");
        await Set(peer, setting, value);
    }

    [Given("^(host|client [A-Z]) has set the station's (.+?) to (.+)$")]
    public async Task GivenPeerHasSet(string peer, string setting, string value)
    {
        await Set(peer, setting, value);
        await ThenStationSettingIs(setting, value);
    }

    // To the first other planet of its star, through the starmap
    [When("^(host|client [A-Z]) adds a route from its planet to another planet for (.+)$")]
    public async Task WhenPeerAddsPlanetRoute(string peer, string item)
    {
        var instance = game.Peer(peer);
        await instance.Do(new SetStarmap { Open = true }, $"{peer} opens the starmap");
        await instance.Do(new AddPlanetRoute { ItemId = Protos.Items.Id(item) }, $"{peer} adds a route for {item}");
        await instance.Do(new SetStarmap { Open = false }, $"{peer} shuts the starmap");
    }

    // Routes are galaxy wide, so every peer has them.
    [Then("^every peer has (\\d+) planet routes? for (.+)$")]
    public async Task ThenEveryPeerHasPlanetRoutes(int count, string item)
    {
        await game.PassBarrier();
        var suffix = $" item {Protos.Items.Id(item)}";
        foreach (var peer in game.Peers)
        {
            var routes = (await peer.Send(new GetSnapshot())).Areas["routes"].Keys.Count(key => key.EndsWith(suffix));
            Assert.AreEqual(count, routes, $"routes for {item} at {peer.Name}");
        }
    }

    // On every peer, once the change reached it
    [Then("^the station's (.+?) is (.+)$")]
    public async Task ThenStationSettingIs(string setting, string value)
    {
        await game.PassBarrier();
        var expected = Value(setting, value);
        var until = DateTime.UtcNow + syncTimeout;
        while (true)
        {
            var actual = await Task.WhenAll(game.Peers.Select(async p => (await p.Send(new GetStation())).GetValueOrDefault(setting)));
            if (actual.All(v => v == expected))
            {
                return;
            }
            if (DateTime.UtcNow > until)
            {
                var shown = game.Peers.Zip(actual, (p, v) => $"{p.Name} {v ?? "no station"}");
                Assert.Fail($"{setting} should be {expected} after {syncTimeout}: {string.Join(", ", shown)}");
            }
            await Task.Delay(500);
        }
    }

    // Opens the station's window first if needed, as a player clicks the station.
    private async Task Set(string peer, string setting, string value)
    {
        var instance = game.Peer(peer);
        if ((await instance.Send(new GetStatus())).StationWindow == 0)
        {
            await instance.Do(new OpenStation(), $"{peer} opens the station's window");
            await instance.WaitFor(s => s.StationWindow != 0, windowTimeout, "station window");
        }
        await instance.Do(new ChangeStation { Setting = setting, Value = Value(setting, value) }, $"{peer} sets {setting}");
    }

    private static string Value(string setting, string value)
    {
        return setting.EndsWith(" item") ? Protos.Items.Id(value).ToString() : value;
    }
}
