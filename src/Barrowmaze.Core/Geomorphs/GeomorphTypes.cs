namespace Barrowmaze.Core.Geomorphs;

public enum GeomorphKind { Entrance, Chamber, Connector }

/// <summary>
/// How a floor cell is drawn. Cut = that corner is removed by a diagonal; Round = that corner is a
/// quarter-circle arc of radius 1 cell; Alcove = a burial-alcove cell drawn as a niche.
/// </summary>
public enum CellShape { Full, CutNW, CutNE, CutSE, CutSW, RoundNW, RoundNE, RoundSE, RoundSW, Alcove }

public enum Direction { North, East, South, West }

public enum ExitType { Stairs, Door, Open }

/// <summary>A floor cell. Y grows downward, X rightward.</summary>
public sealed record Cell(int X, int Y, CellShape Shape);

/// <summary>An exit on the floor cell (X, Y). Facing points outward, toward where the marker was drawn.</summary>
public sealed record Exit(int X, int Y, Direction Facing, ExitType Type);

public static class DirectionExtensions
{
    public static (int Dx, int Dy) Offset(this Direction direction) => direction switch
    {
        Direction.North => (0, -1),
        Direction.East => (1, 0),
        Direction.South => (0, 1),
        Direction.West => (-1, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };

    public static Direction Opposite(this Direction direction) => direction.Clockwise(2);

    /// <summary>Turns the direction clockwise by a number of quarter turns (negative turns counter-clockwise).</summary>
    public static Direction Clockwise(this Direction direction, int quarterTurns = 1) =>
        (Direction)((((int)direction + quarterTurns) % 4 + 4) % 4);
}

public static class CellShapeExtensions
{
    public static bool IsCut(this CellShape shape) => shape is CellShape.CutNW or CellShape.CutNE or CellShape.CutSE or CellShape.CutSW;
    public static bool IsRound(this CellShape shape) => shape is CellShape.RoundNW or CellShape.RoundNE or CellShape.RoundSE or CellShape.RoundSW;

    /// <summary>The corner that is cut away or rounded, or null for full and alcove cells.</summary>
    public static Corner? MissingCorner(this CellShape shape) => shape switch
    {
        CellShape.CutNW or CellShape.RoundNW => Corner.NW,
        CellShape.CutNE or CellShape.RoundNE => Corner.NE,
        CellShape.CutSE or CellShape.RoundSE => Corner.SE,
        CellShape.CutSW or CellShape.RoundSW => Corner.SW,
        _ => null,
    };

    /// <summary>True if the cell covers the whole of that side. A cut or rounded corner removes its two sides.</summary>
    public static bool CoversSide(this CellShape shape, Direction side) => shape.MissingCorner() switch
    {
        null => true,
        Corner.NW => side is Direction.East or Direction.South,
        Corner.NE => side is Direction.West or Direction.South,
        Corner.SE => side is Direction.West or Direction.North,
        Corner.SW => side is Direction.East or Direction.North,
        _ => true,
    };

    /// <summary>The shape after a clockwise quarter-turn rotation of the whole geomorph.</summary>
    public static CellShape Clockwise(this CellShape shape, int quarterTurns = 1)
    {
        var corner = shape.MissingCorner();
        if (corner is null) return shape;
        var turned = (Corner)((((int)corner.Value + quarterTurns) % 4 + 4) % 4);
        return shape.IsCut() ? CutAt(turned) : RoundAt(turned);
    }

    public static CellShape CutAt(Corner corner) => corner switch
    {
        Corner.NW => CellShape.CutNW,
        Corner.NE => CellShape.CutNE,
        Corner.SE => CellShape.CutSE,
        _ => CellShape.CutSW,
    };

    public static CellShape RoundAt(Corner corner) => corner switch
    {
        Corner.NW => CellShape.RoundNW,
        Corner.NE => CellShape.RoundNE,
        Corner.SE => CellShape.RoundSE,
        _ => CellShape.RoundSW,
    };
}

/// <summary>Cell corners in clockwise order, so rotating adds quarter turns.</summary>
public enum Corner { NW, NE, SE, SW }
