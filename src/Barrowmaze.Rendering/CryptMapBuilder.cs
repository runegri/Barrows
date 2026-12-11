using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Layout;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Rendering;

/// <summary>One chamber on the map: its floor (for highlighting) and where its number goes.</summary>
public sealed record MapTile(int ChamberNumber, string Name, IReadOnlyList<FloorShape> Floor, Point LabelAt);

/// <summary>Everything needed to draw a whole crypt map. Coordinates are in cells, like <see cref="RenderModel"/>.</summary>
public sealed class MapRenderModel
{
    public required IReadOnlyList<MapTile> Tiles { get; init; }
    public required IReadOnlyList<FloorShape> CorridorFloors { get; init; }
    public required IReadOnlyList<Segment> Walls { get; init; }
    public required IReadOnlyList<LineSegment> GridLines { get; init; }

    /// <summary>The 5 ft lines through the middle of every floor cell; clip to the floor.</summary>
    public required IReadOnlyList<LineSegment> HalfGridLines { get; init; }

    /// <summary>Exits still to draw: entrance stairs, doors, and open exits that lead nowhere yet.</summary>
    public required IReadOnlyList<RenderExit> Exits { get; init; }

    public required IReadOnlyList<AlcoveNiche> Alcoves { get; init; }

    /// <summary>
    /// Wall edges that hold a secret door. They are also in <see cref="Walls"/>, so leaving out the marker
    /// (as the image export does) shows a plain wall.
    /// </summary>
    public required IReadOnlyList<LineSegment> SecretDoors { get; init; }

    /// <summary>Unused arm ends drawn as collapsed passages.</summary>
    public required IReadOnlyList<CollapsedArm> CollapsedArms { get; init; }

    /// <summary>The map area, with a one-cell margin.</summary>
    public required Bounds Bounds { get; init; }

    public IEnumerable<FloorShape> AllFloor => Tiles.SelectMany(t => t.Floor).Concat(CorridorFloors);
}

/// <summary>Turns a crypt layout into drawable geometry: every tile, the corridors between them and the doors.</summary>
public static class CryptMapBuilder
{
    public static MapRenderModel Build(Crypt crypt) =>
        Build(crypt.Layout ?? throw new InvalidOperationException($"Crypt {crypt.Seed} has no layout."));

    public static MapRenderModel Build(CryptLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        // Edges where a corridor meets a tile: (cell, side) seen from the tile.
        var attachEdges = layout.Connections.ToDictionary(c => (c.AttachCell, c.AttachSide));
        var exitEdges = layout.Connections.ToDictionary(c => (c.ExitCell, c.ExitSide));

        var tiles = new List<MapTile>();
        var walls = new List<Segment>();
        var grid = new List<LineSegment>();
        var halfGrid = new List<LineSegment>();
        var exits = new List<RenderExit>();
        var alcoves = new List<AlcoveNiche>();
        var secret = new List<LineSegment>();
        var collapsed = new List<CollapsedArm>();

        foreach (var placed in layout.Placements)
        {
            var model = GeometryBuilder.Build(placed.Geomorph);
            double ox = placed.OffsetX, oy = placed.OffsetY;

            var floor = model.FloorShapes.Select(f => Move(f, ox, oy)).ToList();
            var tileWalls = model.Walls.Select(w => Move(w, ox, oy)).ToList();
            if (placed.Geomorph.Circular)
                tileWalls = OpenRoundWall(floor.OfType<FloorCircle>().Single(), OpenEdgesOf(placed.ChamberNumber, layout), floor);

            foreach (var moved in tileWalls)
            {
                // The attached tile's wall opens onto the passage; a door at this end is added below.
                if (moved is LineSegment line && AttachEdgeOf(line, attachEdges) is not null) continue;
                walls.Add(moved);
            }

            grid.AddRange(model.GridLines.Select(g => (LineSegment)Move(g, ox, oy)));
            halfGrid.AddRange(model.HalfGridLines.Select(g => (LineSegment)Move(g, ox, oy)));
            alcoves.AddRange(model.Alcoves.Select(a => a with { X = a.X + ox, Y = a.Y + oy }));

            foreach (var exit in model.Exits)
            {
                var moved = Move(exit, placed.OffsetX, placed.OffsetY);
                var cell = new GridCell(moved.CellX, moved.CellY).Step(moved.Facing.Opposite());
                var by = exitEdges.GetValueOrDefault((cell, moved.Facing));
                bool connected = by is not null || attachEdges.ContainsKey((cell, moved.Facing));
                // Connected open exits become part of the corridor; unused ones are walled off and get an
                // alcove or rubble below (layout.ArmEnds). Stairs are always drawn, and so are doors, unless
                // the door was moved to the start of its passage (this end is then open) or is secret.
                if (moved.Type == ExitType.Open)
                {
                    if (!connected) walls.Add(GeometryBuilder.Edge(cell.X, cell.Y, moved.Facing));
                    continue;
                }
                if (moved.Type == ExitType.Door && by is { Type: ConnectionType.Door })
                {
                    if (by.DoorAt == DoorEnd.Attach) continue;
                    if (by.SecretDoor)
                    {
                        // Seen from the attached chamber (the side explorers come from) the passage is a dead end:
                        // a burial alcove against the secret door makes it an ordinary alcove.
                        AddSecretDoor(GeometryBuilder.Edge(cell.X, cell.Y, moved.Facing), walls, secret);
                        var front = by.Corridor[^1];
                        if (by.HidingAlcove) alcoves.Add(GeometryBuilder.NicheAgainst(front.X, front.Y, moved.Facing.Opposite()));
                        continue;
                    }
                }
                exits.Add(moved);
            }

            tiles.Add(new MapTile(placed.ChamberNumber, placed.Geomorph.Name, floor, LabelPoint(placed)));
        }

        // Doors at the start of a passage, in the attached tile's wall (or across its open exit, when the passage
        // attaches to one). Added per connection, since an open exit has no wall edge on the tile to replace.
        foreach (var connection in layout.Connections)
        {
            var edge = GeometryBuilder.Edge(connection.AttachCell.X, connection.AttachCell.Y, connection.AttachSide);
            if (SecretAtAttach(connection))
            {
                // In the attached chamber's own wall, which explorers see from inside that chamber: a burial alcove
                // in the chamber, against the door, hides it among the chamber's other alcoves. (Not in the passage
                // behind it, which is only reached through the door.)
                AddSecretDoor(edge, walls, secret);
                if (connection.HidingAlcove && NeedsNiche(layout.Placement(connection.ToChamber), connection.AttachCell))
                    alcoves.Add(GeometryBuilder.NicheAgainst(connection.AttachCell.X, connection.AttachCell.Y, connection.AttachSide));
            }
            else if (DoorAtAttach(connection))
            {
                // The door marker draws the wall across the opening.
                var first = connection.Corridor[0];
                exits.Add(new RenderExit(first.X, first.Y, connection.AttachSide, ExitType.Door, edge.From, edge.To));
            }
        }

        // Unused arm ends: a burial alcove (the same niche as alcoves in rooms) or rubble.
        foreach (var end in layout.ArmEnds)
        {
            if (end.Kind == ArmEndKind.BurialAlcove) alcoves.Add(GeometryBuilder.NicheAgainst(end.Cell.X, end.Cell.Y, end.Side));
            else collapsed.Add(Rubble.For(end.Cell.X, end.Cell.Y, end.Side));
        }

        var corridorFloors = new List<FloorShape>();
        foreach (var connection in layout.Connections)
        {
            AddCorridor(connection, corridorFloors, walls, grid);
            foreach (var cell in connection.Corridor) halfGrid.AddRange(GeometryBuilder.HalfLines(cell.X, cell.Y));
        }

        var b = layout.Bounds;
        return new MapRenderModel
        {
            Tiles = tiles,
            CorridorFloors = corridorFloors,
            Walls = walls,
            GridLines = grid,
            HalfGridLines = halfGrid,
            Exits = exits,
            Alcoves = alcoves,
            SecretDoors = secret,
            CollapsedArms = collapsed,
            Bounds = new Bounds(b.MinX - 1, b.MinY - 1, b.Width + 2, b.Height + 2),
        };
    }

    private static Connection? AttachEdgeOf(LineSegment wall, Dictionary<(GridCell, Direction), Connection> attachEdges)
    {
        foreach (var ((cell, side), connection) in attachEdges)
        {
            var edge = GeometryBuilder.Edge(cell.X, cell.Y, side);
            if (edge == wall) return connection;
        }
        return null;
    }

    /// <summary>Edges of a chamber's wall where a passage opens into it with no door.</summary>
    private static List<LineSegment> OpenEdgesOf(int chamber, CryptLayout layout) =>
    [
        .. layout.Connections.Where(c => c.ToChamber == chamber && !DoorAtAttach(c))
            .Select(c => GeometryBuilder.Edge(c.AttachCell.X, c.AttachCell.Y, c.AttachSide)),
        .. layout.Connections.Where(c => c.FromChamber == chamber && !DoorAtExit(c))
            .Select(c => GeometryBuilder.Edge(c.ExitCell.X, c.ExitCell.Y, c.ExitSide)),
    ];

    /// <summary>
    /// The wall of a round chamber, with a gap where each open passage meets it. A passage edge touches the circle
    /// only at its middle, so the gap runs between the points where the passage's side walls, carried on, cross the
    /// circle; short walls join those points to the passage, and a floor strip fills the sliver between.
    /// Doors need no gap: their marker is drawn across the edge.
    /// </summary>
    private static List<Segment> OpenRoundWall(FloorCircle circle, List<LineSegment> openings, List<FloorShape> floor)
    {
        var (c, r) = (circle.Center, circle.Radius);
        Point At(double angle) => new(c.X + r * Math.Cos(angle), c.Y + r * Math.Sin(angle));
        static double Norm(double a) => ((a % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI);

        var walls = new List<Segment>();
        var gaps = new List<(double Start, double Length)>();
        foreach (var edge in openings)
        {
            bool horizontal = edge.From.Y == edge.To.Y;
            // Where the line through each end of the edge, square to it, crosses the circle on the edge's side.
            Point Cross(Point p)
            {
                if (horizontal)
                {
                    double h = Math.Sqrt(Math.Max(0, r * r - (p.X - c.X) * (p.X - c.X)));
                    return new Point(p.X, p.Y < c.Y ? c.Y - h : c.Y + h);
                }
                double w = Math.Sqrt(Math.Max(0, r * r - (p.Y - c.Y) * (p.Y - c.Y)));
                return new Point(p.X < c.X ? c.X - w : c.X + w, p.Y);
            }

            var (a, b) = (Cross(edge.From), Cross(edge.To));
            walls.Add(new LineSegment(edge.From, a));
            walls.Add(new LineSegment(edge.To, b));
            floor.Add(new FloorPath([new LineSegment(edge.From, edge.To), new LineSegment(edge.To, b), new LineSegment(b, a), new LineSegment(a, edge.From)]));

            double angleA = Norm(Math.Atan2(a.Y - c.Y, a.X - c.X)), angleB = Norm(Math.Atan2(b.Y - c.Y, b.X - c.X));
            double length = Norm(angleB - angleA);
            gaps.Add(length <= Math.PI ? (angleA, length) : (angleB, Norm(angleA - angleB)));
        }

        if (gaps.Count == 0)
        {
            walls.Add(new ArcSegment(At(-Math.PI / 2), At(Math.PI / 2), c, r, Clockwise: true));
            walls.Add(new ArcSegment(At(Math.PI / 2), At(-Math.PI / 2), c, r, Clockwise: true));
            return walls;
        }

        // Clockwise (on screen) from the end of each gap to the start of the next, in pieces of at most 180°.
        gaps.Sort((x, y) => x.Start.CompareTo(y.Start));
        for (int i = 0; i < gaps.Count; i++)
        {
            double from = gaps[i].Start + gaps[i].Length;
            double to = gaps[(i + 1) % gaps.Count].Start;
            double span = Norm(to - from);
            if (gaps.Count == 1) span = 2 * Math.PI - gaps[0].Length;
            int pieces = (int)Math.Ceiling(span / (Math.PI * 0.99));
            for (int k = 0; k < pieces; k++)
                walls.Add(new ArcSegment(At(from + span * k / pieces), At(from + span * (k + 1) / pieces), c, r, Clockwise: true));
        }
        return walls;
    }

    /// <summary>A door (secret or not) at the start of the passage, in the attached chamber's wall.</summary>
    private static bool DoorAtAttach(Connection c) =>
        c.Type == ConnectionType.Secret || (c.Type == ConnectionType.Door && c.DoorAt == DoorEnd.Attach);

    /// <summary>A door (secret or not) at the far end of the passage, in the new chamber's wall.</summary>
    private static bool DoorAtExit(Connection c) =>
        c.ExitType == ExitType.Door && !(c.Type == ConnectionType.Door && c.DoorAt == DoorEnd.Attach);

    private static bool SecretAtAttach(Connection c) =>
        c.Type == ConnectionType.Secret || (c.Type == ConnectionType.Door && c.DoorAt == DoorEnd.Attach && c.SecretDoor);

    /// <summary>
    /// A secret door is drawn as wall and marked for the page (<see cref="MapRenderModel.SecretDoors"/>).
    /// <para>Explorers always reach a passage from the chamber it attaches to: each chamber joins the map by one
    /// passage to a chamber placed before it, so that one is nearer the entrance. The burial alcove that hides a
    /// secret door (when <see cref="Connection.HidingAlcove"/> is set) is always on that near side: in the passage
    /// for a door at its far end, in the near chamber for a door in that chamber's wall.</para>
    /// </summary>
    /// <summary>False for a round room (a straight niche does not fit its wall) or a cell that is already a burial alcove.</summary>
    private static bool NeedsNiche(PlacedGeomorph room, GridCell cell) =>
        !room.Geomorph.Circular
        && room.Geomorph.CellAt(cell.X - room.OffsetX, cell.Y - room.OffsetY)?.Shape != CellShape.Alcove;

    private static void AddSecretDoor(LineSegment edge, List<Segment> walls, List<LineSegment> secret)
    {
        walls.Add(edge);
        secret.Add(edge);
    }

    /// <summary>
    /// Corridor cells are floor with walls on both long sides; their ends stay open. Grid lines run between
    /// corridor cells and across the open ends where the corridor meets a tile, since neither tile draws them
    /// on its own perimeter. Where a door sits at an end, the door (or, for a secret door, the wall) is drawn instead.
    /// </summary>
    private static void AddCorridor(Connection connection, List<FloorShape> floor, List<Segment> walls, List<LineSegment> grid)
    {
        if (!DoorAtAttach(connection))
            grid.Add(GeometryBuilder.Edge(connection.AttachCell.X, connection.AttachCell.Y, connection.AttachSide));
        if (!DoorAtExit(connection))
            grid.Add(GeometryBuilder.Edge(connection.ExitCell.X, connection.ExitCell.Y, connection.ExitSide));

        var cells = connection.Corridor;
        var along = connection.AttachSide;
        for (int i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            floor.Add(new FloorPath([.. Enum.GetValues<Direction>().Select(d => (Segment)GeometryBuilder.Edge(cell.X, cell.Y, d))]));
            foreach (var side in Enum.GetValues<Direction>())
            {
                if (side == along || side == along.Opposite()) continue;
                walls.Add(GeometryBuilder.Edge(cell.X, cell.Y, side));
            }
            if (i > 0) grid.Add(GeometryBuilder.Edge(cell.X, cell.Y, along.Opposite()));
        }
    }

    /// <summary>The tile's centroid, moved to the nearest floor cell centre when it falls outside the floor.</summary>
    private static Point LabelPoint(PlacedGeomorph placed)
    {
        var centres = placed.FloorCells.Select(c => new Point(c.X + 0.5, c.Y + 0.5)).ToList();
        var centroid = new Point(centres.Average(p => p.X), centres.Average(p => p.Y));
        var inside = placed.FloorCells.Any(c => centroid.X >= c.X && centroid.X <= c.X + 1 && centroid.Y >= c.Y && centroid.Y <= c.Y + 1);
        if (inside || placed.Geomorph.Circular) return centroid;
        return centres.OrderBy(p => (p.X - centroid.X) * (p.X - centroid.X) + (p.Y - centroid.Y) * (p.Y - centroid.Y)).First();
    }

    private static Point Move(Point p, double dx, double dy) => new(p.X + dx, p.Y + dy);

    private static Segment Move(Segment s, double dx, double dy) => s switch
    {
        ArcSegment a => a with { From = Move(a.From, dx, dy), To = Move(a.To, dx, dy), Center = Move(a.Center, dx, dy) },
        LineSegment l => new LineSegment(Move(l.From, dx, dy), Move(l.To, dx, dy)),
        _ => throw new NotSupportedException(s.GetType().Name),
    };

    private static FloorShape Move(FloorShape f, double dx, double dy) => f switch
    {
        FloorCircle c => c with { Center = Move(c.Center, dx, dy) },
        FloorPath p => new FloorPath([.. p.Segments.Select(s => Move(s, dx, dy))]),
        _ => throw new NotSupportedException(f.GetType().Name),
    };

    private static RenderExit Move(RenderExit e, int dx, int dy) =>
        e with { CellX = e.CellX + dx, CellY = e.CellY + dy, EdgeFrom = Move(e.EdgeFrom, dx, dy), EdgeTo = Move(e.EdgeTo, dx, dy) };
}
