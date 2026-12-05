namespace NebulaScenarios.Contracts;

public interface ICommandHandler
{
    Status Handle(GetStatus command);
    Done Handle(HostNewGame command);
    Done Handle(JoinGame command);
    Done Handle(StartGame command);
    Done Handle(LeaveGame command);
    Done Handle(Quit command);
}
