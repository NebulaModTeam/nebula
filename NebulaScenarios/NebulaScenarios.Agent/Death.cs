#region

using NebulaScenarios.Contracts;

#endregion

namespace NebulaScenarios.Agent;

public static class Death
{
    // The death panel's button; in multiplayer it costs nothing, as in sandbox games.
    public static ActionResult Respawn()
    {
        var player = GameMain.mainPlayer;
        if (player.isAlive)
        {
            return ActionResult.Of(Outcome.Rejected, "the player is alive");
        }
        UIRoot.instance.uiGame.deathPanel.OnReassembleButtonClick(0);
        return player.respawning ? ActionResult.Of(Outcome.Done) : ActionResult.Of(Outcome.Rejected, "not respawning");
    }
}
