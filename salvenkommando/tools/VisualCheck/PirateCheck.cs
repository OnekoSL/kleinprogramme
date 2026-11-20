using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Salvenkommando.App;
using Salvenkommando.Core;

internal static partial class Program
{
    private static void VerifyPirates()
    {
        Output = Path.Combine(OutputRoot, "karibikgefecht");
        Directory.CreateDirectory(Output);
        var checks = new List<string>();
        foreach (var level in Enum.GetValues<Difficulty>())
        {
            var window = new PirateWindow();
            Select(window, "BlueCount", 4);
            Select(window, "RedCount", 1);
            Select(window, "DifficultyBox", (int)level);
            if (level == Difficulty.Tactical) CheckPirateLayout(window, "01-aufstellung", 984, 680);
            Click(window, "Primary");
            if (level == Difficulty.Tactical)
            {
                CheckPirateLayout(window, "02-befehle-klein", 984, 680);
                CheckPirateLayout(window, "03-befehle", 1250, 770);
            }
            GivePirateOrders(window, 5, PirateAction.Fire);
            Click(window, "Primary");
            if (!IsShown((Button)window.FindName("NextFrame")))
                throw new Exception("Pirate replay did not open.");
            Click(window, "NextFrame");
            Click(window, "PrevFrame");
            if (level == Difficulty.Tactical) CheckPirateLayout(window, "04-auswertung", 984, 680);
            Click(window, "Primary");
            GivePirateOrders(window, 5, PirateAction.TurnRight);
            Click(window, "Primary");
            checks.Add($"PASS Solo {level}: 5 gegen 2 Schiffe, zwei Runden, Rundenschritte vor und zurück.");
        }

        var shared = new PirateWindow();
        Select(shared, "OpponentBox", 1);
        Select(shared, "BlueCount", 0);
        Select(shared, "RedCount", 4);
        Click(shared, "Primary");
        GivePirateOrders(shared, 1, PirateAction.Fire);
        Click(shared, "Primary");
        CheckHandoff(shared);
        Click(shared, "AcceptHandoff");
        GivePirateOrders(shared, 5, PirateAction.TurnLeft);
        Click(shared, "Primary");
        Click(shared, "NextFrame");
        Click(shared, "Primary");
        CheckHandoff(shared);
        Click(shared, "AcceptHandoff");
        GivePirateOrders(shared, 1, PirateAction.Fire);
        checks.Add("PASS Zwei Spieler: 1 gegen 5 Schiffe, verdeckte Befehle beider Seiten, gemeinsame Auswertung, nächste Runde.");
        VerifyCrossingShot();
        checks.Add("PASS Abgefangener Kurs: Die vorbereitete Breitseite trifft erst bei Schritt 2, sichtbar im Logbuch.");
        VerifySplitBroadside();
        checks.Add("PASS Geteilte Breitseite: Drei Treffer mit 4, 4 und 8 Schaden im selben Anfangsfeuer, im Logbuch einzeln abrufbar.");
        VerifyReserve();
        checks.Add("PASS Rand: Auslaufen, Reparaturbefehl und Rückkehr über ein per Tastatur gewähltes Randfeld.");
        VerifyForcedFleetReturn();
        checks.Add("PASS Pflichtreserve: Zwei blaue Schiffe verlassen die Karte, erhalten verschiedene Randfelder und spielen mit erhaltener Rumpfstärke weiter.");
        VerifyBothReturn();
        checks.Add("PASS Beide Seiten ohne Schiff auf See: Verdeckte Wahl desselben Randfeldes setzt beide Schiffe auf getrennten Feldern ein.");
        File.WriteAllLines(Path.Combine(Output, "verification.txt"), checks);
        foreach (string check in checks) Console.WriteLine(check);
    }

    private static PirateWindow Hotseat(int blue, int red = 1)
    {
        var window = new PirateWindow();
        Select(window, "OpponentBox", 1);
        Select(window, "BlueCount", blue - 1);
        Select(window, "RedCount", red - 1);
        Click(window, "Primary");
        return window;
    }

    private static void RedResolves(PirateWindow window, PirateAction action)
    {
        Click(window, "Primary");
        Click(window, "AcceptHandoff");
        GivePirateOrders(window, 1, action);
        Click(window, "Primary");
    }

    private static void NextBlue(PirateWindow window)
    {
        Click(window, "Primary");
        Click(window, "AcceptHandoff");
    }

    private static void VerifyCrossingShot()
    {
        var window = Hotseat(1);
        GivePirateOrders(window, 1, PirateAction.SailUp);
        RedResolves(window, PirateAction.TurnRight);
        NextBlue(window);
        GivePirateOrders(window, 1, PirateAction.Fire);
        RedResolves(window, PirateAction.SailDown);
        NextBlue(window);
        GivePirateOrders(window, 1, PirateAction.Fire);
        RedResolves(window, PirateAction.SailUp);
        while (((TextBlock)window.FindName("FrameTitle")).Text != "Schritt 2")
        {
            if (((TextBlock)window.FindName("JournalLine")).Text.Contains("trifft"))
                throw new Exception("Die Breitseite feuerte vor dem Kreuzen der Schusslinie.");
            Click(window, "NextFrame");
        }
        var log = ((TextBlock)window.FindName("JournalLine")).Text;
        if (!log.Contains("Blau 1 trifft Rot 1") || !log.Contains("−16"))
            throw new Exception($"Der Treffer beim Kreuzen fehlt im Logbuch: {log}");
        CheckPirateLayout(window, "05-breitseite-schritt-2", 1100, 700);
    }

    private static void VerifySplitBroadside()
    {
        var window = Hotseat(1, 3);
        void Maneuver(params PirateAction[] redOrders)
        {
            GivePirateOrders(window, 1, PirateAction.SailUp);
            Click(window, "Primary");
            Click(window, "AcceptHandoff");
            foreach (var order in redOrders) Choose(window, order);
            Click(window, "Primary");
            NextBlue(window);
        }
        // Blue reaches G6 heading east. Reds at E8, J3 and G4 span three side rays.
        Maneuver(PirateAction.SailUp, PirateAction.TurnRight, PirateAction.SailUp);
        Maneuver(PirateAction.SailDown, PirateAction.SailUp, PirateAction.SailDown);
        GivePirateOrders(window, 1, PirateAction.Fire);
        Click(window, "Primary");
        Click(window, "AcceptHandoff");
        GivePirateOrders(window, 3, PirateAction.TurnRight);
        Click(window, "Primary");
        if (((TextBlock)window.FindName("FrameTitle")).Text != "Anfangsfeuer")
            throw new Exception("Die Breitseite wird in der falschen Phase angezeigt.");

        var frame = Battle(window).LastFrames[0];
        var expected = new Dictionary<int, int> { [6] = 8, [7] = 4, [8] = 4 };
        var journal = new List<string>();
        do
        {
            journal.Add(((TextBlock)window.FindName("JournalLine")).Text);
            if (!((Button)window.FindName("NextEvent")).IsEnabled) break;
            Click(window, "NextEvent");
        } while (journal.Count < 4);
        if (journal.Count != expected.Count || frame.Shots.Count != expected.Count)
            throw new Exception("Nicht alle drei Treffer erscheinen gemeinsam in der Auswertung.");
        foreach (var (id, damage) in expected)
        {
            var target = frame.Ships.Single(ship => ship.Id == id);
            if (target.Health != 100 - damage || !journal.Any(line =>
                    line.Contains($"Blau 1 trifft {target.Name}") && line.Contains($"−{damage}")))
                throw new Exception($"Schaden an {target.Name} fehlt im Logbuch oder am Schiff.");
        }
        CheckPirateLayout(window, "07-geteilte-breitseite", 984, 680);
    }

    private static void VerifyReserve()
    {
        var window = Hotseat(5);
        Choose(window, PirateAction.TurnLeft);
        GivePirateOrders(window, 4, PirateAction.SailDown);
        RedResolves(window, PirateAction.SailDown);
        NextBlue(window);
        GivePirateOrders(window, 5, PirateAction.Fire);
        RedResolves(window, PirateAction.Fire);
        NextBlue(window);
        if (!((TextBlock)window.FindName("BlueLabel")).Text.Contains("1 außerhalb")) throw new Exception("Rückzug fehlt.");
        Choose(window, PirateAction.Repair);
        GivePirateOrders(window, 4, PirateAction.Fire);
        RedResolves(window, PirateAction.Fire);
        NextBlue(window);
        ReturnAtTop(window, 0);
        GivePirateOrders(window, 4, PirateAction.Fire);
        RedResolves(window, PirateAction.Fire);
        NextBlue(window);
        if (!((TextBlock)window.FindName("BlueLabel")).Text.Contains("5 auf See")) throw new Exception("Rückkehr fehlt.");
    }

    private static void ReturnAtTop(PirateWindow window, int offset)
    {
        Choose(window, PirateAction.Return);
        var chart = (PirateChart)window.FindName("Chart");
        using var source = new HwndSource(new HwndSourceParameters("PirateChart key events") { Width = 1, Height = 1, WindowStyle = 0 });
        void Press(Key key) => chart.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key)
            { RoutedEvent = Keyboard.KeyDownEvent });
        // From any sea cell, the easternmost cell in its row can be reached from the north rim.
        foreach (var direction in new[] { Key.Right, Key.Up, Key.Left })
            for (int i = 0; i < PirateGame.Width; i++) Press(direction);
        for (int i = 0; i < offset; i++) Press(Key.Right);
        Press(Key.Enter);
    }

    private static PirateGame Battle(PirateWindow window) => (PirateGame)ReadPrivate(window, "game");

    private static void CheckForcedPlanning(PirateWindow window)
    {
        var choices = Descendants((Panel)window.FindName("OrderChoices")).OfType<Button>().Where(IsShown);
        if (!choices.Any(b => Equals(b.Tag, PirateAction.Return) && b.IsEnabled) ||
            choices.Any(b => Equals(b.Tag, PirateAction.Repair) && b.IsEnabled) ||
            ((Button)window.FindName("Primary")).IsEnabled)
            throw new Exception("Pflichteinsatz lässt sich überspringen oder durch Reparatur ersetzen.");
    }

    private static void VerifyForcedFleetReturn()
    {
        var window = Hotseat(2);
        GivePirateOrders(window, 2, PirateAction.TurnLeft);
        RedResolves(window, PirateAction.SailDown);
        NextBlue(window);
        var game = Battle(window);
        // Sail both ships northeast. The first to reach the edge repairs while the other is still at sea.
        for (int turn = 0; turn < PirateGame.Height && !game.MustDeployReserves(1); turn++)
        {
            foreach (var ship in game.Ships.Where(s => s.Side == 1))
                Choose(window, ship.Position.HasValue ? PirateAction.Fire : PirateAction.Repair);
            RedResolves(window, PirateAction.Fire);
            NextBlue(window);
        }
        if (!game.MustDeployReserves(1)) throw new Exception("Pflichtreserve wurde nicht ausgelöst.");
        var health = game.Ships.Where(s => s.Side == 1).ToDictionary(s => s.Id, s => s.Health);
        CheckForcedPlanning(window);
        CheckPirateLayout(window, "06-pflichteinsatz", 984, 680);
        ReturnAtTop(window, 0);
        ReturnAtTop(window, 0);
        if (((Button)window.FindName("Primary")).IsEnabled) throw new Exception("Eigenes Randfeld doppelt vergeben.");
        ReturnAtTop(window, 1);
        RedResolves(window, PirateAction.Fire);
        NextBlue(window);
        var blue = game.Ships.Where(s => s.Side == 1).ToArray();
        var top = PirateGame.Cells.Where(h => h.R == 0).OrderBy(h => h.Q).Take(2);
        if (!blue.Select(s => s.Position!.Value).ToHashSet().SetEquals(top) ||
            blue.Any(s => s.Speed != 0 || s.Health != health[s.Id]) || game.Outcome != Outcome.InProgress)
            throw new Exception("Reserveflotte wurde nicht wie geplant eingesetzt.");
        GivePirateOrders(window, 2, PirateAction.SailUp);
    }

    private static void VerifyBothReturn()
    {
        var window = Hotseat(1);
        foreach (var action in new[] { PirateAction.TurnLeft, PirateAction.SailUp, PirateAction.SailUp })
        {
            GivePirateOrders(window, 1, action);
            RedResolves(window, action);
            NextBlue(window);
        }
        var game = Battle(window);
        if (!game.MustDeployReserves(1) || !game.MustDeployReserves(2)) throw new Exception("Beide Flotten sollten zurückkehren.");
        CheckForcedPlanning(window);
        ReturnAtTop(window, 0);
        Click(window, "Primary");
        CheckHandoff(window);
        Click(window, "AcceptHandoff");
        CheckForcedPlanning(window);
        ReturnAtTop(window, 0);
        Click(window, "Primary");
        NextBlue(window);
        if (game.Ships.Any(s => s.Position is not Hex h || !PirateGame.IsEdge(h)) ||
            game.Ships.Select(s => s.Position).Distinct().Count() != 2 || game.Outcome != Outcome.InProgress)
            throw new Exception("Gemeinsame Rückkehr der letzten Schiffe fehlgeschlagen.");
    }

    private static void Select(Window window, string name, int index)
    {
        var combo = (ComboBox)window.FindName(name);
        if (combo.Items.Count <= index) throw new Exception($"{name} lacks option {index}.");
        combo.SelectedIndex = index;
    }

    private static void GivePirateOrders(PirateWindow window, int number, PirateAction order)
    {
        var primary = (Button)window.FindName("Primary");
        for (int i = 0; i < number; i++)
        {
            if (primary.IsEnabled) throw new Exception($"Orders committed early ({i} of {number}).");
            Choose(window, order);
        }
        if (!primary.IsEnabled) throw new Exception($"Unable to commit {number} orders.");
    }

    private static void Choose(PirateWindow window, PirateAction order)
    {
        var choices = (Panel)window.FindName("OrderChoices");
        var button = Descendants(choices).OfType<Button>().Single(b => Equals(b.Tag, order));
        if (!button.IsEnabled || !IsShown(button)) throw new Exception($"Order {order} unavailable.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, button));
    }

    private static void CheckHandoff(PirateWindow window)
    {
        if (!IsShown((FrameworkElement)window.FindName("Handoff")) || IsShown((FrameworkElement)window.FindName("Chart")))
            throw new Exception("Pirate handoff exposes the previous player's chart.");
    }

    private static void CheckPirateLayout(PirateWindow window, string phase, int width, int height)
    {
        var root = (FrameworkElement)window.Content;
        Render(root, window.Background, width, height, $"{phase}.png");
        var viewport = new Rect(-1, -1, width + 2, height + 2);
        foreach (var item in Descendants(root).OfType<FrameworkElement>().Where(IsShown)
                     .Where(item => item is TextBlock or Button or ComboBox || item.Name == "Chart"))
        {
            var bounds = item.TransformToAncestor(root).TransformBounds(new Rect(item.RenderSize));
            if (!viewport.Contains(bounds))
                throw new Exception($"Karibikgefecht {phase}: {item.Name}/{item.GetType().Name} außerhalb des Fensters: {bounds}.");
        }
    }
}
