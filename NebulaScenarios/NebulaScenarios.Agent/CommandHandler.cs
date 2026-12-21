#region

using System.Collections.Generic;
using NebulaModel;
using NebulaScenarios.Contracts;
using NebulaWorld;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

public class CommandHandler : ICommandHandler
{
    public Status Handle(GetStatus command)
    {
        var players = Multiplayer.IsActive ? Multiplayer.Session.Server?.Players : null;
        return new Status
        {
            Name = ScenarioAgent.InstanceName,
            Phase = GetPhase(),
            Role = !Multiplayer.IsActive ? Role.None : Multiplayer.Session.LocalPlayer.IsHost ? Role.Host : Role.Client,
            LocalPlanetId = GameMain.localPlanet?.id ?? 0,
            LocalStarId = GameMain.localStar?.id ?? 0,
            Warping = GameMain.mainPlayer?.warping ?? false,
            Sandbox = GameMain.sandboxToolsEnabled,
            Indicator = GameMain.mainPlayer?.navigation.indicatorAstroId ?? 0,
            Travelling = GameMain.mainPlayer?.fastTravelling ?? false,
            Flight = Pilot.Stage,
            Movement = GameMain.mainPlayer?.movementState.ToString(),
            Position = GameMain.mainPlayer == null ? null : Surface.ToArray(GameMain.mainPlayer.position),
            Joining = players == null ? 0 : players.Pending.Count + players.Syncing.Count,
            Connected = players?.Connected.Count ?? 0,
            HandItem = GameMain.mainPlayer?.inhandItemId ?? 0,
            Tool = GameMain.mainPlayer?.controller?.actionBuild?.activeTool?.GetType().Name,
            StationWindow = Stations.Shown(),
            Popup = Menu.Popup()
        };
    }

    public Done Handle(HostNewGame command)
    {
        Config.Options.HostPort = command.Port;
        Menu.HostNewGame(command.Seed, command.StarCount, command.Sandbox);
        return new Done();
    }

    public Done Handle(JoinGame command)
    {
        Menu.JoinGame(command.Address);
        return new Done();
    }

    public Done Handle(StartGame command)
    {
        Menu.StartGame();
        return new Done();
    }

    public Done Handle(LeaveGame command)
    {
        Menu.LeaveGame();
        return new Done();
    }

    public bool Handle(ClosePopup command)
    {
        return UIMessageBox.CloseTopMessage();
    }

    public Snapshot Handle(GetSnapshot command)
    {
        return GameState.Capture();
    }

    public Done Handle(SendBarrier command)
    {
        Barrier.Send(command.Id);
        return new Done();
    }

    public int Handle(GetBarrier command)
    {
        return Barrier.Reached;
    }

    public List<string> Handle(TakeErrors command)
    {
        return ScenarioAgent.Errors.Take();
    }

    public Dictionary<int, int> Handle(GetInventory command)
    {
        return GameState.Inventory();
    }

    public bool Handle(SaveGame command)
    {
        return GameSave.SaveCurrentGame(command.Name);
    }

    public Done Handle(HostSavedGame command)
    {
        Config.Options.HostPort = command.Port;
        Menu.HostSavedGame(command.Name);
        return new Done();
    }

    public string Handle(TakeScreenshot command)
    {
        return Screenshot.Take(command.Name, command.Scale);
    }

    public bool Handle(ScreenshotSaved command)
    {
        return Screenshot.Saved(command.Path);
    }

    public string Handle(AskMod command)
    {
        return Mods.Ask(command.Type, command.Verb, command.Args);
    }

    public Done Handle(Quit command)
    {
        // After this reply went out.
        ScenarioAgent.RunOnMainThread(Application.Quit);
        return new Done();
    }

    public int Handle(GiveItems command)
    {
        return Setup.GiveItems(command.ItemId, command.Count);
    }

    public Done Handle(UnlockItem command)
    {
        Setup.UnlockItem(command.ItemId);
        return new Done();
    }

    public string Handle(UnlockTech command)
    {
        return Setup.UnlockTech(command.TechId);
    }

    public Done Handle(MovePlayer command)
    {
        Setup.MovePlayer(command.East, command.North);
        return new Done();
    }

    public Ui Handle(GetUi command)
    {
        return UiState.Capture();
    }

    public Dictionary<int, int> Handle(GetBuildings command)
    {
        return GameState.Buildings();
    }

    public Dictionary<string, string> Handle(GetStation command)
    {
        var factory = GameMain.localPlanet?.factory;
        var station = Stations.First(factory);
        return station == null ? [] : new Dictionary<string, string>(Stations.Read(factory, station));
    }

    public ActionResult Handle(SelectBuilding command)
    {
        return Building.Select(command.ItemId);
    }

    public ActionResult Handle(ClickBuild command)
    {
        return Building.Click(command.East, command.North);
    }

    public ActionResult Handle(SelectDismantle command)
    {
        return Building.SelectDismantle();
    }

    public ActionResult Handle(SelectUpgrade command)
    {
        return Building.SelectUpgrade();
    }

    public ActionResult Handle(ClickObject command)
    {
        return Building.ClickObject(command.ItemId, command.Index);
    }

    public ActionResult Handle(OpenStation command)
    {
        return Stations.Open();
    }

    public ActionResult Handle(ChangeStation command)
    {
        return Stations.Change(command.Setting, command.Value);
    }

    public ActionResult Handle(SetStarmap command)
    {
        return Routes.SetStarmap(command.Open);
    }

    public ActionResult Handle(AddPlanetRoute command)
    {
        return Routes.AddPlanetRoute(command.ItemId);
    }

    public int Handle(TravelTo command)
    {
        return Travel.To(command.Place);
    }

    public int Handle(FlyTo command)
    {
        return Pilot.Fly(command.Place);
    }

    public int Handle(LoadWarpers command)
    {
        return Setup.LoadWarpers(command.Count);
    }

    public Done Handle(UnlockFunctions command)
    {
        Setup.UnlockFunctions(command.Functions);
        return new Done();
    }

    public ActionResult Handle(SendChat command)
    {
        return Chat.Send(command.Text);
    }

    public ActionResult Handle(SendChatLink command)
    {
        return Chat.SendLink(command.Place, command.Position);
    }

    public ActionResult Handle(ClickChatLink command)
    {
        return Chat.ClickLink(command.Right);
    }

    public ActionResult Handle(AimAt command)
    {
        return Travel.Aim(command.Place);
    }

    public ActionResult Handle(PressWarp command)
    {
        return Travel.PressWarp();
    }

    public ActionResult Handle(ApplyMechaAppearance command)
    {
        return Appearance.Apply(ScenarioAgent.InstanceName);
    }

    public ActionResult Handle(Respawn command)
    {
        return Death.Respawn();
    }

    public ActionResult Handle(ReformPlanet command)
    {
        return Sandbox.Reform(command.Revert);
    }

    public ActionResult Handle(UnlockInTechTree command)
    {
        return Sandbox.Unlock(command.TechId);
    }

    public PlayerViews Handle(GetPlayers command)
    {
        return PlayerState.Capture();
    }

    public MechaState Handle(GetMecha command)
    {
        return PlayerState.Mecha();
    }

    public List<ChatLine> Handle(TakeChat command)
    {
        return Chat.Take();
    }

    private static Phase GetPhase()
    {
        var inGame = !DSPGame.IsMenuDemo && GameMain.isRunning && GameMain.mainPlayer != null;
        if (inGame && (!Multiplayer.IsActive || Multiplayer.Session.IsGameLoaded))
        {
            return Phase.InGame;
        }
        if (Multiplayer.IsActive && Multiplayer.Session.IsInLobby)
        {
            return Phase.Lobby;
        }
        if (inGame || Multiplayer.IsActive || GameMain.isLoading)
        {
            return Phase.Loading;
        }
        // The menu opens before its background demo game runs; Nebula's menu actions need that game's data.
        var menuReady = DSPGame.IsMenuDemo && GameMain.isRunning && UIRoot.instance.uiMainMenu.active;
        return menuReady ? Phase.Menu : Phase.Starting;
    }
}
