using Barrowmaze.Core.Geomorphs;

namespace Barrowmaze.Rendering;

/// <summary>An arm end that nothing attaches to, drawn as a collapsed passage: a few stones against its end wall.</summary>
public sealed record CollapsedArm(int CellX, int CellY, Direction Side, LineSegment Edge, IReadOnlyList<IReadOnlyList<Point>> Stones);

/// <summary>Builds the rubble stones for a collapsed arm end. Pure geometry, in cells.</summary>
public static class Rubble
{
    // Stones in a local frame: u runs along the end wall (0..1), v goes into the cell from the wall.
    private static readonly (double U, double V)[][] Pattern =
    [
        [(0.08, 0.05), (0.30, 0.04), (0.34, 0.22), (0.14, 0.28), (0.05, 0.18)],
        [(0.38, 0.06), (0.62, 0.05), (0.66, 0.25), (0.45, 0.30), (0.36, 0.20)],
        [(0.70, 0.04), (0.92, 0.07), (0.94, 0.26), (0.74, 0.30), (0.67, 0.17)],
        [(0.18, 0.33), (0.40, 0.35), (0.42, 0.50), (0.22, 0.53), (0.14, 0.43)],
        [(0.50, 0.36), (0.70, 0.33), (0.77, 0.48), (0.58, 0.56), (0.47, 0.47)],
    ];

    /// <summary>Rubble for the end of the arm on cell (x, y) whose open end faces <paramref name="side"/>.</summary>
    public static CollapsedArm For(int x, int y, Direction side)
    {
        var edge = GeometryBuilder.Edge(x, y, side);
        var (nx, ny) = side.Opposite().Offset(); // into the cell
        bool mirror = ((x * 31 + y * 17) & 1) == 1; // vary the look from arm to arm, deterministically

        var stones = Pattern.Select(stone => (IReadOnlyList<Point>)stone.Select(p =>
        {
            double u = mirror ? 1 - p.U : p.U;
            return new Point(
                edge.From.X + (edge.To.X - edge.From.X) * u + nx * p.V,
                edge.From.Y + (edge.To.Y - edge.From.Y) * u + ny * p.V);
        }).ToList()).ToList();

        return new CollapsedArm(x, y, side, edge, stones);
    }
}

