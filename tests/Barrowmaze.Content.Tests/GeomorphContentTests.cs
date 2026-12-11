using Barrowmaze.Content.Geomorphs;
using Barrowmaze.Core.Content;
using Barrowmaze.Core.Geomorphs;

namespace Barrowmaze.Content.Tests;

public class GeomorphContentTests
{
    private static readonly ContentRegistry Registry = CoreContent.CreateRegistry();

    private static IReadOnlyList<Geomorph> Table(string id) =>
        Registry.Get<Geomorph>(id).Entries.Select(e => e.Value!).ToList();

    public static TheoryData<string> AllIds() =>
        [.. EntranceGeomorphs.All.Concat(ChamberGeomorphs.All).Select(g => g.Id)];

    private static Geomorph ById(string id) =>
        EntranceGeomorphs.All.Concat(ChamberGeomorphs.All).Single(g => g.Id == id);

    [Theory]
    [MemberData(nameof(AllIds))]
    public void Every_geomorph_parses_into_floor_and_exits(string id)
    {
        var g = ById(id);
        Assert.NotEmpty(g.Cells);
        Assert.NotEmpty(g.Exits);
        foreach (var exit in g.Exits)
        {
            Assert.NotNull(g.CellAt(exit.X, exit.Y));
            var (dx, dy) = exit.Facing.Offset();
            Assert.Null(g.CellAt(exit.X + dx, exit.Y + dy));
        }
    }

    [Fact]
    public void Tables_hold_eight_geomorphs_each_with_total_weight_eight()
    {
        Assert.Equal(8, Registry.Get(TableIds.EntranceGeomorph).TotalWeight);
        Assert.Equal(8, Registry.Get(TableIds.ChamberGeomorph).TotalWeight);
        Assert.Equal(Enumerable.Range(1, 8).Select(i => $"Entrance {i}"), Table(TableIds.EntranceGeomorph).Select(g => g.Name));
        Assert.Equal(Enumerable.Range(1, 8).Select(i => $"chamber-{i}"), Table(TableIds.ChamberGeomorph).Select(g => g.Id));
    }

    [Fact]
    public void Entrances_have_exactly_one_stairs_exit()
    {
        foreach (var g in Table(TableIds.EntranceGeomorph))
        {
            Assert.Equal(GeomorphKind.Entrance, g.Kind);
            Assert.Single(g.Exits, e => e.Type == ExitType.Stairs);
        }
    }

    [Fact]
    public void Every_chamber_is_a_room_with_one_door_or_a_passage_with_open_ends()
    {
        foreach (var g in Table(TableIds.ChamberGeomorph))
        {
            Assert.Equal(GeomorphKind.Chamber, g.Kind);
            Assert.NotEmpty(g.Exits);
            if (g.Exits.All(e => e.Type == ExitType.Open)) continue; // a passage, like Chamber 8
            Assert.Equal(ExitType.Door, Assert.Single(g.Exits).Type);
        }
    }

    /// <summary>Chamber 8 is a straight passage, two squares long, open at both ends.</summary>
    [Fact]
    public void Chamber_eight_is_a_straight_passage_open_at_both_ends()
    {
        var g = ChamberGeomorphs.Chamber8;
        Assert.Equal(2, g.Cells.Count);
        Assert.Equal(2, g.Exits.Count);
        Assert.All(g.Exits, e => Assert.Equal(ExitType.Open, e.Type));
    }

    [Fact]
    public void Chamber_three_is_circular_and_chamber_seven_has_alcoves()
    {
        Assert.True(ChamberGeomorphs.Chamber3.Circular);
        Assert.Equal(8, ChamberGeomorphs.Chamber7.Cells.Count(c => c.Shape == CellShape.Alcove));
        Assert.Equal([CellShape.CutNW, CellShape.CutNE, CellShape.CutSW, CellShape.CutSE],
            ChamberGeomorphs.Chamber6.Cells.Where(c => c.Shape != CellShape.Full).Select(c => c.Shape));
        Assert.Equal([CellShape.RoundNW, CellShape.RoundNE, CellShape.RoundSW, CellShape.RoundSE],
            EntranceGeomorphs.Entrance8.Cells.Where(c => c.Shape != CellShape.Full).Select(c => c.Shape));
    }

    [Fact]
    public void Generated_chambers_use_the_right_tables()
    {
        var generator = Core.Generation.CryptGenerator.CreateDefault(Registry);
        for (int i = 0; i < 200; i++)
        {
            var crypt = generator.Generate(new Core.Generation.GenerationSettings { Seed = $"geo-{i}" });
            Assert.Equal(GeomorphKind.Entrance, crypt.Entrance.Geomorph.Kind);
            Assert.All(crypt.Chambers.Skip(1), c => Assert.NotEqual(GeomorphKind.Entrance, c.Geomorph.Kind));
        }
    }
}
