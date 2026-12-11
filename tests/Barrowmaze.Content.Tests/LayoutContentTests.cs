using Barrowmaze.Core.Generation;
using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Layout;
using Barrowmaze.Core.Model;
using Xunit.Abstractions;

namespace Barrowmaze.Content.Tests;

public class LayoutContentTests(ITestOutputHelper output)
{
    private static readonly CryptGenerator Generator = CryptGenerator.CreateDefault(CoreContent.CreateRegistry());

    private static readonly Lazy<List<Crypt>> Crypts = new(() =>
        Enumerable.Range(0, 2000).Select(i => Generator.Generate(new GenerationSettings { Seed = $"layout-{i}" })).ToList());

    [Fact]
    public void Two_thousand_seeds_lay_out_without_overlap()
    {
        foreach (var crypt in Crypts.Value)
        {
            var layout = crypt.Layout!;
            Assert.Equal(crypt.Chambers.Count, layout.Placements.Count);

            var seen = new Dictionary<GridCell, string>();
            void Claim(GridCell cell, string what)
            {
                Assert.True(seen.TryAdd(cell, what), $"Seed {crypt.Seed}: {what} overlaps {seen.GetValueOrDefault(cell)} at {cell}");
            }

            foreach (var p in layout.Placements)
                foreach (var cell in p.FloorCells) Claim(cell, $"chamber {p.ChamberNumber}");
            foreach (var c in layout.Connections)
                foreach (var cell in c.Corridor) Claim(cell, $"corridor to {c.FromChamber}");

            var stairs = layout.Placements[0].MarkerCell(layout.Placements[0].Geomorph.Exits.Single(e => e.Type == ExitType.Stairs));
            Claim(stairs, "entrance stairs");
        }
    }

    [Fact]
    public void Tiles_keep_a_rock_gap_except_through_their_connection()
    {
        foreach (var crypt in Crypts.Value)
        {
            var layout = crypt.Layout!;
            var owner = layout.Placements.SelectMany(p => p.FloorCells.Select(c => (c, p.ChamberNumber))).ToDictionary(x => x.c, x => x.ChamberNumber);
            foreach (var (cell, chamber) in owner)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if (owner.TryGetValue(new GridCell(cell.X + dx, cell.Y + dy), out var other))
                            Assert.True(other == chamber, $"Seed {crypt.Seed}: chambers {chamber} and {other} touch at {cell}");
        }
    }

    [Fact]
    public void Every_chamber_connects_once_to_an_earlier_one_so_all_are_reachable()
    {
        foreach (var crypt in Crypts.Value)
        {
            var layout = crypt.Layout!;
            Assert.Null(layout.ConnectionOf(1));
            foreach (var chamber in crypt.Chambers.Skip(1))
            {
                var connection = Assert.Single(layout.Connections, c => c.FromChamber == chamber.Number);
                Assert.True(connection.ToChamber < chamber.Number, $"Seed {crypt.Seed}: chamber {chamber.Number} attaches to later chamber {connection.ToChamber}");
            }

            // Walk from the entrance through the connections.
            var reached = new HashSet<int> { 1 };
            bool grew = true;
            while (grew)
            {
                grew = false;
                foreach (var c in layout.Connections)
                    if (reached.Contains(c.ToChamber) && reached.Add(c.FromChamber)) grew = true;
            }
            Assert.Equal(crypt.Chambers.Select(c => c.Number).ToHashSet(), reached);
        }
    }

    [Fact]
    public void Connections_join_the_attached_wall_to_the_new_chambers_exit()
    {
        foreach (var crypt in Crypts.Value)
        {
            var layout = crypt.Layout!;
            foreach (var c in layout.Connections)
            {
                Assert.Equal(c.AttachCell.Step(c.AttachSide), c.Corridor[0]);
                Assert.Equal(c.ExitCell.Step(c.ExitSide), c.Corridor[^1]);
                Assert.Equal(c.AttachSide.Opposite(), c.ExitSide); // the door faces the attached tile
                Assert.Contains(c.AttachCell, layout.Placement(c.ToChamber).FloorCells);
                Assert.Contains(c.ExitCell, layout.Placement(c.FromChamber).FloorCells);
            }
        }
    }

    [Fact]
    public void Same_seed_gives_same_layout()
    {
        string Text(Crypt c) => string.Join(";", c.Layout!.Placements.Select(p => $"{p.ChamberNumber}:{p.Geomorph.Id}@{p.OffsetX},{p.OffsetY}r{p.Rotation}"))
            + "|" + string.Join(";", c.Layout.Connections.Select(x => $"{x.FromChamber}>{x.ToChamber}:{x.Type}:{string.Join(",", x.Corridor)}"));

        for (int i = 0; i < 50; i++)
        {
            var a = Generator.Generate(new GenerationSettings { Seed = $"same-{i}" });
            var b = Generator.Generate(new GenerationSettings { Seed = $"same-{i}" });
            Assert.Equal(Text(a), Text(b));
        }
    }

    [Fact]
    public void Report_layout_statistics()
    {
        var connections = Crypts.Value.SelectMany(c => c.Layout!.Connections).ToList();
        output.WriteLine($"Crypts: {Crypts.Value.Count}, connections: {connections.Count}");
        foreach (var group in connections.GroupBy(c => c.Type))
            output.WriteLine($"  {group.Key}: {group.Count()}");
        output.WriteLine($"  Max map size: {Crypts.Value.Max(c => c.Layout!.Bounds.Width)} x {Crypts.Value.Max(c => c.Layout!.Bounds.Height)}");
        Assert.NotEmpty(connections);
    }
}
