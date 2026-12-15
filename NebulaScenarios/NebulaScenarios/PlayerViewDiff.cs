using static System.FormattableString;
using NebulaScenarios.Contracts;

namespace NebulaScenarios;

// Check C1 for what a peer holds of another player: it must match the player's own state within a tolerance.
public static class PlayerViewDiff
{
    // Of the position on the planet: the sender's last packet against where it stands now.
    public const double PlanetMeters = 1;
    // Of the universe position, plus what the planet moves it meanwhile.
    public const double SpaceMeters = 5;
    // The packet's age: its rate, plus a margin for the observer's frame.
    public const double LagSeconds = 1;

    // The universe position only if asked: the game logic's is checked on its own.
    public static List<string> Compare(PlayerView actual, PlayerView seen, string observer, bool universe = true)
    {
        var diffs = new List<string>();
        var who = $"{observer} sees {actual.Name}";
        if (seen.PlanetId != actual.PlanetId)
        {
            diffs.Add($"{who} on planet {seen.PlanetId}, it is on planet {actual.PlanetId}");
            return diffs;
        }
        if (actual.PlanetId > 0)
        {
            var apart = Distance(actual.Position, seen.Position);
            if (apart > PlanetMeters)
            {
                diffs.Add(Invariant($"{who} {apart:F1} m from where it stands on planet {actual.PlanetId}"));
            }
        }
        var tolerance = SpaceMeters + actual.Speed * LagSeconds;
        var away = Distance(actual.UPosition, seen.UPosition);
        if (universe && away > tolerance)
        {
            diffs.Add(Invariant($"{who} {away:F0} m from where it is in the universe, more than {tolerance:F0} m"));
        }
        if (seen.Alive != actual.Alive)
        {
            diffs.Add($"{who} {(seen.Alive ? "alive" : "dead")}, it is {(actual.Alive ? "alive" : "dead")}");
        }
        if (seen.Warping != actual.Warping)
        {
            diffs.Add($"{who} {(seen.Warping ? "warping" : "not warping")}, it is {(actual.Warping ? "warping" : "not")}");
        }
        return diffs;
    }

    private static double Distance(IReadOnlyList<float>? a, IReadOnlyList<float>? b)
    {
        return a == null || b == null ? double.PositiveInfinity : Distance(a.Select(v => (double)v).ToArray(), b.Select(v => (double)v).ToArray());
    }

    private static double Distance(IReadOnlyList<double>? a, IReadOnlyList<double>? b)
    {
        return a == null || b == null ? double.PositiveInfinity : Math.Sqrt(a.Zip(b, (x, y) => (x - y) * (x - y)).Sum());
    }
}
