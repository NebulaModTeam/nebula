using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using NebulaAPI.Interfaces;

namespace NebulaAPI;

internal sealed class MultiplayerModRegistry
{
    private readonly Dictionary<string, IMultiplayerMod> registrations = new(StringComparer.Ordinal);

    internal bool Register(string guid, IMultiplayerMod mod, IMultiplayerMod plugin)
    {
        Validate(guid, mod);
        lock (registrations)
        {
            if (plugin != null && !ReferenceEquals(plugin, mod))
            {
                return false;
            }
            if (registrations.TryGetValue(guid, out var existing))
            {
                return ReferenceEquals(existing, mod);
            }
            registrations.Add(guid, mod);
            return true;
        }
    }

    internal bool Unregister(string guid, IMultiplayerMod mod)
    {
        Validate(guid, mod);
        lock (registrations)
        {
            return registrations.TryGetValue(guid, out var existing) && ReferenceEquals(existing, mod) && registrations.Remove(guid);
        }
    }

    internal IReadOnlyDictionary<string, IMultiplayerMod> Snapshot()
    {
        lock (registrations)
        {
            return new ReadOnlyDictionary<string, IMultiplayerMod>(new Dictionary<string, IMultiplayerMod>(registrations, StringComparer.Ordinal));
        }
    }

    private static void Validate(string guid, IMultiplayerMod mod)
    {
        if (string.IsNullOrWhiteSpace(guid))
        {
            throw new ArgumentException("A mod GUID is required.", nameof(guid));
        }
        if (mod == null)
        {
            throw new ArgumentNullException(nameof(mod));
        }
    }
}
