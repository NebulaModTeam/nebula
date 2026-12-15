using NebulaScenarios.Contracts;

namespace NebulaScenarios;

// Check C4: every peer's inventory before the current When block, to compare against after it.
public class Inventories(Game game)
{
    private Dictionary<string, Dictionary<int, int>> before = [];

    // Who acts; null if the step names none.
    public string? Actor { get; private set; }

    public async Task Record(string? actor)
    {
        await game.PassBarrier();
        Actor = actor;
        before = (await Task.WhenAll(game.Peers.Select(async p => (p.Name, await p.Send(new GetInventory())))))
            .ToDictionary(p => p.Name, p => p.Item2);
    }

    // What the peer carried at Record.
    public Dictionary<int, int> Before(Instance peer)
    {
        return before[peer.Name];
    }

    // Items gained (positive) or lost (negative) since Record.
    public async Task<Dictionary<int, int>> Change(Instance peer)
    {
        return Diff(before[peer.Name], await peer.Send(new GetInventory()));
    }

    public static Dictionary<int, int> Diff(Dictionary<int, int> before, Dictionary<int, int> after)
    {
        return before.Keys.Union(after.Keys)
            .Select(id => (id, Count: after.GetValueOrDefault(id) - before.GetValueOrDefault(id)))
            .Where(c => c.Count != 0)
            .ToDictionary(c => c.id, c => c.Count);
    }

    // e.g. "-1 Tesla tower, +20 item 1001"
    public static string Format(Dictionary<int, int> change)
    {
        return change.Count == 0
            ? "nothing"
            : string.Join(", ", change.OrderBy(c => c.Key).Select(c => $"{c.Value:+0;-0} {Protos.Items.Name(c.Key)}"));
    }
}
