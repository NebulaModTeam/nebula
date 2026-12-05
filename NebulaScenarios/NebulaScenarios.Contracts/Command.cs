namespace NebulaScenarios.Contracts;

// A request from the runner to one agent. Accept() binds each command to its ICommandHandler overload,
// so a command without a handler in the agent does not compile.
public abstract class Command
{
    public abstract object Accept(ICommandHandler handler);
}

public abstract class Command<TResult> : Command;

// Result of commands that only trigger something; the runner then polls GetStatus.
public class Done;
