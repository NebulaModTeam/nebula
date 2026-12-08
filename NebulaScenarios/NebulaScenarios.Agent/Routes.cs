#region

using System.Linq;
using NebulaScenarios.Contracts;

#endregion

namespace NebulaScenarios.Agent;

// Planet-to-planet routes, added in the starmap's planet panel like a player.
public static class Routes
{
    // Opening shows the starmap at once; shutting fades it out over the next frames.
    public static ActionResult SetStarmap(bool open)
    {
        var uiGame = UIRoot.instance.uiGame;
        if (open)
        {
            uiGame.OpenStarmap();
        }
        else
        {
            uiGame.ShutStarmap();
        }
        return ActionResult.Of(Outcome.Done);
    }

    // To the first other planet of the local star
    public static ActionResult AddPlanetRoute(int itemId)
    {
        var local = GameMain.localPlanet;
        var target = local?.star.planets.FirstOrDefault(planet => planet != local);
        if (target == null)
        {
            return ActionResult.Of(Outcome.Missing, "no other planet in the local star");
        }
        var uiGame = UIRoot.instance.uiGame;
        if (!uiGame.starmap.active)
        {
            return ActionResult.Of(Outcome.Rejected, "the starmap is shut");
        }
        // What focusing the planet in the starmap does
        uiGame.SetPlanetDetail(local);
        var detail = uiGame.planetDetail;
        Pointer.Click(detail.routeBtn);
        var panel = detail.uiRoutePanel;
        // Shows the panel's buttons
        panel.Refresh();
        Pointer.Click(panel.addRouteTopBtn);
        if (!panel.addRouteMode)
        {
            return ActionResult.Of(Outcome.Rejected, "no add route mode");
        }
        uiGame.starmap.OnPlanetClickInRouteSelectMode(target);
        if (!Pointer.PickItem(itemId))
        {
            return ActionResult.Of(Outcome.Rejected, "no item picker");
        }
        return GameMain.data.galacticTransport.IsAstro2AstroRouteExist(local.id, target.id, itemId)
            ? ActionResult.Of(Outcome.Done)
            : ActionResult.Of(Outcome.Rejected, "no route after picking the item");
    }
}
