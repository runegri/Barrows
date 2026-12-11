using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Randomness;

namespace Barrowmaze.Core.Layout;

/// <summary>
/// Places the crypt's geomorphs on one map. Deterministic: the same chambers and random source always give
/// the same layout.
/// <list type="number">
/// <item>The entrance goes at the origin, unrotated (stairs facing south). Its stairs cell is kept free.</item>
/// <item>Each further chamber attaches by its door (a connector by its first open exit) to a free rock cell
/// next to the wall of a placed tile. That cell becomes a 10' passage, and the chamber is turned so its door
/// faces the wall. Tiles keep at least one cell of rock between them (diagonals included) so walls stay distinct.</item>
/// <item>Free open exits of connectors are tried first, then the free ends of one-square-wide arms on any
/// tile, then the walls of the entrance and of the latest chamber, then all other walls. Each group is
/// shuffled with the seed.</item>
/// <item>If nothing fits, a straight corridor of 2–6 cells is run out from a wall, ending in a secret door
/// (PDF: "add secret doors or connect when necessary").</item>
/// </list>
/// </summary>
public static class LayoutEngine
{
    public const int MinSecretCorridor = 2;
    public const int MaxSecretCorridor = 6;

    /// <summary>Lays out chambers in order; the first must be the entrance.</summary>
    /// <param name="seed">Only used in error messages.</param>
    public static CryptLayout Layout(IReadOnlyList<(int Number, Geomorph Geomorph)> chambers, IRng rng, string? seed = null)
    {
        ArgumentNullException.ThrowIfNull(chambers);
        if (chambers.Count == 0) throw new ArgumentException("A crypt needs at least an entrance.", nameof(chambers));

        var builder = new Builder();
        var (entranceNumber, entrance) = chambers[0];
        builder.PlaceEntrance(entranceNumber, entrance);

        foreach (var (number, geomorph) in chambers.Skip(1))
        {
            if (!builder.TryAttach(number, geomorph, rng))
                throw new InvalidOperationException(
                    $"Could not lay out chamber {number} ({geomorph.Name}) for seed '{seed ?? rng.Seed.ToString()}'.");
        }

        return builder.Build();
    }

    /// <summary>
    /// A place to attach: free cell T next to perimeter floor cell F of a placed tile. Side points from F to T.
    /// OpenExit is set when F–T is a connector's free open exit (then T is that exit's marker cell).
    /// </summary>
    private sealed record Candidate(int Chamber, GridCell F, Direction Side, Exit? OpenExit)
    {
        public GridCell T => F.Step(Side);
    }

    private sealed class Builder
    {
        private readonly List<PlacedGeomorph> _placements = [];
        private readonly List<Connection> _connections = [];
        private readonly Dictionary<GridCell, Occupant> _occupied = [];

        /// <summary>Open exits of placed connectors that nothing is attached to yet.</summary>
        private readonly List<(int Chamber, Exit Exit)> _freeOpenExits = [];

        public void PlaceEntrance(int number, Geomorph geomorph)
        {
            var placed = new PlacedGeomorph(number, geomorph, 0, 0, 0);
            Commit(placed, corridor: [], usedExit: null);
            AddFreeOpenExits(placed, usedExit: null);
        }

        public bool TryAttach(int number, Geomorph geomorph, IRng rng)
        {
            int exitIndex = AttachExitIndex(geomorph);
            if (exitIndex < 0) return false;

            var candidates = Candidates(rng);

            foreach (var candidate in candidates)
                if (TryPlace(number, geomorph, exitIndex, candidate, corridorLength: 1))
                    return true;

            for (int length = MinSecretCorridor; length <= MaxSecretCorridor; length++)
                foreach (var candidate in candidates)
                    if (TryPlace(number, geomorph, exitIndex, candidate, length))
                        return true;

            return false;
        }

        public CryptLayout Build() => new(_placements, _connections, _occupied);

        /// <summary>Chambers attach by their door; connectors by their first open exit.</summary>
        private static int AttachExitIndex(Geomorph geomorph)
        {
            var wanted = geomorph.Kind == GeomorphKind.Connector ? ExitType.Open : ExitType.Door;
            for (int i = 0; i < geomorph.Exits.Count; i++)
                if (geomorph.Exits[i].Type == wanted) return i;
            for (int i = 0; i < geomorph.Exits.Count; i++)
                if (geomorph.Exits[i].Type != ExitType.Stairs) return i;
            return -1;
        }

        private List<Candidate> Candidates(IRng rng)
        {
            var openExits = _freeOpenExits
                .Select(e => new Candidate(e.Chamber, Placement(e.Chamber).ExitCell(e.Exit), e.Exit.Facing, e.Exit))
                .ToList();

            var armTips = _placements.SelectMany(ArmTipCandidates).ToList();
            var tipEdges = armTips.Select(c => (c.F, c.Side)).ToHashSet();

            var preferred = new HashSet<int> { _placements[0].ChamberNumber, _placements[^1].ChamberNumber };
            var near = new List<Candidate>();
            var far = new List<Candidate>();
            foreach (var placed in _placements)
                (preferred.Contains(placed.ChamberNumber) ? near : far)
                    .AddRange(WallCandidates(placed).Where(c => !tipEdges.Contains((c.F, c.Side))));

            Shuffle(openExits, rng);
            Shuffle(armTips, rng);
            Shuffle(near, rng);
            Shuffle(far, rng);
            return [.. openExits, .. armTips, .. near, .. far];
        }

        /// <summary>Free ends of one-square-wide arms (see <see cref="Geomorph.ArmTips"/>) on a placed tile.</summary>
        private IEnumerable<Candidate> ArmTipCandidates(PlacedGeomorph placed)
        {
            foreach (var (cell, side) in placed.Geomorph.ArmTips())
            {
                var f = placed.ToWorld(cell.X, cell.Y);
                if (_occupied.ContainsKey(f.Step(side))) continue;
                if (_connections.Any(c => c.AttachCell == f && c.AttachSide == side)) continue;
                yield return new Candidate(placed.ChamberNumber, f, side, null);
            }
        }

        /// <summary>Straight wall edges of a tile with free rock beyond them. Cut, round and alcove cells and existing exits are skipped.</summary>
        private IEnumerable<Candidate> WallCandidates(PlacedGeomorph placed)
        {
            var g = placed.Geomorph;
            var floor = g.Cells.Select(c => (c.X, c.Y)).ToHashSet();
            var exitEdges = g.Exits.Select(e => (e.X, e.Y, e.Facing)).ToHashSet();

            foreach (var cell in g.Cells)
            {
                if (cell.Shape != CellShape.Full) continue;
                foreach (var side in Enum.GetValues<Direction>())
                {
                    var (dx, dy) = side.Offset();
                    if (floor.Contains((cell.X + dx, cell.Y + dy))) continue;
                    if (exitEdges.Contains((cell.X, cell.Y, side))) continue;
                    if (g.Circular && !TouchesCircle(g, cell, side)) continue;

                    var f = placed.ToWorld(cell.X, cell.Y);
                    if (_occupied.ContainsKey(f.Step(side))) continue;
                    yield return new Candidate(placed.ChamberNumber, f, side, null);
                }
            }
        }

        /// <summary>In a circular room only the middle of each bounding-box side lies on the circle.</summary>
        private static bool TouchesCircle(Geomorph g, Cell cell, Direction side)
        {
            int minX = g.Cells.Min(c => c.X), maxX = g.Cells.Max(c => c.X) + 1;
            int minY = g.Cells.Min(c => c.Y), maxY = g.Cells.Max(c => c.Y) + 1;
            double cx = (minX + maxX) / 2.0, cy = (minY + maxY) / 2.0, r = Math.Min(maxX - minX, maxY - minY) / 2.0;
            var (dx, dy) = side.Offset();
            double mx = cell.X + 0.5 + dx * 0.5, my = cell.Y + 0.5 + dy * 0.5;
            return Math.Abs(Math.Sqrt((mx - cx) * (mx - cx) + (my - cy) * (my - cy)) - r) < 1e-9;
        }

        private bool TryPlace(int number, Geomorph geomorph, int exitIndex, Candidate at, int corridorLength)
        {
            // Turn the new geomorph so its exit faces back toward the attached tile.
            var toward = at.Side.Opposite();
            int turns = ((int)toward - (int)geomorph.Exits[exitIndex].Facing + 4) % 4;
            var rotated = geomorph.Rotate(turns);
            var exit = rotated.Exits[exitIndex];

            var corridor = Enumerable.Range(0, corridorLength).Select(i => at.T.Step(at.Side, i)).ToList();
            var marker = corridor[^1];
            var (dx, dy) = exit.Facing.Offset();
            var placed = new PlacedGeomorph(number, rotated, turns, marker.X - exit.X - dx, marker.Y - exit.Y - dy);

            if (!CorridorFits(corridor, at)) return false;

            var corridorSet = corridor.ToHashSet();
            var floor = placed.FloorCells.ToList();
            foreach (var cell in floor)
            {
                if (_occupied.ContainsKey(cell) || corridorSet.Contains(cell)) return false;
                // The corridor end may already be occupied when it is a connector's open-exit marker.
                if (Neighbours(cell).Any(n => n != marker && _occupied.ContainsKey(n))) return false;
                // Only the exit cell may touch the corridor, and only its end.
                if (Neighbours(cell).Any(n => corridorSet.Contains(n) && n != marker)) return false;
            }

            foreach (var other in rotated.Exits.Where(e => e != exit))
            {
                var m = placed.MarkerCell(other);
                if (_occupied.ContainsKey(m) || corridorSet.Contains(m)) return false;
                if (Neighbours(m).Any(n => _occupied.ContainsKey(n))) return false;
            }

            // A long corridor from a plain wall ends in a secret door; from an open exit it is just a longer passage.
            var type = corridorLength > 1 && at.OpenExit is null ? ConnectionType.Secret
                : exit.Type == ExitType.Open ? ConnectionType.Open
                : ConnectionType.Door;

            Commit(placed, corridor, exit);
            _connections.Add(new Connection(number, at.Chamber, corridor, at.F, at.Side, placed.ExitCell(exit), exit.Facing, exit.Type, type));

            if (at.OpenExit is not null)
                _freeOpenExits.RemoveAll(e => e.Chamber == at.Chamber && e.Exit == at.OpenExit);
            AddFreeOpenExits(placed, usedExit: exit);
            return true;
        }

        /// <summary>
        /// Corridor cells must be free. The first may touch only the tile it attaches to (its wall and, when
        /// attaching to an open exit, that exit's own marker cell); the rest must have rock all around.
        /// </summary>
        private bool CorridorFits(List<GridCell> corridor, Candidate at)
        {
            for (int i = 0; i < corridor.Count; i++)
            {
                var cell = corridor[i];
                if (_occupied.TryGetValue(cell, out var own))
                {
                    bool isAttachedMarker = i == 0 && at.OpenExit is not null && own.ChamberNumber == at.Chamber && own.Kind == OccupantKind.Marker;
                    if (!isAttachedMarker) return false;
                }

                foreach (var n in Neighbours(cell))
                {
                    if (!_occupied.TryGetValue(n, out var o)) continue;
                    if (i == 0 && o.ChamberNumber == at.Chamber && o.Kind == OccupantKind.Floor) continue;
                    return false;
                }
            }
            return true;
        }

        private void Commit(PlacedGeomorph placed, List<GridCell> corridor, Exit? usedExit)
        {
            _placements.Add(placed);
            foreach (var cell in placed.FloorCells)
                _occupied[cell] = new Occupant(OccupantKind.Floor, placed.ChamberNumber);
            foreach (var exit in placed.Geomorph.Exits.Where(e => e != usedExit))
                _occupied[placed.MarkerCell(exit)] = new Occupant(OccupantKind.Marker, placed.ChamberNumber);
            foreach (var cell in corridor)
                _occupied[cell] = new Occupant(OccupantKind.Corridor, placed.ChamberNumber);
        }

        private void AddFreeOpenExits(PlacedGeomorph placed, Exit? usedExit)
        {
            foreach (var exit in placed.Geomorph.Exits.Where(e => e.Type == ExitType.Open && e != usedExit))
                _freeOpenExits.Add((placed.ChamberNumber, exit));
        }

        private PlacedGeomorph Placement(int chamber) => _placements.First(p => p.ChamberNumber == chamber);

        private static IEnumerable<GridCell> Neighbours(GridCell cell)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (dx != 0 || dy != 0)
                        yield return new GridCell(cell.X + dx, cell.Y + dy);
        }

        private static void Shuffle<T>(List<T> list, IRng rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
