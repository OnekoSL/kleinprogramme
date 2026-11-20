namespace Salvenkommando.Core;

// Axial coordinates. Headings rotate clockwise, starting with east.
public readonly record struct Hex(int Q, int R)
{
    private static readonly Hex[] Steps = [new(1, 0), new(0, 1), new(-1, 1), new(-1, 0), new(0, -1), new(1, -1)];
    public string Label => $"{(char)('A' + Q)}{R + 1}";
    public Hex Neighbor(int heading)
    {
        var delta = Steps[(heading % 6 + 6) % 6];
        return new Hex(Q + delta.Q, R + delta.R);
    }
    public int DistanceTo(Hex other)
    {
        int dq = Q - other.Q, dr = R - other.R;
        return Math.Max(Math.Abs(dq + dr), Math.Max(Math.Abs(dq), Math.Abs(dr)));
    }
}

public sealed record PirateShip(int Id, int Side, Hex? Position, int Heading, int Speed, int Health)
{
    public int MaxSpeed => Health switch { <= 0 => 0, < 25 => 1, < 50 => 2, _ => 3 };
    public bool IsSunk => Health == 0;
    public string Name => Side == 1 ? $"Blau {Id}" : $"Rot {(Id > 5 ? Id - 5 : Id)}";
}

public enum PirateAction { SailUp, SailDown, TurnLeft, TurnRight, Fire, Repair, Return }
public sealed record PirateOrder(PirateAction Action, Hex? Entry = null);
public readonly record struct CannonHit(PirateShip Target, int Damage);
public readonly record struct PirateShot(Hex From, Hex To, int Damage);
public sealed record PirateFrame(string Label, IReadOnlyList<PirateShip> Ships, IReadOnlyList<string> Events)
{
    public IReadOnlyList<PirateShot> Shots { get; init; } = Array.Empty<PirateShot>();
}

public sealed class PirateGame
{
    public const int Radius = 5;
    public const int Width = 2 * Radius + 1, Height = Width;
    public static Hex Center { get; } = new(Radius, Radius);
    public const int CannonRange = 3, CannonDamage = 16;
    private static readonly int[] BroadsideOffsets = [-2, -1, 1, 2];
    private readonly Random random;
    public IReadOnlyList<PirateShip> Ships { get; private set; }
    public IReadOnlyList<PirateFrame> LastFrames { get; private set; } = Array.Empty<PirateFrame>();
    public int Round { get; private set; } = 1;
    public Outcome Outcome { get; private set; }
    public static IReadOnlyList<Hex> Cells { get; } = Array.AsReadOnly(
        (from r in Enumerable.Range(0, Height)
         from q in Enumerable.Range(0, Width)
         let cell = new Hex(q, r)
         where Contains(cell)
         select cell).ToArray());
    public static bool Contains(Hex cell) =>
        cell.Q >= 0 && cell.Q < Width && cell.R >= 0 && cell.R < Height &&
        cell.DistanceTo(Center) <= Radius;
    public static bool IsEdge(Hex cell) => Contains(cell) && cell.DistanceTo(Center) == Radius;

    public PirateGame(int one, int two, Random random) : this(StartingShips(one, two), random) { }

    public PirateGame(IEnumerable<PirateShip> ships, Random random)
    {
        this.random = random ?? throw new ArgumentNullException(nameof(random));
        var fleet = ships.OrderBy(s => s.Id).ToArray();
        if (fleet.Select(s => s.Id).Distinct().Count() != fleet.Length ||
            fleet.Any(s => s.Side is not (1 or 2) || s.Health is < 0 or > 100 || s.Heading is < 0 or > 5 ||
                s.Speed < 0 || s.Speed > s.MaxSpeed || (s.Position is Hex h && (!Contains(h) || s.IsSunk)) ||
                (s.Position is null && s.Speed != 0)) ||
            fleet.Count(s => s.Side == 1) is < 1 or > 5 || fleet.Count(s => s.Side == 2) is < 1 or > 5)
            throw new ArgumentException("Ungültige Piratenflotte.", nameof(ships));
        if (fleet.Where(s => s.Position.HasValue).GroupBy(s => s.Position).Any(g => g.Count() > 1))
            throw new ArgumentException("Ein Feld kann nur ein Schiff tragen.", nameof(ships));
        Ships = Array.AsReadOnly(fleet);
        Outcome = Result(fleet);
    }

    private static IEnumerable<PirateShip> StartingShips(int one, int two)
    {
        if (one is < 1 or > 5 || two is < 1 or > 5)
            throw new ArgumentOutOfRangeException(one is < 1 or > 5 ? nameof(one) : nameof(two));
        for (int side = 1; side <= 2; side++)
        {
            int count = side == 1 ? one : two;
            for (int i = 0; i < count; i++)
            {
                int row = Center.R + 2 * i - (count - 1);
                // Follow the western edge one hex inland; mirror the other fleet through the center.
                int column = Math.Max(0, Radius - row) + 1;
                var cell = side == 1 ? new Hex(column, row) : new Hex(Width - 1 - column, Height - 1 - row);
                yield return new PirateShip((side - 1) * 5 + i + 1, side, cell, side == 1 ? 0 : 3, 1, 100);
            }
        }
    }

    public bool MustDeployReserves(int side) =>
        Outcome == Outcome.InProgress && NeedsDeployment(Ships, side);

    private static bool NeedsDeployment(IEnumerable<PirateShip> ships, int side) =>
        ships.Any(s => s.Side == side && !s.IsSunk) && !ships.Any(s => s.Side == side && s.Position.HasValue);

    public IReadOnlyList<PirateOrder> LegalOrders(int shipId)
    {
        var ship = Ships.First(s => s.Id == shipId);
        if (Outcome != Outcome.InProgress || ship.IsSunk) return [];
        if (ship.Position is null)
        {
            var orders = new List<PirateOrder>();
            if (!MustDeployReserves(ship.Side)) orders.Add(new(PirateAction.Repair));
            var occupied = Ships.Select(s => s.Position).ToHashSet();
            orders.AddRange(Cells.Where(h => IsEdge(h) && !occupied.Contains(h))
                .Select(h => new PirateOrder(PirateAction.Return, h)));
            return orders;
        }
        var atSea = new List<PirateOrder> { new(PirateAction.Fire), new(PirateAction.TurnLeft), new(PirateAction.TurnRight) };
        if (ship.Speed < ship.MaxSpeed) atSea.Add(new(PirateAction.SailUp));
        if (ship.Speed > 0) atSea.Add(new(PirateAction.SailDown));
        return atSea;
    }

    public static bool OnBroadside(Hex origin, int heading, Hex to)
    {
        int distance = origin.DistanceTo(to);
        if (distance is < 1 or > CannonRange) return false;
        foreach (int offset in BroadsideOffsets)
        {
            var first = origin.Neighbor(heading + offset);
            if (to.Q - origin.Q == (first.Q - origin.Q) * distance &&
                to.R - origin.R == (first.R - origin.R) * distance) return true;
        }
        return false;
    }

    public static IReadOnlyList<CannonHit> BroadsideHits(PirateShip shooter, IEnumerable<PirateShip> ships)
    {
        if (shooter.Position is not Hex origin || shooter.IsSunk) return [];
        var occupied = ships.Where(s => s.Position.HasValue && !s.IsSunk).ToDictionary(s => s.Position!.Value);
        var port = new List<PirateShip>(2);
        var starboard = new List<PirateShip>(2);
        foreach (int offset in BroadsideOffsets)
        {
            var flank = offset < 0 ? port : starboard;
            var cell = origin;
            for (int distance = 1; distance <= CannonRange; distance++)
            {
                cell = cell.Neighbor(shooter.Heading + offset);
                if (!occupied.TryGetValue(cell, out var candidate)) continue;
                if (candidate.Side != shooter.Side) flank.Add(candidate);
                break;
            }
        }
        int damagePerFlank = port.Count > 0 && starboard.Count > 0 ? CannonDamage / 2 : CannonDamage;
        var hits = new List<CannonHit>(port.Count + starboard.Count);
        foreach (var target in port) hits.Add(new CannonHit(target, damagePerFlank / port.Count));
        foreach (var target in starboard) hits.Add(new CannonHit(target, damagePerFlank / starboard.Count));
        return hits;
    }

    public IReadOnlyList<string> Resolve(IReadOnlyDictionary<int, PirateOrder> orders)
    {
        if (Outcome != Outcome.InProgress) throw new InvalidOperationException("Das Gefecht ist beendet.");
        var crews = Ships.Where(s => !s.IsSunk).ToArray();
        if (orders.Count != crews.Length || crews.Any(s =>
            !orders.TryGetValue(s.Id, out var order) || !LegalOrders(s.Id).Contains(order)))
            throw new ArgumentException("Jedes einsatzfähige Schiff benötigt einen gültigen Befehl.", nameof(orders));

        var ships = Ships.ToDictionary(s => s.Id);
        var guns = orders.Where(p => p.Value.Action == PirateAction.Fire).Select(p => p.Key).ToHashSet();
        var frames = new List<PirateFrame>();
        var events = new List<string>();
        var shots = new List<PirateShot>();
        void Frame(string label)
        {
            frames.Add(new(label, Snapshot(ships), events.AsReadOnly()) { Shots = shots.AsReadOnly() });
            events = [];
            shots = [];
        }

        Fire(ships, guns, events, shots);
        Frame("Anfangsfeuer");
        if (Result(ships.Values) == Outcome.InProgress)
        {
            Maneuver(ships, orders, events);
            Frame("Manöver");
            var stopped = new HashSet<int>();
            for (int step = 1; step <= 3; step++)
            {
                bool moving = ships.Values.Any(s => s.Position.HasValue && s.Speed >= step && !stopped.Contains(s.Id));
                // The first checkpoint also covers a return when everyone is stationary.
                if (step > 1 && !moving) break;
                Move(ships, step, stopped, events);
                Fire(ships, guns, events, shots);
                Frame($"Schritt {step}");
                if (Result(ships.Values) != Outcome.InProgress) break;
            }
        }
        foreach (var original in crews.Where(s => s.Position is null))
        {
            var ship = ships[original.Id];
            if (ship.Position.HasValue || ship.IsSunk || ship.Health >= 100) continue;
            int repair = Math.Min(5, 100 - ship.Health);
            ships[ship.Id] = ship with { Health = ship.Health + repair };
            events.Add($"{ship.Name} repariert {repair} Rumpfpunkte auf Reede.");
        }
        Outcome = Result(ships.Values);
        if (Outcome != Outcome.InProgress)
            events.Add(Outcome switch {
                Outcome.Draw => "Unentschieden. Beide Flotten sind gesunken.",
                Outcome.PlayerOneWins => "Blau gewinnt. Die rote Flotte ist gesunken.",
                _ => "Rot gewinnt. Die blaue Flotte ist gesunken."
            });
        else
        {
            foreach (int side in new[] { 1, 2 })
                if (NeedsDeployment(ships.Values, side))
                    events.Add($"{(side == 1 ? "Blau" : "Rot")} muss in der nächsten Runde alle Reserveschiffe einsetzen.");
        }
        Frame("Rundenende");
        Ships = frames[^1].Ships;
        LastFrames = frames.AsReadOnly();
        if (Outcome == Outcome.InProgress) Round++;
        return frames.SelectMany(f => f.Events).ToArray();
    }

    private static IReadOnlyList<PirateShip> Snapshot(Dictionary<int, PirateShip> ships) =>
        Array.AsReadOnly(ships.Values.OrderBy(s => s.Id).ToArray());

    private static Outcome Result(IEnumerable<PirateShip> ships) =>
        (ships.Any(s => s.Side == 1 && !s.IsSunk), ships.Any(s => s.Side == 2 && !s.IsSunk)) switch
        {
            (true, true) => Outcome.InProgress,
            (true, false) => Outcome.PlayerOneWins,
            (false, true) => Outcome.PlayerTwoWins,
            _ => Outcome.Draw
        };

    private static void Fire(Dictionary<int, PirateShip> ships, HashSet<int> guns, List<string> events, List<PirateShot> shots)
    {
        var damage = new Dictionary<int, int>();
        foreach (int id in guns.Order().ToArray())
        {
            var shooter = ships[id];
            var hits = BroadsideHits(shooter, ships.Values);
            if (hits.Count == 0) continue;
            guns.Remove(id);
            foreach (var hit in hits)
            {
                var target = hit.Target;
                shots.Add(new PirateShot(shooter.Position!.Value, target.Position!.Value, hit.Damage));
                damage[target.Id] = damage.GetValueOrDefault(target.Id) + hit.Damage;
                events.Add($"{shooter.Name} trifft {target.Name} auf {target.Position!.Value.Label} (−{hit.Damage}).");
            }
        }
        ApplyDamage(ships, damage, events);
    }

    private static void ApplyDamage(Dictionary<int, PirateShip> ships, Dictionary<int, int> damage, List<string> events)
    {
        foreach (var (id, loss) in damage)
        {
            var ship = ships[id] with { Health = Math.Max(0, ships[id].Health - loss) };
            if (ship.IsSunk)
            {
                ship = ship with { Position = null };
                events.Add($"{ship.Name} sinkt.");
            }
            ships[id] = ship with { Speed = Math.Min(ship.Speed, ship.MaxSpeed) };
        }
    }

    private Dictionary<int, Hex> AllocateEntries(IReadOnlyDictionary<int, PirateOrder> orders)
    {
        var assigned = new Dictionary<int, Hex>();
        var requests = orders.Where(p => p.Value.Action == PirateAction.Return)
            .OrderBy(p => p.Key).GroupBy(p => p.Value.Entry!.Value).ToArray();
        if (requests.Length == 0) return assigned;

        // Use the planning position: opening fire cannot change an already issued order.
        var mandatory = Ships.Where(s => MustDeployReserves(s.Side) && !s.IsSunk).Select(s => s.Id).ToHashSet();
        var displaced = new List<(int ShipId, Hex Requested)>();
        foreach (var group in requests)
        {
            var forced = group.Where(p => mandatory.Contains(p.Key)).Select(p => p.Key).ToArray();
            if (forced.Length == 0)
            {
                if (group.Count() == 1) assigned.Add(group.First().Key, group.Key);
                continue;
            }
            int winner = forced.Length == 1 ? forced[0] : forced[random.Next(forced.Length)];
            assigned.Add(winner, group.Key);
            displaced.AddRange(forced.Where(id => id != winner).Select(id => (id, group.Key)));
        }
        // Honor uncontested choices before finding nearby berths for the remaining ships.
        if (displaced.Count > 0)
        {
            var unavailable = Ships.Where(s => s.Position.HasValue).Select(s => s.Position!.Value)
                .Concat(assigned.Values).ToHashSet();
            var free = Cells.Where(h => IsEdge(h) && !unavailable.Contains(h)).ToList();
            var pending = displaced.ToArray();
            random.Shuffle(pending);
            foreach (var (id, requested) in pending)
            {
                var berth = free.MinBy(h => requested.DistanceTo(h));
                assigned.Add(id, berth);
                free.Remove(berth);
            }
        }
        return assigned;
    }

    private void Maneuver(Dictionary<int, PirateShip> ships, IReadOnlyDictionary<int, PirateOrder> orders, List<string> events)
    {
        var entries = AllocateEntries(orders);
        foreach (var (id, order) in orders.OrderBy(p => p.Key))
        {
            var ship = ships[id];
            if (ship.IsSunk) continue;
            switch (order.Action)
            {
                case PirateAction.SailUp:
                    ships[id] = ship with { Speed = Math.Min(ship.Speed + 1, ship.MaxSpeed) };
                    break;
                case PirateAction.SailDown:
                    ships[id] = ship with { Speed = Math.Max(0, ship.Speed - 1) };
                    break;
                case PirateAction.TurnLeft:
                case PirateAction.TurnRight:
                    int delta = order.Action == PirateAction.TurnLeft ? 5 : 1;
                    ships[id] = ship with { Heading = (ship.Heading + delta) % 6 };
                    break;
                case PirateAction.Return:
                    var requested = order.Entry!.Value;
                    if (!entries.TryGetValue(id, out var cell))
                    {
                        events.Add($"{ship.Name} wartet auf Reede. Mehrere Schiffe wollen nach {requested.Label}.");
                        break;
                    }
                    if (cell != requested)
                        events.Add($"{ship.Name} weicht bei der Pflichtaufstellung von {requested.Label} auf {cell.Label} aus.");
                    int heading = Enumerable.Range(0, 6).Where(h => Contains(cell.Neighbor(h)))
                        .OrderBy(h => cell.Neighbor(h).DistanceTo(Center))
                        .ThenBy(h => IsEdge(cell.Neighbor(h))).First();
                    ships[id] = ship with { Position = cell, Heading = heading, Speed = 0 };
                    events.Add($"{ship.Name} kehrt bei {cell.Label} zurück.");
                    break;
            }
        }
    }

    private void Move(Dictionary<int, PirateShip> ships, int step, HashSet<int> stopped, List<string> events)
    {
        var movers = ships.Values.Where(s => s.Position.HasValue && s.Speed >= step && !stopped.Contains(s.Id))
            .ToDictionary(s => s.Id, s => s.Position!.Value.Neighbor(s.Heading));
        var occupants = ships.Values.Where(s => s.Position.HasValue).ToDictionary(s => s.Position!.Value, s => s.Id);
        var blocked = new HashSet<int>();
        var rams = new HashSet<(int Attacker, int Target)>();
        // Ships arriving on the same hex or crossing the same edge head-on cannot pass.
        foreach (var arrivals in movers.Where(p => Contains(p.Value)).GroupBy(p => p.Value))
        {
            var ids = arrivals.Select(p => p.Key).ToArray();
            if (ids.Length < 2) continue;
            foreach (int id in ids)
            foreach (int other in ids.Where(other => other != id))
            {
                blocked.Add(id);
                rams.Add((id, other));
            }
        }
        foreach (var (id, destination) in movers)
        {
            if (occupants.TryGetValue(destination, out int other) && movers.TryGetValue(other, out var next) &&
                next == ships[id].Position)
            {
                blocked.Add(id);
                rams.Add((id, other));
            }
        }
        // A failed move keeps the old hex occupied. Propagate that obstruction back through
        // any convoy before committing positions, independently of the order of the ships.
        int prior;
        do
        {
            prior = blocked.Count;
            foreach (var (id, destination) in movers)
            {
                if (!occupants.TryGetValue(destination, out int other) || (movers.ContainsKey(other) && !blocked.Contains(other))) continue;
                blocked.Add(id);
                rams.Add((id, other));
            }
        } while (prior != blocked.Count);

        stopped.UnionWith(blocked);
        foreach (var (id, destination) in movers.Where(p => !blocked.Contains(p.Key)))
        {
            var ship = ships[id];
            if (Contains(destination)) ships[id] = ship with { Position = destination };
            else
            {
                ships[id] = ship with { Position = null, Speed = 0 };
                events.Add($"{ship.Name} verlässt das Seegebiet.");
            }
        }
        var damage = new Dictionary<int, int>();
        foreach (var (attacker, target) in rams.OrderBy(pair => pair.Attacker).ThenBy(pair => pair.Target))
        {
            int impact = random.Next(10, 31);
            damage[attacker] = damage.GetValueOrDefault(attacker) + 10;
            damage[target] = damage.GetValueOrDefault(target) + impact;
            events.Add($"{ships[attacker].Name} rammt {ships[target].Name} (−10 selbst, −{impact} am Ziel).");
        }
        ApplyDamage(ships, damage, events);
    }
}
