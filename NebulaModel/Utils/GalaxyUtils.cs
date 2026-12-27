#region

using System;

#endregion

namespace NebulaModel.Utils;

public static class GalaxyUtils
{
    // The game's own length of its tables indexed by astro id (star ids up to 256).
    private const int VANILLA_ASTRO_TABLE_LENGTH = 25700;

    /// <summary>
    ///     Length of a table indexed by astro id (star id * 100 + planet index) that fits every star of the galaxy.
    /// </summary>
    public static int AstroTableLength(int starCount)
    {
        return Math.Max(VANILLA_ASTRO_TABLE_LENGTH, (starCount + 1) * 100);
    }

    /// <summary>
    ///     Grows a table indexed by astro id to fit every star of the galaxy, keeping its entries.
    ///     The game makes such tables once when its UI starts, so they outlive the galaxy they were made for.
    /// </summary>
    public static void FitAstroTable<T>(ref T[] table, int starCount)
    {
        var length = AstroTableLength(starCount);
        if (table == null || table.Length < length)
        {
            Array.Resize(ref table, length);
        }
    }
}
