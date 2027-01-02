namespace NebulaModel.Packets.Planet;

public class PlanetShieldResponse
{
    public PlanetShieldResponse() { }

    public PlanetShieldResponse(int planetID)
    {
        PlanetID = planetID;
    }

    public int PlanetID { get; set; }
    public int GeneratorCount { get; set; }
    public long Energy { get; set; }
    public long EnergyMax { get; set; }
    public uint Coverage { get; set; }
    public uint Protection { get; set; }
    public long SurplusPerTick { get; set; } // spare power that can charge the shield
}
