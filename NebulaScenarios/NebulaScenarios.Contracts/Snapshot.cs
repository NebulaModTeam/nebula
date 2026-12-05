#region

using System.Collections.Generic;

#endregion

namespace NebulaScenarios.Contracts;

// Per-area state that every peer with the area loaded must agree on, e.g. area "planet 103",
// key "entity 12", value "proto 2001 at (1.50, 200.10, 3.00)".
public class Snapshot
{
    public Dictionary<string, SortedDictionary<string, string>> Areas { get; set; } = [];
}
