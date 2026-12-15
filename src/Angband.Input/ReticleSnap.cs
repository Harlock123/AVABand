using Angband.Core.Geometry;

namespace Angband.Input;

/// <summary>
/// AVABand's own: where a flick of the right stick takes the aiming reticle. Of the spots (the monsters
/// that can be shot, or whatever look mode stops at), the one that best lies the way the stick points
/// from where the reticle is: within <see cref="ConeDegrees"/> of that line, nearer and straighter
/// ahead winning. Pure geometry, so it is testable without a controller.
/// </summary>
public static class ReticleSnap
{
    /// <summary>How far either side of the stick's line (in degrees) a spot may lie and still be chosen.</summary>
    public const double ConeDegrees = 50;

    /// <summary>
    /// The spot the way (<paramref name="x"/>, <paramref name="y"/>) points from <paramref name="from"/>
    /// (y down is positive, as on the map); null if none lies within the cone or the stick is centred.
    /// </summary>
    public static Loc? Next(Loc from, IEnumerable<Loc> spots, double x, double y)
    {
        var length = Math.Sqrt(x * x + y * y);
        if (length < 1e-6) return null;
        var cone = ConeDegrees * Math.PI / 180;
        Loc? best = null;
        var bestScore = double.MaxValue;
        foreach (var spot in spots)
        {
            if (spot == from) continue;
            double dx = spot.X - from.X, dy = spot.Y - from.Y;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            var cos = Math.Clamp((dx * x + dy * y) / (distance * length), -1, 1);
            var angle = Math.Acos(cos);
            if (angle > cone) continue;
            // Straight ahead counts most: a spot off to the side has to be much nearer to win.
            var score = distance * (1 + 2 * angle / cone);
            if (score < bestScore)
            {
                bestScore = score;
                best = spot;
            }
        }
        return best;
    }
}
