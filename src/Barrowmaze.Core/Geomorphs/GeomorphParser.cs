namespace Barrowmaze.Core.Geomorphs;

/// <summary>
/// Turns ASCII art into a <see cref="Geomorph"/>. One character per 10' cell; Y grows downward.
/// <list type="bullet">
/// <item><c>.</c> or space: rock</item>
/// <item><c>#</c>: floor</item>
/// <item><c>A</c>: burial alcove (floor)</item>
/// <item><c>/</c> <c>\</c>: floor with a corner cut off diagonally. <c>/</c> cuts the north-west corner when
/// there is floor to the south and east, otherwise the south-east. <c>\</c> cuts the north-east corner when
/// there is floor to the south and west, otherwise the south-west.</item>
/// <item><c>(</c> <c>)</c>: floor with a rounded corner. <c>(</c> rounds the north-west corner when there is
/// floor to the south, otherwise the south-west; <c>)</c> the north-east, otherwise the south-east.</item>
/// <item><c>S</c> stairs, <c>D</c> door, <c>+</c> open exit: not floor. Each must touch exactly one floor
/// cell (not diagonally) and becomes an exit on that cell, facing the marker.</item>
/// </list>
/// </summary>
public static class GeomorphParser
{
    public static Geomorph Parse(string id, string name, GeomorphKind kind, string ascii)
    {
        ArgumentNullException.ThrowIfNull(ascii);
        var rows = Normalize(ascii);
        int height = rows.Count;
        int width = rows.Count == 0 ? 0 : rows.Max(r => r.Length);

        char At(int x, int y) => y >= 0 && y < height && x >= 0 && x < rows[y].Length ? rows[y][x] : '.';
        bool IsFloor(int x, int y) => IsFloorChar(At(x, y));

        var cells = new List<Cell>();
        var exits = new List<Exit>();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                char c = rows[y][x];
                switch (c)
                {
                    case '.' or ' ':
                        break;
                    case '#':
                        cells.Add(new Cell(x, y, CellShape.Full));
                        break;
                    case 'A':
                        cells.Add(new Cell(x, y, CellShape.Alcove));
                        break;
                    case '/':
                        cells.Add(new Cell(x, y, IsFloor(x, y + 1) && IsFloor(x + 1, y) ? CellShape.CutNW : CellShape.CutSE));
                        break;
                    case '\\':
                        cells.Add(new Cell(x, y, IsFloor(x, y + 1) && IsFloor(x - 1, y) ? CellShape.CutNE : CellShape.CutSW));
                        break;
                    case '(':
                        cells.Add(new Cell(x, y, IsFloor(x, y + 1) ? CellShape.RoundNW : CellShape.RoundSW));
                        break;
                    case ')':
                        cells.Add(new Cell(x, y, IsFloor(x, y + 1) ? CellShape.RoundNE : CellShape.RoundSE));
                        break;
                    case 'S' or 'D' or '+':
                        exits.Add(ParseExit(id, x, y, c, IsFloor));
                        break;
                    default:
                        throw new FormatException($"Geomorph '{id}': unknown character '{c}' at row {y + 1}, column {x + 1}.");
                }
            }
        }

        if (cells.Count == 0)
            throw new FormatException($"Geomorph '{id}' has no floor cells.");

        return new Geomorph(id, name, kind, cells, exits, width, height);
    }

    private static Exit ParseExit(string id, int x, int y, char marker, Func<int, int, bool> isFloor)
    {
        var attached = Enum.GetValues<Direction>()
            .Select(d => (Direction: d, Offset: d.Offset()))
            .Where(n => isFloor(x + n.Offset.Dx, y + n.Offset.Dy))
            .ToList();

        if (attached.Count != 1)
            throw new FormatException(
                $"Geomorph '{id}': exit '{marker}' at row {y + 1}, column {x + 1} must touch exactly one floor cell (not diagonally); it touches {attached.Count}.");

        var (toFloor, offset) = attached[0];
        var type = marker switch { 'S' => ExitType.Stairs, 'D' => ExitType.Door, _ => ExitType.Open };
        // The exit sits on the floor cell and faces back toward the marker.
        return new Exit(x + offset.Dx, y + offset.Dy, toFloor.Opposite(), type);
    }

    private static bool IsFloorChar(char c) => c is '#' or 'A' or '/' or '\\' or '(' or ')';

    /// <summary>Splits into lines, drops blank lines at the start and end, and trims common indentation.</summary>
    private static List<string> Normalize(string ascii)
    {
        var lines = ascii.Replace("\r", "").Split('\n').Select(l => l.TrimEnd()).ToList();
        while (lines.Count > 0 && lines[0].Length == 0) lines.RemoveAt(0);
        while (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);

        int indent = lines.Where(l => l.Length > 0).Select(l => l.Length - l.TrimStart(' ').Length).DefaultIfEmpty(0).Min();
        return lines.Select(l => l.Length >= indent ? l[indent..] : "").ToList();
    }
}
