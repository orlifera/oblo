namespace Oblo.Core;

public sealed record AppState
{
    public bool On { get; init; } = true;
    /// null follows the day.
    public double? Depth { get; init; }
    public bool Fish { get; init; } = true;
    public bool Gauge { get; init; }
    public bool Still { get; init; } = true;

    /// How deep the sea is at an hour of the day, and how light. A depth picked by hand is lit as if by day.
    public (double Metres, double Light) At(double hour) => Depth is { } d ? (Dive.Within(d), Math.Max(0.25, 1 - Dive.Within(d) / 60)) : Dive.At(hour);
}

/// The dive that takes a day: up in the shallows in the morning, deep at night, and back up before dawn.
public static class Dive
{
    public const double Least = 3, Most = 45;
    static readonly (double Hour, double Metres, double Light)[] points = [(0, 45, 0.12), (4, 38, 0.12), (6.5, 6, 0.6), (9, 4, 1), (13, 11, 1), (17, 21, 0.85), (20, 34, 0.4), (22, 43, 0.15), (24, 45, 0.12)];

    public static double Within(double metres) => double.IsFinite(metres) ? Math.Clamp(metres, Least, Most) : Least;
    public static (double Metres, double Light) At(double hour)
    {
        var h = Math.Clamp(hour, 0, 24); int k = Array.FindLastIndex(points, p => p.Hour <= h);
        if (k + 1 >= points.Length) return (points[k].Metres, points[k].Light);
        var (a, b) = (points[k], points[k + 1]); double x = (h - a.Hour) / (b.Hour - a.Hour), t = x * x * (3 - 2 * x);
        return (a.Metres + (b.Metres - a.Metres) * t, a.Light + (b.Light - a.Light) * t);
    }
    public static double Hour(DateTime d) => d.TimeOfDay.TotalHours;
}

public static class Pace
{
    /// Pictures a second: 20 on the mains, 12 on the battery. 0 is a still sea, drawn anew every half minute.
    /// Without a graphics card the processor does all the work, so it gets two.
    public static double Rate(bool onBattery, bool saver, bool still, bool noAnimations, bool noCard) => noAnimations || (saver && still) ? 0 : noCard ? 2 : onBattery ? 12 : 20;
}

/// A rectangle in real pixels.
public readonly record struct Box(int Left, int Top, int Right, int Bottom)
{
    public long Area => Right > Left && Bottom > Top ? (long)(Right - Left) * (Bottom - Top) : 0;
    /// What is left of this one after taking the other away: up to four pieces.
    public IEnumerable<Box> Without(Box o)
    {
        int l = Math.Max(Left, o.Left), t = Math.Max(Top, o.Top), r = Math.Min(Right, o.Right), b = Math.Min(Bottom, o.Bottom);
        if (l >= r || t >= b) return [this];
        return new[] { this with { Bottom = t }, this with { Top = b }, new Box(Left, t, l, b), new Box(r, t, Right, b) }.Where(x => x.Area > 0);
    }
    /// Whether windows leave nothing of this area in sight, together or alone. A gap as thin as the one between two
    /// windows side by side doesn't count.
    public bool HiddenBy(IEnumerable<Box> windows)
    {
        List<Box> free = [this]; var enough = Area / 200;
        foreach (var w in windows) { free = free.SelectMany(f => f.Without(w)).ToList(); if (free.Sum(f => f.Area) <= enough) return true; }
        return false;
    }
}
