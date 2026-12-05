namespace NebulaScenarios.Contracts;

public class GetStatus : Command<Status>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

public class Quit : Command<Done>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
