using System;

namespace KellersCompass;

/// <summary>The compass maths, kept free of Unity types so that it can be tested outside the game.</summary>
public static class Heading
{
    private static readonly string[] Points = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

    /// <summary>
    /// Clockwise angle from north to the view direction, seen from above, in [0, 360).
    /// Uses the flat parts of both vectors: x is Unity's right, z is Unity's forward.
    /// Returns NaN when either one points straight up or down and so has no direction on the map.
    /// </summary>
    public static float Between(float northX, float northZ, float viewX, float viewZ)
    {
        const float tiny = 1e-8f;
        if (northX * northX + northZ * northZ < tiny || viewX * viewX + viewZ * viewZ < tiny) return float.NaN;
        double degrees = (Math.Atan2(viewX, viewZ) - Math.Atan2(northX, northZ)) * (180.0 / Math.PI);
        return Wrap((float)degrees);
    }

    public static float Wrap(float degrees)
    {
        float wrapped = degrees % 360f;
        if (wrapped < 0f) wrapped += 360f;
        return wrapped >= 360f ? 0f : wrapped; // Adding 360 to a tiny negative number rounds up to 360.
    }

    /// <summary>The whole-degree bearing to call out, 0 to 359.</summary>
    public static int Bearing(float heading) => (int)MathF.Round(Wrap(heading), MidpointRounding.AwayFromZero) % 360;

    /// <summary>Text for a mark on the strip: a compass point every 45 degrees, a number elsewhere.</summary>
    public static string Label(int degrees)
    {
        int d = ((degrees % 360) + 360) % 360;
        return d % 45 == 0 ? Points[d / 45] : d.ToString();
    }

    public static bool IsPoint(int degrees) => degrees % 45 == 0;
}
