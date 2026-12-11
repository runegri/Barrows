using Barrowmaze.Core.Geomorphs;

namespace Barrowmaze.Rendering;

/// <summary>Turns a geomorph into drawable geometry. Pure C#: no UI framework.</summary>
public static class GeometryBuilder
{
    private const double NicheDepth = 0.45;
    private const double NicheWidth = 0.7;
    private const double NicheInset = 0.08;

    /// <summary>Builds the geometry, turned clockwise by 0, 90, 180 or 270 degrees.</summary>
    public static RenderModel Build(Geomorph geomorph, int rotation = 0)
    {
        ArgumentNullException.ThrowIfNull(geomorph);
        if (rotation is not (0 or 90 or 180 or 270))
            throw new ArgumentOutOfRangeException(nameof(rotation), rotation, "Rotation must be 0, 90, 180 or 270 degrees.");

        var g = geomorph.Rotate(rotation / 90);
        var cells = g.Cells.ToDictionary(c => (c.X, c.Y));

        bool Covers(int x, int y, Direction side) => cells.TryGetValue((x, y), out var c) && c.Shape.CoversSide(side);

        var exitEdges = g.Exits.Select(e => (e.X, e.Y, e.Facing)).ToHashSet();

        var floor = new List<FloorShape>();
        var walls = new List<Segment>();
        var grid = new List<LineSegment>();
        var halfGrid = new List<LineSegment>();
        var alcoves = new List<AlcoveNiche>();

        foreach (var cell in g.Cells)
        {
            if (!g.Circular)
            {
                var (outline, closing) = Outline(cell);
                floor.Add(new FloorPath(outline));
                if (closing is not null) walls.Add(closing);
            }

            foreach (var side in Enum.GetValues<Direction>())
            {
                if (!cell.Shape.CoversSide(side)) continue;
                var (dx, dy) = side.Offset();
                bool shared = Covers(cell.X + dx, cell.Y + dy, side.Opposite());

                if (shared)
                {
                    // Each shared edge belongs to two cells; record it once, from the west / north cell.
                    if (side is Direction.East or Direction.South)
                        grid.Add(Edge(cell.X, cell.Y, side));
                }
                else if (!g.Circular && !exitEdges.Contains((cell.X, cell.Y, side)))
                {
                    walls.Add(Edge(cell.X, cell.Y, side));
                }
            }

            halfGrid.AddRange(HalfLines(cell.X, cell.Y));

            if (cell.Shape == CellShape.Alcove && !g.Circular)
                alcoves.Add(Niche(cell, Covers, (x, y) => cells.TryGetValue((x, y), out var n) && n.Shape != CellShape.Alcove));
        }

        if (g.Circular)
        {
            var (center, radius) = InscribedCircle(g);
            floor.Add(new FloorCircle(center, radius));
            var top = new Point(center.X, center.Y - radius);
            var bottom = new Point(center.X, center.Y + radius);
            walls.Add(new ArcSegment(top, bottom, center, radius, Clockwise: true));
            walls.Add(new ArcSegment(bottom, top, center, radius, Clockwise: true));
        }

        var exits = g.Exits.Select(e =>
        {
            var (dx, dy) = e.Facing.Offset();
            var edge = Edge(e.X, e.Y, e.Facing);
            return new RenderExit(e.X + dx, e.Y + dy, e.Facing, e.Type, edge.From, edge.To);
        }).ToList();

        return new RenderModel
        {
            Geomorph = g,
            FloorShapes = floor,
            Walls = walls,
            GridLines = grid,
            HalfGridLines = halfGrid,
            Exits = exits,
            Alcoves = alcoves,
            Bounds = new Bounds(0, 0, g.Width, g.Height),
        };
    }

    /// <summary>The edge on one side of a cell, running clockwise around the cell.</summary>
    public static LineSegment Edge(int x, int y, Direction side) => side switch
    {
        Direction.North => new(new(x, y), new(x + 1, y)),
        Direction.East => new(new(x + 1, y), new(x + 1, y + 1)),
        Direction.South => new(new(x + 1, y + 1), new(x, y + 1)),
        Direction.West => new(new(x, y + 1), new(x, y)),
        _ => throw new ArgumentOutOfRangeException(nameof(side)),
    };

    /// <summary>The floor outline of a cell, and the diagonal or curved wall that replaces a missing corner.</summary>
    private static (IReadOnlyList<Segment> Outline, Segment? Closing) Outline(Cell cell)
    {
        Point[] corners =
        [
            new(cell.X, cell.Y),         // NW
            new(cell.X + 1, cell.Y),     // NE
            new(cell.X + 1, cell.Y + 1), // SE
            new(cell.X, cell.Y + 1),     // SW
        ];

        if (cell.Shape.MissingCorner() is not { } missing)
            return ([.. Enumerable.Range(0, 4).Select(i => new LineSegment(corners[i], corners[(i + 1) % 4]))], null);

        int m = (int)missing;
        var a = corners[(m + 1) % 4];
        var opposite = corners[(m + 2) % 4];
        var b = corners[(m + 3) % 4];

        Segment closing = cell.Shape.IsRound()
            ? new ArcSegment(b, a, opposite, 1, IsClockwise(b, a, opposite))
            : new LineSegment(b, a);

        return ([new LineSegment(a, opposite), new LineSegment(opposite, b), closing], closing);
    }

    /// <summary>Short arc from <paramref name="from"/> to <paramref name="to"/> around <paramref name="center"/>: clockwise on screen?</summary>
    private static bool IsClockwise(Point from, Point to, Point center)
    {
        double ax = from.X - center.X, ay = from.Y - center.Y;
        double bx = to.X - center.X, by = to.Y - center.Y;
        return ax * by - ay * bx > 0; // positive cross product is clockwise when Y points down
    }

    private static (Point Center, double Radius) InscribedCircle(Geomorph g)
    {
        int minX = g.Cells.Min(c => c.X), maxX = g.Cells.Max(c => c.X) + 1;
        int minY = g.Cells.Min(c => c.Y), maxY = g.Cells.Max(c => c.Y) + 1;
        return (new Point((minX + maxX) / 2.0, (minY + maxY) / 2.0), Math.Min(maxX - minX, maxY - minY) / 2.0);
    }

    /// <summary>
    /// A niche against the alcove cell's rock side, facing into the room: the side opposite a non-alcove
    /// floor cell is preferred, so a corner alcove in a row of alcoves lines up with the others.
    /// </summary>
    private static AlcoveNiche Niche(Cell cell, Func<int, int, Direction, bool> covers, Func<int, int, bool> isRoomFloor)
    {
        var sides = new[] { Direction.North, Direction.South, Direction.West, Direction.East };
        var ordered = sides
            .OrderByDescending(side =>
            {
                var (ox, oy) = side.Opposite().Offset();
                return isRoomFloor(cell.X + ox, cell.Y + oy);
            })
            .ToList();

        foreach (var side in ordered)
        {
            var (dx, dy) = side.Offset();
            if (covers(cell.X + dx, cell.Y + dy, side.Opposite())) continue;

            return NicheAgainst(cell.X, cell.Y, side);
        }
        return new(cell.X + 0.25, cell.Y + 0.25, 0.5, 0.5);
    }

    /// <summary>The 5 ft lines of cell (x, y): one across and one down through its middle, edge to edge.</summary>
    public static IEnumerable<LineSegment> HalfLines(int x, int y)
    {
        yield return new LineSegment(new Point(x + 0.5, y), new Point(x + 0.5, y + 1));
        yield return new LineSegment(new Point(x, y + 0.5), new Point(x + 1, y + 0.5));
    }

    /// <summary>A burial niche in cell (x, y) against its <paramref name="side"/> wall.</summary>
    public static AlcoveNiche NicheAgainst(int x, int y, Direction side)
    {
        double across = (1 - NicheWidth) / 2;
        return side switch
        {
            Direction.North => new(x + across, y + NicheInset, NicheWidth, NicheDepth),
            Direction.South => new(x + across, y + 1 - NicheInset - NicheDepth, NicheWidth, NicheDepth),
            Direction.West => new(x + NicheInset, y + across, NicheDepth, NicheWidth),
            _ => new(x + 1 - NicheInset - NicheDepth, y + across, NicheDepth, NicheWidth),
        };
    }
}
