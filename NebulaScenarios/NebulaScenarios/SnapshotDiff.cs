using NebulaScenarios.Contracts;

namespace NebulaScenarios;

public static class SnapshotDiff
{
    // Each client against the host, only in areas both have loaded.
    public static List<string> Compare(IReadOnlyList<(string Name, Snapshot Snapshot)> peers)
    {
        var (hostName, host) = peers[0];
        var diffs = new List<string>();
        foreach (var (name, snapshot) in peers.Skip(1))
        {
            var areas = SharedAreas(host, snapshot);
            if (areas.Count == 0)
            {
                diffs.Add($"{name} has no area in common with {hostName}");
            }
            foreach (var area in areas)
            {
                var hostValues = host.Areas[area];
                var values = snapshot.Areas[area];
                foreach (var key in hostValues.Keys.Union(values.Keys).Order())
                {
                    var expected = hostValues.GetValueOrDefault(key);
                    var actual = values.GetValueOrDefault(key);
                    if (expected != actual)
                    {
                        diffs.Add($"{area} {key}: {hostName} {expected ?? "missing"}, {name} {actual ?? "missing"}");
                    }
                }
            }
        }
        return diffs;
    }

    public static List<string> SharedAreas(Snapshot host, Snapshot client)
    {
        return host.Areas.Keys.Where(client.Areas.ContainsKey).Order().ToList();
    }
}
