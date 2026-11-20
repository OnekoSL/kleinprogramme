namespace Salvenkommando.Core;

public readonly record struct Cell(int Row, int Column)
{
    public string Label => $"{(char)('A' + Column)}{Row + 1}";
}

public sealed record ShipType(int Id, string Name, int Length);

public static class Rules
{
    public const int ShotsPerShip = 4;
    public const int FixedSalvoSize = 5;
    public static IReadOnlyList<int> BoardSizes { get; } = Array.AsReadOnly(new[] { 10, 12, 14 });
    public static IReadOnlyList<int> HexBoardSizes { get; } = Array.AsReadOnly(new[] { 9, 11, 13 });
    public static IReadOnlyList<ShipType> Fleet { get; } = Array.AsReadOnly(new[]
    {
        new ShipType(0, "Flugzeugträger", 5),
        new ShipType(1, "Schlachtschiff", 4),
        new ShipType(2, "Kreuzer", 3),
        new ShipType(3, "U-Boot", 3),
        new ShipType(4, "Zerstörer", 2)
    });

    public static int ShotBudget(FleetBoard fleet, FiringMode mode) => mode switch
    {
        FiringMode.Salvo => fleet.Afloat * ShotsPerShip,
        FiringMode.Damage => fleet.IntactCells,
        FiringMode.Fixed => fleet.Afloat > 0 ? FixedSalvoSize : 0,
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };
}

public sealed record Ship(ShipType Type, IReadOnlyList<Cell> Cells);
public enum Observation { Unknown, Miss, Hit, Sunk, Outside }
public enum Outcome { InProgress, PlayerOneWins, PlayerTwoWins, Draw }
public enum Difficulty { Easy, Tactical, Expert }
public enum FiringMode { Salvo, Damage, Fixed }

// Contains only the information that is visible to the attacker.
public sealed record Knowledge(int Size, IReadOnlyList<Observation> Cells, IReadOnlyList<int> RemainingLengths,
    BoardShape Shape = BoardShape.Square)
{
    public Observation At(Cell cell) => ClassicMap.Contains(Size, Shape, cell)
        ? Cells[cell.Row * Size + cell.Column] : Observation.Outside;
    public IEnumerable<Cell> UnknownCells => ClassicMap.Cells(Size, Shape)
        .Where(c => Cells[c.Row * Size + c.Column] == Observation.Unknown);
}

public sealed class FleetBoard
{
    private readonly Dictionary<int, Ship> ships = new();
    private readonly HashSet<Cell> shots = new();
    public int Size { get; }
    public BoardShape Shape { get; }
    public IReadOnlyList<Cell> Cells { get; }
    public IReadOnlyCollection<Ship> Ships => ships.Values;
    public IReadOnlySet<Cell> Shots => shots;
    public int Afloat => ships.Values.Count(s => !IsSunk(s));
    public int IntactCells => ships.Values.Sum(s => s.Cells.Count(c => !shots.Contains(c)));
    public int UnshotCount => Cells.Count - shots.Count;
    public bool IsReady => Rules.Fleet.All(t => ships.ContainsKey(t.Id));

    public FleetBoard(int size, BoardShape shape = BoardShape.Square)
    {
        var supported = shape switch
        {
            BoardShape.Square => Rules.BoardSizes,
            BoardShape.Hexagon => Rules.HexBoardSizes,
            _ => throw new ArgumentOutOfRangeException(nameof(shape))
        };
        if (!supported.Contains(size)) throw new ArgumentOutOfRangeException(nameof(size));
        Size = size;
        Shape = shape;
        Cells = Array.AsReadOnly(ClassicMap.Cells(size, shape).ToArray());
    }

    public bool Contains(Cell c) => ClassicMap.Contains(Size, Shape, c);
    public Ship? ShipAt(Cell cell) => ships.Values.FirstOrDefault(s => s.Cells.Contains(cell));
    public bool IsSunk(Ship ship) => ship.Cells.All(shots.Contains);
    public static IReadOnlyList<Cell> Footprint(int shipId, Cell start, bool vertical) =>
        FootprintAlong(shipId, start, ClassicMap.AxisSteps(BoardShape.Square)[vertical ? 1 : 0]);

    public IReadOnlyList<Cell> Footprint(int shipId, Cell start, int orientation) =>
        FootprintAlong(shipId, start, ClassicMap.AxisSteps(Shape)[orientation]);

    private static IReadOnlyList<Cell> FootprintAlong(int shipId, Cell start, Cell step)
    {
        var type = Rules.Fleet.Single(t => t.Id == shipId);
        return Array.AsReadOnly(Enumerable.Range(0, type.Length)
            .Select(i => new Cell(start.Row + i * step.Row, start.Column + i * step.Column)).ToArray());
    }

    public bool CanPlace(int shipId, Cell start, bool vertical) => CanPlace(shipId, start, vertical ? 1 : 0);

    public bool CanPlace(int shipId, Cell start, int orientation)
    {
        if (shots.Count != 0 || orientation < 0 || orientation >= ClassicMap.AxisSteps(Shape).Count) return false;
        var cells = Footprint(shipId, start, orientation);
        if (cells.Any(c => !Contains(c))) return false;
        return ships.Values.Where(s => s.Type.Id != shipId).All(s => s.Cells.All(existing =>
            cells.All(c => !ClassicMap.Touches(Shape, c, existing))));
    }

    public bool Place(int shipId, Cell start, bool vertical) => Place(shipId, start, vertical ? 1 : 0);

    public bool Place(int shipId, Cell start, int orientation)
    {
        if (!CanPlace(shipId, start, orientation)) return false;
        ships[shipId] = new Ship(Rules.Fleet.Single(t => t.Id == shipId), Footprint(shipId, start, orientation));
        return true;
    }

    public bool Remove(int shipId)
    {
        if (shots.Count != 0) throw new InvalidOperationException("Eine laufende Flotte lässt sich nicht verändern.");
        return ships.Remove(shipId);
    }

    public void Clear()
    {
        if (shots.Count != 0) throw new InvalidOperationException("Eine laufende Flotte lässt sich nicht verändern.");
        ships.Clear();
    }

    public static FleetBoard RandomFleet(int size, Random random, BoardShape shape = BoardShape.Square)
    {
        int orientations = ClassicMap.AxisSteps(shape).Count;
        // Full restart prevents a partial fleet if an unlucky placement blocks the remaining ships.
        for (int attempt = 0; attempt < 1000; attempt++)
        {
            var board = new FleetBoard(size, shape);
            foreach (var type in Rules.Fleet)
            {
                var candidates = new List<(Cell Cell, int Orientation)>();
                foreach (var cell in board.Cells)
                for (int axis = 0; axis < orientations; axis++)
                    if (board.CanPlace(type.Id, cell, axis)) candidates.Add((cell, axis));
                if (candidates.Count == 0) break;
                var selected = candidates[random.Next(candidates.Count)];
                board.Place(type.Id, selected.Cell, selected.Orientation);
            }
            if (board.IsReady) return board;
        }
        throw new InvalidOperationException("Es konnte keine vollständige Flotte aufgestellt werden.");
    }

    public FleetBoard Copy()
    {
        var result = new FleetBoard(Size, Shape);
        foreach (var ship in ships.Values) result.ships.Add(ship.Type.Id, ship);
        result.shots.UnionWith(shots);
        return result;
    }

    internal void Fire(IReadOnlyList<Cell> cells) => shots.UnionWith(cells);

    public Knowledge Observe()
    {
        var visible = new Observation[Size * Size];
        if (Shape == BoardShape.Hexagon)
        {
            Array.Fill(visible, Observation.Outside);
            foreach (var c in Cells) visible[c.Row * Size + c.Column] = Observation.Unknown;
        }
        foreach (var c in shots)
        {
            var ship = ShipAt(c);
            visible[c.Row * Size + c.Column] = ship is null ? Observation.Miss : IsSunk(ship) ? Observation.Sunk : Observation.Hit;
        }
        return new Knowledge(Size, Array.AsReadOnly(visible),
            Array.AsReadOnly(ships.Values.Where(s => !IsSunk(s)).Select(s => s.Type.Length).Order().ToArray()), Shape);
    }
}

public sealed record SalvoResult(IReadOnlyList<Cell> Targets, IReadOnlyList<Cell> Hits, IReadOnlyList<ShipType> Sunk);
public sealed record RoundResult(int Round, SalvoResult PlayerOne, SalvoResult PlayerTwo, Outcome Outcome);

public sealed class Game
{
    public FleetBoard PlayerOne { get; }
    public FleetBoard PlayerTwo { get; }
    public FiringMode Mode { get; }
    public int Round { get; private set; } = 1;
    public Outcome Outcome { get; private set; } = Outcome.InProgress;
    public List<RoundResult> History { get; } = new();
    public int PlayerOneQuota => Outcome == Outcome.InProgress ? Math.Min(Rules.ShotBudget(PlayerOne, Mode), PlayerTwo.UnshotCount) : 0;
    public int PlayerTwoQuota => Outcome == Outcome.InProgress ? Math.Min(Rules.ShotBudget(PlayerTwo, Mode), PlayerOne.UnshotCount) : 0;

    public Game(FleetBoard playerOne, FleetBoard playerTwo, FiringMode mode = FiringMode.Salvo)
    {
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        if (!playerOne.IsReady || !playerTwo.IsReady || playerOne.Size != playerTwo.Size || playerOne.Shape != playerTwo.Shape)
            throw new ArgumentException("Beide Flotten müssen vollständig auf Karten gleicher Form und Größe aufgestellt sein.");
        if (playerOne.Shots.Count != 0 || playerTwo.Shots.Count != 0)
            throw new ArgumentException("Ein neues Gefecht benötigt unbeschossene Flotten.");
        PlayerOne = playerOne.Copy();
        PlayerTwo = playerTwo.Copy();
        Mode = mode;
    }

    public RoundResult Resolve(IReadOnlyList<Cell> playerOneTargets, IReadOnlyList<Cell> playerTwoTargets)
    {
        if (Outcome != Outcome.InProgress) throw new InvalidOperationException("Das Gefecht ist beendet.");
        // Validate both complete salvos against the state at the START of the round before modifying either board.
        Validate(PlayerTwo, playerOneTargets, PlayerOneQuota);
        Validate(PlayerOne, playerTwoTargets, PlayerTwoQuota);
        var sunkOne = PlayerOne.Ships.Where(PlayerOne.IsSunk).Select(s => s.Type.Id).ToHashSet();
        var sunkTwo = PlayerTwo.Ships.Where(PlayerTwo.IsSunk).Select(s => s.Type.Id).ToHashSet();
        PlayerTwo.Fire(playerOneTargets);
        PlayerOne.Fire(playerTwoTargets);
        Outcome = (PlayerOne.Afloat, PlayerTwo.Afloat) switch
        {
            (0, 0) => Outcome.Draw,
            (0, _) => Outcome.PlayerTwoWins,
            (_, 0) => Outcome.PlayerOneWins,
            _ => Outcome.InProgress
        };
        var result = new RoundResult(Round, Result(PlayerTwo, playerOneTargets, sunkTwo), Result(PlayerOne, playerTwoTargets, sunkOne), Outcome);
        History.Add(result);
        if (Outcome == Outcome.InProgress) Round++;
        return result;
    }

    private static void Validate(FleetBoard target, IReadOnlyList<Cell> cells, int quota)
    {
        if (cells.Count != quota) throw new ArgumentException($"Es müssen genau {quota} Ziele markiert sein.");
        if (cells.Distinct().Count() != cells.Count) throw new ArgumentException("Ein Ziel darf nur einmal pro Salve vorkommen.");
        if (cells.Any(c => !target.Contains(c) || target.Shots.Contains(c)))
            throw new ArgumentException("Alle Ziele müssen auf dem Feld liegen und unbeschossen sein.");
    }

    private static SalvoResult Result(FleetBoard target, IReadOnlyList<Cell> cells, HashSet<int> alreadySunk) => new(
        Array.AsReadOnly(cells.ToArray()),
        Array.AsReadOnly(cells.Where(c => target.ShipAt(c) is not null).ToArray()),
        Array.AsReadOnly(target.Ships.Where(s => target.IsSunk(s) && !alreadySunk.Contains(s.Type.Id)).Select(s => s.Type).ToArray()));
}
