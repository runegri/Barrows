using Barrowmaze.Core.Generation;
using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Layout;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Content.Tests;

public class DoorContentTests
{
    private static readonly CryptGenerator Generator = CryptGenerator.CreateDefault(CoreContent.CreateRegistry());

    private static readonly Lazy<List<Crypt>> Crypts = new(() =>
        Enumerable.Range(0, 3000).Select(i => Generator.Generate(new GenerationSettings { Seed = $"doors-{i}" })).ToList());

    private static IEnumerable<Connection> DoorPassages =>
        Crypts.Value.SelectMany(c => c.Layout!.Connections).Where(c => c.Type == ConnectionType.Door);

    /// <summary>Passages touching a round room keep their door in place (see the round-room test), so they are left out.</summary>
    [Fact]
    public void About_half_the_doors_sit_at_the_start_of_their_passage()
    {
        var doors = Crypts.Value.SelectMany(crypt => crypt.Layout!.Connections
            .Where(c => c.Type == ConnectionType.Door)
            .Where(c => !crypt.Layout.Placement(c.FromChamber).Geomorph.Circular && !crypt.Layout.Placement(c.ToChamber).Geomorph.Circular)).ToList();
        double share = doors.Count(c => c.DoorAt == DoorEnd.Attach) / (double)doors.Count;
        Assert.InRange(share, CryptLayout.DoorAtPassageStartChance - 0.04, CryptLayout.DoorAtPassageStartChance + 0.04);
    }

    [Fact]
    public void About_one_door_in_ten_is_secret()
    {
        var doors = DoorPassages.ToList();
        double share = doors.Count(c => c.SecretDoor) / (double)doors.Count;
        Assert.InRange(share, CryptLayout.SecretDoorChance - 0.03, CryptLayout.SecretDoorChance + 0.03);
    }

    [Fact]
    public void About_half_the_secret_doors_have_a_hiding_alcove()
    {
        var secret = Crypts.Value.SelectMany(c => c.Layout!.Connections).Where(c => c.HasSecretDoor).ToList();
        double share = secret.Count(c => c.HidingAlcove) / (double)secret.Count;
        Assert.InRange(share, CryptLayout.SecretDoorAlcoveChance - 0.07, CryptLayout.SecretDoorAlcoveChance + 0.07);
        Assert.DoesNotContain(Crypts.Value.SelectMany(c => c.Layout!.Connections), c => c.HidingAlcove && !c.HasSecretDoor);
    }

    [Fact]
    public void Only_door_passages_get_door_rolls()
    {
        var others = Crypts.Value.SelectMany(c => c.Layout!.Connections).Where(c => c.Type != ConnectionType.Door);
        Assert.All(others, c => Assert.True(c.DoorAt == DoorEnd.Exit && !c.SecretDoor));
    }

    [Fact]
    public void Both_rooms_list_each_secret_door_and_other_rooms_list_none()
    {
        foreach (var crypt in Crypts.Value)
        {
            var layout = crypt.Layout!;
            foreach (var chamber in crypt.Chambers)
            {
                var expected = layout.Connections.Where(c => c.HasSecretDoor)
                    .SelectMany(c => new[] { (c.FromChamber, c.ToChamber), (c.ToChamber, c.FromChamber) })
                    .Where(p => p.Item1 == chamber.Number).Select(p => p.Item2).Order();
                Assert.Equal(expected, layout.SecretDoorsOf(chamber.Number).Order());
            }
        }
        Assert.Contains(Crypts.Value, c => c.Layout!.Connections.Any(k => k.HasSecretDoor));
    }

    [Fact]
    public void Round_rooms_keep_their_doors_and_never_get_a_secret_door()
    {
        int round = 0;
        foreach (var crypt in Crypts.Value)
        {
            var layout = crypt.Layout!;
            foreach (var c in layout.Connections.Where(c => c.Type == ConnectionType.Door))
            {
                bool newRoomRound = layout.Placement(c.FromChamber).Geomorph.Circular;
                bool attachedRoomRound = layout.Placement(c.ToChamber).Geomorph.Circular;
                if (!newRoomRound && !attachedRoomRound) continue;
                round++;
                Assert.Equal(DoorEnd.Exit, c.DoorAt);
                if (newRoomRound) Assert.False(c.SecretDoor, $"Seed {crypt.Seed}: secret door in round chamber {c.FromChamber}");
            }
        }
        Assert.True(round > 100, $"only {round} door passages touch a round room");
    }

    /// <summary>Every door passage shows exactly one door on the map: a door marker, or a secret door.</summary>
    [Fact]
    public void Every_door_passage_is_drawn_with_one_door()
    {
        static bool Same(Barrowmaze.Rendering.LineSegment a, Barrowmaze.Rendering.LineSegment b) =>
            a == b || (a.From == b.To && a.To == b.From);

        foreach (var crypt in Crypts.Value.Take(1000))
        {
            var map = Barrowmaze.Rendering.CryptMapBuilder.Build(crypt);
            foreach (var c in crypt.Layout!.Connections.Where(c => c.Type == ConnectionType.Door))
            {
                var ends = new[]
                {
                    Barrowmaze.Rendering.GeometryBuilder.Edge(c.AttachCell.X, c.AttachCell.Y, c.AttachSide),
                    Barrowmaze.Rendering.GeometryBuilder.Edge(c.ExitCell.X, c.ExitCell.Y, c.ExitSide),
                };
                int doors = map.Exits.Count(e => e.Type == Barrowmaze.Core.Geomorphs.ExitType.Door && ends.Any(end => Same(end, new(e.EdgeFrom, e.EdgeTo))))
                    + map.SecretDoors.Count(s => ends.Any(end => Same(end, s)));
                Assert.True(doors == 1, $"Seed {crypt.Seed}: passage {c.FromChamber}->{c.ToChamber} has {doors} doors drawn");
            }
        }
    }

    /// <summary>
    /// The attached chamber (ToChamber) is always the one nearer the entrance: each chamber joins by one passage
    /// to an earlier one, so the map is a tree rooted at the entrance. The hiding alcove relies on this.
    /// </summary>
    [Fact]
    public void Every_passage_is_reached_from_its_attached_chamber()
    {
        foreach (var crypt in Crypts.Value)
        {
            var layout = crypt.Layout!;
            var depth = new Dictionary<int, int> { [layout.Placements[0].ChamberNumber] = 0 };
            foreach (var c in layout.Connections) depth[c.FromChamber] = depth[c.ToChamber] + 1;
            Assert.All(layout.Connections, c => Assert.True(depth[c.ToChamber] < depth[c.FromChamber]));
            Assert.Equal(layout.Placements.Count, depth.Count);
        }
    }

    /// <summary>Every hiding alcove sits on the near (attached chamber's) side of its secret door.</summary>
    [Fact]
    public void Hiding_alcoves_face_the_explorers()
    {
        foreach (var crypt in Crypts.Value.Where(c => c.Layout!.Connections.Any(k => k.HasSecretDoor)))
        {
            var map = Barrowmaze.Rendering.CryptMapBuilder.Build(crypt);
            foreach (var c in crypt.Layout!.Connections.Where(k => k.HasSecretDoor))
            {
                bool farEnd = c.Type == ConnectionType.Door && c.DoorAt == DoorEnd.Exit;
                var near = crypt.Layout.Placement(c.ToChamber);
                var front = farEnd
                    ? Barrowmaze.Rendering.GeometryBuilder.NicheAgainst(c.Corridor[^1].X, c.Corridor[^1].Y, c.ExitSide.Opposite())
                    : Barrowmaze.Rendering.GeometryBuilder.NicheAgainst(c.AttachCell.X, c.AttachCell.Y, c.AttachSide);
                var behind = farEnd
                    ? Barrowmaze.Rendering.GeometryBuilder.NicheAgainst(c.ExitCell.X, c.ExitCell.Y, c.ExitSide)
                    : Barrowmaze.Rendering.GeometryBuilder.NicheAgainst(c.Corridor[0].X, c.Corridor[0].Y, c.AttachSide.Opposite());
                bool alreadyAlcove = !farEnd && near.Geomorph.CellAt(c.AttachCell.X - near.OffsetX, c.AttachCell.Y - near.OffsetY)?.Shape == CellShape.Alcove;
                bool fits = farEnd || (!near.Geomorph.Circular && !alreadyAlcove);
                if (c.HidingAlcove && fits) Assert.Contains(front, map.Alcoves);
                if (!c.HidingAlcove && !alreadyAlcove) Assert.DoesNotContain(front, map.Alcoves);
                Assert.DoesNotContain(behind, map.Alcoves);
            }
        }
    }

    [Fact]
    public void Same_seed_gives_the_same_doors()
    {
        var a = Generator.Generate(new GenerationSettings { Seed = "doors-again" }).Layout!.Connections;
        var b = Generator.Generate(new GenerationSettings { Seed = "doors-again" }).Layout!.Connections;
        Assert.Equal(a.Select(c => (c.DoorAt, c.SecretDoor)), b.Select(c => (c.DoorAt, c.SecretDoor)));
    }
}
