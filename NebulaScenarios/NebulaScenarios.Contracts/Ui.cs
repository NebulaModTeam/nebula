namespace NebulaScenarios.Contracts;

// What the local player sees of the other players, to catch views left over from an earlier session.
public class Ui
{
    // TMPro and IMGUI views
    public int ChatWindows { get; set; }
    public int MinimapNames { get; set; }
    public int OtherPlayers { get; set; }
}

public class GetUi : Command<Ui>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
