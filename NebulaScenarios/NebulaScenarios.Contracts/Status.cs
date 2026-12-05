namespace NebulaScenarios.Contracts;

public enum Phase
{
    Starting,
    Menu,
    Lobby,
    Loading,
    InGame
}

public enum Role
{
    None,
    Host,
    Client
}

public class Status
{
    public string Name { get; set; }
    public Phase Phase { get; set; }
    public Role Role { get; set; }
    public int LocalPlanetId { get; set; }
}
