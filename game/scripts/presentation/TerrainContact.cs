using System;
using Godot;
using TokisanGames;

namespace OpenVTBattalion.Presentation;

public readonly record struct TerrainSupport(double Height, double Grade, double Slope, double Depth);

public sealed class TerrainContact(Terrain3D terrain, double climbLimit, double waterLimit, double waterElevation)
{
    private const float ProbeSpacing = 0.5f;
    internal const int ProbeCount = 13 * 13;
    private readonly Terrain3DData _data = terrain.Data;
    private readonly double _minClimbNormalY = Math.Cos((climbLimit + 0.001) * Math.PI / 180);

    public bool Sample(Vector3 position, double heading, out TerrainSupport support, out string reason) =>
        Sample(position, heading, out support, out reason, default);

    internal bool Sample(Vector3 position, double heading, out TerrainSupport support, out string reason,
        Span<double> heights, Vector3? travel = null)
    {
        support = default;
        double highest = double.NegativeInfinity, minNormalY = 1, deepest = 0;
        Vector3 centerNormal = default;
        int index = 0;
        var basis = new Basis(Vector3.Up, -(float)(heading * Math.PI / 180));
        for (int z = -6; z <= 6; z++)
        for (int x = -6; x <= 6; x++)
        {
            var point = position + basis * new Vector3(x * ProbeSpacing, 0, z * ProbeSpacing);
            if (!Point(point, out double height, out var normal))
            {
                reason = "Missing, hole or nonfinite terrain support";
                return false;
            }
            if (travel is { } motion)
            {
                if (waterElevation - height > waterLimit + 0.0001 && height < heights[index] - 0.0001)
                {
                    reason = $"Deep water: limit {waterLimit:F1} m; steer or retreat toward shallower ground";
                    return false;
                }
                if (normal.Y < _minClimbNormalY && normal.X * motion.X + normal.Z * motion.Z < -0.0001)
                {
                    reason = $"Uphill slope exceeds {climbLimit:F1} degrees; steer or reverse downhill";
                    return false;
                }
            }
            if (!heights.IsEmpty) heights[index++] = height;
            if (x == 0 && z == 0) centerNormal = normal;
            highest = Math.Max(highest, height);
            minNormalY = Math.Min(minNormalY, normal.Y);
            deepest = Math.Max(deepest, waterElevation - height);
        }
        double slope = Math.Acos(minNormalY) * 180 / Math.PI;
        var forward = -basis.Z;
        double rise = -(centerNormal.X * forward.X + centerNormal.Z * forward.Z) / centerNormal.Y;
        support = new(highest, Math.Atan(rise) * 180 / Math.PI, slope, deepest);
        reason = "";
        return true;
    }

    public bool Sweep(Vector3 from, Vector3 to, double fromHeading, double toHeading,
        out TerrainSupport target, out string reason)
    {
        Span<double> heights = stackalloc double[ProbeCount];
        if (!Sample(from, fromHeading, out target, out reason, heights)) return false;
        return SweepFromSample(from, to, fromHeading, toHeading, heights, ref target, out reason);
    }

    // Each probe compares against its previous height before replacing it for the next sweep step.
    internal bool SweepFromSample(Vector3 from, Vector3 to, double fromHeading, double toHeading,
        Span<double> heights, ref TerrainSupport target, out string reason)
    {
        reason = "";
        if (from == to && fromHeading == toHeading) return true;
        double turn = Mathf.Wrap(toHeading - fromHeading, -180, 180);
        int steps = Math.Max(1, (int)Math.Ceiling((from.DistanceTo(to) + Math.Abs(turn) * Math.PI / 180 * 4.25) / 0.25));
        var previous = from;
        for (int i = 1; i <= steps; i++)
        {
            float fraction = (float)i / steps;
            var position = i == steps ? to : from.Lerp(to, fraction);
            double heading = i == steps ? toHeading : fromHeading + turn * fraction;
            if (!Sample(position, heading, out target, out reason, heights, position - previous)) return false;
            previous = position;
        }
        return true;
    }

    private bool Point(Vector3 point, out double height, out Vector3 normal)
    {
        height = _data.GetSurfaceHeight(point);
        normal = _data.GetNormal(point);
        if (!double.IsFinite(height) || !normal.IsFinite() || normal.LengthSquared() < 0.5f || normal.Y <= 0.001f)
            return false;
        normal = normal.Normalized();
        return true;
    }
}
