using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Salvenkommando.Core;

namespace Salvenkommando.App;

public partial class MainWindow : Window
{
    private readonly Random random = new();
    private FleetBoard setupOne = new(12), setupTwo = new(12);
    private Game? game;
    private bool initialized, setup = true, review;
    private int orientation;
    private int activePlayer = 1, selectedShip;
    private int logIndex = -1;
    private Cell? previewCell;
    private readonly List<Cell> selectedOne = new(), selectedTwo = new();
    private IReadOnlyList<Cell> computerSalvo = Array.Empty<Cell>();
    private ComputerCaptain? computerCaptain;
    private Action? afterHandoff;
    private bool Hotseat => ModeBox.SelectedIndex == 1;
    private Difficulty Level => DifficultyBox.SelectedIndex switch
    {
        0 => Difficulty.Easy,
        2 => Difficulty.Expert,
        _ => Difficulty.Tactical
    };
    private FiringMode CurrentFiringMode => game?.Mode ?? FiringModeBox.SelectedIndex switch
    {
        1 => FiringMode.Damage,
        2 => FiringMode.Fixed,
        _ => FiringMode.Salvo
    };
    private static string FiringModeName(FiringMode mode) => mode switch
    {
        FiringMode.Damage => "Schadensmodus",
        FiringMode.Fixed => "Feste Salve",
        _ => "Salvenmodus"
    };
    private FleetBoard Own => setup ? (activePlayer == 1 ? setupOne : setupTwo) : activePlayer == 1 ? game!.PlayerOne : game!.PlayerTwo;
    private FleetBoard Enemy => setup ? (activePlayer == 1 ? setupTwo : setupOne) : activePlayer == 1 ? game!.PlayerTwo : game!.PlayerOne;
    private List<Cell> Selected => activePlayer == 1 ? selectedOne : selectedTwo;
    private int Quota => game is null ? 0 : activePlayer == 1 ? game.PlayerOneQuota : game.PlayerTwoQuota;
    private bool Finished => game is not null && game.Outcome != Outcome.InProgress;
    private string PlayerOneName => Hotseat ? "Spieler 1" : "Du";
    private string PlayerTwoName => Hotseat ? "Spieler 2" : "Computer";

    public MainWindow()
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        OwnBoard.CellPressed += PlaceShip;
        OwnBoard.HoverChanged += UpdatePreview;
        OwnBoard.RotateRequested += Rotate;
        EnemyBoard.IsTargetBoard = true;
        EnemyBoard.CellPressed += ToggleTarget;
        initialized = true;
        Reset();
        Closing += ConfirmClose;
    }

    private static Brush Color(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;

    private void Reset()
    {
        int index = Math.Max(0, SizeBox.SelectedIndex);
        bool hex = index >= Rules.BoardSizes.Count;
        int size = hex ? Rules.HexBoardSizes[index - Rules.BoardSizes.Count] : Rules.BoardSizes[index];
        var shape = hex ? BoardShape.Hexagon : BoardShape.Square;
        setupOne = FleetBoard.RandomFleet(size, random, shape);
        setupTwo = FleetBoard.RandomFleet(size, random, shape);
        game = null;
        computerCaptain = null;
        logIndex = -1;
        setup = true; review = false; activePlayer = 1; selectedShip = 0; orientation = 0;
        selectedOne.Clear(); selectedTwo.Clear(); computerSalvo = Array.Empty<Cell>();
        previewCell = null; OwnBoard.Preview = Array.Empty<Cell>();
        Handoff.Visibility = Visibility.Collapsed; MainContent.Visibility = Visibility.Visible; afterHandoff = null;
        Refresh();
    }

    private void Settings_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (initialized && setup && activePlayer == 1) Reset();
    }

    private void FiringMode_Changed(object sender, SelectionChangedEventArgs e)
    {
        // A rule change must preserve an already arranged fleet.
        if (initialized && setup && activePlayer == 1) Refresh();
    }

    private void Refresh()
    {
        ModeBox.IsEnabled = SizeBox.IsEnabled = FiringModeBox.IsEnabled = setup && activePlayer == 1;
        DifficultyBox.IsEnabled = setup && !Hotseat;
        ModeSummary.Text = CurrentFiringMode switch
        {
            FiringMode.Damage => "1 Schuss je intaktem Feld\nGleichzeitige Salven",
            FiringMode.Fixed => "5 Schüsse je Runde\nGleichzeitige Salven",
            _ => "4 Schüsse je Schiff\nGleichzeitige Salven"
        };
        string spacing = Own.Shape == BoardShape.Hexagon ? "Zwischen zwei Schiffen bleibt mindestens ein Hexfeld frei." : "Schiffe dürfen sich auch diagonal nicht berühren.";
        ModeFooter.Text = $"{FiringModeName(CurrentFiringMode).ToUpperInvariant()}   ·   {spacing}";
        PlacementControls.Visibility = setup ? Visibility.Visible : Visibility.Collapsed;
        OwnLegend.Visibility = setup ? Visibility.Collapsed : Visibility.Visible;
        var latest = game?.History.LastOrDefault();
        var incoming = activePlayer == 1 ? latest?.PlayerTwo.Targets : latest?.PlayerOne.Targets;
        var outgoing = activePlayer == 1 ? latest?.PlayerOne.Targets : latest?.PlayerTwo.Targets;
        OwnBoard.Configure(Own, true, setup, recent: incoming);
        EnemyBoard.Configure(Enemy, Finished, !setup && !Finished && !review, Selected, outgoing);
        OwnTitle.Text = Hotseat ? $"Flotte · Spieler {activePlayer}" : "Deine Flotte";
        EnemyTitle.Text = Hotseat ? $"Flotte · Spieler {(activePlayer == 1 ? 2 : 1)}" : "Gegnerische Flotte";
        OwnCount.Text = $"{Own.Afloat} / 5";
        EnemyCount.Text = $"{Enemy.Afloat} / 5";
        OwnSubtitle.Text = setup ? "Schiffe auswählen, drehen und platzieren." : Finished ? $"{Own.Afloat} Schiffe übrig · Gefecht beendet" :
            CurrentFiringMode == FiringMode.Damage ? $"{Own.IntactCells} intakte Schiffsfelder · {Quota} Schüsse" :
            CurrentFiringMode == FiringMode.Fixed ? $"Feste Salve · {Quota} Schüsse" : $"{Own.Afloat} Schiffe im Einsatz · {Quota} Schüsse";
        EnemySubtitle.Text = setup ? "Die gegnerische Aufstellung bleibt verborgen." : Finished ? "Gefecht beendet · alle Schiffe aufgedeckt." : "Ziele markieren. Dann die gesamte Salve abfeuern.";
        RenderFleet(OwnFleet, Own, true);
        RenderFleet(EnemyFleet, Enemy, false);
        RotateButton.Content = Own.Shape == BoardShape.Hexagon
            ? orientation switch { 0 => "→ Ost", 1 => "↘ Südost", _ => "↗ Nordost" }
            : orientation == 0 ? "↻ Waagerecht" : "↻ Senkrecht";
        PlacementHint.Text = $"{Rules.Fleet[selectedShip].Name} · {Rules.Fleet[selectedShip].Length} Felder. Anfangsfeld wählen.";
        RoundLabel.Text = setup ? "VORBEREITUNG" : $"RUNDE {game!.Round:00}";
        FillButton.Visibility = ClearTargetsButton.Visibility = !setup && !Finished && !review ? Visibility.Visible : Visibility.Collapsed;
        ClearTargetsButton.IsEnabled = Selected.Count > 0;
        FillButton.IsEnabled = Selected.Count < Quota;

        if (setup)
        {
            BannerTitle.Text = Hotseat ? $"Spieler {activePlayer}, bring deine Flotte in Stellung." : "Bring deine Flotte in Stellung.";
            BannerDetail.Text = "Die zufällige Aufstellung ist spielbereit. Du kannst jedes Schiff noch versetzen oder neu aufstellen.";
            PhaseLabel.Text = "FLOTTENAUFSTELLUNG";
            Counter.Text = $"{Own.Ships.Count:00} / 05";
            CounterCaption.Text = "Schiffe bereit";
            SelectionProgress.Maximum = 5; SelectionProgress.Value = Own.Ships.Count;
            ActionHint.Text = CurrentFiringMode switch
            {
                FiringMode.Damage => "Ein Schuss je intaktem Feld.\nZu Beginn: 17 Schüsse.",
                FiringMode.Fixed => "Immer fünf Schüsse pro Runde.\nSchäden ändern die Salve nicht.",
                _ => "Vier Schüsse je Schiff.\nZu Beginn: 20 Schüsse."
            };
            PrimaryButton.Content = Hotseat && activePlayer == 1 ? "An Spieler 2 übergeben →" : "Gefecht starten →";
            PrimaryButton.IsEnabled = Own.IsReady;
        }
        else if (Finished)
        {
            string result = game!.Outcome switch
            {
                Outcome.Draw => "Unentschieden!",
                Outcome.PlayerOneWins => Hotseat ? "Spieler 1 gewinnt!" : "Du hast gewonnen!",
                _ => Hotseat ? "Spieler 2 gewinnt!" : "Der Computer gewinnt."
            };
            BannerTitle.Text = result;
            BannerDetail.Text = game.Outcome == Outcome.Draw ? "Beide Flotten wurden in derselben Runde vollständig versenkt." : $"Das Gefecht ist nach {game.Round} Runden entschieden. Beide Salven wurden vollständig ausgewertet.";
            PhaseLabel.Text = "GEFECHT BEENDET";
            Counter.Text = $"{game.Round:00}"; CounterCaption.Text = "Runden gespielt";
            SelectionProgress.Maximum = 1; SelectionProgress.Value = 1;
            ActionHint.Text = "Alle Flotten sind aufgedeckt.\nDetails stehen im Funkprotokoll.";
            PrimaryButton.Content = "Noch ein Gefecht →"; PrimaryButton.IsEnabled = true;
        }
        else if (review)
        {
            BannerTitle.Text = $"Runde {latest!.Round} ist ausgewertet.";
            BannerDetail.Text = $"Spieler 1: {latest.PlayerOne.Hits.Count} Treffer · Spieler 2: {latest.PlayerTwo.Hits.Count} Treffer. Nächste Runde: {game!.PlayerOneQuota} / {game.PlayerTwoQuota} Schüsse.";
            PhaseLabel.Text = "RUNDENERGEBNIS";
            Counter.Text = $"{latest.PlayerOne.Hits.Count:00} : {latest.PlayerTwo.Hits.Count:00}";
            CounterCaption.Text = "Treffer · Spieler 1 : Spieler 2";
            SelectionProgress.Maximum = 1; SelectionProgress.Value = 1;
            ActionHint.Text = "Prüfe die letzte Runde.\nDanach übernimmt Spieler 1.";
            PrimaryButton.Content = "Nächste Runde →"; PrimaryButton.IsEnabled = true;
        }
        else
        {
            BannerTitle.Text = Hotseat ? $"Spieler {activePlayer}, plane deine Salve." : "Deine Salve. Deine Entscheidung.";
            BannerDetail.Text = latest is null ? "Markiere alle Ziele, bevor du feuerst. Treffer werden erst nach der gesamten Salve sichtbar." :
                $"Letzte Runde: {PlayerOneName} {latest.PlayerOne.Hits.Count} Treffer · {PlayerTwoName} {latest.PlayerTwo.Hits.Count} Treffer. Die hellen Rahmen zeigen die letzte Salve.";
            PhaseLabel.Text = "SALVE PLANEN";
            Counter.Text = $"{Selected.Count:00} / {Quota:00}";
            CounterCaption.Text = "Ziele markiert";
            SelectionProgress.Maximum = Math.Max(1, Quota); SelectionProgress.Value = Selected.Count;
            int missing = Quota - Selected.Count;
            ActionHint.Text = missing > 0 ? $"Noch {missing} {(missing == 1 ? "Ziel" : "Ziele")} markieren.\nFeuerkraft: {Rules.ShotBudget(Own, CurrentFiringMode)} Schüsse." :
                Hotseat && activePlayer == 1 ? "Salve bereit. Jetzt verdeckt\nan Spieler 2 übergeben." : "Alle Ziele bereit. Beide Salven\nwerden gemeinsam ausgewertet.";
            PrimaryButton.Content = Hotseat && activePlayer == 1 ? "Salve festlegen →" : "Salve abfeuern →";
            PrimaryButton.IsEnabled = Selected.Count == Quota;
        }
        RenderLog();
    }

    private void RenderFleet(Panel panel, FleetBoard board, bool own)
    {
        panel.Children.Clear();
        string[] names = { "Träger", "Schlacht.", "Kreuzer", "U-Boot", "Zerstörer" };
        foreach (var type in Rules.Fleet)
        {
            var ship = board.Ships.FirstOrDefault(s => s.Type.Id == type.Id);
            bool sunk = ship is not null && board.IsSunk(ship);
            string tint = sunk ? "#FF8E77" : ship is null ? "#627D8D" : own ? "#6DE1CE" : "#96ADBC";
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = names[type.Id], FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Color(tint) });
            stack.Children.Add(new TextBlock { Text = new string('▪', type.Length), FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Color(tint) });
            stack.Children.Add(new TextBlock { Text = sunk ? "versenkt" : setup && own ? ship is null ? "offen" : "bereit" : "aktiv", FontSize = 9, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Color(tint) });
            var button = new Button
            {
                Content = stack, Padding = new Thickness(2, 5, 2, 4), Margin = new Thickness(2, 0, 2, 0),
                Background = Color(setup && own && selectedShip == type.Id ? "#244A50" : "#142B38"),
                BorderBrush = Color(setup && own && selectedShip == type.Id ? "#6DE1CE" : "#284352"),
                IsTabStop = setup && own, Cursor = setup && own ? Cursors.Hand : Cursors.Arrow,
                ToolTip = $"{type.Name} · {type.Length} Felder" + (setup && own ? " · zum Platzieren auswählen" : sunk ? " · versenkt" : "")
            };
            System.Windows.Automation.AutomationProperties.SetName(button, $"{type.Name}, {type.Length} Felder, {(sunk ? "versenkt" : "aktiv")}");
            int id = type.Id;
            button.Click += (_, _) => { if (setup && own) { selectedShip = id; UpdatePreview(previewCell); Refresh(); } };
            panel.Children.Add(button);
        }
    }

    private void RenderLog()
    {
        LogPanel.Children.Clear();
        if (game is null || game.History.Count == 0)
        {
            PreviousLogButton.IsEnabled = NextLogButton.IsEnabled = false;
            LogPanel.Children.Add(new TextBlock { Text = "Noch keine Schüsse gefallen.", Style = (Style)FindResource("MutedText"), FontSize = 12 });
            return;
        }
        int index = logIndex < 0 ? game.History.Count - 1 : Math.Clamp(logIndex, 0, game.History.Count - 1);
        var result = game.History[index];
        PreviousLogButton.IsEnabled = index > 0;
        NextLogButton.IsEnabled = index < game.History.Count - 1;
        LogPanel.Children.Add(new TextBlock { Text = $"RUNDE {result.Round:00}", FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Color("#6DE1CE"), Margin = new Thickness(0, 0, 0, 5) });
        AddSalvoLog(LogPanel, PlayerOneName, result.PlayerOne);
        AddSalvoLog(LogPanel, PlayerTwoName, result.PlayerTwo);
    }

    private void AddSalvoLog(Panel panel, string name, SalvoResult salvo)
    {
        var text = new TextBlock { Text = $"{name}: {salvo.Hits.Count}/{salvo.Targets.Count} Treffer · {salvo.Sunk.Count} versenkt", FontSize = 11, Margin = new Thickness(0, 0, 0, 4) };
        text.ToolTip = $"Ziele: {string.Join(", ", salvo.Targets.Select(c => c.Label))}\nTreffer: {string.Join(", ", salvo.Hits.Select(c => c.Label))}\nVersenkt: {(salvo.Sunk.Count == 0 ? "–" : string.Join(", ", salvo.Sunk.Select(s => s.Name)))}";
        panel.Children.Add(text);
    }

    private void PreviousLog_Click(object sender, RoutedEventArgs e)
    {
        if (game is null || game.History.Count == 0) return;
        logIndex = Math.Max(0, (logIndex < 0 ? game.History.Count - 1 : logIndex) - 1);
        RenderLog();
    }

    private void NextLog_Click(object sender, RoutedEventArgs e)
    {
        if (game is null || logIndex < 0) return;
        logIndex = Math.Min(game.History.Count - 1, logIndex + 1);
        RenderLog();
    }

    private void UpdatePreview(Cell? cell)
    {
        previewCell = cell;
        OwnBoard.Preview = setup && cell.HasValue ? Own.Footprint(selectedShip, cell.Value, orientation) : Array.Empty<Cell>();
        OwnBoard.PreviewValid = setup && cell.HasValue && Own.CanPlace(selectedShip, cell.Value, orientation);
        OwnBoard.InvalidateVisual();
    }

    private void PlaceShip(Cell cell)
    {
        if (!setup) return;
        if (!Own.Place(selectedShip, cell, orientation))
        {
            BannerDetail.Text = "Hier passt das Schiff nicht: Es muss innerhalb des Feldes liegen und ein Feld Abstand zu anderen Schiffen halten.";
            return;
        }
        var next = Rules.Fleet.FirstOrDefault(t => Own.Ships.All(s => s.Type.Id != t.Id));
        if (next is not null) selectedShip = next.Id;
        UpdatePreview(previewCell); Refresh();
    }

    private void Rotate()
    {
        if (!setup) return;
        orientation = (orientation + 1) % ClassicMap.AxisSteps(Own.Shape).Count;
        UpdatePreview(previewCell);
        Refresh();
    }
    private void Rotate_Click(object sender, RoutedEventArgs e) => Rotate();
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.R && setup && Handoff.Visibility != Visibility.Visible) { Rotate(); e.Handled = true; }
    }
    private void RandomFleet_Click(object sender, RoutedEventArgs e)
    {
        if (!setup) return;
        var fleet = FleetBoard.RandomFleet(Own.Size, random, Own.Shape);
        if (activePlayer == 1) setupOne = fleet;
        else setupTwo = fleet;
        UpdatePreview(null); Refresh();
    }
    private void ClearFleet_Click(object sender, RoutedEventArgs e)
    {
        if (!setup) return;
        Own.Clear(); selectedShip = 0; UpdatePreview(null); Refresh();
    }

    private void ToggleTarget(Cell cell)
    {
        if (setup || Finished || review || Enemy.Shots.Contains(cell)) return;
        if (!Selected.Remove(cell) && Selected.Count < Quota) Selected.Add(cell);
        Refresh();
    }

    private void Fill_Click(object sender, RoutedEventArgs e)
    {
        var available = Enemy.Observe().UnknownCells.Where(c => !Selected.Contains(c)).ToArray();
        random.Shuffle(available);
        Selected.AddRange(available.Take(Quota - Selected.Count));
        Refresh();
    }
    private void ClearTargets_Click(object sender, RoutedEventArgs e) { Selected.Clear(); Refresh(); }

    private void Primary_Click(object sender, RoutedEventArgs e)
    {
        if (setup)
        {
            if (!Own.IsReady) return;
            if (Hotseat && activePlayer == 1)
            {
                ShowHandoff("Spieler 2 übernimmt.", "Spieler 1 schaut jetzt weg. Stelle anschließend deine eigene Flotte auf.", () => { activePlayer = 2; UpdatePreview(null); Refresh(); });
                return;
            }
            game = new Game(setupOne, setupTwo, CurrentFiringMode); setup = false; activePlayer = 1;
            computerCaptain = Hotseat ? null : new ComputerCaptain(Level, new Random(random.Next()));
            OwnBoard.Preview = Array.Empty<Cell>();
            if (Hotseat) ShowHandoff("Spieler 1 beginnt.", $"Beide Flotten stehen. Plane deine erste Salve mit {game.PlayerOneQuota} Zielen.", Refresh);
            else { PlanComputer(); Refresh(); }
            return;
        }
        if (Finished) { Reset(); return; }
        if (review)
        {
            ShowHandoff("Spieler 1 übernimmt.", "Die nächste Runde beginnt. Spieler 2 schaut während der Zielauswahl weg.", () => { activePlayer = 1; review = false; Refresh(); });
            return;
        }
        if (Selected.Count != Quota) return;
        if (Hotseat && activePlayer == 1)
        {
            ShowHandoff("Spieler 2 übernimmt.", "Die erste Salve ist festgelegt und bleibt verdeckt. Wähle jetzt deine Ziele.", () => { activePlayer = 2; Refresh(); });
            return;
        }
        game!.Resolve(selectedOne.ToArray(), Hotseat ? selectedTwo.ToArray() : computerSalvo);
        logIndex = -1;
        selectedOne.Clear(); selectedTwo.Clear();
        if (!Finished && Hotseat) review = true;
        if (!Finished && !Hotseat) PlanComputer();
        Refresh();
    }

    private void PlanComputer() => computerSalvo = computerCaptain!.Plan(game!.PlayerOne.Observe(), game.PlayerTwoQuota);

    private void ShowHandoff(string title, string detail, Action next)
    {
        HandoffTitle.Text = title; HandoffDetail.Text = detail; afterHandoff = next;
        MainContent.Visibility = Visibility.Hidden;
        Handoff.Visibility = Visibility.Visible;
        Handoff.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }
    private void Handoff_Click(object sender, RoutedEventArgs e)
    {
        var next = afterHandoff; afterHandoff = null;
        next?.Invoke();
        MainContent.Visibility = Visibility.Visible; Handoff.Visibility = Visibility.Collapsed;
        PrimaryButton.Focus();
    }

    private bool MayDiscard() => game is null || Finished || MessageBox.Show(this,
        "Das laufende Gefecht wird beendet. Der Spielstand wird nicht gespeichert. Fortfahren?", "Gefecht beenden?", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    private void NewGame_Click(object sender, RoutedEventArgs e) { if (MayDiscard()) Reset(); }
    private void PirateMode_Click(object sender, RoutedEventArgs e)
    {
        var pirates = new PirateWindow { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        pirates.ShowDialog();
    }
    private void ConfirmClose(object? sender, CancelEventArgs e) { if (!MayDiscard()) e.Cancel = true; }

    private void Rules_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Window { Title = "Spielregeln · Salvenkommando", Owner = this, Width = 620, Height = 650, MinHeight = 500,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Color("#0A1824"), Foreground = Color("#E7F0F4"), ShowInTaskbar = false };
        var panel = new StackPanel { Margin = new Thickness(30) };
        panel.Children.Add(new TextBlock { Text = "Eine Flotte. Eine Salve.", FontSize = 27, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 22) });
        string[] paragraphs =
        {
            "01  AUFSTELLEN\nFünf Schiffe belegen 5, 4, 3, 3 und 2 Felder. Auf quadratischen Karten liegen sie waagerecht oder senkrecht und dürfen sich auch diagonal nicht berühren. Auf Sechseckkarten liegen sie entlang einer der drei Feldachsen. Zwischen zwei Schiffen bleibt mindestens ein Hexfeld frei. Wähle eine Schiffskarte und klicke das Anfangsfeld an. R oder Rechtsklick dreht das Schiff. „Leeren“ ermöglicht eine komplett eigene Aufstellung.",
            "02  SPIELMODUS WÄHLEN\nSalvenmodus: Jedes schwimmende Schiff liefert vier Schüsse, anfangs also 20. Beschädigte Schiffe zählen weiterhin vollständig.\nSchadensmodus: Ein Schuss pro noch ungetroffenem Schiffsfeld, anfangs 17. Jeder Treffer reduziert die Feuerkraft der nächsten Runde um einen Schuss.\nFeste Salve: Fünf Schüsse pro Runde, unabhängig von Schäden und versenkten Schiffen.\nAlle Modi sind gegen alle drei Computerstufen und zu zweit spielbar. Der Modus gilt für das gesamte Gefecht.",
            "03  SALVE PLANEN UND AUSWERTEN\nMarkiere so viele verschiedene, unbeschossene Felder, wie die Anzeige vorgibt. Ein zweiter Klick entfernt eine Markierung. Sind weniger freie Ziele übrig, wird die Salve entsprechend begrenzt. Beide Salven werden vollständig und gleichzeitig ausgewertet. Es zählt immer die Feuerkraft zu Rundenbeginn. Schäden reduzieren die Schüsse erst ab der nächsten Runde; bei der festen Salve bleiben es fünf. Werden beide letzten Schiffe in derselben Runde versenkt, endet die Partie unentschieden.",
            "04  ALLEINE ODER ZU ZWEIT\nDer einfache Computer schießt zufällig. „Taktisch“ wechselt zwischen Wahrscheinlichkeits-, Raster-, Sektor- und Randsuche und verfolgt bekannte Treffer. „Admiral“ wechselt häufiger, verteilt Suchschüsse gezielter und verfolgt Treffer stärker. Nach erfolglosen Salven ändern beide ihre Suche. Kein Computer kennt deine verborgene Aufstellung. Bei zwei Personen am selben PC verdeckt ein Übergabebildschirm die Karten. Während der andere plant, bitte wegschauen.",
            "BEDIENUNG\nPfeiltasten bewegen den Cursor auf dem Spielfeld. Auf Sechseckkarten führen Pos1 nach Nordost und Ende nach Südwest. Leertaste oder Eingabe wählt das Feld aus. Das Funkprotokoll zeigt alle Rundenergebnisse. Seine Trefferzeilen zeigen beim Darüberfahren die Koordinaten."
        };
        foreach (string p in paragraphs) panel.Children.Add(new TextBlock { Text = p, Style = (Style)FindResource("MutedText"), Margin = new Thickness(0, 0, 0, 20) });
        var close = new Button { Content = "Verstanden", Style = (Style)FindResource("PrimaryButton") };
        close.Click += (_, _) => dialog.Close(); panel.Children.Add(close);
        dialog.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        dialog.ShowDialog();
    }
}
