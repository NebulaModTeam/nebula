#region

using System.Collections.Generic;
using NebulaModel.Packets.Planet;
using UnityEngine;

#endregion

namespace NebulaWorld.Planet;

// Latest shield answers from the server, for planets this client has not loaded
public class RemoteShieldData
{
    private readonly Dictionary<int, (PlanetShieldResponse data, float time)> Latest = new();
    private int lastPlanetID;
    private float lastRequest;

    public void Request(int planetID)
    {
        var now = Time.realtimeSinceStartup;
        if (planetID == lastPlanetID && now - lastRequest < 1f)
        {
            return;
        }
        lastPlanetID = planetID;
        lastRequest = now;
        Multiplayer.Session.Network.SendPacket(new PlanetShieldRequest(planetID));
    }

    public void Store(PlanetShieldResponse response)
    {
        Latest[response.PlanetID] = (response, Time.realtimeSinceStartup);
    }

    // Answers older than a few seconds are not shown
    public PlanetShieldResponse Get(int planetID)
    {
        return Latest.TryGetValue(planetID, out var entry) && Time.realtimeSinceStartup - entry.time < 5f ? entry.data : null;
    }
}
