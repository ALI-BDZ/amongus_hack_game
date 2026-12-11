using System;
using UnityEngine;

namespace ImposterPeek.Utilities;

/// <summary>
/// Plain C# math so we never depend on Unity engine methods that IL2CPP
/// may have stripped (Vector3.Distance, Mathf.Atan2, ...).
/// </summary>
internal static class GameMath
{
    public static float Distance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dy = a.y - b.y;
        float dz = a.z - b.z;
        return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    /// <summary>Compass label (N/NE/...) from a to b, using the map's XY plane.</summary>
    public static string CompassDirection(Vector3 from, Vector3 to)
    {
        double degrees = Math.Atan2(to.y - from.y, to.x - from.x) * 180.0 / Math.PI;
        double angle = (degrees + 360.0) % 360.0;

        string[] names = { "E", "NE", "N", "NW", "W", "SW", "S", "SE" };
        int index = (int)Math.Round(angle / 45.0) % 8;
        return names[index];
    }
}
