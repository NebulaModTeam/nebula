#region

using System.Collections.Generic;

#endregion

namespace NebulaScenarios.Contracts;

public interface ICommandHandler
{
    Status Handle(GetStatus command);
    Done Handle(HostNewGame command);
    Done Handle(JoinGame command);
    Done Handle(StartGame command);
    Done Handle(LeaveGame command);
    bool Handle(ClosePopup command);
    Snapshot Handle(GetSnapshot command);
    Done Handle(SendBarrier command);
    int Handle(GetBarrier command);
    List<string> Handle(TakeErrors command);
    Dictionary<int, int> Handle(GetInventory command);
    Done Handle(Quit command);
    bool Handle(SaveGame command);
    Done Handle(HostSavedGame command);
    string Handle(TakeScreenshot command);
    bool Handle(ScreenshotSaved command);
    string Handle(AskMod command);
    int Handle(GiveItems command);
    Done Handle(UnlockItem command);
    string Handle(UnlockTech command);
    Done Handle(MovePlayer command);
    Ui Handle(GetUi command);
    Dictionary<int, int> Handle(GetBuildings command);
    Dictionary<string, string> Handle(GetStation command);
    ActionResult Handle(SelectBuilding command);
    ActionResult Handle(ClickBuild command);
    ActionResult Handle(SelectDismantle command);
    ActionResult Handle(SelectUpgrade command);
    ActionResult Handle(ClickObject command);
    ActionResult Handle(OpenStation command);
    ActionResult Handle(ChangeStation command);
    ActionResult Handle(SetStarmap command);
    ActionResult Handle(AddPlanetRoute command);
    int Handle(TravelTo command);
    int Handle(FlyTo command);
    int Handle(LoadWarpers command);
    Done Handle(UnlockFunctions command);
    ActionResult Handle(SendChat command);
    ActionResult Handle(SendChatLink command);
    ActionResult Handle(ClickChatLink command);
    ActionResult Handle(AimAt command);
    ActionResult Handle(PressWarp command);
    ActionResult Handle(ApplyMechaAppearance command);
    ActionResult Handle(Respawn command);
    ActionResult Handle(ReformPlanet command);
    ActionResult Handle(UnlockInTechTree command);
    PlayerViews Handle(GetPlayers command);
    MechaState Handle(GetMecha command);
    List<ChatLine> Handle(TakeChat command);
}
