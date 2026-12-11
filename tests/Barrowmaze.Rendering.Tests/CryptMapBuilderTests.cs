using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Layout;
using Barrowmaze.Core.Randomness;

namespace Barrowmaze.Rendering.Tests;

public class CryptMapBuilderTests
{
    private static Geomorph G(string id, GeomorphKind kind, string ascii) => Geomorph.Parse(id, id, kind, ascii);

    private static readonly Geomorph Entrance = G("e", GeomorphKind.Entrance, """
        ###
        ###
        .S.
        """);

    private static readonly Geomorph Room = G("r", GeomorphKind.Chamber, """
        ##.
        ##D
        """);

    private static readonly Geomorph Bend = G("c", GeomorphKind.Connector, """
        .+.
        .#.
        .#+
        """);

    private static CryptLayout Lay(int seed, params Geomorph[] chambers) =>
        LayoutEngine.Layout(chambers.Select((g, i) => (i + 1, g)).ToList(), new SeededRng((ulong)seed));

    private static bool Inside(Bounds b, Point p) => p.X >= b.X && p.X <= b.X + b.Width && p.Y >= b.Y && p.Y <= b.Y + b.Height;

    [Fact]
    public void Bounds_include_every_tile_and_corridor_with_a_margin()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var layout = Lay(seed, Entrance, Room, Bend, Room);
            var map = CryptMapBuilder.Build(layout);
            var points = map.AllFloor.OfType<FloorPath>().SelectMany(p => p.Segments).SelectMany(s => new[] { s.From, s.To })
                .Concat(map.Walls.SelectMany(w => new[] { w.From, w.To }));
            Assert.All(points, p => Assert.True(Inside(map.Bounds, p), $"{p} outside {map.Bounds}"));
            Assert.Equal(layout.Bounds.MinX - 1, map.Bounds.X);
            Assert.Equal(layout.Bounds.Width + 2, map.Bounds.Width);
        }
    }

    [Fact]
    public void Grid_lines_cross_the_open_ends_of_every_corridor()
    {
        static bool Has(IEnumerable<LineSegment> lines, LineSegment e) => lines.Any(l => l == e || (l.From == e.To && l.To == e.From));

        for (int seed = 0; seed < 40; seed++)
        {
            var layout = Lay(seed, Entrance, Room, Bend, Room, Bend, Room);
            layout.FurnishDoors(new SeededRng((ulong)seed), new SeededRng((ulong)seed + 1000), new SeededRng((ulong)seed + 2000));
            var map = CryptMapBuilder.Build(layout);
            foreach (var c in layout.Connections)
            {
                var attach = GeometryBuilder.Edge(c.AttachCell.X, c.AttachCell.Y, c.AttachSide);
                var exit = GeometryBuilder.Edge(c.ExitCell.X, c.ExitCell.Y, c.ExitSide);
                bool doorMoved = c.Type == ConnectionType.Door && c.DoorAt == DoorEnd.Attach;
                bool doorAtAttach = c.Type == ConnectionType.Secret || doorMoved;
                bool doorAtExit = c.ExitType == ExitType.Door && !doorMoved;
                Assert.Equal(!doorAtAttach, Has(map.GridLines, attach));
                Assert.Equal(!doorAtExit, Has(map.GridLines, exit));
            }
        }
    }

    [Fact]
    public void One_label_per_chamber_on_its_floor()
    {
        var map = CryptMapBuilder.Build(Lay(3, Entrance, Room, Bend, Room));
        Assert.Equal([1, 2, 3, 4], map.Tiles.Select(t => t.ChamberNumber));
        foreach (var tile in map.Tiles)
        {
            var cells = tile.Floor.OfType<FloorPath>().Select(p => (X: p.Segments.Min(s => Math.Min(s.From.X, s.To.X)), Y: p.Segments.Min(s => Math.Min(s.From.Y, s.To.Y))));
            Assert.Contains(cells, c => tile.LabelAt.X >= c.X && tile.LabelAt.X <= c.X + 1 && tile.LabelAt.Y >= c.Y && tile.LabelAt.Y <= c.Y + 1);
        }
    }

    [Fact]
    public void Wall_opens_where_a_passage_joins_and_the_passage_has_side_walls()
    {
        var layout = Lay(5, Entrance, Room);
        var map = CryptMapBuilder.Build(layout);
        var c = Assert.Single(layout.Connections);

        var opening = GeometryBuilder.Edge(c.AttachCell.X, c.AttachCell.Y, c.AttachSide);
        Assert.DoesNotContain(opening, map.Walls);
        Assert.Empty(map.SecretDoors);

        var passage = Assert.Single(c.Corridor);
        foreach (var side in new[] { c.AttachSide.Clockwise(), c.AttachSide.Clockwise(-1) })
            Assert.Contains(GeometryBuilder.Edge(passage.X, passage.Y, side), map.Walls);
        Assert.Single(map.CorridorFloors);

        // The new chamber's door is drawn; the entrance stairs too.
        Assert.Contains(map.Exits, e => e.Type == ExitType.Door);
        Assert.Contains(map.Exits, e => e.Type == ExitType.Stairs);
    }

    [Fact]
    public void Secret_connection_keeps_the_wall_and_adds_a_secret_marker()
    {
        var small = G("small", GeomorphKind.Entrance, """
            ###
            .S.
            """);
        var horseshoe = G("u", GeomorphKind.Chamber, """
            #...#
            #...#
            #...#
            #.D.#
            #####
            """);

        var layout = Lay(1, small, horseshoe);
        var c = Assert.Single(layout.Connections);
        Assert.Equal(ConnectionType.Secret, c.Type);

        var map = CryptMapBuilder.Build(layout);
        var edge = GeometryBuilder.Edge(c.AttachCell.X, c.AttachCell.Y, c.AttachSide);
        Assert.Equal(edge, Assert.Single(map.SecretDoors));
        Assert.Contains(edge, map.Walls);
        Assert.Equal(c.Corridor.Count, map.CorridorFloors.Count);
    }

    /// <summary>A random source whose every chance roll gives the same answer.</summary>
    private sealed class Always(bool result) : IRng
    {
        public ulong Seed => 0;
        public int Next(int maxExclusive) => 0;
        public int Between(int min, int max) => min;
        public bool Chance(double probability) => result;
        public IRng Fork(string key) => this;
    }

    private static (Connection Door, LineSegment AttachEdge, LineSegment ExitEdge, MapRenderModel Map) DoorPassage(bool atStart, bool secret, bool alcove = true)
    {
        var layout = Lay(5, Entrance, Room);
        layout.FurnishDoors(new Always(atStart), new Always(secret), new Always(alcove));
        var c = Assert.Single(layout.Connections);
        Assert.Equal(ConnectionType.Door, c.Type);
        Assert.Equal(atStart ? DoorEnd.Attach : DoorEnd.Exit, c.DoorAt);
        Assert.Equal(secret, c.SecretDoor);
        return (c, GeometryBuilder.Edge(c.AttachCell.X, c.AttachCell.Y, c.AttachSide),
            GeometryBuilder.Edge(c.ExitCell.X, c.ExitCell.Y, c.ExitSide), CryptMapBuilder.Build(layout));
    }

    [Fact]
    public void Door_at_the_start_of_the_passage_is_drawn_in_the_attached_wall_and_the_far_end_is_open()
    {
        var (c, attach, exit, map) = DoorPassage(atStart: true, secret: false);

        var door = Assert.Single(map.Exits, e => e.Type == ExitType.Door);
        Assert.Equal(attach, new LineSegment(door.EdgeFrom, door.EdgeTo));
        Assert.Equal(c.AttachSide, door.Facing);
        Assert.Equal((c.Corridor[0].X, c.Corridor[0].Y), (door.CellX, door.CellY));

        // The new chamber's own door edge is open onto the passage: no wall, a grid line across it.
        Assert.DoesNotContain(exit, map.Walls);
        Assert.Contains(exit, map.GridLines);
        Assert.Empty(map.SecretDoors);
    }

    [Fact]
    public void Door_at_the_far_end_is_the_chambers_own_door_as_before()
    {
        var (_, attach, exit, map) = DoorPassage(atStart: false, secret: false);

        var door = Assert.Single(map.Exits, e => e.Type == ExitType.Door);
        Assert.Equal(exit, new LineSegment(door.EdgeFrom, door.EdgeTo));
        Assert.DoesNotContain(attach, map.Walls);
        Assert.Contains(attach, map.GridLines);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Secret_door_is_a_wall_with_no_door_marker_and_an_alcove_only_on_the_side_explorers_come_from(bool atStart)
    {
        var (c, attach, exit, map) = DoorPassage(atStart, secret: true);
        var (edge, other) = atStart ? (attach, exit) : (exit, attach);

        Assert.Equal(edge, Assert.Single(map.SecretDoors));
        Assert.Contains(edge, map.Walls);
        Assert.DoesNotContain(edge, map.GridLines);
        Assert.DoesNotContain(map.Exits, e => e.Type == ExitType.Door);

        // Explorers come from the attached chamber, so the hiding niche is on that side of the door: in the
        // passage when the door is at its far end, in the attached chamber when the door is in its wall.
        var niche = atStart
            ? GeometryBuilder.NicheAgainst(c.AttachCell.X, c.AttachCell.Y, c.AttachSide)
            : GeometryBuilder.NicheAgainst(c.Corridor[^1].X, c.Corridor[^1].Y, c.ExitSide.Opposite());
        Assert.Equal(niche, Assert.Single(map.Alcoves));

        // The other end is open.
        Assert.DoesNotContain(other, map.Walls);
        Assert.Contains(other, map.GridLines);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Secret_door_without_a_hiding_alcove_is_a_plain_wall(bool atStart)
    {
        var (c, attach, exit, map) = DoorPassage(atStart, secret: true, alcove: false);
        Assert.False(c.HidingAlcove);
        Assert.Equal(atStart ? attach : exit, Assert.Single(map.SecretDoors));
        Assert.Empty(map.Alcoves);
    }

    [Fact]
    public void Connected_open_exits_are_not_drawn_as_dead_ends()
    {
        var layout = Lay(2, Entrance, Bend, Room);
        var map = CryptMapBuilder.Build(layout);
        // Both of the bend's open exits are used: one to the entrance, one by the room.
        Assert.DoesNotContain(map.Exits, e => e.Type == ExitType.Open);

    }

    [Fact]
    public void Unused_open_exits_are_walled_off_and_closed_like_arm_ends()
    {
        var layout = Lay(2, Entrance, Bend);
        var end = Assert.Single(layout.ArmEnds, e => e.Chamber == 2);
        var map = CryptMapBuilder.Build(layout);

        Assert.DoesNotContain(map.Exits, e => e.Type == ExitType.Open);
        Assert.Contains(map.CollapsedArms, a => (a.CellX, a.CellY, a.Side) == (end.Cell.X, end.Cell.Y, end.Side));
        Assert.Contains(map.Walls, w => w is LineSegment l && l == GeometryBuilder.Edge(end.Cell.X, end.Cell.Y, end.Side));
    }

    [Fact]
    public void Every_floor_cell_and_corridor_cell_gets_the_5_ft_lines()
    {
        var layout = Lay(5, Entrance, Room, Bend, Room);
        var map = CryptMapBuilder.Build(layout);
        int floorCells = layout.Placements.Sum(p => p.FloorCells.Count()) + layout.Connections.Sum(c => c.Corridor.Count);
        Assert.Equal(2 * floorCells, map.HalfGridLines.Count);
        // They run through cell middles, never along a 10 ft line.
        Assert.All(map.HalfGridLines, l => Assert.True(l.From.X % 1 == 0.5 || l.From.Y % 1 == 0.5));
    }

    [Fact]
    public void Half_lines_cross_the_middle_of_the_cell()
    {
        Assert.Equal(
            [new LineSegment(new Point(2.5, 3), new Point(2.5, 4)), new LineSegment(new Point(2, 3.5), new Point(3, 3.5))],
            GeometryBuilder.HalfLines(2, 3));
    }
}
