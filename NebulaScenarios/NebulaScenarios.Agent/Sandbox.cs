#region

using NebulaScenarios.Contracts;

#endregion

namespace NebulaScenarios.Agent;

// The sandbox tools a player has in the build menu and the tech tree.
public static class Sandbox
{
    public static ActionResult Reform(bool revert)
    {
        if (!GameMain.sandboxToolsEnabled)
        {
            return ActionResult.Of(Outcome.Rejected, "no sandbox tools");
        }
        var menu = UIRoot.instance.uiGame.buildMenu;
        if (revert)
        {
            menu.OnReformRevertClick();
        }
        else
        {
            menu.OnReformAllClick();
        }
        return ActionResult.Of(Outcome.Done);
    }

    public static ActionResult Unlock(int techId)
    {
        if (!GameMain.sandboxToolsEnabled)
        {
            return ActionResult.Of(Outcome.Rejected, "no sandbox tools");
        }
        var tech = LDB.techs.Select(techId);
        if (tech == null)
        {
            return ActionResult.Of(Outcome.Missing, $"no tech {techId}");
        }
        GameMain.history.UnlockTechUnlimited(techId, true);
        return ActionResult.Of(Outcome.Done);
    }
}
