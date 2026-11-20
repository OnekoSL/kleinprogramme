namespace Salvenkommando.Core;

public enum BoardShape { Square, Hexagon }

public static class ClassicMap
{
    private static readonly IReadOnlyList<Cell> squareAxes = Array.AsReadOnly(new Cell[] { new(0, 1), new(1, 0) });
    private static readonly IReadOnlyList<Cell> hexAxes = Array.AsReadOnly(new Cell[] { new(0, 1), new(1, 0), new(-1, 1) });

    public static IReadOnlyList<Cell> AxisSteps(BoardShape shape) => shape switch
    {
        BoardShape.Square => squareAxes,
        BoardShape.Hexagon => hexAxes,
        _ => throw new ArgumentOutOfRangeException(nameof(shape))
    };

    public static bool Contains(int size, BoardShape shape, Cell cell) =>
        cell.Row >= 0 && cell.Row < size && cell.Column >= 0 && cell.Column < size &&
        DistanceFromEdge(size, shape, cell) >= 0;

    public static int DistanceFromEdge(int size, BoardShape shape, Cell cell) => shape switch
    {
        BoardShape.Square => Math.Min(Math.Min(cell.Row, size - 1 - cell.Row),
                                      Math.Min(cell.Column, size - 1 - cell.Column)),
        BoardShape.Hexagon => size / 2 - Distance(shape, new Cell(size / 2, size / 2), cell),
        _ => throw new ArgumentOutOfRangeException(nameof(shape))
    };

    public static bool IsEdge(int size, BoardShape shape, Cell cell) =>
        Contains(size, shape, cell) && DistanceFromEdge(size, shape, cell) == 0;

    public static int Distance(BoardShape shape, Cell from, Cell to) => shape switch
    {
        BoardShape.Square => Math.Abs(from.Row - to.Row) + Math.Abs(from.Column - to.Column),
        BoardShape.Hexagon => new Hex(from.Column, from.Row).DistanceTo(new Hex(to.Column, to.Row)),
        _ => throw new ArgumentOutOfRangeException(nameof(shape))
    };

    public static IEnumerable<Cell> Cells(int size, BoardShape shape)
    {
        for (int row = 0; row < size; row++)
        for (int column = 0; column < size; column++)
        {
            var cell = new Cell(row, column);
            if (Contains(size, shape, cell)) yield return cell;
        }
    }

    // Square ships must also keep diagonal clearance. On hex maps only fields sharing an edge touch.
    internal static bool Touches(BoardShape shape, Cell first, Cell second) =>
        shape == BoardShape.Square
            ? Math.Abs(first.Row - second.Row) <= 1 && Math.Abs(first.Column - second.Column) <= 1
            : Distance(shape, first, second) <= 1;

    public static IEnumerable<Cell> Neighbors(int size, BoardShape shape, Cell cell)
    {
        for (int dr = -1; dr <= 1; dr++)
        for (int dc = -1; dc <= 1; dc++)
        {
            var other = new Cell(cell.Row + dr, cell.Column + dc);
            if (other != cell && Contains(size, shape, other) && Touches(shape, cell, other))
                yield return other;
        }
    }
}
