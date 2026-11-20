using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Salvenkommando.App;
using Salvenkommando.Core;

internal static partial class Program
{
    private static void VerifyClassicHex()
    {
        Output = Path.Combine(OutputRoot, "klassik-sechseck");
        Directory.CreateDirectory(Output);
        int firstReport = Report.Count;
        foreach (var mode in Enum.GetValues<FiringMode>())
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            var window = new MainWindow();
            int map = ((int)mode + (int)difficulty) % 3;
            int size = Rules.HexBoardSizes[map];
            Select(window, "SizeBox", 3 + map);
            Select(window, "FiringModeBox", (int)mode);
            Select(window, "DifficultyBox", (int)difficulty);
            var own = (BoardControl)window.FindName("OwnBoard");
            var enemy = (BoardControl)window.FindName("EnemyBoard");
            if (own.Board?.Shape != BoardShape.Hexagon || enemy.Board?.Size != size || !own.Board.IsReady)
                throw new Exception("Kartenauswahl hat keine spielbereiten Hexflotten erstellt.");
            if (mode == FiringMode.Salvo)
            {
                RenderLayoutMatrix(window, $"aufstellung-{size}");
                TestHexInput(window, own);
            }
            Click(window, "PrimaryButton");
            if (((ComboBox)window.FindName("SizeBox")).IsEnabled || enemy.RevealShips)
                throw new Exception("Karte oder gegnerische Flotte während des Gefechts offen.");
            var sea = enemy.Board!;
            if (sea.Shape != BoardShape.Hexagon || sea.Size != size) throw new Exception("Form der Zielflotte verloren.");
            var target = sea.Ships.First().Cells.First();
            InvokeSeaCell(enemy, target);
            int quota = Rules.ShotBudget(own.Board!, mode);
            AssertText(window, "Counter", $"01 / {quota:00}");
            Click(window, "FillButton");
            if (enemy.Selected.Distinct().Count() != quota || enemy.Selected.Any(c => !sea.Contains(c)))
                throw new Exception("Markierungen außerhalb der Hexkarte.");
            if (mode == FiringMode.Salvo && difficulty == Difficulty.Tactical)
            {
                RenderLayoutMatrix(window, "salve");
                Render((FrameworkElement)window.Content, window.Background, 1320, 800, "zielauswahl.png");
            }
            Click(window, "PrimaryButton");
            if (!enemy.Board!.Shots.Contains(target) || own.Board!.Shots.Count != quota ||
                !enemy.Describe(target).Contains("Treffer") && !enemy.Describe(target).Contains("versenkt"))
                throw new Exception("Markierter Treffer wurde nicht ausgewertet.");
            AssertText(window, "RoundLabel", "RUNDE 02");
            if (mode == FiringMode.Salvo && difficulty == Difficulty.Tactical)
                Render((FrameworkElement)window.Content, window.Background, 1320, 800, "gefecht.png");
            Report.Add($"PASS Hex: {size}, {mode}, {difficulty}, Platzierung und vollständige Runde.");
        }

        var hotseat = new MainWindow();
        Select(hotseat, "ModeBox", 1);
        Select(hotseat, "SizeBox", 5);
        Select(hotseat, "FiringModeBox", 2);
        var handoff = (FrameworkElement)hotseat.FindName("Handoff");
        void Accept()
        {
            if (handoff.Visibility != Visibility.Visible || ((FrameworkElement)hotseat.FindName("MainContent")).Visibility != Visibility.Hidden)
                throw new Exception("Karten bei der Übergabe sichtbar.");
            var ready = Descendants(handoff).OfType<Button>().Single();
            ready.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, ready));
        }
        Click(hotseat, "PrimaryButton"); Accept();
        if (((BoardControl)hotseat.FindName("OwnBoard")).Board?.Shape != BoardShape.Hexagon ||
            ((ComboBox)hotseat.FindName("SizeBox")).IsEnabled)
            throw new Exception("Spieler 2 hat die vereinbarte Karte nicht übernommen.");
        Click(hotseat, "PrimaryButton"); Accept();
        Click(hotseat, "FillButton"); Click(hotseat, "PrimaryButton"); Accept();
        Click(hotseat, "FillButton"); Click(hotseat, "PrimaryButton");
        AssertText(hotseat, "PhaseLabel", "RUNDENERGEBNIS");
        Report.Add("PASS Hex: Hotseat mit verdeckter Planung und gemeinsamer Auswertung.");
        File.WriteAllLines(Path.Combine(Output, "verification.txt"), Report.Skip(firstReport));
        Console.WriteLine("PASS: klassische Sechseckkarten in allen drei Salvenmodi, Computerstufen und zu zweit.");
    }

    private static void TestHexInput(MainWindow window, BoardControl board)
    {
        var peers = UIElementAutomationPeer.CreatePeerForElement(board).GetChildren();
        var cells = board.Board!.Cells;
        if (!peers.Select(p => p.GetAutomationId()).ToHashSet().SetEquals(cells.Select(c => $"Flotte-{c.Label}")))
            throw new Exception("Nicht spielbare Felder in der Feldauswahl.");
        var centerOf = typeof(BoardControl).GetMethod("CellCenter", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var hitTest = typeof(BoardControl).GetMethod("HitCell", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Cell? Hit(Point point) => (Cell?)hitTest.Invoke(board, new object[] { point });
        foreach (var c in cells)
            if (Hit((Point)centerOf.Invoke(board, new object[] { c })!) != c) throw new Exception($"Falsches Klickziel bei {c.Label}.");
        if (Hit(new Point(2, 2)) != null || Hit(new Point(board.ActualWidth - 2, board.ActualHeight - 2)) != null)
            throw new Exception("Klick in eine Kartenecke wurde akzeptiert.");

        Click(window, "ClearFleetButton");
        Click(window, "RotateButton");
        Click(window, "RotateButton");
        int middle = board.Board.Size / 2;
        var start = new Cell(middle + 2, middle - 2);
        InvokeSeaCell(board, start);
        var carrier = board.Board.Ships.Single();
        if (carrier.Cells[^1] != new Cell(middle - 2, middle + 2)) throw new Exception("Dritte Schiffsausrichtung nicht bedienbar.");
        Click(window, "RandomFleetButton");

        // Check the two keyboard directions added for travel on the third hex axis.
        var center = new Cell(middle, middle);
        peers.Single(p => p.GetAutomationId() == $"Flotte-{center.Label}").SetFocus();
        using var source = new HwndSource(new HwndSourceParameters("Hex board keys") { Width = 1, Height = 1, WindowStyle = 0 });
        Cell? hovered = null;
        board.HoverChanged += c => hovered = c;
        void Press(Key key) => board.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key)
            { RoutedEvent = Keyboard.KeyDownEvent });
        Press(Key.Home);
        if (hovered != new Cell(middle - 1, middle + 1)) throw new Exception("Nordost per Tastatur nicht erreichbar.");
        Press(Key.End);
        if (hovered != center) throw new Exception("Südwest per Tastatur nicht erreichbar.");
    }

    private static void InvokeSeaCell(BoardControl board, Cell cell)
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(board);
        var id = $"{(board.IsTargetBoard ? "Ziel" : "Flotte")}-{cell.Label}";
        ((IInvokeProvider)peer.GetChildren().Single(p => p.GetAutomationId() == id).GetPattern(PatternInterface.Invoke)).Invoke();
    }
}
