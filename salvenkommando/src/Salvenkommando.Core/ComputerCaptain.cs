namespace Salvenkommando.Core;

public enum SearchStrategy { Random, Probability, Sweep, Sector, Edge }

/// <summary>One captain per game; all decisions use previously revealed observations only.</summary>
public sealed partial class ComputerCaptain
{
    private readonly Difficulty difficulty;
    private readonly Random random;
    private Observation[]? previousObservation;
    private int[] previousLengths = Array.Empty<int>();
    private Cell[] previousPlan = Array.Empty<Cell>();
    private BoardShape previousShape;
    private int previousSize, strategyAge, strategyDuration;
    private int sweepOffset, sweepSign, sector, edgeBand;
    public SearchStrategy CurrentStrategy { get; private set; } = SearchStrategy.Random;

    public ComputerCaptain(Difficulty difficulty, Random random)
    {
        if (!Enum.IsDefined(difficulty)) throw new ArgumentOutOfRangeException(nameof(difficulty));
        this.difficulty = difficulty;
        this.random = random ?? throw new ArgumentNullException(nameof(random));
    }

    // For isolated analyses. A live game keeps one captain and calls its instance method.
    public static IReadOnlyList<Cell> Plan(Knowledge knowledge, int count, Difficulty difficulty, Random random) =>
        new ComputerCaptain(difficulty, random).Plan(knowledge, count);

    // No FleetBoard parameter: no hidden positions or results from the current salvo.
    public IReadOnlyList<Cell> Plan(Knowledge knowledge, int count)
    {
        var available = knowledge.UnknownCells.ToArray();
        if (count < 0 || count > available.Length) throw new ArgumentOutOfRangeException(nameof(count));
        if (count == 0) return Array.Empty<Cell>();
        if (previousSize == knowledge.Size && previousShape == knowledge.Shape && previousPlan.Length == count &&
            previousObservation is not null && previousObservation.SequenceEqual(knowledge.Cells) &&
            previousLengths.SequenceEqual(knowledge.RemainingLengths))
            return Array.AsReadOnly(previousPlan.ToArray());

        if (difficulty == Difficulty.Easy)
        {
            random.Shuffle(available);
            return Remember(knowledge, available.Take(count).ToArray());
        }

        var placements = PlausiblePlacements(knowledge);
        ChooseStrategy(knowledge);
        int area = knowledge.Size * knowledge.Size;
        var chosen = new bool[area];
        var searchScores = new double[area];
        var targetScores = new double[area];
        var salvo = new List<Cell>(count);
        int shortest = knowledge.RemainingLengths.DefaultIfEmpty(2).Min();
        int longest = knowledge.RemainingLengths.DefaultIfEmpty(2).Max();
        var clusters = HitClusters(knowledge);
        // Pursue useful extensions, but leave part of a large salvo for finding other ships.
        int pursuitBudget = Math.Min(count, clusters.Sum(c => Math.Max(1, longest - c.Count + (c.Count == 1 ? 2 : 1))));

        for (int shot = 0; shot < count; shot++)
        {
            Array.Clear(searchScores);
            Array.Clear(targetScores);
            foreach (var placement in placements)
            {
                int covered = placement.Unknown.Count(i => chosen[i]);
                // A selected cell is pending, not a hit or miss. Discount redundant coverage,
                // without deleting a hypothesis or learning during the current salvo.
                double discount = placement.Hits > 0 ? .45 : difficulty == Difficulty.Expert ? 3.0 : 1.6;
                double weight = placement.Multiplicity / (1 + covered * discount);
                if (placement.Hits > 0)
                    weight *= Math.Pow(placement.Hits + 1, difficulty == Difficulty.Expert ? 3 : 2);
                var scores = placement.Hits > 0 ? targetScores : searchScores;
                foreach (int index in placement.Unknown)
                    if (!chosen[index]) scores[index] += weight;
            }

            bool pursue = shot < pursuitBudget && targetScores.Any(s => s > 0);
            var scoresToUse = pursue ? targetScores : searchScores;
            if (!scoresToUse.Any(s => s > 0)) scoresToUse = pursue ? searchScores : targetScores;
            bool targeting = ReferenceEquals(scoresToUse, targetScores);
            double peak = scoresToUse.Max();
            var candidates = new List<(Cell Cell, double Weight)>();
            foreach (var cell in available)
            {
                int index = cell.Row * knowledge.Size + cell.Column;
                if (chosen[index]) continue;
                double value = scoresToUse[index];
                if (value <= 0) continue;
                if (targeting)
                {
                    double threshold = difficulty == Difficulty.Expert ? .65 : .35;
                    if (value < peak * threshold) continue;
                    value = Math.Pow(value / peak, difficulty == Difficulty.Expert ? 3 : 1.5);
                }
                else
                {
                    value = Math.Pow(value / peak, difficulty == Difficulty.Expert ? .9 : .6);
                    value *= SearchWeight(cell, knowledge.Size, knowledge.Shape, shortest);
                    if (salvo.Count > 0)
                    {
                        int distance = salvo.Min(c => ClassicMap.Distance(knowledge.Shape, c, cell));
                        if (distance == 1) value *= difficulty == Difficulty.Expert ? .18 : .4;
                        else if (distance == 2) value *= .8;
                    }
                    value = Math.Pow(value, difficulty == Difficulty.Expert ? 2.4 : 1.5);
                }
                candidates.Add((cell, value));
            }

            Cell selected;
            if (candidates.Count == 0)
            {
                // Only fill with inferred water when the salvo needs more shots than
                // there are plausible occupied squares left.
                var rest = available.Where(c => !chosen[c.Row * knowledge.Size + c.Column]).ToArray();
                selected = rest[random.Next(rest.Length)];
            }
            else selected = WeightedPick(candidates);
            chosen[selected.Row * knowledge.Size + selected.Column] = true;
            salvo.Add(selected);
        }
        strategyAge++;
        return Remember(knowledge, salvo.ToArray());
    }

    private Cell WeightedPick(List<(Cell Cell, double Weight)> candidates)
    {
        double draw = random.NextDouble() * candidates.Sum(c => c.Weight);
        foreach (var candidate in candidates)
        {
            draw -= candidate.Weight;
            if (draw <= 0) return candidate.Cell;
        }
        return candidates[^1].Cell;
    }

    private IReadOnlyList<Cell> Remember(Knowledge knowledge, Cell[] plan)
    {
        previousObservation = knowledge.Cells.ToArray();
        previousLengths = knowledge.RemainingLengths.ToArray();
        previousSize = knowledge.Size;
        previousShape = knowledge.Shape;
        previousPlan = plan;
        return Array.AsReadOnly(plan.ToArray());
    }

    private void ChooseStrategy(Knowledge knowledge)
    {
        bool sameMap = previousSize == knowledge.Size && previousShape == knowledge.Shape;
        bool noHits = previousPlan.Length > 0 && sameMap && previousPlan.All(c => knowledge.At(c) == Observation.Miss);
        if (sameMap && CurrentStrategy != SearchStrategy.Random && strategyAge < strategyDuration && !noHits) return;

        int edgeUnknown = 0, edgeTotal = 0, innerUnknown = 0, innerTotal = 0;
        foreach (var cell in ClassicMap.Cells(knowledge.Size, knowledge.Shape))
        {
            bool edge = ClassicMap.IsEdge(knowledge.Size, knowledge.Shape, cell);
            bool unknown = knowledge.At(cell) == Observation.Unknown;
            if (edge) { edgeTotal++; if (unknown) edgeUnknown++; }
            else { innerTotal++; if (unknown) innerUnknown++; }
        }
        bool late = 2 * (edgeUnknown + innerUnknown) < edgeTotal + innerTotal;
        bool neglectedEdges = (double)edgeUnknown / edgeTotal > (double)innerUnknown / Math.Max(1, innerTotal) + .15;
        var choices = new List<(SearchStrategy Strategy, double Weight)>
        {
            (SearchStrategy.Probability, late ? 5 : 3),
            (SearchStrategy.Sweep, late ? 3 : 4),
            (SearchStrategy.Sector, 3),
            (SearchStrategy.Edge, neglectedEdges ? 5 : 2)
        }.Where(x => x.Strategy != CurrentStrategy).ToArray();
        double draw = random.NextDouble() * choices.Sum(x => x.Weight);
        CurrentStrategy = choices[^1].Strategy;
        foreach (var choice in choices)
        {
            draw -= choice.Weight;
            if (draw <= 0) { CurrentStrategy = choice.Strategy; break; }
        }
        strategyAge = 0;
        strategyDuration = difficulty == Difficulty.Expert ? random.Next(1, 3) : random.Next(1, 4);
        sweepOffset = random.Next(knowledge.Shape == BoardShape.Hexagon ? 3 : knowledge.RemainingLengths.DefaultIfEmpty(2).Min());
        sweepSign = random.Next(2) == 0 ? 1 : -1;
        edgeBand = random.Next(1, 3);

        var sectorOptions = knowledge.UnknownCells.GroupBy(c => SectorOf(c, knowledge.Size, knowledge.Shape))
            .Select(g => (Sector: g.Key, Score: g.Count() * (.7 + random.NextDouble() * .6)))
            .OrderByDescending(x => x.Score).Take(3).ToArray();
        sector = sectorOptions[random.Next(sectorOptions.Length)].Sector;
    }

    private double SearchWeight(Cell cell, int size, BoardShape shape, int spacing) => CurrentStrategy switch
    {
        // A hex grid has three color classes: three straight steps along any axis visit all three.
        // Use two classes while a length-two hull is still afloat, then one suffices.
        SearchStrategy.Sweep when shape == BoardShape.Hexagon =>
            ((cell.Row - cell.Column + sweepOffset) % 3 + 3) % 3 < (spacing == 2 ? 2 : 1) ? 2.2 : .25,
        SearchStrategy.Sweep => ((cell.Row + sweepSign * cell.Column + sweepOffset) % spacing + spacing) % spacing == 0 ? 2.2 : .25,
        SearchStrategy.Sector => SectorOf(cell, size, shape) == sector ? 2.6 : .65,
        SearchStrategy.Edge => ClassicMap.DistanceFromEdge(size, shape, cell) < edgeBand ? 2.8 : .55,
        _ => 1
    };

    private static int SectorOf(Cell c, int size, BoardShape shape)
    {
        if (shape == BoardShape.Square)
            return Math.Min(2, c.Row * 3 / size) * 3 + Math.Min(2, c.Column * 3 / size);

        // Axial coordinates split the hexagon into six equal wedges around the center cell.
        int q = c.Column - size / 2, r = c.Row - size / 2;
        if (q == 0 && r == 0) return 6;
        if (q > 0 && r >= 0) return 0;
        if (r > 0) return q + r > 0 ? 1 : 2;
        if (q < 0) return 3;
        return q + r < 0 ? 4 : 5;
    }
}
