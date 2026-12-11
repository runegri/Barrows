using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Layout;
using Barrowmaze.Core.Randomness;

namespace Barrowmaze.Core.Tests;

public class LayoutEngineTests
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
        ##.
        """);

    private static readonly Geomorph Bend = G("c", GeomorphKind.Connector, """
        .+.
        .#.
        .#+
        """);

    /// <summary>A U-shaped room whose arms reach past its door, so it cannot sit right next to a small entrance.</summary>
    private static readonly Geomorph Horseshoe = G("u", GeomorphKind.Chamber, """
        #...#
        #...#
        #...#
        #.D.#
        #####
        """);

    private static CryptLayout Lay(int seed, params Geomorph[] chambers) =>
        LayoutEngine.Layout(chambers.Select((g, i) => (i + 1, g)).ToList(), new SeededRng((ulong)seed));

    private static void AssertNoOverlapAndGap(CryptLayout layout)
    {
        var owner = new Dictionary<GridCell, int>();
        foreach (var p in layout.Placements)
            foreach (var cell in p.FloorCells)
                Assert.True(owner.TryAdd(cell, p.ChamberNumber), $"overlap at {cell}");

        foreach (var c in layout.Connections)
            foreach (var cell in c.Corridor)
                Assert.False(owner.ContainsKey(cell), $"corridor on floor at {cell}");

        foreach (var (cell, chamber) in owner)
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (owner.TryGetValue(new GridCell(cell.X + dx, cell.Y + dy), out var other))
                        Assert.Equal(chamber, other);
    }

    [Fact]
    public void Entrance_sits_at_the_origin_unrotated_with_its_stairs_kept_free()
    {
        var layout = Lay(1, Entrance, Room, Room);
        var entrance = layout.Placements[0];
        Assert.Equal((0, 0, 0), (entrance.OffsetX, entrance.OffsetY, entrance.Rotation));
        Assert.Equal(new Occupant(OccupantKind.Marker, 1), layout.At(new GridCell(1, 2)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Chambers_do_not_overlap_and_keep_a_rock_gap(int seed)
    {
        var layout = Lay(seed, Entrance, Room, Room, Bend, Room, Room);
        Assert.Equal(6, layout.Placements.Count);
        AssertNoOverlapAndGap(layout);
    }

    [Fact]
    public void Door_faces_the_attached_chamber_through_a_one_cell_passage()
    {
        for (int seed = 0; seed < 30; seed++)
        {
            var layout = Lay(seed, Entrance, Room, Room);
            foreach (var c in layout.Connections)
            {
                Assert.Equal(ConnectionType.Door, c.Type);
                var passage = Assert.Single(c.Corridor);
                Assert.Equal(c.AttachCell.Step(c.AttachSide), passage);
                Assert.Equal(c.ExitCell.Step(c.ExitSide), passage);
                Assert.Equal(c.AttachSide.Opposite(), c.ExitSide);

                var placed = layout.Placement(c.FromChamber);
                var door = Assert.Single(placed.Geomorph.Exits);
                Assert.Equal(c.ExitCell, placed.ExitCell(door));
                Assert.Equal(c.ExitSide, door.Facing);
            }
        }
    }

    [Fact]
    public void Same_seed_gives_same_layout_and_other_seeds_vary()
    {
        string Text(CryptLayout l) => string.Join(";", l.Placements.Select(p => $"{p.OffsetX},{p.OffsetY},{p.Rotation}"));
        Assert.Equal(Text(Lay(7, Entrance, Room, Bend, Room)), Text(Lay(7, Entrance, Room, Bend, Room)));
        Assert.True(Enumerable.Range(0, 20).Select(s => Text(Lay(s, Entrance, Room, Bend, Room))).Distinct().Count() > 5);
    }

    [Fact]
    public void Next_chamber_prefers_a_connectors_free_open_exit()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var layout = Lay(seed, Entrance, Bend, Room);
            var bend = layout.Placement(2);
            var toBend = layout.ConnectionOf(2)!;
            var freeExit = bend.Geomorph.Exits.Single(e => bend.ExitCell(e) != toBend.ExitCell || e.Facing != toBend.ExitSide);

            var next = layout.ConnectionOf(3)!;
            Assert.Equal(2, next.ToChamber);
            Assert.Equal(bend.MarkerCell(freeExit), next.Corridor[0]);
        }
    }

    [Fact]
    public void Falls_back_to_a_secret_door_corridor_when_no_direct_spot_fits()
    {
        var small = G("small", GeomorphKind.Entrance, """
            ###
            .S.
            """);

        for (int seed = 0; seed < 10; seed++)
        {
            var layout = Lay(seed, small, Horseshoe);
            var connection = Assert.Single(layout.Connections);
            Assert.Equal(ConnectionType.Secret, connection.Type);
            Assert.InRange(connection.Corridor.Count, LayoutEngine.MinSecretCorridor, LayoutEngine.MaxSecretCorridor);
            for (int i = 1; i < connection.Corridor.Count; i++)
                Assert.Equal(connection.Corridor[i - 1].Step(connection.AttachSide), connection.Corridor[i]); // straight
            AssertNoOverlapAndGap(layout);
        }
    }

    [Fact]
    public void Impossible_layout_throws_with_the_seed()
    {
        // A chamber without a door or open exit has nothing to attach with.
        var sealedRoom = G("sealed", GeomorphKind.Chamber, "##");
        var ex = Assert.Throws<InvalidOperationException>(() =>
            LayoutEngine.Layout([(1, Entrance), (2, sealedRoom)], new SeededRng(1), "MY-SEED"));
        Assert.Contains("MY-SEED", ex.Message);
        Assert.Contains("chamber 2", ex.Message);
    }
}
