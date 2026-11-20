using Salvenkommando.Core;

internal static class HexCaptainTests
{
    public static void Run()
    {
        foreach (var level in new[] { Difficulty.Tactical, Difficulty.Expert })
        {
            // Two hits on the sloping edge; there is only one continuation on the third ship axis.
            var edge = View(Observation.Unknown, 3, (new(0, 4), Observation.Hit), (new(1, 3), Observation.Hit));
            Check(ComputerCaptain.Plan(edge, 1, level, new Random(1)).Single() == new Cell(2, 2),
                "Missed the forced continuation of a hex ship along the edge");

            // (3,3) can hold another hull: its distance from the sunk ship at (4,4) is two hexes.
            var water = View(Observation.Miss, 2, (new(4, 4), Observation.Sunk), (new(4, 5), Observation.Sunk), (new(4, 6), Observation.Sunk),
                (new(3, 3), Observation.Unknown), (new(2, 3), Observation.Unknown),
                (new(3, 4), Observation.Unknown), (new(5, 3), Observation.Unknown));
            var targets = ComputerCaptain.Plan(water, 2, level, new Random(4));
            Check(targets.ToHashSet().SetEquals(new[] { new Cell(3, 3), new Cell(2, 3) }),
                "Sunk halo did not match the six neighbors of the ship");
        }
        foreach (int diameter in Rules.HexBoardSizes)
        {
            var left = FleetBoard.RandomFleet(diameter, new Random(3), BoardShape.Hexagon).Observe();
            var right = FleetBoard.RandomFleet(diameter, new Random(7), BoardShape.Hexagon).Observe();
            foreach (var level in Enum.GetValues<Difficulty>())
            {
                var captain = new ComputerCaptain(level, new Random(51));
                var plan = captain.Plan(left, 20);
                Check(plan.Distinct().Count() == 20 && plan.All(c => left.At(c) == Observation.Unknown),
                    "Duplicate or off-map hex target");
                Check(ComputerCaptain.Plan(right, 20, level, new Random(51)).SequenceEqual(plan),
                    "Hidden hex deployment changed the opening salvo");
                var sweep = captain.Plan(left, left.UnknownCells.Count());
                Check(sweep.ToHashSet().SetEquals(left.UnknownCells) && sweep.Count == left.UnknownCells.Count(),
                    "Quota sweep did not cover exactly the playable hexes");
            }
        }
    }

    private static Knowledge View(Observation background, int length, params (Cell Cell, Observation Value)[] observations)
    {
        const int diameter = 9;
        var cells = Enumerable.Repeat(background, diameter * diameter).ToArray();
        foreach (var (cell, value) in observations) cells[cell.Row * diameter + cell.Column] = value;
        return new Knowledge(diameter, cells, new[] { length }, BoardShape.Hexagon);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
