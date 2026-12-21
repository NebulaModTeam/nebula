#region

using System.Collections.Generic;

#endregion

namespace NebulaScenarios.Contracts;

public class GetStatus : Command<Status>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Host a new game through the multiplayer menu, up to its lobby. A StarCount of null keeps the menu's.
public class HostNewGame : Command<Done>
{
    public int Seed { get; set; }
    public int? StarCount { get; set; }
    public ushort Port { get; set; }
    public bool Sandbox { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Join through the multiplayer menu, up to the host's lobby; Address as typed into the join dialog.
public class JoinGame : Command<Done>
{
    public string Address { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Start from the lobby with its start button.
public class StartGame : Command<Done>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Back to the main menu: from the lobby with its cancel button, from the game through the escape menu.
public class LeaveGame : Command<Done>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Answers the message box on top with its first button, as a player confirms it; false when none is shown.
public class ClosePopup : Command<bool>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

public class GetSnapshot : Command<Snapshot>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Sends barrier Id through the host to every peer. A peer that reached it has processed all packets sent before.
public class SendBarrier : Command<Done>
{
    public int Id { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Highest barrier id this peer has reached.
public class GetBarrier : Command<int>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Errors logged since the last call.
public class TakeErrors : Command<List<string>>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Item counts the local player carries: inventory, delivery package, warper slot and hand.
public class GetInventory : Command<Dictionary<int, int>>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Buildings on the local planet by item id, without prebuilds.
public class GetBuildings : Command<Dictionary<int, int>>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Settings of the first station on the local planet, e.g. "slot 1 max" -> "1000".
public class GetStation : Command<Dictionary<string, string>>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Saves the running game under Name; false if the save failed.
public class SaveGame : Command<bool>
{
    public string Name { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Host the save Name through the multiplayer menu, as the load window's click does.
public class HostSavedGame : Command<Done>
{
    public string Name { get; set; }
    public ushort Port { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

public class Quit : Command<Done>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
