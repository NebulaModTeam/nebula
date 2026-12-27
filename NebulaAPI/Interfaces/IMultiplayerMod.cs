#region

using System.IO;

#endregion

namespace NebulaAPI.Interfaces;

/// <summary>
///     Implement this interface to make sure your mod will be the same version on the host
/// </summary>
public interface IMultiplayerMod
{
    string Version { get; }

    bool CheckVersion(string hostVersion, string clientVersion);
}

/// <summary>
///     Optionally explain why a client version is incompatible. Hosts use this overload when available.
/// </summary>
public interface IMultiplayerModWithVersionReason : IMultiplayerMod
{
    /// <param name="hostVersion">The host mod version.</param>
    /// <param name="clientVersion">The client mod version.</param>
    /// <param name="reason">A short, player-facing explanation on failure. The host may truncate it for transport.</param>
    /// <returns>True if the client can join.</returns>
    bool CheckVersion(string hostVersion, string clientVersion, out string reason);
}

/// <summary>
///     Implement this interface if you have important settings that clients need to know
/// </summary>
public interface IMultiplayerModWithSettings : IMultiplayerMod
{
    void Export(BinaryWriter w);

    void Import(BinaryReader r);
}
