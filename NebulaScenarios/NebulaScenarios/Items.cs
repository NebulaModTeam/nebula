namespace NebulaScenarios;

// Item ids by English name for the steps; only what the scenarios use.
public static class Items
{
    private static readonly Dictionary<string, int> ids = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Tesla tower"] = 2201
    };

    public static string Name(int id)
    {
        return ids.FirstOrDefault(pair => pair.Value == id).Key ?? $"item {id}";
    }

    // Also takes the plural, e.g. "Tesla towers".
    public static int Id(string name)
    {
        if (ids.TryGetValue(name, out var id) || (name.EndsWith('s') && ids.TryGetValue(name[..^1], out id)))
        {
            return id;
        }
        throw new ArgumentException($"Unknown item {name}, add it to Items");
    }
}
