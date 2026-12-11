using Barrowmaze.Core.Geomorphs;

namespace Barrowmaze.Core.Tests;

public class GeomorphParserTests
{
    private static Geomorph Parse(string ascii, GeomorphKind kind = GeomorphKind.Chamber) =>
        GeomorphParser.Parse("test", "Test", kind, ascii);

    private static CellShape ShapeAt(Geomorph g, int x, int y) =>
        (g.CellAt(x, y) ?? throw new Xunit.Sdk.XunitException($"No cell at ({x},{y})")).Shape;

    [Fact]
    public void Hash_is_a_full_floor_cell_and_dot_and_space_are_rock()
    {
        var g = Parse("#. #");
        Assert.Equal([new Cell(0, 0, CellShape.Full), new Cell(3, 0, CellShape.Full)], g.Cells);
        Assert.Equal(4, g.Width);
        Assert.Equal(1, g.Height);
    }

    [Fact]
    public void A_is_an_alcove()
    {
        var g = Parse("""
            AA
            ##
            """);
        Assert.Equal(CellShape.Alcove, ShapeAt(g, 0, 0));
        Assert.Equal(CellShape.Full, ShapeAt(g, 0, 1));
    }

    [Fact]
    public void Slash_cuts_north_west_when_floor_is_south_and_east_otherwise_south_east()
    {
        var g = Parse("""
            /#
            #/
            """);
        Assert.Equal(CellShape.CutNW, ShapeAt(g, 0, 0));
        Assert.Equal(CellShape.CutSE, ShapeAt(g, 1, 1));
    }

    [Fact]
    public void Backslash_cuts_north_east_when_floor_is_south_and_west_otherwise_south_west()
    {
        var g = Parse("""
            #\
            \#
            """);
        Assert.Equal(CellShape.CutNE, ShapeAt(g, 1, 0));
        Assert.Equal(CellShape.CutSW, ShapeAt(g, 0, 1));
    }

    [Fact]
    public void Parentheses_round_the_north_corners_when_floor_is_south_otherwise_the_south_corners()
    {
        var g = Parse("""
            (#)
            ###
            (#)
            """);
        Assert.Equal(CellShape.RoundNW, ShapeAt(g, 0, 0));
        Assert.Equal(CellShape.RoundNE, ShapeAt(g, 2, 0));
        Assert.Equal(CellShape.RoundSW, ShapeAt(g, 0, 2));
        Assert.Equal(CellShape.RoundSE, ShapeAt(g, 2, 2));
    }

    [Theory]
    [InlineData("""
        .S.
        .#.
        """, 1, 1, Direction.North, ExitType.Stairs)]
    [InlineData("#D", 0, 0, Direction.East, ExitType.Door)]
    [InlineData("""
        .#.
        .+.
        """, 1, 0, Direction.South, ExitType.Open)]
    [InlineData("+#", 1, 0, Direction.West, ExitType.Open)]
    public void Exit_markers_attach_to_their_floor_cell_and_face_outward(string ascii, int x, int y, Direction facing, ExitType type)
    {
        var g = Parse(ascii);
        var exit = Assert.Single(g.Exits);
        Assert.Equal(new Exit(x, y, facing, type), exit);
        Assert.Null(g.CellAt(exit.X + facing.Offset().Dx, exit.Y + facing.Offset().Dy)); // the marker is not floor
    }

    [Fact]
    public void Common_indentation_and_blank_edge_lines_are_trimmed()
    {
        var g = Parse("\n\n      ##\n       #\n\n");
        Assert.Equal(2, g.Width);
        Assert.Equal(2, g.Height);
        Assert.Equal([new Cell(0, 0, CellShape.Full), new Cell(1, 0, CellShape.Full), new Cell(1, 1, CellShape.Full)], g.Cells);
    }

    [Fact]
    public void Unknown_character_names_the_geomorph_row_and_column()
    {
        var ex = Assert.Throws<FormatException>(() => Parse("""
            ##
            #x
            """));
        Assert.Contains("'test'", ex.Message);
        Assert.Contains("row 2, column 2", ex.Message);
    }

    [Fact]
    public void Exit_without_floor_neighbour_is_rejected()
    {
        var ex = Assert.Throws<FormatException>(() => Parse("""
            #.
            .D
            """));
        Assert.Contains("row 2, column 2", ex.Message);
        Assert.Contains("touches 0", ex.Message);
    }

    [Fact]
    public void Exit_with_two_floor_neighbours_is_ambiguous()
    {
        var ex = Assert.Throws<FormatException>(() => Parse("#D#"));
        Assert.Contains("touches 2", ex.Message);
    }

    [Fact]
    public void Geomorph_without_floor_is_rejected()
    {
        var ex = Assert.Throws<FormatException>(() => Parse("..."));
        Assert.Contains("no floor", ex.Message);
    }

    [Fact]
    public void Parse_keeps_id_name_and_kind_and_ToString_is_the_name()
    {
        var g = Geomorph.Parse("entrance-9", "Entrance 9", GeomorphKind.Entrance, "#");
        Assert.Equal("entrance-9", g.Id);
        Assert.Equal(GeomorphKind.Entrance, g.Kind);
        Assert.Equal("Entrance 9", g.ToString());
        Assert.False(g.Circular);
        Assert.True(g.AsCircle().Circular);
    }

    [Fact]
    public void Rotating_a_quarter_turn_turns_cells_corners_and_exits_clockwise()
    {
        var g = Parse("""
            /#D
            """);
        var r = g.Rotate(1);

        Assert.Equal((1, 3), (r.Width, r.Height));
        Assert.Equal(CellShape.CutSE, ShapeAt(g, 0, 0)); // nothing south, so '/' cuts the south-east corner
        Assert.Equal(CellShape.CutSW, ShapeAt(r, 0, 0));
        Assert.Equal(new Exit(0, 1, Direction.South, ExitType.Door), Assert.Single(r.Exits));
    }

    [Fact]
    public void Four_quarter_turns_give_back_the_original()
    {
        var g = Parse("""
            (#\.
            ###D
            A#/.
            """);
        var r = g.Rotate(4);
        Assert.Equal(g.Cells, r.Cells);
        Assert.Equal(g.Exits, r.Exits);
        Assert.Equal(g.Cells, g.Rotate(-1).Rotate(1).Cells);
    }
}
