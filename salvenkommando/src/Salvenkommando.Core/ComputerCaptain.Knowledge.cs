namespace Salvenkommando.Core;

public sealed partial class ComputerCaptain
{
    private sealed record Placement(int[] Unknown, int Hits, int Multiplicity);

    private static List<Placement> PlausiblePlacements(Knowledge knowledge)
    {
        int size = knowledge.Size;
        var forbidden = new bool[size * size];
        var hits = new List<Cell>();
        var playable = ClassicMap.Cells(size, knowledge.Shape).ToArray();
        foreach (var cell in playable)
        {
            var observation = knowledge.At(cell);
            if (observation == Observation.Hit) hits.Add(cell);
            if (observation is Observation.Miss or Observation.Sunk)
                forbidden[cell.Row * size + cell.Column] = true;
            if (observation == Observation.Sunk)
                foreach (var neighbor in ClassicMap.Neighbors(size, knowledge.Shape, cell))
                    forbidden[neighbor.Row * size + neighbor.Column] = true;
        }
        var result = new List<Placement>();
        foreach (var group in knowledge.RemainingLengths.GroupBy(length => length))
        foreach (var start in playable)
        foreach (var step in ClassicMap.AxisSteps(knowledge.Shape))
        {
            int length = group.Key;
            var end = new Cell(start.Row + (length - 1) * step.Row, start.Column + (length - 1) * step.Column);
            if (!ClassicMap.Contains(size, knowledge.Shape, end)) continue;
            var cells = Enumerable.Range(0, length)
                .Select(i => new Cell(start.Row + i * step.Row, start.Column + i * step.Column)).ToArray();
            if (cells.Any(x => forbidden[x.Row * size + x.Column])) continue;
            // A separate ship cannot touch a known hit. Consequently each candidate must
            // include an entire adjacent hit cluster and follow its established orientation.
            if (hits.Any(hit => !cells.Contains(hit) && cells.Any(c => ClassicMap.Touches(knowledge.Shape, hit, c)))) continue;
            var unknown = cells.Where(x => knowledge.At(x) == Observation.Unknown).Select(x => x.Row * size + x.Column).ToArray();
            if (unknown.Length > 0) result.Add(new Placement(unknown, length - unknown.Length, group.Count()));
        }
        return result;
    }

    private static List<List<Cell>> HitClusters(Knowledge knowledge)
    {
        var remaining = ClassicMap.Cells(knowledge.Size, knowledge.Shape)
            .Where(c => knowledge.At(c) == Observation.Hit).ToHashSet();
        var clusters = new List<List<Cell>>();
        while (remaining.Count > 0)
        {
            var cluster = new List<Cell> { remaining.First() };
            remaining.Remove(cluster[0]);
            for (int i = 0; i < cluster.Count; i++)
            {
                var current = cluster[i];
                foreach (var neighbor in ClassicMap.Neighbors(knowledge.Size, knowledge.Shape, current))
                    if (ClassicMap.Distance(knowledge.Shape, current, neighbor) == 1 && remaining.Remove(neighbor))
                        cluster.Add(neighbor);
            }
            clusters.Add(cluster);
        }
        return clusters;
    }
}
