using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Layout;
using Barrowmaze.Core.Randomness;

namespace Barrowmaze.Core.Tests;

public class ArmTipTests
{
    private static Geomorph G(string ascii, GeomorphKind kind = GeomorphKind.Chamber) => Geomorph.Parse("t", "t", kind, ascii);

    [Fact]
    public void Cross_has_a_tip_at_the_end_of_each_arm()
    {
        var g = G("""
            .#.
            ###
            .#.
            """);
        Assert.Equal(
            [((1, 0), Direction.North), ((2, 1), Direction.East), ((1, 2), Direction.South), ((0, 1), Direction.West)],
            g.ArmTips().Select(t => ((t.Cell.X, t.Cell.Y), t.Side)).OrderBy(t => t.Item2));
    }

    [Fact]
    public void Ends_with_an_exit_are_not_tips()
    {
        var g = G("""
            .#.
            ###
            .S.
            """, GeomorphKind.Entrance);
        // (1,2) is not floor here; (1,1)'s stairs make it the entrance, not an arm.
        Assert.DoesNotContain(g.ArmTips(), t => t.Cell.X == 1 && t.Cell.Y == 1);
        Assert.Contains(g.ArmTips(), t => (t.Cell.X, t.Cell.Y, t.Side) == (1, 0, Direction.North));

        var withDoor = G("""
            #D
            #.
            ##
            """);
        Assert.DoesNotContain(withDoor.ArmTips(), t => t.Cell.Y == 0);
    }

    [Fact]
    public void Wide_rooms_cut_and_round_cells_and_circles_have_no_tips()
    {
        Assert.Empty(G("""
            ###
            ###
            """).ArmTips());
        Assert.Empty(G("""
            /#\
            ###
            """).ArmTips());
        Assert.Empty(G("""
            (#)
            ###
            (#)
            """).AsCircle().ArmTips());
        // A single floor cell has no neighbour at all, so it is a room, not an arm.
        Assert.Empty(G("#").ArmTips());
    }

    [Fact]
    public void Tips_rotate_with_the_geomorph()
    {
        var g = G("""
            .#.
            ###
            ###
            """);
        var tip = Assert.Single(g.ArmTips());
        Assert.Equal(Direction.North, tip.Side);
        Assert.Equal(Direction.East, Assert.Single(g.Rotate(1).ArmTips()).Side);
    }

    [Fact]
    public void A_chamber_that_fits_at_an_arm_tip_attaches_there()
    {
        var entrance = G("""
            ..#..
            #####
            #####
            ..S..
            """, GeomorphKind.Entrance);
        var room = G("""
            ##.
            ##D
            """);

        for (int seed = 0; seed < 50; seed++)
        {
            var layout = LayoutEngine.Layout([(1, entrance), (2, room)], new SeededRng((ulong)seed));
            var c = Assert.Single(layout.Connections);
            Assert.Equal((new GridCell(2, 0), Direction.North), (c.AttachCell, c.AttachSide));
        }
    }

    [Fact]
    public void Chambers_fill_arm_tips_before_plain_walls()
    {
        var cross = G("""
            ..#..
            .###.
            #####
            .###.
            ..S..
            """, GeomorphKind.Entrance);
        var room = G("""
            ##.
            ##D
            """);

        for (int seed = 0; seed < 50; seed++)
        {
            var layout = LayoutEngine.Layout([(1, cross), (2, room), (3, room), (4, room)], new SeededRng((ulong)seed));
            var tips = cross.ArmTips().Select(t => (new GridCell(t.Cell.X, t.Cell.Y), t.Side)).ToHashSet();
            Assert.Equal(3, tips.Count);
            // Three small rooms, three arm ends: every room goes on an arm end.
            Assert.All(layout.Connections, c => Assert.Contains((c.AttachCell, c.AttachSide), tips));
        }
    }
}
