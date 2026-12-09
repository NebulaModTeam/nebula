namespace NebulaScenarios;

// Proto ids by English name for the steps; only what the scenarios use.
public sealed class Protos(string kind, Dictionary<string, int> ids)
{
    public static readonly Protos Items = new("item", new(StringComparer.OrdinalIgnoreCase)
    {
        ["Iron ore"] = 1001,
        ["Iron ingot"] = 1101,
        ["Gear"] = 1201,
        ["Copper ore"] = 1002,
        ["Interstellar logistics station"] = 2104,
        ["Space warper"] = 1210,
        ["Tesla tower"] = 2201,
        ["Assembling machine Mk.I"] = 2303,
        ["Assembling machine Mk.II"] = 2304
    });

    public static readonly Protos Techs = new("tech", new(StringComparer.OrdinalIgnoreCase)
    {
        ["Mecha Core"] = 2101
    });

    public string Name(int id)
    {
        return ids.FirstOrDefault(pair => pair.Value == id).Key ?? $"{kind} {id}";
    }

    public bool Has(string name)
    {
        return ids.ContainsKey(name);
    }

    // Also takes the plural, e.g. "Tesla towers".
    public int Id(string name)
    {
        if (ids.TryGetValue(name, out var id) || (name.EndsWith('s') && ids.TryGetValue(name[..^1], out id)))
        {
            return id;
        }
        throw new ArgumentException($"Unknown {kind} {name}, add it to Protos");
    }
}
