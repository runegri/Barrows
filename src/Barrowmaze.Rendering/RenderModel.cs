using Barrowmaze.Core.Geomorphs;

namespace Barrowmaze.Rendering;

// All coordinates are in cells (1.0 = one 10' square), Y downward. Multiply by a cell size to draw.

public readonly record struct Point(double X, double Y)
{
    public override string ToString() => $"({X:0.###}, {Y:0.###})";
}

public abstract record Segment(Point From, Point To);

public sealed record LineSegment(Point From, Point To) : Segment(From, To);

/// <summary>A circular arc of at most 180°. Clockwise is as seen on screen (Y downward), like SVG's sweep flag.</summary>
public sealed record ArcSegment(Point From, Point To, Point Center, double Radius, bool Clockwise) : Segment(From, To);

public abstract record FloorShape;

/// <summary>A closed outline: the segments run end to end and the last one ends where the first starts.</summary>
public sealed record FloorPath(IReadOnlyList<Segment> Segments) : FloorShape;

public sealed record FloorCircle(Point Center, double Radius) : FloorShape;

/// <summary>
/// An exit. (CellX, CellY) is the cell outside the room where the marker was drawn;
/// EdgeFrom–EdgeTo is the room edge the exit passes through.
/// </summary>
public sealed record RenderExit(int CellX, int CellY, Direction Facing, ExitType Type, Point EdgeFrom, Point EdgeTo);

/// <summary>A burial niche, as a rectangle.</summary>
public sealed record AlcoveNiche(double X, double Y, double Width, double Height);

public sealed record Bounds(double X, double Y, double Width, double Height);

/// <summary>Everything needed to draw a geomorph, independent of any UI framework.</summary>
public sealed class RenderModel
{
    public required Geomorph Geomorph { get; init; }
    public required IReadOnlyList<FloorShape> FloorShapes { get; init; }

    /// <summary>Outline between floor and rock, including diagonal and curved walls. Exit edges are left open.</summary>
    public required IReadOnlyList<Segment> Walls { get; init; }

    /// <summary>Edges shared by two floor cells (the 10 ft grid), drawn faintly.</summary>
    public required IReadOnlyList<LineSegment> GridLines { get; init; }

    /// <summary>Lines through the middle of every floor cell (the 5 ft grid), drawn fainter still; clip to the floor.</summary>
    public required IReadOnlyList<LineSegment> HalfGridLines { get; init; }

    public required IReadOnlyList<RenderExit> Exits { get; init; }
    public required IReadOnlyList<AlcoveNiche> Alcoves { get; init; }
    public required Bounds Bounds { get; init; }
}
