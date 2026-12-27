namespace NebulaScenarios.Contracts;

// Runs Verb with Args of a mod's scenario probe: its public static `string Run(string verb, string args)` on the class
// Type (full name) of any loaded plugin.
public class AskMod : Command<string>
{
    public string Type { get; set; }
    public string Verb { get; set; }
    public string Args { get; set; } = "";

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
