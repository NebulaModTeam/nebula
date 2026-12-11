#region

using System.Collections.Generic;

#endregion

namespace NebulaScenarios.Contracts;

// One player as a peer sees it.
public class PlayerView
{
    public string Name { get; set; }
    // 0 in space
    public int PlanetId { get; set; }
    // 0 outside every star's range
    public int StarId { get; set; }
    // On the planet, [x, y, z] in its frame
    public float[] Position { get; set; }
    // [x, y, z] in the universe
    public double[] UPosition { get; set; }
    // Meters per second the player moves in the universe, by its planet or on its own; two views of it differ by that per second of delay.
    public double Speed { get; set; }
    public bool Alive { get; set; }
    public bool Warping { get; set; }
    // Hash of the mecha's applied appearance
    public string Appearance { get; set; }
}

// The local player and every other player as this peer shows them.
public class PlayerViews
{
    public PlayerView Local { get; set; }
    public List<PlayerView> Others { get; set; } = [];
    // The others as the game logic holds them, e.g. for enemies to target (CombatManager.Players)
    public List<PlayerView> Logic { get; set; } = [];
}

public class GetPlayers : Command<PlayerViews>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

public class ChatLine
{
    public string Type { get; set; }
    public string User { get; set; }
    public string Text { get; set; }
}

// Chat messages this peer received or wrote since the last call.
public class TakeChat : Command<List<ChatLine>>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// What the local mecha holds that belongs to its player alone.
public class MechaState
{
    public double CoreEnergy { get; set; }
    public double CoreEnergyCap { get; set; }
    // Energy of the fuel burning now
    public double ReactorEnergy { get; set; }
    // Items in the fuel chamber
    public int Fuel { get; set; }
    public int IdleDrones { get; set; }
    public int Drones { get; set; }
}

public class GetMecha : Command<MechaState>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
