using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

[Binding]
public class CheckSteps(Game game)
{
    private static readonly TimeSpan barrierTimeout = TimeSpan.FromSeconds(30);
    // Some effects follow a few ticks after the packet, e.g. drones.
    private static readonly TimeSpan settleTimeout = TimeSpan.FromSeconds(10);

    [Then("all peers agree")]
    public async Task ThenAllPeersAgree()
    {
        await PassBarrier();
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

    // Through the host to all clients, so everything sent before is processed everywhere.
    private async Task PassBarrier()
    {
        var reached = await Task.WhenAll(game.Peers.Select(p => p.Send(new GetBarrier())));
        var id = reached.Max() + 1;
        await game.Peers[0].Send(new SendBarrier { Id = id });
        var until = DateTime.UtcNow + barrierTimeout;
        foreach (var peer in game.Peers)
        {
            while (await peer.Send(new GetBarrier()) < id)
            {
                if (DateTime.UtcNow > until)
                {
                    Assert.Fail($"{peer.Name} did not reach barrier {id} within {barrierTimeout}");
                }
                await Task.Delay(200);
            }
        }
    }
}
