using Barrowmaze.Core.Generation;
using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Layout;
using Barrowmaze.Core.Model;
using Barrowmaze.Rendering;
using Xunit.Abstractions;

namespace Barrowmaze.Content.Tests;

public class ArmTipLayoutTests(ITestOutputHelper output)
{
    private static readonly CryptGenerator Generator = CryptGenerator.CreateDefault(CoreContent.CreateRegistry());

    private static readonly Lazy<List<Crypt>> Crypts = new(() =>
        Enumerable.Range(0, 2000).Select(i => Generator.Generate(new GenerationSettings { Seed = $"arm-{i}" })).ToList());

    private static IEnumerable<(GridCell Cell, Direction Side, int Chamber)> Tips(CryptLayout layout, int belowChamber = int.MaxValue) =>
        layout.Placements.Where(p => p.ChamberNumber < belowChamber)
            .SelectMany(p => p.Geomorph.ArmTips().Select(t => (p.ToWorld(t.Cell.X, t.Cell.Y), t.Side, p.ChamberNumber)));

    [Fact]
    public void Every_unused_arm_tip_gets_exactly_one_end_and_the_map_draws_it()
    {
        foreach (var crypt in Crypts.Value)
        {
            var layout = crypt.Layout!;
            var used = layout.Connections.Select(c => (c.AttachCell, c.AttachSide)).ToHashSet();
            var usedExits = layout.Connections.Select(c => (c.ExitCell, c.ExitSide)).ToHashSet();
            var openEnds = layout.Placements.SelectMany(p => p.Geomorph.Exits.Where(e => e.Type == ExitType.Open)
                    .Select(e => (Cell: p.ExitCell(e), e.Facing)))
                .Where(e => !used.Contains(e) && !usedExits.Contains(e))
                .Select(e => (e.Cell.X, e.Cell.Y, Side: e.Facing));
            var unused = Tips(layout).Where(t => !used.Contains((t.Cell, t.Side))).Select(t => (t.Cell.X, t.Cell.Y, t.Side))
                .Concat(openEnds).ToList();

            // No open passage end is ever left drawn as open on the map.
            Assert.DoesNotContain(CryptMapBuilder.Build(layout).Exits, e => e.Type == ExitType.Open);

            var ends = layout.ArmEnds.Select(e => (e.Cell.X, e.Cell.Y, e.Side)).ToList();
            Assert.Equal(unused.Count, ends.Distinct().Count());
            Assert.Equal(unused.ToHashSet(), ends.ToHashSet());

            var map = CryptMapBuilder.Build(layout);
            Assert.Equal(
                layout.ArmEnds.Where(e => e.Kind == ArmEndKind.Collapsed).Select(e => (e.Cell.X, e.Cell.Y, e.Side)).ToHashSet(),
                map.CollapsedArms.Select(a => (a.CellX, a.CellY, a.Side)).ToHashSet());
            Assert.All(layout.ArmEnds.Where(e => e.Kind == ArmEndKind.BurialAlcove),
                e => Assert.Contains(GeometryBuilder.NicheAgainst(e.Cell.X, e.Cell.Y, e.Side), map.Alcoves));
            Assert.All(map.CollapsedArms, a => Assert.Equal(5, a.Stones.Count));
        }
    }

    [Fact]
    public void About_three_in_four_unused_arm_ends_are_burial_alcoves()
    {
        var ends = Crypts.Value.SelectMany(c => c.Layout!.ArmEnds).ToList();
        double share = (double)ends.Count(e => e.Kind == ArmEndKind.BurialAlcove) / ends.Count;
        output.WriteLine($"Unused arm ends: {ends.Count}, burial alcoves: {share:P1}");
        Assert.InRange(share, 0.70, 0.80);
    }

    [Fact]
    public void Same_seed_gives_the_same_arm_ends()
    {
        for (int i = 0; i < 200; i++)
        {
            var a = Generator.Generate(new GenerationSettings { Seed = $"arm-{i}" }).Layout!.ArmEnds;
            var b = Generator.Generate(new GenerationSettings { Seed = $"arm-{i}" }).Layout!.ArmEnds;
            Assert.Equal(a, b);
        }
    }

    [Fact]
    public void Alcove_niche_sits_in_the_arm_square_against_the_closed_end()
    {
        var niche = GeometryBuilder.NicheAgainst(3, 5, Direction.North);
        Assert.True(niche.X > 3 && niche.X + niche.Width < 4);
        Assert.True(niche.Y > 5 && niche.Y < 5.2 && niche.Y + niche.Height < 6);
    }

    [Fact]
    public void Report_arm_tip_statistics()
    {
        int tips = 0, used = 0, cryptsWithCollapsed = 0, wallAttachments = 0, wallWhileTipFree = 0;
        foreach (var crypt in Crypts.Value)
        {
            var layout = crypt.Layout!;
            var usedEdges = layout.Connections.Select(c => (c.AttachCell, c.AttachSide)).ToHashSet();
            var all = Tips(layout).ToList();
            tips += all.Count;
            int u = all.Count(t => usedEdges.Contains((t.Cell, t.Side)));
            used += u;
            if (u < all.Count) cryptsWithCollapsed++;

            // For each chamber that went onto a plain wall: was some arm end still open at that moment?
            var tipEdges = all.Select(t => (t.Cell, t.Side)).ToHashSet();
            foreach (var c in layout.Connections.Where(c => !tipEdges.Contains((c.AttachCell, c.AttachSide))))
            {
                wallAttachments++;
                var earlier = layout.Connections.Where(x => x.FromChamber < c.FromChamber).ToList();
                var occupied = layout.Placements.Where(p => p.ChamberNumber < c.FromChamber).SelectMany(p => p.FloorCells)
                    .Concat(earlier.SelectMany(x => x.Corridor)).ToHashSet();
                bool tipFree = Tips(layout, c.FromChamber).Any(t =>
                    !earlier.Any(x => x.AttachCell == t.Cell && x.AttachSide == t.Side) && !occupied.Contains(t.Cell.Step(t.Side)));
                if (tipFree) wallWhileTipFree++;
            }
        }

        output.WriteLine($"Arm tips: {tips}, used: {used} ({100.0 * used / tips:0}%)");
        output.WriteLine($"Crypts with at least one unused arm end: {cryptsWithCollapsed} of {Crypts.Value.Count} ({100.0 * cryptsWithCollapsed / Crypts.Value.Count:0}%)");
        output.WriteLine($"Chambers on plain walls: {wallAttachments}; of those, with an arm end still open (but blocked for that chamber): {wallWhileTipFree}");
        Assert.True(used > tips / 2, "most arm tips should lead somewhere");
    }
}
