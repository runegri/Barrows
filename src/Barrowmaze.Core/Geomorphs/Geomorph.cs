namespace Barrowmaze.Core.Geomorphs;

/// <summary>
/// A room shape on a grid of 10' cells, defined in code as ASCII art (see <see cref="GeomorphParser"/>).
/// Width and Height are the size of the grid, exit markers included.
/// </summary>
public sealed class Geomorph
{
    public Geomorph(string id, string name, GeomorphKind kind, IEnumerable<Cell> cells, IEnumerable<Exit> exits,
        int width, int height, bool circular = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
        Name = name;
        Kind = kind;
        Cells = cells.ToList();
        Exits = exits.ToList();
        Width = width;
        Height = height;
        Circular = circular;
    }

    public string Id { get; }
    public string Name { get; }
    public GeomorphKind Kind { get; }
    public IReadOnlyList<Cell> Cells { get; }
    public IReadOnlyList<Exit> Exits { get; }

    /// <summary>The floor is drawn as the circle inscribed in the cells' bounding box.</summary>
    public bool Circular { get; }

    public int Width { get; }
    public int Height { get; }

    /// <summary>Parses ASCII art. See <see cref="GeomorphParser"/> for the legend.</summary>
    public static Geomorph Parse(string id, string name, GeomorphKind kind, string ascii) =>
        GeomorphParser.Parse(id, name, kind, ascii);

    /// <summary>A copy drawn as a circular room.</summary>
    public Geomorph AsCircle() => new(Id, Name, Kind, Cells, Exits, Width, Height, circular: true);

    /// <summary>A copy turned clockwise by a number of quarter turns (negative turns counter-clockwise).</summary>
    public Geomorph Rotate(int quarterTurns)
    {
        int turns = ((quarterTurns % 4) + 4) % 4;
        var result = this;
        for (int i = 0; i < turns; i++) result = result.RotateOnce();
        return result;
    }

    private Geomorph RotateOnce()
    {
        // Clockwise with Y down: (x, y) -> (H - 1 - y, x).
        int h = Height;
        return new Geomorph(Id, Name, Kind,
            Cells.Select(c => new Cell(h - 1 - c.Y, c.X, c.Shape.Clockwise())),
            Exits.Select(e => new Exit(h - 1 - e.Y, e.X, e.Facing.Clockwise(), e.Type)),
            width: Height, height: Width, Circular);
    }

    public Cell? CellAt(int x, int y) => Cells.FirstOrDefault(c => c.X == x && c.Y == y);

    /// <summary>
    /// The ends of one-square-wide arms: full floor cells with exactly one floor neighbour (not diagonally).
    /// Side is the arm's outer edge, opposite that neighbour. Ends that already carry an exit are left out.
    /// Chambers attach here first; ends left unused are drawn as collapsed.
    /// </summary>
    public IReadOnlyList<(Cell Cell, Direction Side)> ArmTips()
    {
        if (Circular) return [];
        var floor = Cells.Select(c => (c.X, c.Y)).ToHashSet();
        var tips = new List<(Cell, Direction)>();
        foreach (var cell in Cells.Where(c => c.Shape == CellShape.Full))
        {
            var neighbours = Enum.GetValues<Direction>()
                .Where(d => floor.Contains((cell.X + d.Offset().Dx, cell.Y + d.Offset().Dy)))
                .ToList();
            if (neighbours.Count != 1) continue;

            var side = neighbours[0].Opposite();
            if (Exits.Any(e => e.X == cell.X && e.Y == cell.Y)) continue;
            tips.Add((cell, side));
        }
        return tips;
    }

    public override string ToString() => Name;
}
