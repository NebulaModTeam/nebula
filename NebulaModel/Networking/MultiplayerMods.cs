using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using BepInEx.Bootstrap;
using NebulaAPI;
using NebulaAPI.Interfaces;

namespace NebulaModel.Networking;

// Keep the same adapters for version checks and settings throughout a session.
internal sealed class MultiplayerMods
{
    internal IReadOnlyDictionary<string, IMultiplayerMod> Entries { get; }

    internal static MultiplayerMods Capture()
    {
        var plugins = Chainloader.PluginInfos.Select(pair => (pair.Key, pair.Value.Instance as IMultiplayerMod,
            pair.Value.Dependencies.Any(d => d.DependencyGUID == NebulaModAPI.API_GUID) ? pair.Value.Metadata.Version : null));
        return new MultiplayerMods(plugins, NebulaModAPI.GetRegisteredMods());
    }

    internal MultiplayerMods(IEnumerable<(string Guid, IMultiplayerMod Mod, System.Version PluginVersion)> plugins,
        IReadOnlyDictionary<string, IMultiplayerMod> registrations)
    {
        var mods = new Dictionary<string, IMultiplayerMod>(StringComparer.Ordinal);
        // Preserve plugin order, including adapters registered under an existing plugin GUID.
        foreach (var (guid, plugin, version) in plugins)
        {
            if (plugin != null)
            {
                mods.Add(guid, plugin);
            }
            else if (registrations.TryGetValue(guid, out var adapter))
            {
                mods.Add(guid, adapter);
            }
            else if (version != null)
            {
                mods.Add(guid, new VersionOnlyMod(version));
            }
        }
        foreach (var pair in registrations)
        {
            if (!mods.ContainsKey(pair.Key))
            {
                mods.Add(pair.Key, pair.Value);
            }
        }
        Entries = new ReadOnlyDictionary<string, IMultiplayerMod>(mods);
    }

    internal bool IsInstalled(string guid) => Entries.ContainsKey(guid) || Chainloader.PluginInfos.ContainsKey(guid);

    internal void WriteVersions(BinaryWriter writer)
    {
        foreach (var pair in Entries)
        {
            writer.Write(pair.Key);
            writer.Write(pair.Value.Version);
        }
    }

    internal int ExportSettings(BinaryWriter writer)
    {
        var count = 0;
        foreach (var pair in Entries)
        {
            if (pair.Value is IMultiplayerModWithSettings mod)
            {
                writer.Write(pair.Key);
                mod.Export(writer);
                count++;
            }
        }
        return count;
    }

    internal void ImportSettings(BinaryReader reader, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var guid = reader.ReadString();
            if (Entries[guid] is IMultiplayerModWithSettings mod)
            {
                mod.Import(reader);
            }
        }
    }

    private sealed class VersionOnlyMod(System.Version version) : IMultiplayerMod
    {
        public string Version => version.ToString();
        public bool CheckVersion(string hostVersion, string clientVersion) => hostVersion == clientVersion;
    }
}
