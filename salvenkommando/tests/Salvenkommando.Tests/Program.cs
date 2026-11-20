using Salvenkommando.Core;

int passed = 0;
void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
void Throws(Action action)
{
    try { action(); } catch (ArgumentException) { return; } catch (InvalidOperationException) { return; }
    throw new Exception("Expected an exception.");
}
void Test(string name, Action action)
{
    try { action(); Console.WriteLine($"PASS  {name}"); passed++; }
    catch (Exception ex) { Console.Error.WriteLine($"FAIL  {name}: {ex}"); Environment.ExitCode = 1; }
}
IEnumerable<Cell> All(FleetBoard board) => board.Cells;
Cell[] Water(FleetBoard board, int count) => All(board).Where(c => board.ShipAt(c) is null && !board.Shots.Contains(c)).Take(count).ToArray();
Game Fresh(int seed = 42, int size = 10, FiringMode mode = FiringMode.Salvo, BoardShape shape = BoardShape.Square) =>
    new(FleetBoard.RandomFleet(size, new Random(seed), shape), FleetBoard.RandomFleet(size, new Random(seed + 1), shape), mode);

Test("Supported board sizes and fleet lengths", () =>
{
    Throws(() => new FleetBoard(9));
    Check(Rules.Fleet.Select(t => t.Length).SequenceEqual(new[] { 5, 4, 3, 3, 2 }), "Wrong fleet");
});
Test("Placement rejects overflow, overlap, diagonal contact; relocation is atomic", () =>
{
    var b = new FleetBoard(10);
    Check(b.Place(0, new Cell(0, 0), false), "First ship");
    Check(!b.Place(1, new Cell(1, 5), true), "Diagonal contact accepted");
    Check(!b.Place(1, new Cell(0, 3), true), "Overlap accepted");
    Check(!b.Place(1, new Cell(8, 8), true), "Overflow accepted");
    Check(b.Place(1, new Cell(2, 0), false), "Separated ship rejected");
    Check(!b.Place(0, new Cell(1, 0), false), "Invalid relocation accepted");
    Check(b.ShipAt(new Cell(0, 0))?.Type.Id == 0, "Failed relocation changed original");
    Check(b.Place(0, new Cell(5, 5), true), "Valid relocation rejected");
    Check(b.ShipAt(new Cell(0, 0)) is null, "Old placement survived");
});
Test("300 random fleets are complete, separated and within bounds", () =>
{
    foreach (int size in Rules.BoardSizes)
    for (int seed = 0; seed < 100; seed++)
    {
        var board = FleetBoard.RandomFleet(size, new Random(seed));
        Check(board.IsReady && board.Ships.Count == 5, "Incomplete fleet");
        Check(board.Ships.SelectMany(s => s.Cells).Distinct().Count() == 17, "Overlap");
        Check(board.Ships.SelectMany(s => s.Cells).All(board.Contains), "Out of bounds");
        foreach (var a in board.Ships)
        foreach (var b in board.Ships.Where(b => b.Type.Id != a.Type.Id))
            Check(a.Cells.All(x => b.Cells.All(y => Math.Abs(x.Row - y.Row) > 1 || Math.Abs(x.Column - y.Column) > 1)), "Ships touch");
    }
});
Test("New games require complete, equal, unshot fleets and copy setup", () =>
{
    var a = FleetBoard.RandomFleet(10, new Random(1));
    Throws(() => new Game(a, new FleetBoard(10)));
    Throws(() => new Game(a, FleetBoard.RandomFleet(12, new Random(2))));
    var game = new Game(a, a);
    a.Clear();
    Check(game.PlayerOne.IsReady && game.PlayerTwo.IsReady, "Game shares mutable setup");
    Check(game.PlayerOneQuota == 20 && game.PlayerTwoQuota == 20, "Initial salvo must be 20");
});
Test("Invalid salvos leave BOTH boards and the round unchanged", () =>
{
    var g = Fresh(); var a = Water(g.PlayerTwo, 20); var b = Water(g.PlayerOne, 20);
    Throws(() => g.Resolve(a.Take(19).ToArray(), b));
    Throws(() => g.Resolve(a, b.Take(19).ToArray()));
    Throws(() => g.Resolve(Enumerable.Repeat(a[0], 20).ToArray(), b));
    var outside = a.ToArray(); outside[0] = new Cell(-1, 0); Throws(() => g.Resolve(outside, b));
    Check(g.Round == 1 && g.History.Count == 0 && g.PlayerOne.Shots.Count == 0 && g.PlayerTwo.Shots.Count == 0, "Partial mutation on invalid input");
});
Test("All 20 shots fire even if both fleets sink: simultaneous draw", () =>
{
    var g = Fresh();
    var a = g.PlayerTwo.Ships.SelectMany(s => s.Cells).Concat(Water(g.PlayerTwo, 3)).ToArray();
    var b = g.PlayerOne.Ships.SelectMany(s => s.Cells).Concat(Water(g.PlayerOne, 3)).ToArray();
    var result = g.Resolve(a, b);
    Check(result.Outcome == Outcome.Draw, "Simultaneous destruction should draw");
    Check(g.PlayerOne.Shots.Count == 20 && g.PlayerTwo.Shots.Count == 20, "Salvo stopped early");
    Check(result.PlayerOne.Sunk.Count == 5 && result.PlayerTwo.Sunk.Count == 5, "Missing sunk reports");
    Throws(() => g.Resolve(a, b));
});
Test("Sinking reduces NEXT quota by four; damage alone keeps four", () =>
{
    var g = Fresh();
    var destroyer = g.PlayerTwo.Ships.Single(s => s.Type.Id == 4);
    var carrier = g.PlayerOne.Ships.Single(s => s.Type.Id == 0);
    var a = destroyer.Cells.Concat(Water(g.PlayerTwo, 18)).ToArray();
    var b = new[] { carrier.Cells[0] }.Concat(Water(g.PlayerOne, 19)).ToArray();
    var result = g.Resolve(a, b);
    Check(result.PlayerTwo.Targets.Count == 20, "Sunk ship lost shots too early");
    Check(g.PlayerOneQuota == 20 && g.PlayerTwoQuota == 16, "Wrong next-round quota");
    Check(result.PlayerOne.Sunk.Single().Id == 4 && result.PlayerTwo.Sunk.Count == 0, "Damage/sinking confused");
    Check(g.Round == 2, "Round didn't advance");
    Throws(() => g.Resolve(a, Water(g.PlayerOne, 16)));
    Check(g.PlayerTwo.Shots.Count == 20, "Repeated targets changed state");
    var next = g.Resolve(Water(g.PlayerTwo, 20), Water(g.PlayerOne, 16));
    Check(next.PlayerOne.Sunk.Count == 0, "Previously sunk ship announced again");
});
Test("Final sweep of the remaining squares completes without deadlock", () =>
{
    var g = Fresh();
    for (int i = 0; i < 4; i++) g.Resolve(Water(g.PlayerTwo, 20), Water(g.PlayerOne, 20));
    // At 20 remaining cells both complete fleets still have their full quota.
    Check(g.PlayerOneQuota == 20 && g.PlayerTwoQuota == 20, "Incorrect cap");
    var final = g.Resolve(All(g.PlayerTwo).Where(c => !g.PlayerTwo.Shots.Contains(c)).ToArray(), All(g.PlayerOne).Where(c => !g.PlayerOne.Shots.Contains(c)).ToArray());
    Check(final.Outcome == Outcome.Draw, "Final sweep failed");
});
Test("Either player can win and the opponent still fires the complete salvo", () =>
{
    foreach (bool firstWins in new[] { true, false })
    {
        var g = Fresh();
        var a = firstWins ? g.PlayerTwo.Ships.SelectMany(s => s.Cells).Concat(Water(g.PlayerTwo, 3)).ToArray() : Water(g.PlayerTwo, 20);
        var b = firstWins ? Water(g.PlayerOne, 20) : g.PlayerOne.Ships.SelectMany(s => s.Cells).Concat(Water(g.PlayerOne, 3)).ToArray();
        var result = g.Resolve(a, b);
        Check(result.Outcome == (firstWins ? Outcome.PlayerOneWins : Outcome.PlayerTwoWins), "Wrong winner");
        Check(result.PlayerOne.Targets.Count == 20 && result.PlayerTwo.Targets.Count == 20, "Losing salvo was shortened");
    }
});
Test("Knowledge conceals every unshot hull and discloses sunk cells only", () =>
{
    var g = Fresh(); var before = g.PlayerOne.Observe();
    Check(before.Cells.All(s => s == Observation.Unknown), "Initial positions leaked");
    var ship = g.PlayerOne.Ships.Single(s => s.Type.Id == 4);
    g.Resolve(Water(g.PlayerTwo, 20), ship.Cells.Concat(Water(g.PlayerOne, 18)).ToArray());
    var view = g.PlayerOne.Observe();
    Check(ship.Cells.All(c => view.At(c) == Observation.Sunk), "Sunk ship not visible");
    Check(view.RemainingLengths.SequenceEqual(new[] { 3, 3, 4, 5 }), "Wrong remaining lengths");
    Check(g.PlayerOne.Ships.Where(s => s.Type.Id != 4).SelectMany(s => s.Cells).All(c => view.At(c) == Observation.Unknown), "Unshot hull leaked");
});
Test("AI plans solely from visible knowledge and respects hits/duplicates", () =>
{
    var g = Fresh();
    var view1 = g.PlayerOne.Observe(); var view2 = g.PlayerTwo.Observe();
    var a = ComputerCaptain.Plan(view1, 20, Difficulty.Tactical, new Random(123));
    var b = ComputerCaptain.Plan(view2, 20, Difficulty.Tactical, new Random(123));
    Check(a.SequenceEqual(b), "Hidden placement affected AI");
    Check(a.Count == 20 && a.Distinct().Count() == 20, "Invalid salvo");
    Check(g.PlayerOne.Shots.Count == 0, "Planning fired shots");
    var cells = Enumerable.Repeat(Observation.Unknown, 100).ToArray();
    cells[44] = Observation.Hit; cells[43] = Observation.Miss; cells[34] = Observation.Miss; cells[54] = Observation.Miss;
    var view = new Knowledge(10, cells, new[] { 2 });
    Check(ComputerCaptain.Plan(view, 1, Difficulty.Tactical, new Random(1)).Single() == new Cell(4, 5), "AI ignored forced continuation");
});
Test("Advanced captains vary their openings across games", () =>
{
    var view = Fresh(size: 12).PlayerOne.Observe();
    foreach (var level in new[] { Difficulty.Tactical, Difficulty.Expert })
    {
        var strategies = new HashSet<SearchStrategy>();
        var openings = new HashSet<string>();
        var firstTargets = new HashSet<Cell>();
        for (int seed = 0; seed < 80; seed++)
        {
            var captain = new ComputerCaptain(level, new Random(seed));
            var plan = captain.Plan(view, 5);
            strategies.Add(captain.CurrentStrategy);
            openings.Add(string.Join(";", plan.OrderBy(c => c.Row).ThenBy(c => c.Column)));
            firstTargets.Add(plan[0]);
        }
        Check(strategies.Count == 4, $"{level} did not use all search approaches");
        Check(openings.Count >= 75 && firstTargets.Count >= 30, $"{level} openings are too repetitive");
    }
});
Test("Unsuccessful salvos trigger a change without a fixed strategy cycle", () =>
{
    foreach (var level in new[] { Difficulty.Tactical, Difficulty.Expert })
    {
        var paths = new HashSet<string>();
        for (int seed = 0; seed < 24; seed++)
        {
            var cells = new Observation[144];
            var captain = new ComputerCaptain(level, new Random(seed));
            var path = new List<SearchStrategy>();
            for (int round = 0; round < 8; round++)
            {
                var plan = captain.Plan(new Knowledge(12, cells, new[] { 2, 3, 3, 4, 5 }), 5);
                if (path.Count > 0) Check(captain.CurrentStrategy != path[^1], "Misses did not change the search");
                path.Add(captain.CurrentStrategy);
                foreach (var cell in plan) cells[cell.Row * 12 + cell.Column] = Observation.Miss;
            }
            Check(path.Distinct().Count() >= 3, "Search only alternates between two approaches");
            paths.Add(string.Join(";", path));
        }
        Check(paths.Count >= 20, "Games follow the same strategy cycle");
    }
});
Test("Repeated planning preserves the pending salvo and next-round random state", () =>
{
    foreach (var level in Enum.GetValues<Difficulty>())
    {
        var first = new ComputerCaptain(level, new Random(72));
        var second = new ComputerCaptain(level, new Random(72));
        var cells = new Observation[100];
        var lengths = new[] { 2, 3, 3, 4, 5 };
        for (int round = 0; round < 8; round++)
        {
            var view = new Knowledge(10, cells, lengths);
            var plan = first.Plan(view, 5);
            Check(plan.SequenceEqual(second.Plan(view, 5)), "Equal public history produced different plans");
            var strategy = first.CurrentStrategy;
            for (int repeat = 0; repeat < 5; repeat++)
                Check(plan.SequenceEqual(first.Plan(new Knowledge(10, cells.ToArray(), lengths.ToArray()), 5)), "Pending salvo was rerolled");
            Check(first.CurrentStrategy == strategy, "Pending salvo changed strategy");
            foreach (var cell in plan) cells[cell.Row * 10 + cell.Column] = Observation.Miss;
        }
    }
});
Test("Advanced captains finish a known ship line in either orientation", () =>
{
    foreach (var level in new[] { Difficulty.Tactical, Difficulty.Expert })
    foreach (bool vertical in new[] { false, true })
    for (int seed = 0; seed < 30; seed++)
    {
        var cells = new Observation[100];
        cells[44] = Observation.Hit;
        cells[vertical ? 54 : 45] = Observation.Hit;
        cells[vertical ? 34 : 43] = Observation.Miss;
        var plan = new ComputerCaptain(level, new Random(seed)).Plan(new Knowledge(10, cells, new[] { 2, 3 }), 1);
        Check(plan.Single() == (vertical ? new Cell(6, 4) : new Cell(4, 6)), "Ignored forced continuation of a two-hit ship");
    }
});
Test("Advanced search avoids the water around sunk ships unless quota requires it", () =>
{
    foreach (var level in new[] { Difficulty.Tactical, Difficulty.Expert })
    {
        var cells = new Observation[100];
        cells[44] = cells[45] = Observation.Sunk;
        var view = new Knowledge(10, cells, new[] { 3, 3, 4, 5 });
        var plan = new ComputerCaptain(level, new Random(18)).Plan(view, 20);
        Check(plan.All(c => c.Row < 3 || c.Row > 5 || c.Column < 3 || c.Column > 6), "Fired into known water near a sunk ship");
        var all = new ComputerCaptain(level, new Random(18)).Plan(view, 98);
        Check(all.Count == 98 && all.Distinct().Count() == 98 && all.All(c => view.At(c) == Observation.Unknown), "Could not fill quota with remaining unknown cells");
    }
});
Test("Captains validate quotas and handle empty salvos", () =>
{
    Throws(() => new ComputerCaptain((Difficulty)99, new Random(1)));
    foreach (var level in Enum.GetValues<Difficulty>())
    {
        var captain = new ComputerCaptain(level, new Random(1));
        var view = Fresh().PlayerOne.Observe();
        Check(captain.Plan(view, 0).Count == 0, "Empty salvo failed");
        Throws(() => captain.Plan(view, -1));
        Throws(() => captain.Plan(view, 101));
    }
});
Test("Three selectable rules begin with 20, 17 and 5 shots; original remains default", () =>
{
    Check(Fresh().Mode == FiringMode.Salvo, "Original default changed");
    foreach (var (mode, quota) in new[] { (FiringMode.Salvo, 20), (FiringMode.Damage, 17), (FiringMode.Fixed, 5) })
    {
        var g = Fresh(mode: mode);
        Check(g.Mode == mode && g.PlayerOneQuota == quota && g.PlayerTwoQuota == quota, "Wrong starting quota");
        Check(g.PlayerOne.IntactCells == 17, "Wrong intact field count");
    }
    Throws(() => Fresh(mode: (FiringMode)999));
});
Test("Damage mode counts individual hits next round, including partly damaged ships", () =>
{
    var g = Fresh(mode: FiringMode.Damage);
    var carrier = g.PlayerOne.Ships.Single(s => s.Type.Id == 0);
    var roundOne = g.Resolve(Water(g.PlayerTwo, 17), carrier.Cells.Take(3).Concat(Water(g.PlayerOne, 14)).ToArray());
    Check(roundOne.PlayerOne.Targets.Count == 17 && roundOne.PlayerTwo.Targets.Count == 17, "Damage shortened the current salvo");
    Check(g.PlayerOne.Afloat == 5 && g.PlayerOne.IntactCells == 14 && g.PlayerOneQuota == 14, "Three hits should leave 14 shots even though all five ships still float");
    Check(g.PlayerTwoQuota == 17, "Misses reduced the opponent's firepower");
    Throws(() => g.Resolve(Water(g.PlayerTwo, 17), Water(g.PlayerOne, 17)));
    Check(g.Round == 2 && g.PlayerOne.Shots.Count == 17, "Invalid old quota partially modified the game");
    var roundTwo = g.Resolve(Water(g.PlayerTwo, 14), carrier.Cells.Skip(3).Concat(Water(g.PlayerOne, 15)).ToArray());
    Check(roundTwo.PlayerTwo.Sunk.Single().Id == 0, "Carrier should sink");
    Check(g.PlayerOne.Afloat == 4 && g.PlayerOneQuota == 12, "Sinking counted earlier damage twice");
});
Test("Fixed salvo remains five after sinking and partial damage", () =>
{
    var g = Fresh(mode: FiringMode.Fixed);
    var carrier = g.PlayerOne.Ships.Single(s => s.Type.Id == 0);
    g.Resolve(Water(g.PlayerTwo, 5), carrier.Cells);
    Check(g.PlayerOne.Afloat == 4 && g.PlayerOneQuota == 5 && g.PlayerTwoQuota == 5, "Sinking reduced fixed salvo");
    var battleship = g.PlayerOne.Ships.Single(s => s.Type.Id == 1);
    g.Resolve(Water(g.PlayerTwo, 5), battleship.Cells.Take(1).Concat(Water(g.PlayerOne, 4)).ToArray());
    Check(g.PlayerOne.IntactCells == 11 && g.PlayerOneQuota == 5, "Partial damage reduced fixed salvo");
});
Test("Every mode validates both complete salvo sizes before modifying the game", () =>
{
    foreach (var mode in Enum.GetValues<FiringMode>())
    {
        var g = Fresh(mode: mode);
        var own = Water(g.PlayerTwo, g.PlayerOneQuota);
        var opponent = Water(g.PlayerOne, g.PlayerTwoQuota);
        Throws(() => g.Resolve(own, opponent.Skip(1).ToArray()));
        Throws(() => g.Resolve(own.Concat(Water(g.PlayerTwo, own.Length + 1).TakeLast(1)).ToArray(), opponent));
        Check(g.History.Count == 0 && g.PlayerOne.Shots.Count == 0 && g.PlayerTwo.Shots.Count == 0, "Partial round committed");
    }
});
Test("All modes allow simultaneous final destruction and reject further rounds", () =>
{
    foreach (var mode in Enum.GetValues<FiringMode>())
    {
        var g = Fresh(mode: mode);
        while (g.Outcome == Outcome.InProgress)
        {
            int q1 = g.PlayerOneQuota, q2 = g.PlayerTwoQuota;
            var a = g.PlayerTwo.Ships.SelectMany(s => s.Cells).Where(c => !g.PlayerTwo.Shots.Contains(c)).Concat(Water(g.PlayerTwo, q1)).Take(q1).ToArray();
            var b = g.PlayerOne.Ships.SelectMany(s => s.Cells).Where(c => !g.PlayerOne.Shots.Contains(c)).Concat(Water(g.PlayerOne, q2)).Take(q2).ToArray();
            var result = g.Resolve(a, b);
            Check(result.PlayerOne.Targets.Count == q1 && result.PlayerTwo.Targets.Count == q2, "Final salvo cut short");
        }
        Check(g.Outcome == Outcome.Draw && g.PlayerOneQuota == 0 && g.PlayerTwoQuota == 0, "Wrong ending");
        Throws(() => g.Resolve(Array.Empty<Cell>(), Array.Empty<Cell>()));
    }
});
Test("Fixed salvo caps at four remaining targets on a 12 by 12 board", () =>
{
    var g = Fresh(size: 12, mode: FiringMode.Fixed);
    for (int i = 0; i < 28; i++)
    {
        var a = g.PlayerTwo.Observe().UnknownCells.OrderBy(c => g.PlayerTwo.ShipAt(c) is null ? 0 : 1).Take(5).ToArray();
        var b = g.PlayerOne.Observe().UnknownCells.OrderBy(c => g.PlayerOne.ShipAt(c) is null ? 0 : 1).Take(5).ToArray();
        g.Resolve(a, b);
    }
    Check(g.Outcome == Outcome.InProgress && g.PlayerOneQuota == 4 && g.PlayerTwoQuota == 4, "Remaining fields should cap the five-shot salvo");
    var final = g.Resolve(g.PlayerTwo.Observe().UnknownCells.ToArray(), g.PlayerOne.Observe().UnknownCells.ToArray());
    Check(final.Outcome == Outcome.Draw, "Capped final salvo failed");
});
Test("Hex maps have six sides, three ship axes and only playable water in the shot budget", () =>
{
    foreach (var (width, count) in new[] { (9, 61), (11, 91), (13, 127) })
    {
        var board = new FleetBoard(width, BoardShape.Hexagon);
        var rows = board.Cells.GroupBy(c => c.Row).OrderBy(g => g.Key).Select(g => g.Count());
        Check(rows.SequenceEqual(Enumerable.Range(0, width).Select(r => width - Math.Abs(r - width / 2))), "Wrong hex outline");
        Check(board.Cells.Distinct().Count() == count && board.UnshotCount == count, "Padded corners counted as sea");
        Check(!board.Contains(new Cell(0, 0)) && !board.Contains(new Cell(width - 1, width - 1)), "Corner admitted");
        var view = board.Observe();
        Check(view.At(new Cell(0, 0)) == Observation.Outside && view.UnknownCells.ToHashSet().SetEquals(board.Cells), "Observer sees targets outside the map");
    }
    var compact = new FleetBoard(9, BoardShape.Hexagon);
    Check(compact.Place(0, new Cell(6, 2), 2) && compact.Ships.Single().Cells.Last() == new Cell(2, 6), "Third axis failed");
    Check(!compact.Place(1, new Cell(0, 4), 2), "Hull extends beyond hex edge");
    compact.Clear();
    Check(compact.Place(4, new Cell(4, 2), 0), "Destroyer placement failed");
    Check(!compact.Place(2, new Cell(5, 3), 0) && compact.Place(2, new Cell(5, 4), 0), "Gap rule does not follow the six neighbors");

    foreach (int width in Rules.HexBoardSizes)
    for (int seed = 0; seed < 24; seed++)
    {
        var board = FleetBoard.RandomFleet(width, new Random(seed), BoardShape.Hexagon);
        var hull = board.Ships.SelectMany(ship => ship.Cells).ToArray();
        Check(board.IsReady && hull.Distinct().Count() == 17 && hull.All(board.Contains), "Invalid generated fleet");
        foreach (var ship in board.Ships)
        foreach (var a in ship.Cells)
        foreach (var b in board.Ships.Where(other => other.Type != ship.Type).SelectMany(other => other.Cells))
        {
            int dr = a.Row - b.Row, dc = a.Column - b.Column;
            Check(Math.Max(Math.Abs(dr + dc), Math.Max(Math.Abs(dr), Math.Abs(dc))) > 1, "Generated hex ships touch");
        }
    }
});
Test("Hex corner shots are rejected atomically and the final single target is playable", () =>
{
    var game = Fresh(size: 9, shape: BoardShape.Hexagon);
    var bad = Water(game.PlayerOne, 20);
    bad[0] = new Cell(0, 0);
    Throws(() => game.Resolve(Water(game.PlayerTwo, 20), bad));
    Check(game.Round == 1 && game.PlayerTwo.Shots.Count == 0 && game.PlayerOne.Shots.Count == 0, "Invalid corner caused partial round");
    for (int i = 0; i < 2; i++) game.Resolve(Water(game.PlayerTwo, 20), Water(game.PlayerOne, 20));
    Cell[] AlmostAll(FleetBoard b) => Water(b, 4).Concat(b.Ships.SelectMany(s => s.Cells).Take(16)).ToArray();
    game.Resolve(AlmostAll(game.PlayerTwo), AlmostAll(game.PlayerOne));
    Check(game.PlayerOneQuota == 1 && game.PlayerTwoQuota == 1, "Empty corners inflated the remaining quota");
    game.Resolve(game.PlayerTwo.Observe().UnknownCells.ToArray(), game.PlayerOne.Observe().UnknownCells.ToArray());
    Check(game.Outcome == Outcome.Draw, "Final shared shot did not end the hex game");
});
Test("Computer targeting on the three axes of a hex map", HexCaptainTests.Run);
Test("540 full AI games cover both map shapes, all firing modes, sizes and difficulty levels", () =>
{
    int cappedSalvos = 0;
    foreach (var mode in Enum.GetValues<FiringMode>())
    foreach (var shape in new[] { BoardShape.Square, BoardShape.Hexagon })
    foreach (int size in shape == BoardShape.Hexagon ? Rules.HexBoardSizes : Rules.BoardSizes)
    for (int seed = 0; seed < 30; seed++)
    {
        var g = Fresh(seed * 7, size, mode, shape);
        var firstCaptain = new ComputerCaptain((Difficulty)(seed % 3), new Random(seed * 2));
        var secondCaptain = new ComputerCaptain((Difficulty)(seed / 3 % 3), new Random(seed * 2 + 1));
        while (g.Outcome == Outcome.InProgress)
        {
            Check(g.Round <= g.PlayerOne.Cells.Count, "Game did not terminate");
            Check(g.PlayerOneQuota > 0 && g.PlayerTwoQuota > 0, "A live fleet cannot fire");
            if (g.PlayerOneQuota < Rules.ShotBudget(g.PlayerOne, mode)) { cappedSalvos++; Check(g.PlayerOneQuota == g.PlayerTwo.UnshotCount, "Wrong capped target count"); }
            if (g.PlayerTwoQuota < Rules.ShotBudget(g.PlayerTwo, mode)) { cappedSalvos++; Check(g.PlayerTwoQuota == g.PlayerOne.UnshotCount, "Wrong capped target count"); }
            var a = firstCaptain.Plan(g.PlayerTwo.Observe(), g.PlayerOneQuota);
            var b = secondCaptain.Plan(g.PlayerOne.Observe(), g.PlayerTwoQuota);
            int priorOne = g.PlayerOne.Shots.Count, priorTwo = g.PlayerTwo.Shots.Count;
            g.Resolve(a, b);
            Check(g.PlayerOne.Shots.Count == priorOne + b.Count && g.PlayerTwo.Shots.Count == priorTwo + a.Count, "A shot was lost or repeated");
        }
        Check(g.PlayerOne.Afloat == 0 || g.PlayerTwo.Afloat == 0, "False victory");
    }
    Console.WriteLine($"      Includes {cappedSalvos} salvos capped to the remaining target squares.");
});
Test("Karibikgefecht: rules and computer games", PirateTests.Run);
Test("Karibikgefecht: 16 damage shared between broadsides and visible targets", PirateTests.BroadsideDamage);
Test("Karibikgefecht: mandatory reserves and contested returns", PirateReserveTests.Run);
Console.WriteLine($"\n{passed} tests passed.");
