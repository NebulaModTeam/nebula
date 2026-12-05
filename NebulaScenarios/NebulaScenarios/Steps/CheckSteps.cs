using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

[Binding]
public class CheckSteps(Game game)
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

}
