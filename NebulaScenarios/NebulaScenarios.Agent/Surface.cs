#region

using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

// Points on the local planet relative to the local player, as the steps name them.
public static class Surface
{
    // In the player's tangent plane, so a few meters above the ground at larger distances.
    public static Vector3 Offset(float east, float north)
    {
        var position = GameMain.mainPlayer.position;
        return position + Maths.SphericalRotation(position, 0f) * new Vector3(east, 0f, north);
    }

    public static float[] ToArray(Vector3 point)
    {
        return [point.x, point.y, point.z];
    }
}
