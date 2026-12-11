using Barrowmaze.Core.Geomorphs;

namespace Barrowmaze.Rendering.Tests;

public class GeometryBuilderTests
{
    private static RenderModel Build(string ascii, int rotation = 0, bool circle = false)
    {
        var g = Geomorph.Parse("test", "Test", GeomorphKind.Chamber, ascii);
        return GeometryBuilder.Build(circle ? g.AsCircle() : g, rotation);
    }

    private static IEnumerable<Point> Points(FloorShape shape) =>
        Assert.IsType<FloorPath>(shape).Segments.Select(s => s.From);

    [Fact]
    public void One_cell_has_four_walls_and_no_grid_lines()
    {
        var m = Build("#");
        Assert.Equal(4, m.Walls.Count);
        Assert.All(m.Walls, w => Assert.IsType<LineSegment>(w));
        Assert.Empty(m.GridLines);
        Assert.Equal(4, Points(Assert.Single(m.FloorShapes)).Count());
        Assert.Equal(new Bounds(0, 0, 1, 1), m.Bounds);
    }

    [Fact]
    public void Two_adjacent_cells_have_six_walls_and_one_grid_line()
    {
        var m = Build("##");
        Assert.Equal(6, m.Walls.Count);
        var grid = Assert.Single(m.GridLines);
        Assert.Equal(new LineSegment(new Point(1, 0), new Point(1, 1)), grid);
        Assert.DoesNotContain(m.Walls, w => w.From.X == 1 && w.To.X == 1);
    }

    [Fact]
    public void Cut_corner_gives_a_diagonal_wall_and_a_three_point_floor()
    {
        var m = Build("""
            /#
            ##
            """);

        var cut = m.FloorShapes[0];
        Assert.Equal([new Point(1, 0), new Point(1, 1), new Point(0, 1)], Points(cut));

        var diagonal = Assert.Single(m.Walls, w => w.From.X != w.To.X && w.From.Y != w.To.Y);
        Assert.IsType<LineSegment>(diagonal);
        Assert.Equal(new Point(0, 1), diagonal.From);
        Assert.Equal(new Point(1, 0), diagonal.To);

        // The cut cell has no north or west edge, so the walls are the diagonal plus
        // north and east of (1,0), east and south of (1,1), south and west of (0,1).
        Assert.Equal(7, m.Walls.Count);
        Assert.Equal(4, m.GridLines.Count); // all four inner edges are shared
    }

    [Fact]
    public void Round_corner_gives_a_quarter_arc_around_the_opposite_corner()
    {
        var m = Build("""
            (#
            ##
            """);

        var arc = Assert.IsType<ArcSegment>(Assert.Single(m.Walls, w => w is ArcSegment));
        Assert.Equal(new Point(1, 1), arc.Center);
        Assert.Equal(1, arc.Radius);
        Assert.Equal(new Point(0, 1), arc.From);
        Assert.Equal(new Point(1, 0), arc.To);
        Assert.True(arc.Clockwise);
    }

    [Fact]
    public void Circular_room_is_one_circle_inscribed_in_the_cells()
    {
        var m = Build("""
            (#)
            ###D
            (#)
            """, circle: true);

        var circle = Assert.IsType<FloorCircle>(Assert.Single(m.FloorShapes));
        Assert.Equal(new Point(1.5, 1.5), circle.Center);
        Assert.Equal(1.5, circle.Radius);
        Assert.All(m.Walls, w => Assert.IsType<ArcSegment>(w));
        Assert.Equal(circle.Center.X + circle.Radius, Assert.Single(m.Exits).EdgeFrom.X); // the circle touches the door edge
    }

    [Fact]
    public void Exit_edge_is_open_and_exit_sits_outside_the_room()
    {
        var m = Build("#D");
        var exit = Assert.Single(m.Exits);
        Assert.Equal((1, 0, Direction.East, ExitType.Door), (exit.CellX, exit.CellY, exit.Facing, exit.Type));
        Assert.Equal(new Point(1, 0), exit.EdgeFrom);
        Assert.Equal(new Point(1, 1), exit.EdgeTo);
        Assert.Equal(3, m.Walls.Count);
        Assert.Equal(new Bounds(0, 0, 2, 1), m.Bounds);
    }

    [Fact]
    public void Alcove_cells_get_a_niche_against_the_rock()
    {
        var m = Build("""
            AA
            ##
            """);
        Assert.Equal(2, m.Alcoves.Count);
        Assert.All(m.Alcoves, n => Assert.True(n.Y < 0.5 && n.Width > n.Height, "niche should sit against the north wall"));
    }

    [Theory]
    [InlineData(90)]
    [InlineData(180)]
    [InlineData(270)]
    public void Rotation_keeps_cell_count_and_rotates_exits(int rotation)
    {
        const string ascii = """
            /##\
            ####D
            \##/
            """;
        var original = Build(ascii);
        var rotated = Build(ascii, rotation);

        Assert.Equal(original.Geomorph.Cells.Count, rotated.Geomorph.Cells.Count);
        Assert.Equal(original.FloorShapes.Count, rotated.FloorShapes.Count);
        Assert.Equal(original.Walls.Count, rotated.Walls.Count);
        Assert.Equal(original.GridLines.Count, rotated.GridLines.Count);
        Assert.Equal(Direction.East.Clockwise(rotation / 90), Assert.Single(rotated.Exits).Facing);

        if (rotation == 180)
            Assert.Equal((original.Bounds.Width, original.Bounds.Height), (rotated.Bounds.Width, rotated.Bounds.Height));
        else
            Assert.Equal((original.Bounds.Height, original.Bounds.Width), (rotated.Bounds.Width, rotated.Bounds.Height));
    }

    [Fact]
    public void Other_rotations_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Build("#", 45));
    }

    [Fact]
    public void Svg_path_uses_invariant_numbers_and_arcs()
    {
        var m = Build("""
            (#
            ##
            """);
        var d = SvgPath.Segments(m.Walls.OfType<ArcSegment>(), 24);
        Assert.Equal("M0 24 A24 24 0 0 1 24 0", d);
    }
}

public class AlcoveOrientationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(180)]
    [InlineData(270)]
    public void Corner_alcoves_line_up_with_their_row_at_any_rotation(int rotation)
    {
        var g = Geomorph.Parse("t", "t", GeomorphKind.Chamber, """
            AAAA
            ####
            AAAA
            """);
        var m = GeometryBuilder.Build(g, rotation);
        bool rowsRunAcross = rotation is 0 or 180;
        // Niches in a row along the top/bottom are wider than deep; in a column they are taller than wide.
        Assert.All(m.Alcoves, n => Assert.Equal(rowsRunAcross, n.Width > n.Height));
    }
}
