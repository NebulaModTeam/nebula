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
    // 0 outside every star's range
    public int LocalStarId { get; set; }
    public bool Warping { get; set; }
    public bool Sandbox { get; set; }
    // Fast travel under way
    public bool Travelling { get; set; }
    // What the flight of FlyTo does now, null when none is under way
    public string Flight { get; set; }
    // Walk, Drift (on water), Fly or Sail
    public string Movement { get; set; }
    // Astro the navigation indicator points to, 0 for none
    public int Indicator { get; set; }
    // [x, y, z] of the local player on the local planet
    public float[] Position { get; set; }
    // Host only: clients in the lobby or loading, and clients fully in the game
    public int Joining { get; set; }
    public int Connected { get; set; }
    public int HandItem { get; set; }
    // Active build tool type, e.g. BuildTool_Click
    public string Tool { get; set; }
    // Station whose window shows its settings; 0 while closed, and on a client until the host's data arrived
    public int StationWindow { get; set; }
    // Title of the message box on top, null when none is shown
    public string Popup { get; set; }
}
