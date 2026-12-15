using System.Text.RegularExpressions;
using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

[Binding]
public class CheckSteps(Game game, Inventories inventories)
{
    // Some effects follow a few ticks after the packet, e.g. drones.
    private static readonly TimeSpan settleTimeout = TimeSpan.FromSeconds(10);

    [Then("all peers agree")]
    public async Task ThenAllPeersAgree()
    {
        await game.PassBarrier();
        var until = DateTime.UtcNow + settleTimeout;
        while (true)
        {
            var snapshots = await Task.WhenAll(game.Peers.Select(async p => (p.Name, await p.Send(new GetSnapshot()))));
            var diffs = SnapshotDiff.Compare(snapshots);
            if (diffs.Count == 0)
            {
                var (hostName, host) = snapshots[0];
                foreach (var (name, snapshot) in snapshots.Skip(1))
                {
                    var areas = SnapshotDiff.SharedAreas(host, snapshot).Select(a => $"{a} ({host.Areas[a].Count})");
                    Console.WriteLine($"{name} agrees with {hostName} in {string.Join(", ", areas)}");
                }
                return;
            }
            if (DateTime.UtcNow > until)
            {
                Assert.Fail($"Peers disagree in {diffs.Count} entries:\n{string.Join("\n", diffs.Take(20))}");
            }
            await Task.Delay(500);
        }
    }

    // e.g. "used 1 Assembling machine Mk.II and got 1 Assembling machine Mk.I back"
    [Then("^(host|client [A-Z]) ((?:used|got) .+)$")]
    public async Task ThenPeerUsedOrGot(string peer, string changes)
    {
        var expected = Parse(changes);
        await game.PassBarrier();
        AssertChange(expected, await inventories.Change(game.Peer(peer)), peer);
    }

    private static Dictionary<int, int> Parse(string changes)
    {
        var expected = new Dictionary<int, int>();
        foreach (var change in changes.Split(" and "))
        {
            var match = Regex.Match(change, "^(used|got) (\\d+) (.+?)(?: back)?$");
            Assert.IsTrue(match.Success, $"Not an inventory change: {change}");
            var count = int.Parse(match.Groups[2].Value);
            expected[Protos.Items.Id(match.Groups[3].Value)] = match.Groups[1].Value == "used" ? -count : count;
        }
        return expected;
    }

    // The death drops half of each stack; a single stack per item.
    [Then("^(host|client [A-Z]) lost half of what it carried$")]
    public async Task ThenPeerLostHalf(string peer)
    {
        await game.PassBarrier();
        var lost = inventories.Before(game.Peer(peer)).ToDictionary(item => item.Key, item => -(int)(item.Value * 0.5f))
            .Where(item => item.Value != 0).ToDictionary(item => item.Key, item => item.Value);
        AssertChange(lost, await inventories.Change(game.Peer(peer)), peer);
    }

    [Then("^no (other inventory|inventory) changed$")]
    public async Task ThenNoInventoryChanged(string which)
    {
        await game.PassBarrier();
        var actor = which == "other inventory" && inventories.Actor != null ? game.Peer(inventories.Actor) : null;
        foreach (var peer in game.Peers.Where(p => p != actor))
        {
            AssertChange([], await inventories.Change(peer), peer.Name);
        }
    }

    [Then("every peer shows one chat window and one minimap name per other player")]
    public async Task ThenEveryPeerShowsOneChatWindowAndMinimapNames()
    {
        foreach (var peer in game.Peers)
        {
            var ui = await peer.Send(new GetUi());
            Assert.AreEqual(1, ui.ChatWindows, $"chat windows of {peer.Name}");
            Assert.AreEqual(game.Peers.Length - 1, ui.OtherPlayers, $"other players {peer.Name} sees");
            Assert.AreEqual(ui.OtherPlayers, ui.MinimapNames, $"minimap names of {peer.Name}");
        }
    }

    [Then("no peer logged an error")]
    public async Task ThenNoPeerLoggedAnError()
    {
        var errors = new List<string>();
        foreach (var peer in game.Peers)
        {
            errors.AddRange((await peer.Send(new TakeErrors())).Select(e => $"{peer.Name}: {e}"));
        }
        Assert.IsEmpty(errors, string.Join("\n", errors));
    }

    private static void AssertChange(Dictionary<int, int> expected, Dictionary<int, int> actual, string peer)
    {
        Assert.AreEqual(Inventories.Format(expected), Inventories.Format(actual), $"inventory change of {peer}");
    }
}
