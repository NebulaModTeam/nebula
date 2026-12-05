namespace NebulaScenarios.Contracts;

public interface ICommandHandler
{
    Status Handle(GetStatus command);
    Done Handle(Quit command);
}
