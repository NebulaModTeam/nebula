namespace NebulaModel.Packets.GameHistory;

public class DoodadPinPacket
{
    public DoodadPinPacket() { }

    public DoodadPinPacket(int doodadObjKey, int pin)
    {
        DoodadObjKey = doodadObjKey;
        Pin = pin;
    }

    public int DoodadObjKey { get; set; }
    public int Pin { get; set; }
}
