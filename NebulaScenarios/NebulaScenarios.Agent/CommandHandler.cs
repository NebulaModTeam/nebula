#region

using NebulaScenarios.Contracts;
using NebulaWorld;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

public class CommandHandler : ICommandHandler
{
    public Status Handle(GetStatus command)
    {
        return new Status
        {
            Name = ScenarioAgent.InstanceName,
            Phase = GetPhase(),
            Role = !Multiplayer.IsActive ? Role.None : Multiplayer.Session.LocalPlayer.IsHost ? Role.Host : Role.Client,
            LocalPlanetId = GameMain.localPlanet?.id ?? 0
        };
    }

    public Done Handle(Quit command)
    {
        // After this reply went out.
        ScenarioAgent.RunOnMainThread(Application.Quit);
        return new Done();
    }

    private static Phase GetPhase()
    {
        // The main menu runs a demo game in the background.
        var inGame = !DSPGame.IsMenuDemo && GameMain.isRunning && GameMain.mainPlayer != null;
        if (inGame && (!Multiplayer.IsActive || Multiplayer.Session.IsGameLoaded))
        {
            return Phase.InGame;
        }
        if (inGame || Multiplayer.IsActive || GameMain.isLoading)
        {
            return Phase.Loading;
        }
        return UIRoot.instance != null && UIRoot.instance.uiMainMenu.active ? Phase.Menu : Phase.Starting;
    }
}
