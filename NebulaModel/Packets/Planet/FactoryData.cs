namespace NebulaModel.Packets.Planet;

public class FactoryData
{
    public FactoryData() { }

    public FactoryData(int id, long gameTick, byte[] data, byte[] terrainModData)
    {
        PlanetId = id;
        GameTick = gameTick;
        BinaryData = data;
        TerrainModData = terrainModData;
    }

    public int PlanetId { get; set; }
    public long GameTick { get; set; }
    public byte[] BinaryData { get; set; }
    public byte[] TerrainModData { get; set; }
}
