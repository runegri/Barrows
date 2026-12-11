using System.Globalization;
using System.Text;

namespace Barrowmaze.Rendering;

/// <summary>Writes segments as SVG path data, scaled from cells to pixels.</summary>
public static class SvgPath
{
    /// <summary>Path data for separate segments (each starts with a move), e.g. walls or grid lines.</summary>
    public static string Segments(IEnumerable<Segment> segments, double scale)
    {
        var sb = new StringBuilder();
        foreach (var segment in segments)
        {
            Move(sb, segment.From, scale);
            Draw(sb, segment, scale);
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>Path data for a closed outline.</summary>
    public static string Closed(IReadOnlyList<Segment> outline, double scale)
    {
        if (outline.Count == 0) return "";
        var sb = new StringBuilder();
        Move(sb, outline[0].From, scale);
        foreach (var segment in outline) Draw(sb, segment, scale);
        sb.Append('Z');
        return sb.ToString();
    }

    public static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static void Move(StringBuilder sb, Point p, double scale) =>
        sb.Append('M').Append(Number(p.X * scale)).Append(' ').Append(Number(p.Y * scale)).Append(' ');

    private static void Draw(StringBuilder sb, Segment segment, double scale)
    {
        var to = segment.To;
        switch (segment)
        {
            case ArcSegment arc:
                var r = Number(arc.Radius * scale);
                sb.Append('A').Append(r).Append(' ').Append(r).Append(" 0 0 ").Append(arc.Clockwise ? '1' : '0').Append(' ');
                break;
            default:
                sb.Append('L');
                break;
        }
        sb.Append(Number(to.X * scale)).Append(' ').Append(Number(to.Y * scale)).Append(' ');
    }
}
