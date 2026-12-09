using System.Numerics;
using NebulaScenarios.Contracts;

namespace NebulaScenarios.Steps;

public static class Movement
{
    private static readonly TimeSpan settleTimeout = TimeSpan.FromSeconds(10);

    // Until the player stops moving, e.g. after a fall.
    public static async Task<Vector3> Settle(this Instance instance)
    {
        var until = DateTime.UtcNow + settleTimeout;
        var last = Position(await instance.Send(new GetStatus()));
        while (true)
        {
            await Task.Delay(500);
            var status = await instance.Send(new GetStatus());
            var now = Position(status);
            if (Vector3.Distance(last, now) < 0.01f)
            {
                return now;
            }
            if (DateTime.UtcNow > until)
            {
                throw new TimeoutException($"{instance.Name} still moves after {settleTimeout} ({status.Movement}, {Vector3.Distance(last, now):0.###} m in 0.5 s)");
            }
            last = now;
        }
    }

    public static Vector3 Position(Status status)
    {
        return new Vector3(status.Position[0], status.Position[1], status.Position[2]);
    }
}
