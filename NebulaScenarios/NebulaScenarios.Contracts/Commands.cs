namespace NebulaScenarios.Contracts;

public class GetStatus : Command<Status>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Host a new game through the multiplayer menu, up to its lobby.
public class HostNewGame : Command<Done>
{
    public int Seed { get; set; }
    public int StarCount { get; set; }
    public ushort Port { get; set; }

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

public class Quit : Command<Done>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
