using Salvenkommando.Core;

internal static class PirateTests
{
    public static void Run()
    {
        GeometryAndSetup();
        CannonsDuringMovement();
        SimultaneousFire();
        HelmAndSails();
        Collisions();
        DamageLimits();
        LeavingAndReturning();
        ReserveOrders();
        MutualRetreat();
        InvalidOrdersAreAtomic();
        CaptainDecisions();
        SimulatedGames();
    }

    private static PirateShip Ship(int id, int side, int q, int r, int heading = 0, int speed = 0, int hp = 100) =>
        new(id, side, new Hex(q, r), heading, speed, hp);
    private static PirateGame Scenario(params PirateShip[] ships) => new(ships, new Random(123));
    private static PirateShip ShipById(PirateGame game, int id) => game.Ships.Single(s => s.Id == id);
    private static Dictionary<int, PirateOrder> Orders(PirateGame game, params (int Id, PirateOrder Order)[] chosen)
    {
        var orders = game.Ships.Where(s => !s.IsSunk).ToDictionary(s => s.Id,
            s => new PirateOrder(s.Position.HasValue ? PirateAction.Fire : PirateAction.Repair));
        foreach (var (id, order) in chosen) orders[id] = order;
        return orders;
    }
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
    private static void GeometryAndSetup()
    {
        var center = PirateGame.Center;
        var cells = PirateGame.Cells.ToHashSet();
        Check(cells.Count == 91 && PirateGame.Cells.Count == cells.Count, "Unexpected board area or duplicate hex");
        var rowLengths = PirateGame.Cells.GroupBy(cell => cell.R).OrderBy(row => row.Key).Select(row => row.Count());
        Check(rowLengths.SequenceEqual(new[] { 6, 7, 8, 9, 10, 11, 10, 9, 8, 7, 6 }), "Rows do not form a regular hexagon");
        Check(cells.Count(PirateGame.IsEdge) == 30, "Wrong number of perimeter cells");
        var reserve = new PirateShip(3, 1, null, 0, 0, 90);
        var stationed = new[] { Ship(1, 1, 4, 5), Ship(2, 2, 6, 5), reserve };
        var entryOptions = Scenario(stationed).LegalOrders(reserve.Id)
            .Where(o => o.Action == PirateAction.Return).Select(o => o.Entry!.Value).ToHashSet();
        Check(entryOptions.SetEquals(cells.Where(PirateGame.IsEdge)), "Not all six coasts are available for re-entry");
        foreach (var entry in entryOptions)
        {
            var game = Scenario(stationed);
            game.Resolve(Orders(game, (reserve.Id, new PirateOrder(PirateAction.Return, entry))));
            var deployed = ShipById(game, reserve.Id);
            Check(deployed.Position == entry && entry.Neighbor(deployed.Heading).DistanceTo(center) < PirateGame.Radius,
                "Returning ship did not face into the map at " + entry.Label);
        }
        foreach (var cell in cells)
        {
            var neighbors = Enumerable.Range(0, 6).Select(cell.Neighbor);
            Check(PirateGame.IsEdge(cell) == neighbors.Any(neighbor => !cells.Contains(neighbor)), "Wrong boundary for " + cell.Label);
            int dq = cell.Q - center.Q, dr = cell.R - center.R;
            Check(cells.Contains(new Hex(center.Q - dr, center.R + dq + dr)), "Map is not invariant under a 60-degree rotation");
        }
        for (int q = -1; q <= PirateGame.Width; q++)
        for (int r = -1; r <= PirateGame.Height; r++)
            Check(PirateGame.Contains(new Hex(q, r)) == cells.Contains(new Hex(q, r)), "Navigation and map disagree");
        for (int d = 0; d < 6; d++)
        {
            var neighbor = center.Neighbor(d);
            Check(center.DistanceTo(neighbor) == 1 && neighbor.Neighbor((d + 3) % 6) == center, "Broken hex neighbor");
            var corner = center;
            for (int step = 0; step < PirateGame.Radius; step++) corner = corner.Neighbor(d);
            Check(PirateGame.IsEdge(corner) && !PirateGame.Contains(corner.Neighbor(d)), "Missing corner or exit");
        }
        for (int one = 1; one <= 5; one++)
        for (int two = 1; two <= 5; two++)
        {
            var game = new PirateGame(one, two, new Random(one * 8 + two));
            Check(game.Ships.Count(s => s.Side == 1) == one && game.Ships.Count(s => s.Side == 2) == two, "Incorrect fleets");
            Check(game.Ships.All(s => s.Health == 100 && s.Position is Hex h && PirateGame.Contains(h)), "Bad deployment");
            Check(game.Ships.Select(s => s.Position).Distinct().Count() == one + two, "Overlapping deployment");
            if (one == two)
            {
                foreach (var ship in game.Ships.Where(s => s.Side == 1))
                {
                    var position = ship.Position!.Value;
                    var mirror = new Hex(2 * center.Q - position.Q, 2 * center.R - position.R);
                    Check(game.Ships.Any(s => s.Side == 2 && s.Position == mirror && s.Heading == (ship.Heading + 3) % 6),
                        "Starting fleets are not mirror images");
                }
            }
        }
    }
    private static void CannonsDuringMovement()
    {
        // Target reaches the northeast broadside for the first time on the selected tick.
        for (int tick = 1; tick <= 3; tick++)
        {
            int shooterR = 2 + tick;
            var game = Scenario(Ship(1, 1, 5, shooterR), Ship(2, 2, 7, 0, 1, 3));
            game.Resolve(Orders(game));
            Check(ShipById(game, 2).Health == 84, $"Failed to intercept on movement tick {tick}");
            if (tick > 1)
            {
                var slow = Scenario(Ship(1, 1, 5, shooterR), Ship(2, 2, 7, 0, 1, tick - 1));
                slow.Resolve(Orders(slow));
                Check(ShipById(slow, 2).Health == 100, "Ship fired before target was in line");
            }
        }
        var constantLine = Scenario(Ship(1, 1, 4, 3, 0, 2), Ship(2, 2, 4, 5, 0, 2));
        constantLine.Resolve(Orders(constantLine));
        Check(constantLine.Ships.All(s => s.Health == 84), "A cannon fired twice or did not fire at range two");

        var block = Ship(3, 1, 5, 4);
        var shooter = Ship(1, 1, 5, 3);
        var target = Ship(2, 2, 5, 6);
        Check(PirateGame.BroadsideHits(shooter, [shooter, block, target]).Count == 0, "Friendly hull did not block line of fire");
        Check(PirateGame.BroadsideHits(shooter, [target, shooter]).Single().Target.Id == target.Id, "Third hex is out of range");
        Check(PirateGame.BroadsideHits(shooter, [shooter, Ship(2, 2, 5, 7)]).Count == 0, "Hit beyond range");
        Check(PirateGame.BroadsideHits(shooter, [shooter, Ship(2, 2, 7, 3)]).Count == 0, "Fired through the bow");
    }

    public static void BroadsideDamage()
    {
        // Columns are the four firing rays in order: port pair, then starboard pair.
        int[][] cases = [[16,0,0,0], [8,8,0,0], [8,0,0,8], [4,4,0,8], [0,8,4,4], [4,4,4,4]];
        foreach (int heading in Enumerable.Range(0, 6))
        foreach (var expected in cases)
        {
            var fleet = new List<PirateShip> { Ship(1, 1, 5, 5, heading) };
            int[] offsets = [-2, -1, 1, 2];
            for (int ray = 0; ray < offsets.Length; ray++)
            {
                if (expected[ray] == 0) continue;
                var cell = PirateGame.Center;
                for (int i = 0; i <= ray % 3; i++) cell = cell.Neighbor(heading + offsets[ray]);
                fleet.Add(Ship(6 + ray, 2, cell.Q, cell.R));
            }
            var game = Scenario(fleet.ToArray());
            var orders = fleet.ToDictionary(s => s.Id, s => new PirateOrder(s.Id == 1 ? PirateAction.Fire : PirateAction.TurnRight));
            game.Resolve(orders);
            var shots = game.LastFrames[0].Shots;
            foreach (var target in game.Ships.Where(s => s.Side == 2))
            {
                int damage = expected[target.Id - 6];
                Check(target.Health == 100 - damage, $"Wrong split for heading {heading}, target {target.Id}");
                Check(shots.Count(s => s.From == PirateGame.Center && s.To == target.Position && s.Damage == damage) == 1,
                    $"Replay has incorrect shot coordinates or damage for heading {heading}, target {target.Id}");
            }
            Check(shots.Count == fleet.Count - 1 && game.LastFrames.Skip(1).All(f => f.Shots.Count == 0),
                "Replay should show every opening hit and no repeat fire");
        }

        // Both rays are occupied, but on the port side a friendly hull screens the enemy.
        var shooter = Ship(1, 1, 5, 5);
        var friend = Ship(2, 1, 5, 4);
        var screened = Ship(6, 2, 5, 3);
        var nearest = Ship(7, 2, 5, 6);
        var behind = Ship(8, 2, 5, 7);
        var hit = PirateGame.BroadsideHits(shooter, [behind, screened, shooter, friend, nearest]).Single();
        Check(hit.Target == nearest && hit.Damage == 16, "Hidden ships diluted the shot or received damage");

        // One port target is visible at the first check or first step. A starboard target enters on step two.
        foreach (bool atOpening in new[] { true, false })
        {
            var early = Ship(6, 2, atOpening ? 5 : 6, 3, 3);
            var late = Ship(7, 2, 7, 7, 3, 1);
            var battle = Scenario(shooter, early, late);
            battle.Resolve(Orders(battle, (6, new(atOpening ? PirateAction.TurnRight : PirateAction.SailUp)),
                (7, new(PirateAction.SailUp))));
            var first = battle.LastFrames.Single(f => f.Label == (atOpening ? "Anfangsfeuer" : "Schritt 1"));
            var second = battle.LastFrames.Single(f => f.Label == "Schritt 2");
            Check(first.Shots.SequenceEqual(new[] { new PirateShot(new Hex(5, 5), new Hex(5, 3), 16) }) &&
                  battle.LastFrames.Sum(f => f.Shots.Count) == 1, "The first lone target must use the entire broadside");
            Check(PirateGame.BroadsideHits(shooter, second.Ships).Any(h => h.Target.Id == late.Id) &&
                  ShipById(battle, early.Id).Health == 84 && ShipById(battle, late.Id).Health == 100,
                  "An enemy entering the opposite flank later must take no damage from the spent broadside");
        }

        // Two targets cross together at step one. A third reaches a clear firing ray at step two.
        var crossing = Scenario(shooter, Ship(6, 2, 6, 3, 3), Ship(7, 2, 6, 7, 3, 1), Ship(8, 2, 7, 8, 3, 1));
        crossing.Resolve(Orders(crossing, (6, new(PirateAction.SailUp)), (7, new(PirateAction.SailUp)), (8, new(PirateAction.SailUp))));
        Check(ShipById(crossing, 6).Health == 92 && ShipById(crossing, 7).Health == 92 && ShipById(crossing, 8).Health == 100,
            "Held broadside should split on first contact and not fire at later targets");
        Check(crossing.LastFrames.Single(f => f.Label == "Schritt 1").Shots.Count == 2 &&
              crossing.LastFrames.Sum(f => f.Shots.Count) == 2, "Split fire recorded in wrong phase");

        // Both blue ships return fire even though the red ship sinks them in the same phase.
        var lethal = Scenario(Ship(1, 1, 5, 4, hp: 8), Ship(2, 1, 5, 6, hp: 8), Ship(6, 2, 5, 5, hp: 32));
        lethal.Resolve(Orders(lethal));
        Check(lethal.Outcome == Outcome.Draw && lethal.Ships.All(s => s.IsSunk) && lethal.LastFrames[0].Shots.Count == 4,
            "Simultaneous split and focused cannon fire must resolve before removing any sunk ships");
    }
    private static void SimultaneousFire()
    {
        var game = Scenario(Ship(1, 1, 5, 3, hp: 16), Ship(2, 2, 5, 4, hp: 16));
        game.Resolve(Orders(game));
        Check(game.Outcome == Outcome.Draw && game.Ships.All(s => s.IsSunk), "Lethal opening salvos not simultaneous");
        var exit = Scenario(Ship(1, 1, 6, 2), Ship(2, 2, 6, 0, 4, 1));
        exit.Resolve(Orders(exit));
        Check(ShipById(exit, 2).Health == 84 && ShipById(exit, 2).Position is null && exit.MustDeployReserves(2),
            "Opening shot missed the outgoing ship or prevented its deployment next round");
    }
    private static void HelmAndSails()
    {
        var game = Scenario(Ship(1, 1, 4, 4, 0, 1), Ship(2, 2, 8, 7, 3, 0));
        game.Resolve(Orders(game, (1, new(PirateAction.TurnLeft)), (2, new(PirateAction.SailUp))));
        Check(ShipById(game, 1).Heading == 5 && ShipById(game, 1).Position == new Hex(5, 3), "Helm did not precede movement");
        Check(ShipById(game, 2).Speed == 1 && ShipById(game, 2).Position == new Hex(7, 7), "Acceleration did not affect movement");
        game.Resolve(Orders(game, (1, new(PirateAction.TurnRight)), (2, new(PirateAction.SailDown))));
        Check(ShipById(game, 1).Heading == 0 && ShipById(game, 2).Position == new Hex(7, 7), "Wrong heading or slowing to zero failed");
    }
    private static void Collisions()
    {
        var game = Scenario(Ship(1, 1, 3, 3, 0, 2), Ship(2, 2, 4, 3, 0, 0));
        game.Resolve(Orders(game));
        Check(ShipById(game, 1).Health == 90 && ShipById(game, 2).Health is >= 70 and <= 90, "Ram damage incorrect");
        Check(ShipById(game, 1).Position == new Hex(3, 3) && ShipById(game, 2).Position == new Hex(4, 3), "Ram crossed an occupied hex");
        var friendly = Scenario(Ship(1, 1, 3, 3, 0, 2), Ship(2, 1, 4, 3), Ship(6, 2, 8, 6));
        friendly.Resolve(Orders(friendly));
        Check(ShipById(friendly, 1).Health == 90 && ShipById(friendly, 2).Health is >= 70 and <= 90 &&
              ShipById(friendly, 6).Health == 100, "Ramming a friendly ship should damage both participating ships");
        foreach (int q in new[] { 4, 5 })
        {
            var mutual = Scenario(Ship(1, 1, 3, 3, 0, 1), Ship(2, 2, q, 3, 3, 1));
            mutual.Resolve(Orders(mutual));
            Check(mutual.Ships.All(s => s.Health is >= 60 and <= 80), "Mutual ram missed one attacker");
            Check(ShipById(mutual, 1).Position == new Hex(3, 3) && ShipById(mutual, 2).Position == new Hex(q, 3), "Crossed or stacked after mutual ram");
        }
    }
    private static void DamageLimits()
    {
        foreach (var (health, max) in new[] { (100, 3), (50, 3), (49, 2), (25, 2), (24, 1), (1, 1) })
            Check(Ship(1, 1, 5, 5, hp: health).MaxSpeed == max, $"Wrong speed limit at {health} HP");
        foreach (var (health, speed) in new[] { (50, 3), (25, 2) })
        {
            var game = Scenario(Ship(1, 1, 4, 3), Ship(2, 2, 4, 5, 0, speed, health));
            game.Resolve(Orders(game));
            var damaged = ShipById(game, 2);
            Check(damaged.Health == health - 16 && damaged.Speed == speed - 1 &&
                damaged.Position == new Hex(4 + speed - 1, 5), "Opening damage did not limit movement this round");
        }
    }
    private static void LeavingAndReturning()
    {
        var game = Scenario(Ship(1, 1, 0, 5, 3, 1, 75), Ship(2, 1, 0, 8), Ship(3, 2, 10, 5));
        game.Resolve(Orders(game));
        Check(ShipById(game, 1).Position is null && ShipById(game, 1).Health == 75 && game.Outcome == Outcome.InProgress, "Incorrect retreat");
        game.Resolve(Orders(game));
        Check(ShipById(game, 1).Health == 80, "Offboard repair did not add five");
        var returns = game.LegalOrders(1).Where(o => o.Action == PirateAction.Return).ToArray();
        Check(returns.Length > 0 && returns.All(o => o.Entry is Hex h && PirateGame.IsEdge(h) &&
            game.Ships.All(s => s.Position != h)), "Illegal reentry hex offered");
        var chosen = returns[0];
        game.Resolve(Orders(game, (1, chosen)));
        var back = ShipById(game, 1);
        Check(back.Position == chosen.Entry && back.Speed == 0 && back.Health == 80, "Return did not consume the round");
    }
    private static void MutualRetreat()
    {
        var game = Scenario(Ship(1, 1, 0, 5, 3, 1), Ship(2, 2, 10, 5, 0, 1));
        game.Resolve(Orders(game));
        Check(game.Outcome == Outcome.InProgress && game.MustDeployReserves(1) && game.MustDeployReserves(2),
            "Both fleets should be required to return after a mutual retreat");
    }
    private static void ReserveOrders()
    {
        var reserve = new PirateShip(3, 1, null, 0, 0, 98);
        var otherReserve = new PirateShip(4, 2, null, 0, 0, 40);
        var game = Scenario(Ship(1, 1, 2, 3), Ship(2, 2, 10, 5), reserve, otherReserve);
        var entry = new PirateOrder(PirateAction.Return, new Hex(0, 6));
        game.Resolve(Orders(game, (3, entry), (4, entry)));
        Check(ShipById(game, 3).Position is null && ShipById(game, 4).Position is null &&
              ShipById(game, 3).Health == 100 && ShipById(game, 4).Health == 45,
              "Competing reserve entries stacked, lost repairs, or exceeded 100 health");
        game.Resolve(Orders(game, (3, entry)));
        var returned = ShipById(game, 3);
        Check(returned.Position == entry.Entry && PirateGame.Contains(returned.Position!.Value.Neighbor(returned.Heading)),
            "Return did not put ship on its chosen edge facing the sea");
        var retreat = Scenario(Ship(1, 1, 0, 6, 3, 1), Ship(2, 2, 10, 5), reserve);
        retreat.Resolve(Orders(retreat));
        Check(retreat.Outcome == Outcome.InProgress && retreat.MustDeployReserves(1) && !ShipById(retreat, 3).IsSunk,
            "Surviving reserves were lost after the last ship left the board");
    }
    private static void InvalidOrdersAreAtomic()
    {
        var game = new PirateGame(2, 2, new Random(7));
        var before = game.Ships.ToArray();
        var orders = Orders(game);
        orders.Remove(before[0].Id);
        bool rejected = false;
        try { game.Resolve(orders); }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { rejected = true; }
        Check(rejected && before.SequenceEqual(game.Ships) && game.Round == 1, "Incomplete round partially applied");
    }
    private static void CaptainDecisions()
    {
        foreach (var level in new[] { Difficulty.Tactical, Difficulty.Expert })
        {
            var crossing = Scenario(Ship(1, 1, 5, 4), Ship(2, 2, 7, 0, 1, 3));
            var orders = PirateCaptain.Plan(crossing, 1, level, new Random(1));
            Check(orders[1].Action == PirateAction.Fire, "Captain did not hold its cannon for a crossing target");
            var retreat = Scenario(Ship(1, 1, 0, 5, 3, 1), Ship(2, 2, 10, 5));
            var safe = PirateCaptain.Plan(retreat, 1, level, new Random(1));
            retreat.Resolve(Orders(retreat, (1, safe[1])));
            Check(ShipById(retreat, 1).Position.HasValue, "Captain unnecessarily sailed its last ship off the map");
        }
    }
    private static void SimulatedGames()
    {
        int completed = 0;
        var levels = Enum.GetValues<Difficulty>();
        for (int seed = 0; seed < 18; seed++)
        {
            var rng = new Random(seed);
            var game = new PirateGame(1 + seed % 5, 1 + seed / 3 % 5, new Random(seed + 10));
            for (int turn = 0; turn < 120 && game.Outcome == Outcome.InProgress; turn++)
            {
                var orders = PirateCaptain.Plan(game, 1, levels[seed % 3], rng);
                foreach (var pair in PirateCaptain.Plan(game, 2, levels[seed / 3 % 3], rng)) orders.Add(pair.Key, pair.Value);
                game.Resolve(orders);
                var active = game.Ships.Where(s => s.Position.HasValue && !s.IsSunk).ToArray();
                Check(active.Select(s => s.Position).Distinct().Count() == active.Length, "Fleet positions overlap");
                Check(active.All(s => s.Health is > 0 and <= 100 && s.Speed <= s.MaxSpeed), "Invalid live ship after salvo");
            }
            if (game.Outcome != Outcome.InProgress) completed++;
        }
        Check(completed >= 16, $"Only {completed}/18 simulated games concluded in 120 rounds");
        Console.WriteLine($"      {completed}/18 Caribbean AI games concluded within 120 rounds.");
    }
}
