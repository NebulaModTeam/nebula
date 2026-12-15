#region

using System.Linq;
using System.Security.Cryptography;

#endregion

namespace NebulaScenarios.Agent;

// A short MD5 of bytes, for comparing what peers hold.
public static class Digest
{
    public static string Of(byte[] bytes)
    {
        using var md5 = MD5.Create();
        return string.Concat(md5.ComputeHash(bytes).Take(4).Select(b => b.ToString("x2")));
    }
}
