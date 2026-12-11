#region

using System;
using System.Linq;
using NebulaScenarios.Contracts;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

// Where the scenarios' places are, and the ways to get there: the game's fast travel (setup), the warp key and the
// Pilot (actions).
public static class Travel
{
    // The nearest star's range ends at 3.24 million m; leave some margin.
    private const double DeepSpaceMeters = 4000000;

    // Above the planet's range of 900 m
    private const double OrbitMeters = 5000;

    public const int WarperItemId = 1210;

    private static bool warpPressed;

    public static PlanetData Planet(Place place)
    {
        var galaxy = GameMain.galaxy;
        var star = GameMain.localStar ?? galaxy.StarById(galaxy.birthStarId);
        return place switch
        {
            Place.HomePlanet => galaxy.PlanetById(galaxy.birthPlanetId),
            Place.OtherPlanet => Solid(star, GameMain.localPlanet),
            Place.OtherStar => Solid(NearestOther(star), null),
            _ => null
        };
    }

    // The planet it goes to, 0 for deep space.
    public static int To(Place place)
    {
        var sail = GameMain.mainPlayer.controller.actionSail;
        var planet = Planet(place);
        if (planet != null)
        {
            sail.StartFastTravelToPlanet(planet);
            return planet.id;
        }
        sail.StartFastTravelToUPosition(place == Place.Orbit ? Orbit() : DeepSpace());
        return 0;
    }

    public static ActionResult Aim(Place place)
    {
        var player = GameMain.mainPlayer;
        if (!player.sailing)
        {
            return ActionResult.Of(Outcome.Rejected, "the player is not sailing");
        }
        var planet = Planet(place);
        var target = planet == null ? null : planet.star;
        if (target == null)
        {
            return ActionResult.Of(Outcome.Missing, $"no star to aim at for {place}");
        }
        var direction = (target.uPosition - player.uPosition).normalized;
        player.uRotation = Quaternion.LookRotation(direction);
        // The ship turns toward its velocity, so give it one.
        player.uVelocity = direction * 20.0;
        return ActionResult.Of(Outcome.Done);
    }

    public static ActionResult PressWarp()
    {
        var player = GameMain.mainPlayer;
        var was = player.warpCommand;
        warpPressed = true;
        // The key is read in the next sail tick; the runner checks Status.Warping.
        return ActionResult.Of(Outcome.Done, was ? "ends warp" : "starts warp");
    }

    // Consumed by the first read of the key.
    public static bool TakeWarpKey()
    {
        var pressed = warpPressed;
        warpPressed = false;
        return pressed;
    }

    private static PlanetData Solid(StarData star, PlanetData except)
    {
        return star?.planets.FirstOrDefault(planet => planet != except && planet.type != EPlanetType.Gas);
    }

    private static StarData NearestOther(StarData star)
    {
        var from = star?.uPosition ?? GameMain.mainPlayer.uPosition;
        return GameMain.galaxy.stars.Where(other => other != star).OrderBy(other => (other.uPosition - from).magnitude).First();
    }

    public static VectorLF3 Orbit()
    {
        var home = Planet(Place.HomePlanet);
        return home.uPosition + (home.uPosition - home.star.uPosition).normalized * (home.realRadius + OrbitMeters);
    }

    // Outward from the cluster's center, beyond the star farthest out.
    public static VectorLF3 DeepSpace()
    {
        var stars = GameMain.galaxy.stars;
        var center = new VectorLF3(stars.Average(s => s.uPosition.x), stars.Average(s => s.uPosition.y), stars.Average(s => s.uPosition.z));
        var outermost = stars.OrderByDescending(s => (s.uPosition - center).magnitude).First();
        return outermost.uPosition + (outermost.uPosition - center).normalized * DeepSpaceMeters;
    }
}
