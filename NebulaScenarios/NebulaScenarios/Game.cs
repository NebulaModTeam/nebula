using NebulaScenarios.Contracts;

namespace NebulaScenarios;

// The peers of the current scenario, host first; shared between step classes by Reqnroll's context injection.
public class Game
{
    private static readonly TimeSpan barrierTimeout = TimeSpan.FromSeconds(30);

    public Instance[] Peers { get; set; } = [];

    public Instance Host => Peers[0];

    // By Gherkin name, e.g. "client A"
    public Instance Peer(string name)
    {
        var instanceName = Cluster.InstanceName(name);
        return Peers.FirstOrDefault(p => p.Name == instanceName) ??
               throw new ArgumentException($"{name} is not in this game");
    }

    // One barrier from each peer through the host to all, so everything any peer sent before is processed everywhere.
    public async Task PassBarrier()
    {
        var id = (await Task.WhenAll(Peers.Select(p => p.Send(new GetBarrier())))).Max();
        foreach (var sender in Peers)
        {
            await sender.Send(new SendBarrier { Id = ++id });
            var until = DateTime.UtcNow + barrierTimeout;
            foreach (var peer in Peers)
            {
                while (await peer.Send(new GetBarrier()) < id)
                {
                    if (DateTime.UtcNow > until)
                    {
                        throw new TimeoutException($"{peer.Name} did not reach barrier {id} from {sender.Name} within {barrierTimeout}");
                    }
                    await Task.Delay(200);
                }
            }
        }
    }
}
