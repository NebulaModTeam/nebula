using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NebulaAPI.Interfaces;

namespace NebulaModel.Networking;

internal static class ModHandshake
{
    // A WebSocket close frame has 125 bytes including its two-byte status code.
    private const int MaxReasonBytes = 123;
    internal const string SettingsFailure = "The host could not prepare the mod handshake.";

    internal static bool CheckVersion(IMultiplayerMod mod, string hostVersion, string clientVersion, out string reason)
    {
        reason = null;
        return mod is IMultiplayerModWithVersionReason detailed
            ? detailed.CheckVersion(hostVersion, clientVersion, out reason)
            : mod.CheckVersion(hostVersion, clientVersion);
    }

    internal static string VersionMismatch(string guid, string client, string host, string reason = null)
    {
        // Older clients read the first three fields unconditionally. Only the last field may contain semicolons.
        guid = guid.Replace(';', ',');
        client = client.Replace(';', ',');
        host = host.Replace(';', ',');
        var detail = string.IsNullOrWhiteSpace(reason) ? string.Empty : ";" + reason;
        var message = $"{guid};{client};{host}{detail}";
        if (Encoding.UTF8.GetByteCount(message) <= MaxReasonBytes)
        {
            return message;
        }

        // Reserve space for both versions and a short explanation, then give any unused bytes to the explanation.
        guid = Truncate(guid, 48);
        var remaining = MaxReasonBytes - Encoding.UTF8.GetByteCount(guid) - 2;
        var versions = remaining - Math.Min(36, Encoding.UTF8.GetByteCount(detail));
        client = Truncate(client, versions - Math.Min(versions / 2, Encoding.UTF8.GetByteCount(host)));
        host = Truncate(host, versions - Encoding.UTF8.GetByteCount(client));
        return Truncate($"{guid};{client};{host}{detail}");
    }

    internal static string Truncate(string text, int limit = MaxReasonBytes)
    {
        var bytes = Encoding.UTF8.GetBytes(text ?? string.Empty);
        if (bytes.Length <= limit)
        {
            return Encoding.UTF8.GetString(bytes);
        }
        // Back up from a continuation byte to the start of the first excluded Unicode scalar.
        while ((bytes[limit] & 0xc0) == 0x80)
        {
            limit--;
        }
        return Encoding.UTF8.GetString(bytes, 0, limit);
    }

    internal static bool TryParseVersionMismatch(string message, out string[] fields)
    {
        fields = (message ?? string.Empty).Split(new[] { ';' }, 4, StringSplitOptions.None);
        return fields.Length >= 3;
    }

    internal static byte[] ExportSettings(IEnumerable<(string Guid, IMultiplayerModWithSettings Mod)> mods, out int count)
    {
        count = 0;
        using var output = new BinaryUtils.Writer();
        foreach (var (guid, mod) in mods)
        {
            if (mod == null)
            {
                continue;
            }
            output.BinaryWriter.Write(guid);
            try
            {
                mod.Export(output.BinaryWriter);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException($"Failed to export settings for mod '{guid}'.", ex);
            }
            count++;
        }
        return output.CloseAndGetBytes();
    }

    internal static bool TryImportModSettings(byte[] data, int count, Func<string, IMultiplayerModWithSettings> resolve,
        out string guid, out Exception error)
    {
        guid = null;
        error = null;
        try
        {
            if (count < 0)
            {
                throw new InvalidDataException("Negative mod settings count.");
            }
            using var input = new BinaryUtils.Reader(data);
            var reader = input.BinaryReader;
            for (var i = 0; i < count; i++)
            {
                guid = reader.ReadString();
                // Settings share one stream with no per-mod length, so an unknown entry cannot be skipped.
                var mod = resolve(guid) ?? throw new InvalidDataException($"No settings handler for mod '{guid}'.");
                mod.Import(reader);
                guid = null;
            }
            if (reader.BaseStream.ReadByte() != -1)
            {
                throw new InvalidDataException("Unexpected data after mod settings.");
            }
            return true;
        }
        catch (Exception ex)
        {
            error = ex;
            return false;
        }
    }
}
