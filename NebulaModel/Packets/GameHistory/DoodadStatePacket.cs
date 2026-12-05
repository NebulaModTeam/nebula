namespace NebulaModel.Packets.GameHistory;

public class DoodadStatePacket
{
    public DoodadStatePacket() { }

    public DoodadStatePacket(int doodadObjKey, int protoId, long decorationReadyTick)
    {
        DoodadObjKey = doodadObjKey;
        ProtoId = protoId;
        DecorationReadyTick = decorationReadyTick;
    }

    public int DoodadObjKey { get; set; }
    public int ProtoId { get; set; }
    public long DecorationReadyTick { get; set; }
}
