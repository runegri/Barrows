using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Randomness;

namespace Barrowmaze.Core.Layout;

/// <summary>A square on the crypt map, in world coordinates (10' per cell, Y downward).</summary>
public readonly record struct GridCell(int X, int Y)
{
    public GridCell Step(Direction direction, int count = 1)
    {
        var (dx, dy) = direction.Offset();
        return new GridCell(X + dx * count, Y + dy * count);
    }

    public override string ToString() => $"({X},{Y})";
}

/// <summary>A geomorph placed on the map. <see cref="Geomorph"/> is already rotated by <see cref="Rotation"/> quarter turns.</summary>
public sealed record PlacedGeomorph(int ChamberNumber, Geomorph Geomorph, int Rotation, int OffsetX, int OffsetY)
{
    public GridCell ToWorld(int x, int y) => new(x + OffsetX, y + OffsetY);

    public IEnumerable<GridCell> FloorCells => Geomorph.Cells.Select(c => ToWorld(c.X, c.Y));

    /// <summary>The floor cell an exit sits on, in world coordinates.</summary>
    public GridCell ExitCell(Exit exit) => ToWorld(exit.X, exit.Y);

    /// <summary>The cell just outside an exit, where its marker (stairs, door, opening) was drawn.</summary>
    public GridCell MarkerCell(Exit exit) => ExitCell(exit).Step(exit.Facing);
}

public enum ConnectionType
{
    /// <summary>The new chamber's door opens onto a 10' passage into the chamber it attaches to.</summary>
    Door,

    /// <summary>An open passage (connector geomorph) leads into the chamber it attaches to.</summary>
    Open,

    /// <summary>No direct spot fitted: a longer corridor ending in a secret door in the attached chamber's wall.</summary>
    Secret,
}

/// <summary>Which end of a <see cref="ConnectionType.Door"/> passage the door sits at.</summary>
public enum DoorEnd
{
    /// <summary>In the new chamber's own wall, at the far end of the passage (the chamber's door as drawn on its geomorph).</summary>
    Exit,

    /// <summary>At the start of the passage, in the wall of the chamber it attaches to; the passage then belongs to the new chamber.</summary>
    Attach,
}

/// <summary>
/// How a chamber joins the map. The corridor runs from the attached chamber's wall (AttachCell, AttachSide)
/// to the new chamber's exit (ExitCell, ExitSide). Corridor[0] is next to AttachCell; the last corridor
/// cell is next to ExitCell.
/// </summary>
public sealed record Connection(
    int FromChamber,
    int ToChamber,
    IReadOnlyList<GridCell> Corridor,
    GridCell AttachCell,
    Direction AttachSide,
    GridCell ExitCell,
    Direction ExitSide,
    ExitType ExitType,
    ConnectionType Type)
{
    /// <summary>For a <see cref="ConnectionType.Door"/> passage: which end the door is at. Set by <see cref="CryptLayout.FurnishDoors"/>.</summary>
    public DoorEnd DoorAt { get; init; } = DoorEnd.Exit;

    /// <summary>For a <see cref="ConnectionType.Door"/> passage: the door is a secret door. Set by <see cref="CryptLayout.FurnishDoors"/>.</summary>
    public bool SecretDoor { get; init; }

    /// <summary>
    /// For a secret door: a burial alcove hides it on the side explorers come from. Otherwise a door at the far end
    /// leaves a plain dead-end passage, and one at the start of the passage a plain wall.
    /// Set by <see cref="CryptLayout.FurnishDoors"/>.
    /// </summary>
    public bool HidingAlcove { get; init; }

    /// <summary>True when a secret door leads through this connection: a rolled one, or the fallback secret corridor.</summary>
    public bool HasSecretDoor => Type == ConnectionType.Secret || (Type == ConnectionType.Door && SecretDoor);
}

public enum OccupantKind { Floor, Marker, Corridor }

/// <summary>What fills a map cell. ChamberNumber is the tile (or, for corridors, the chamber the corridor belongs to).</summary>
public readonly record struct Occupant(OccupantKind Kind, int ChamberNumber);

/// <summary>Inclusive cell bounds.</summary>
public sealed record LayoutBounds(int MinX, int MinY, int MaxX, int MaxY)
{
    public int Width => MaxX - MinX + 1;
    public int Height => MaxY - MinY + 1;
}

/// <summary>The whole crypt map: where each geomorph sits and how they join.</summary>
public sealed class CryptLayout
{
    public CryptLayout(IEnumerable<PlacedGeomorph> placements, IEnumerable<Connection> connections, IReadOnlyDictionary<GridCell, Occupant> occupancy)
    {
        Placements = placements.ToList();
        Connections = connections.ToList();
        Occupancy = new Dictionary<GridCell, Occupant>(occupancy);
        ArmEnds = UnusedArmTips().ToList();
        Bounds = Occupancy.Count == 0
            ? new LayoutBounds(0, 0, 0, 0)
            : new LayoutBounds(Occupancy.Keys.Min(c => c.X), Occupancy.Keys.Min(c => c.Y), Occupancy.Keys.Max(c => c.X), Occupancy.Keys.Max(c => c.Y));
    }

    public IReadOnlyList<PlacedGeomorph> Placements { get; }
    public IReadOnlyList<Connection> Connections { get; private set; }

    /// <summary>Every used cell: tile floors, exit markers (like the entrance stairs) and corridors.</summary>
    public IReadOnlyDictionary<GridCell, Occupant> Occupancy { get; }

    public LayoutBounds Bounds { get; }

    /// <summary>
    /// Ends of one-square-wide arms and open exits (passage ends) that nothing attaches to, and what closes each one.
    /// All start as collapsed; <see cref="FurnishArmEnds"/> turns most of them into burial alcoves.
    /// </summary>
    public IReadOnlyList<ArmEnd> ArmEnds { get; private set; } = [];

    /// <summary>Chance that an unused arm end is a burial alcove rather than rubble.</summary>
    public const double AlcoveChance = 0.75;

    /// <summary>Rolls burial alcove or rubble for every unused arm end, in placement order, from <paramref name="rng"/>.</summary>
    public void FurnishArmEnds(IRng rng) =>
        ArmEnds = UnusedArmTips()
            .Select(t => t with { Kind = rng.Chance(AlcoveChance) ? ArmEndKind.BurialAlcove : ArmEndKind.Collapsed })
            .ToList();

    /// <summary>Chance that a door is placed at the start of its passage instead of in the new chamber's wall.</summary>
    public const double DoorAtPassageStartChance = 0.5;

    /// <summary>Chance that a door is a secret door.</summary>
    public const double SecretDoorChance = 0.1;

    /// <summary>Chance that a secret door has a burial alcove in front of it.</summary>
    public const double SecretDoorAlcoveChance = 0.5;

    /// <summary>
    /// Rolls, for every door passage in placement order, which end its door sits at (from <paramref name="placementRng"/>)
    /// whether it is secret (from <paramref name="secretRng"/>) and, for a secret door, whether a burial alcove hides it
    /// (from <paramref name="alcoveRng"/>). Separate streams, so changing one chance never changes the other rolls.
    /// <para>Round rooms keep their doors where the geomorph has them: a passage touching a round room never has
    /// its door moved (a round wall cannot be drawn open), and a door in a round wall is never secret (too obvious).
    /// Both rolls are still made for those passages, so they do not shift the rolls of the other doors.</para>
    /// </summary>
    public void FurnishDoors(IRng placementRng, IRng secretRng, IRng alcoveRng) =>
        Connections = Connections
            .Select(c =>
            {
                if (c.Type == ConnectionType.Secret) return c with { HidingAlcove = alcoveRng.Chance(SecretDoorAlcoveChance) };
                if (c.Type != ConnectionType.Door) return c;
                bool moveRoll = placementRng.Chance(DoorAtPassageStartChance);
                bool secretRoll = secretRng.Chance(SecretDoorChance);

                bool newRoomRound = Placement(c.FromChamber).Geomorph.Circular;
                bool attachedRoomRound = Placement(c.ToChamber).Geomorph.Circular;
                var doorAt = moveRoll && !newRoomRound && !attachedRoomRound ? DoorEnd.Attach : DoorEnd.Exit;
                bool doorInRoundWall = doorAt == DoorEnd.Exit ? newRoomRound : attachedRoomRound;
                bool secret = secretRoll && !doorInRoundWall;
                return c with { DoorAt = doorAt, SecretDoor = secret, HidingAlcove = secret && alcoveRng.Chance(SecretDoorAlcoveChance) };
            })
            .ToList();

    /// <summary>The chambers that <paramref name="chamberNumber"/> is joined to by a secret door, in connection order.</summary>
    public IEnumerable<int> SecretDoorsOf(int chamberNumber) =>
        Connections.Where(c => c.HasSecretDoor && (c.FromChamber == chamberNumber || c.ToChamber == chamberNumber))
            .Select(c => c.FromChamber == chamberNumber ? c.ToChamber : c.FromChamber);

    private IEnumerable<ArmEnd> UnusedArmTips()
    {
        var used = Connections.Select(c => (c.AttachCell, c.AttachSide))
            .Concat(Connections.Select(c => (c.ExitCell, c.ExitSide)))
            .ToHashSet();
        foreach (var placed in Placements)
        {
            foreach (var (tip, side) in placed.Geomorph.ArmTips())
            {
                var cell = placed.ToWorld(tip.X, tip.Y);
                if (!used.Contains((cell, side)))
                    yield return new ArmEnd(placed.ChamberNumber, cell, side, ArmEndKind.Collapsed);
            }

            // An open exit (the end of a passage) with nothing attached is closed the same way.
            foreach (var exit in placed.Geomorph.Exits.Where(e => e.Type == ExitType.Open))
            {
                var cell = placed.ToWorld(exit.X, exit.Y);
                if (!used.Contains((cell, exit.Facing)))
                    yield return new ArmEnd(placed.ChamberNumber, cell, exit.Facing, ArmEndKind.Collapsed);
            }
        }
    }

    public Occupant? At(GridCell cell) => Occupancy.TryGetValue(cell, out var o) ? o : null;

    public PlacedGeomorph Placement(int chamberNumber) => Placements.First(p => p.ChamberNumber == chamberNumber);

    /// <summary>The connection that attached this chamber, or null for the entrance.</summary>
    public Connection? ConnectionOf(int chamberNumber) => Connections.FirstOrDefault(c => c.FromChamber == chamberNumber);
}

/// <summary>What closes an arm end that leads nowhere.</summary>
public enum ArmEndKind
{
    /// <summary>A collapsed passage: rubble against the end wall.</summary>
    Collapsed,

    /// <summary>A burial alcove: a niche in the arm's end wall, drawn like the alcoves in rooms.</summary>
    BurialAlcove,
}

/// <summary>The last square of an unused arm on chamber <paramref name="Chamber"/>; <paramref name="Side"/> is its closed end.</summary>
public sealed record ArmEnd(int Chamber, GridCell Cell, Direction Side, ArmEndKind Kind);
