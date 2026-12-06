namespace NebulaScenarios;

public static class Compass
{
    // e.g. 8 m "west" -> (-8, 0)
    public static (float East, float North) Offset(int meters, string direction)
    {
        return direction switch
        {
            "east" => (meters, 0),
            "west" => (-meters, 0),
            "north" => (0, meters),
            "south" => (0, -meters),
            _ => throw new ArgumentException($"Unknown direction {direction}")
        };
    }
}
