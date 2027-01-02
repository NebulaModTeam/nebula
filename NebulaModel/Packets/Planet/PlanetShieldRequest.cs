namespace NebulaModel.Packets.Planet;

// Client asks for the shield of a planet whose factory it has not loaded
public class PlanetShieldRequest
{
    public PlanetShieldRequest() { }

    public PlanetShieldRequest(int planetID)
    {
        PlanetID = planetID;
    }

    public int PlanetID { get; set; }
}
