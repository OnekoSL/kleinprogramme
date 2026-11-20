using Salvenkommando.Core;

internal static class PirateReserveTests
{
    public static void Run()
    {
        LastShipSinksWithReserve();
        BothSidesMustDeploy();
        MandatoryHasPriority();
        ComputerDeploysAndFacesAnEmptySea();
    }

    private static void LastShipSinksWithReserve()
    {
        var blue = new PirateShip(1, 1, new Hex(5, 4), 0, 0, 15);
        var reserve = new PirateShip(2, 1, null, 0, 0, 45);
        var red = new PirateShip(6, 2, new Hex(5, 5), 0, 0, 100);
        var game = new PirateGame([blue, reserve, red], new Random(2));
        game.Resolve(new Dictionary<int, PirateOrder>
        {
            [1] = new(PirateAction.TurnLeft), [2] = new(PirateAction.Repair), [6] = new(PirateAction.Fire)
        });
        Check(game.Ships[0].IsSunk && game.Ships[1].Health == 50 && game.MustDeployReserves(1) &&
              game.Outcome == Outcome.InProgress && game.Round == 2, "Reserve did not preserve the fleet after a lethal hit");
        Check(game.LegalOrders(1).Count == 0 && game.LegalOrders(2).All(o => o.Action == PirateAction.Return),
            "Sunk ship could act or a required reserve could delay");
        var plans = new Dictionary<int, PirateOrder> { [2] = new(PirateAction.Repair), [6] = new(PirateAction.Fire) };
        bool rejected = false;
        try { game.Resolve(plans); }
        catch (ArgumentException) { rejected = true; }
        Check(rejected && game.Round == 2 && game.Ships[1].Health == 50, "Invalid repair altered the round");
        var target = game.LegalOrders(2).First();
        plans[2] = target;
        game.Resolve(plans);
        Check(game.Ships[1].Position == target.Entry && game.Ships[1].Speed == 0 &&
              game.Ships[1].Health == 50 && !game.MustDeployReserves(1), "Required ship failed to enter at rest");
    }

    private static void BothSidesMustDeploy()
    {
        // All ten ships request one berth. The map has enough free edge hexes for everyone.
        var fleet = Enumerable.Range(1, 10).Select(id => new PirateShip(id, id <= 5 ? 1 : 2, null, 0, 0, 44)).ToArray();
        var preferred = PirateGame.Cells.First(PirateGame.IsEdge);
        var plans = fleet.ToDictionary(s => s.Id, s => new PirateOrder(PirateAction.Return, preferred));
        var winners = new HashSet<int>();
        for (int seed = 0; seed < 8; seed++)
        {
            var game = new PirateGame(fleet, new Random(seed));
            Check(game.MustDeployReserves(1) && game.MustDeployReserves(2), "Empty sea with reserves ended the game");
            game.Resolve(plans);
            Check(game.Ships.All(s => s.Position is Hex h && PirateGame.IsEdge(h) && s.Speed == 0 && s.Health == 44) &&
                  game.Ships.Select(s => s.Position).Distinct().Count() == 10, "Mandatory arrivals collided or stayed offshore");
            winners.Add(game.Ships.Single(s => s.Position == preferred).Side);
            var reverse = new PirateGame(fleet.Reverse(), new Random(seed));
            reverse.Resolve(plans.Reverse().ToDictionary());
            Check(game.Ships.SequenceEqual(reverse.Ships), "Input ordering changed a simultaneous contested return");
        }
        Check(winners.Count == 2, "One side always takes the contested berth");
    }

    private static void MandatoryHasPriority()
    {
        var mandatory = new PirateShip(6, 2, null, 0, 0, 50);
        var reserve = new PirateShip(1, 1, null, 0, 0, 60);
        var active = new PirateShip(2, 1, PirateGame.Center, 0, 0, 100);
        var game = new PirateGame([reserve, active, mandatory], new Random(16));
        var entry = game.LegalOrders(6).First();
        game.Resolve(new Dictionary<int, PirateOrder> { [1] = entry, [2] = new(PirateAction.TurnLeft), [6] = entry });
        Check(game.Ships.Single(s => s.Id == 6).Position == entry.Entry &&
              game.Ships.Single(s => s.Id == 1) is { Position: null, Health: 65 }, "Voluntary return blocked mandatory deployment");
    }

    private static void ComputerDeploysAndFacesAnEmptySea()
    {
        foreach (var level in Enum.GetValues<Difficulty>())
        foreach (bool bothInReserve in new[] { false, true })
        {
            var red = new PirateShip(6, 2, bothInReserve ? null : PirateGame.Center, 0, 0, 100);
            var blue = new PirateShip(1, 1, null, 0, 0, 10);
            var game = new PirateGame([blue, red], new Random(45));
            var rng = new Random(212);
            var plans = PirateCaptain.Plan(game, 1, level, rng);
            foreach (var order in PirateCaptain.Plan(game, 2, level, rng)) plans.Add(order.Key, order.Value);
            Check(plans[1].Action == PirateAction.Return && (!bothInReserve || plans[6].Action == PirateAction.Return),
                "Captain did not return its reserves");
            game.Resolve(plans);
            Check(game.Ships.All(s => s.Position.HasValue) && game.Outcome == Outcome.InProgress,
                "Computer failed to resume combat");
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
