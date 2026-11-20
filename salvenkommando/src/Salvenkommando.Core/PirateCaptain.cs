namespace Salvenkommando.Core;

/// <summary>Plans from the public fleet positions before either side reveals its orders.</summary>
public static class PirateCaptain
{
    public sealed record Course(int Heading, int Speed, Hex?[] Positions);
    private sealed record Forecast(PirateShip Ship, Course Course, double Probability);

    public static Dictionary<int, PirateOrder> Plan(PirateGame game, int side, Difficulty difficulty, Random random)
    {
        if (side is not (1 or 2)) throw new ArgumentOutOfRangeException(nameof(side));
        if (!Enum.IsDefined(difficulty)) throw new ArgumentOutOfRangeException(nameof(difficulty));
        ArgumentNullException.ThrowIfNull(random);
        var orders = new Dictionary<int, PirateOrder>();
        if (game.Outcome != Outcome.InProgress) return orders;

        var fleet = game.Ships.Where(s => s.Side == side && !s.IsSunk).ToArray();
        var enemies = game.Ships.Where(s => s.Side != side && s.Position.HasValue && !s.IsSunk).ToArray();
        var forecasts = enemies.Select(s => Forecasts(game, s, difficulty).ToArray()).ToArray();
        // A ship yet to receive its order is expected to hold its present course.
        var friendly = fleet.Where(s => s.Position.HasValue)
            .ToDictionary(s => s.Id, s => new Forecast(s, Project(s, PirateAction.Fire), 1));
        var entries = new HashSet<Hex>();
        foreach (var ship in fleet.OrderByDescending(s => s.Position.HasValue).ThenBy(s => s.Id))
        {
            var choices = game.LegalOrders(ship.Id);
            PirateOrder selected;
            if (!ship.Position.HasValue)
            {
                var free = choices.Where(o => o.Entry.HasValue && !entries.Contains(o.Entry.Value)).ToArray();
                bool repair = choices.Any(o => o.Action == PirateAction.Repair) &&
                    ship.Health < 50 && fleet.Count(s => s.Position.HasValue) > 1;
                if (free.Length == 0 || repair)
                    selected = choices.First(o => o.Action == PirateAction.Repair);
                else
                {
                    selected = free.MaxBy(o =>
                    {
                        var entry = o.Entry!.Value;
                        if (enemies.Length == 0) return random.NextDouble();
                        int distance = enemies.Min(e => entry.DistanceTo(e.Position!.Value));
                        return -Math.Abs(distance - 4) + random.NextDouble() * 2;
                    })!;
                    entries.Add(selected.Entry!.Value);
                }
            }
            else
            {
                var friends = friendly.Where(pair => pair.Key != ship.Id).Select(pair => pair.Value).ToArray();
                double noise = difficulty switch { Difficulty.Easy => 22, Difficulty.Tactical => 5, _ => 2 };
                selected = choices.MaxBy(o =>
                    Score(ship, o, forecasts, friends) + random.NextDouble() * noise)!;
                friendly[ship.Id] = new Forecast(ship, Project(ship, selected.Action), 1);
            }
            orders.Add(ship.Id, selected);
        }
        return orders;
    }

    private static IEnumerable<Forecast> Forecasts(PirateGame game, PirateShip enemy, Difficulty difficulty)
    {
        var coast = Project(enemy, PirateAction.Fire);
        if (difficulty != Difficulty.Expert)
        {
            yield return new Forecast(enemy, coast, 1);
            yield break;
        }
        // Vary the prediction, using only maneuvers available to the other captain.
        var maneuvers = game.LegalOrders(enemy.Id).Where(o => o.Action != PirateAction.Fire).ToArray();
        yield return new Forecast(enemy, coast, .55);
        foreach (var maneuver in maneuvers)
            yield return new Forecast(enemy, Project(enemy, maneuver.Action), .45 / maneuvers.Length);
    }

    /// <summary>Projects one ship's ordered course from the initial position through three
    /// movement steps, before damage or collisions with other ships are known.</summary>
    public static Course Project(PirateShip ship, PirateAction action)
    {
        int heading = action switch
        {
            PirateAction.TurnLeft => (ship.Heading + 5) % 6,
            PirateAction.TurnRight => (ship.Heading + 1) % 6,
            _ => ship.Heading
        };
        int speed = action switch
        {
            PirateAction.SailUp => Math.Min(ship.MaxSpeed, ship.Speed + 1),
            PirateAction.SailDown => Math.Max(0, ship.Speed - 1),
            _ => ship.Speed
        };
        var positions = new Hex?[4];
        positions[0] = ship.Position;
        for (int tick = 1; tick <= 3; tick++)
        {
            positions[tick] = positions[tick - 1];
            if (tick <= speed && positions[tick] is Hex from)
            {
                var next = from.Neighbor(heading);
                positions[tick] = PirateGame.Contains(next) ? next : null;
            }
        }
        return new Course(heading, speed, positions);
    }

    private static double Score(PirateShip ship, PirateOrder order, Forecast[][] enemies, Forecast[] friends)
    {
        var course = Project(ship, order.Action);
        double salvo = order.Action == PirateAction.Fire ? EstimateBroadside(ship, course, friends, enemies) : 0;
        // With the opposing fleet in reserve, stay in the area and allow room to maneuver.
        double approach = enemies.Length == 0 ? -course.Speed * 3 : double.NegativeInfinity;
        double collisions = 0;
        foreach (var group in enemies)
        {
            double targetScore = 0;
            foreach (var enemy in group)
            {
                double weight = enemy.Probability;
                if (Enumerable.Range(1, 3).Any(tick => Contact(course, enemy.Course, tick)))
                    collisions += weight * (ship.Health <= 30 ? -15 : enemy.Ship.Health <= 10 ? 16 : -2);

                var lastEnemy = enemy.Course.Positions.LastOrDefault(p => p.HasValue)!.Value;
                if (course.Positions[3] is not Hex end) continue;
                int range = end.DistanceTo(lastEnemy);
                double position = -2.8 * Math.Abs(range - 2);
                if (PirateGame.OnBroadside(end, course.Heading, lastEnemy)) position += 6;
                if (PirateGame.OnBroadside(lastEnemy, enemy.Course.Heading, end)) position -= 3;
                // When becalmed or sailing away, choose a heading from which closing is possible.
                var next = end.Neighbor(course.Heading);
                if (range > 3)
                    position += 4 * (range - next.DistanceTo(lastEnemy)) + Math.Min(course.Speed, 2);
                targetScore += position * weight;
            }
            approach = Math.Max(approach, targetScore);
        }
        double score = salvo + collisions;
        if (course.Positions[3] is not Hex final)
            return score - 95;
        score += approach;
        if (course.Speed > 0 && !PirateGame.Contains(final.Neighbor(course.Heading))) score -= 12;
        foreach (var friend in friends)
            if (Enumerable.Range(1, 3).Any(tick => Contact(course, friend.Course, tick))) score -= 23;
        return score;
    }

    private static double EstimateBroadside(PirateShip shooter, Course course, Forecast[] friends, Forecast[][] enemies)
    {
        if (enemies.Length == 0) return 0;
        var fleet = enemies.Select(options => options[0]).ToArray();
        var opening = PirateGame.BroadsideHits(shooter, friends.Concat(fleet).Select(f => f.Ship));
        if (opening.Count > 0) return HitValue(opening);

        double coasting = FirstBroadsideValue(shooter, course, friends, fleet);
        double expected = coasting;
        // Admiral tests each possible maneuver of one opponent while the others hold course.
        for (int i = 0; i < enemies.Length; i++)
        {
            foreach (var alternative in enemies[i].Skip(1))
            {
                fleet[i] = alternative;
                double change = FirstBroadsideValue(shooter, course, friends, fleet) - coasting;
                expected += change * alternative.Probability / enemies.Length;
            }
            fleet[i] = enemies[i][0];
        }
        return expected;
    }

    private static double FirstBroadsideValue(PirateShip shooter, Course course, Forecast[] friends, Forecast[] enemies)
    {
        var projected = new List<PirateShip>();
        var occupied = new HashSet<Hex>();
        for (int tick = 1; tick < course.Positions.Length; tick++)
        {
            if (course.Positions[tick] is not Hex origin) break;
            projected.Clear();
            occupied.Clear();
            occupied.Add(origin);
            // Projections omit collisions. Prefer a friendly blocker if predicted courses overlap.
            foreach (var contact in friends.Concat(enemies))
                if (contact.Course.Positions[tick] is Hex position && occupied.Add(position))
                    projected.Add(contact.Ship with { Position = position });
            var hits = PirateGame.BroadsideHits(shooter with { Position = origin }, projected);
            if (hits.Count > 0) return HitValue(hits);
        }
        return 0;
    }

    private static double HitValue(IReadOnlyList<CannonHit> hits) =>
        27 + 21 * hits.Count(hit => hit.Damage >= hit.Target.Health);

    private static bool Contact(Course a, Course b, int tick) =>
        a.Positions[tick] is Hex x && b.Positions[tick] is Hex y &&
        (x == y || (a.Positions[tick - 1] == y && b.Positions[tick - 1] == x));

}
