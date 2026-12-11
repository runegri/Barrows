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

    /// <summary>Wall edges that hold a secret door.</summary>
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
        var exitEdges = layout.Connections.Select(c => (c.ExitCell, c.ExitSide)).ToHashSet();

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

            foreach (var wall in model.Walls)
            {
                var moved = Move(wall, ox, oy);
                if (moved is LineSegment line && AttachEdgeOf(line, attachEdges) is { } connection)
                {
                    // The attached tile's wall opens onto the passage, unless the way in is a secret door.
                    if (connection.Type == ConnectionType.Secret) secret.Add(line);
                    else continue;
                }
                walls.Add(moved);
            }

            grid.AddRange(model.GridLines.Select(g => (LineSegment)Move(g, ox, oy)));
            halfGrid.AddRange(model.HalfGridLines.Select(g => (LineSegment)Move(g, ox, oy)));
            alcoves.AddRange(model.Alcoves.Select(a => a with { X = a.X + ox, Y = a.Y + oy }));

            foreach (var exit in model.Exits)
            {
                var moved = Move(exit, placed.OffsetX, placed.OffsetY);
                var cell = new GridCell(moved.CellX, moved.CellY).Step(moved.Facing.Opposite());
                bool connected = exitEdges.Contains((cell, moved.Facing)) || attachEdges.ContainsKey((cell, moved.Facing));
                // Connected open exits become part of the corridor; unused ones are walled off and get an
                // alcove or rubble below (layout.ArmEnds). Doors and stairs are always drawn.
                if (moved.Type == ExitType.Open)
                {
                    if (!connected) walls.Add(GeometryBuilder.Edge(cell.X, cell.Y, moved.Facing));
                    continue;
                }
                exits.Add(moved);
            }

            var floor = model.FloorShapes.Select(f => Move(f, ox, oy)).ToList();
            tiles.Add(new MapTile(placed.ChamberNumber, placed.Geomorph.Name, floor, LabelPoint(placed)));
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

    /// <summary>Corridor cells are floor with walls on both long sides; their ends stay open.</summary>
    private static void AddCorridor(Connection connection, List<FloorShape> floor, List<Segment> walls, List<LineSegment> grid)
    {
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
