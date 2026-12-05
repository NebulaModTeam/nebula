using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

[Binding]
public class FactorySteps(Game game)
{
    private static readonly TimeSpan toolTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan buildTimeout = TimeSpan.FromMinutes(1);

    // A tech, or the tech that unlocks an item.
    [Given("^the (.+) is unlocked$")]
    [When("^the (.+) is unlocked$")]
    public async Task GivenIsUnlocked(string name)
    {
        if (Protos.Techs.Has(name))
        {
            var unlocked = await game.Host.Send(new UnlockTech { TechId = Protos.Techs.Id(name) });
            Console.WriteLine($"unlocked tech {unlocked}");
        }
        else
        {
            await game.Host.Send(new UnlockItem { ItemId = Protos.Items.Id(name) });
        }
        await game.PassBarrier();
    }

    [Given("^(host|client [A-Z]) has (\\d+) (.+)$")]
    public async Task GivenPeerHas(string peer, int count, string item)
    {
        var added = await game.Peer(peer).Send(new GiveItems { ItemId = Protos.Items.Id(item), Count = count });
        Assert.AreEqual(count, added, $"{peer} has no room for {count} {item}");
    }

    [When("^(host|client [A-Z]) builds an? (.+) (\\d+) m (east|north|west|south)$")]
    public async Task WhenPeerBuilds(string peer, string item, int meters, string direction)
    {
        var instance = game.Peer(peer);
        var itemId = Protos.Items.Id(item);
        Expect(await instance.Send(new SelectBuilding { ItemId = itemId }), $"{peer} selects {item}");
        await instance.WaitFor(s => s.HandItem == itemId && s.Tool == "BuildTool_Click", toolTimeout, "build tool");
        var (east, north) = Compass.Offset(meters, direction);
        Expect(await instance.Send(new ClickBuild { East = east, North = north }), $"{peer} builds {item}");
    }

    [Given("^(host|client [A-Z]) has built an? (.+) (\\d+) m (east|north|west|south)$")]
    public async Task GivenPeerHasBuilt(string peer, string item, int meters, string direction)
    {
        await WhenPeerBuilds(peer, item, meters, direction);
        await ThenAllPrebuildsAreBuilt();
    }

    // The first one by entity id on their planet
    [When("^(host|client [A-Z]) dismantles the (.+)$")]
    public async Task WhenPeerDismantles(string peer, string item)
    {
        await ClickObject(peer, item, new SelectDismantle(), "BuildTool_Dismantle", "dismantles");
    }

    // By one grade; the first one by entity id on their planet
    [When("^(host|client [A-Z]) upgrades the (.+)$")]
    public async Task WhenPeerUpgrades(string peer, string item)
    {
        await ClickObject(peer, item, new SelectUpgrade(), "BuildTool_Upgrade", "upgrades");
    }

    // On every peer's local planet
    [Then("^there (?:is|are) (\\d+) (.+)$")]
    public async Task ThenThereAre(int count, string item)
    {
        await game.PassBarrier();
        var itemId = Protos.Items.Id(item);
        foreach (var peer in game.Peers)
        {
            Assert.AreEqual(count, (await peer.Send(new GetBuildings())).GetValueOrDefault(itemId), $"{item} at {peer.Name}");
        }
    }

    // Construction drones turn the prebuilds into buildings.
    [Then("all prebuilds are built")]
    public async Task ThenAllPrebuildsAreBuilt()
    {
        await game.PassBarrier();
        var until = DateTime.UtcNow + buildTimeout;
        while (true)
        {
            var snapshots = await Task.WhenAll(game.Peers.Select(p => p.Send(new GetSnapshot())));
            var left = snapshots.SelectMany(s => s.Areas.Values).SelectMany(a => a.Keys).Count(k => k.StartsWith("prebuild"));
            if (left == 0)
            {
                return;
            }
            if (DateTime.UtcNow > until)
            {
                Assert.Fail($"{left} prebuilds left after {buildTimeout}");
            }
            await Task.Delay(1000);
        }
    }

    private async Task ClickObject(string peer, string item, Command<ActionResult> select, string tool, string verb)
    {
        var instance = game.Peer(peer);
        Expect(await instance.Send(select), $"{peer} selects {tool}");
        await instance.WaitFor(s => s.Tool == tool, toolTimeout, tool);
        Expect(await instance.Send(new ClickObject { ItemId = Protos.Items.Id(item) }), $"{peer} {verb} {item}");
    }

    private static void Expect(ActionResult result, string what)
    {
        Assert.AreEqual(Outcome.Done, result.Outcome, $"{what}: {result.Reason}");
    }
}
