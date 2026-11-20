using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Salvenkommando.Core;

namespace Salvenkommando.App;

public partial class PirateWindow : Window
{
    private enum Phase { Setup, Planning, Handoff, Replay }
    private readonly Random random = new();
    private readonly Dictionary<int, PirateOrder> orders = new();
    private PirateGame game = null!;
    private Phase phase;
    private bool ready, choosingEntry, allowClose;
    private int side = 1, selectedId, frameIndex, eventIndex, resolvedRound;
    private string notice = "";
    private IReadOnlyList<PirateShip> beforeRound = Array.Empty<PirateShip>();

    private bool Hotseat => OpponentBox.SelectedIndex == 1;
    private Difficulty Level => DifficultyBox.SelectedIndex switch { 0 => Difficulty.Easy, 2 => Difficulty.Expert, _ => Difficulty.Tactical };
    private IEnumerable<PirateShip> Fleet => game.Ships.Where(s => s.Side == side && !s.IsSunk);
    private PirateShip Selected => Fleet.First(s => s.Id == selectedId);
    private static string FleetName(int number) => number == 1 ? "Blau" : "Rot";
    private static string ActionName(PirateAction action) => action switch
    {
        PirateAction.SailUp => "Segel +1", PirateAction.SailDown => "Segel −1",
        PirateAction.TurnLeft => "Ruder links", PirateAction.TurnRight => "Ruder rechts",
        PirateAction.Fire => "Kanonen", PirateAction.Repair => "Reparieren", PirateAction.Return => "Zurückkehren",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };

    public PirateWindow()
    {
        InitializeComponent();
        ChartScale.Text = $"{PirateGame.Cells.Count} Hexfelder";
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        int[] counts = { 1, 2, 3, 4, 5 };
        BlueCount.ItemsSource = counts;
        RedCount.ItemsSource = counts;
        BlueCount.SelectedIndex = RedCount.SelectedIndex = 2;
        Chart.CellSelected += SelectCell;
        ready = true;
        SetupGame();
    }

    private void SetupChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ready && phase == Phase.Setup) SetupGame();
    }

    private void SetupGame()
    {
        phase = Phase.Setup;
        side = 1;
        orders.Clear();
        choosingEntry = false;
        game = new PirateGame(BlueCount.SelectedIndex + 1, RedCount.SelectedIndex + 1, random);
        DifficultyBox.IsEnabled = !Hotseat;
        selectedId = 0;
        Refresh();
    }

    private void PlanFor(int player)
    {
        phase = Phase.Planning;
        side = player;
        selectedId = Fleet.First().Id;
        choosingEntry = game.MustDeployReserves(side);
        notice = "";
        if (!Hotseat)
            foreach (var (id, order) in PirateCaptain.Plan(game, 2, Level, random))
                orders[id] = order;
        Refresh();
        if (choosingEntry) Chart.Focus();
    }

    private void Refresh()
    {
        bool planning = phase == Phase.Planning, replay = phase == Phase.Replay;
        SetupPane.Visibility = phase == Phase.Setup ? Visibility.Visible : Visibility.Collapsed;
        PlanningPane.Visibility = planning ? Visibility.Visible : Visibility.Collapsed;
        ReplayPane.Visibility = replay ? Visibility.Visible : Visibility.Collapsed;
        Handoff.Visibility = phase == Phase.Handoff ? Visibility.Visible : Visibility.Collapsed;
        Surface.Visibility = phase == Phase.Handoff ? Visibility.Hidden : Visibility.Visible;
        Restart.Visibility = phase == Phase.Setup ? Visibility.Collapsed : Visibility.Visible;
        JournalNav.Visibility = replay ? Visibility.Visible : Visibility.Collapsed;
        if (phase == Phase.Handoff) return;
        Primary.IsEnabled = true;
        IReadOnlyList<PirateShip> displayed = game.Ships;
        if (phase == Phase.Setup)
        {
            RoundLabel.Text = "Flottenaufstellung";
            PanelTitle.Text = "Flotten aufstellen";
            Primary.Content = "Gefecht beginnen";
            StatusLine.Text = "Versenke die gegnerische Flotte.";
            JournalLine.Text = "Verliert eine Flotte ihr letztes Schiff auf See, müssen ihre Schiffe von außerhalb wieder einlaufen.";
            Chart.SetScene(displayed);
        }
        else if (planning)
        {
            RoundLabel.Text = $"Runde {game.Round}  ·  Befehle für {FleetName(side)}";
            bool deployment = game.MustDeployReserves(side);
            PanelTitle.Text = deployment ? $"Reserve · {FleetName(side)}" : $"Flotte {FleetName(side)}";
            var fleet = Fleet.ToArray();
            int assigned = fleet.Count(s => orders.ContainsKey(s.Id));
            Primary.IsEnabled = assigned == fleet.Length && !choosingEntry;
            Primary.Content = Hotseat && side == 1 ? "Befehle verdeckt übergeben" : "Runde auswerten";
            DrawFleet(fleet);
            DrawOrders();
            StatusLine.Text = deployment ? $"Pflichtrückkehr · {assigned} von {fleet.Length} Randfeldern gewählt" : $"{assigned} von {fleet.Length} Befehlen erteilt";
            JournalLine.Text = notice.Length > 0 ? notice : deployment
                ? "Wähle für jedes verbliebene Schiff ein eigenes markiertes Randfeld."
                : "Wähle ein Schiff auf der Karte oder in der Liste. Du kannst seinen Befehl bis zur Übergabe ändern.";
            ShowPlanningChart();
        }
        else if (replay)
        {
            var frame = game.LastFrames[frameIndex];
            displayed = frame.Ships;
            RoundLabel.Text = $"Runde {resolvedRound}  ·  Auswertung";
            PanelTitle.Text = "Rundenverlauf";
            FrameTitle.Text = frame.Label;
            FrameCount.Text = $"Phase {frameIndex + 1} von {game.LastFrames.Count}";
            PrevFrame.IsEnabled = frameIndex > 0;
            NextFrame.IsEnabled = frameIndex + 1 < game.LastFrames.Count;
            bool finished = game.Outcome != Outcome.InProgress;
            ReplayHelp.Text = finished ? OutcomeText() : ReplayHint();
            Primary.Content = finished ? "Neue Flotten aufstellen" : "Weiter zur Befehlsplanung";
            PrevEvent.IsEnabled = eventIndex > 0;
            NextEvent.IsEnabled = eventIndex + 1 < frame.Events.Count;
            StatusLine.Text = $"Logbuch · {frame.Label}" + (frame.Events.Count > 0 ? $" · {eventIndex + 1}/{frame.Events.Count}" : "");
            JournalLine.Text = frame.Events.Count > 0 ? frame.Events[eventIndex] : "Keine besonderen Vorkommnisse.";
            Chart.SetScene(displayed, prior: frameIndex > 0 ? game.LastFrames[frameIndex - 1].Ships : beforeRound, fired: frame.Shots);
        }
        BlueLabel.Text = FleetSummary(displayed, 1);
        RedLabel.Text = FleetSummary(displayed, 2);
    }

    private static string FleetSummary(IReadOnlyList<PirateShip> fleet, int side)
    {
        int onMap = fleet.Count(s => s.Side == side && !s.IsSunk && s.Position.HasValue);
        int away = fleet.Count(s => s.Side == side && !s.IsSunk && !s.Position.HasValue);
        return $"{FleetName(side)} · {onMap} auf See" + (away > 0 ? $" · {away} außerhalb" : "");
    }

    private string OutcomeText() => game.Outcome switch
    {
        Outcome.PlayerOneWins => "Blau gewinnt. Alle roten Schiffe sind gesunken.",
        Outcome.PlayerTwoWins => "Rot gewinnt. Alle blauen Schiffe sind gesunken.",
        Outcome.Draw => "Unentschieden. Beide Flotten sind gesunken.",
        _ => ""
    };

    private string ReplayHint()
    {
        bool blue = game.MustDeployReserves(1), red = game.MustDeployReserves(2);
        if (blue && red) return "Beide Flotten müssen in der nächsten Runde alle verbliebenen Schiffe vom Rand aus einsetzen.";
        if (blue || red) return $"{FleetName(blue ? 1 : 2)} muss in der nächsten Runde alle verbliebenen Schiffe vom Rand aus einsetzen.";
        return "Gepunktete Spuren zeigen die Bewegung. Die Zahl am getroffenen Schiff zeigt den Kanonenschaden dieser Phase.";
    }

    private void DrawFleet(IEnumerable<PirateShip> fleet)
    {
        FleetChoices.Children.Clear();
        foreach (var ship in fleet)
        {
            string order = orders.TryGetValue(ship.Id, out var current)
                ? current.Action == PirateAction.Return ? $"Rand {current.Entry?.Label}" : ActionName(current.Action) : "Befehl offen";
            string position = ship.Position is Hex cell ? $"{cell.Label} · {PirateChart.HeadingText(ship.Heading)}" : "außerhalb";
            var row = new Grid { Width = 240 };
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var name = new TextBlock { Text = $"{ship.Name} · {position}", FontWeight = FontWeights.SemiBold, FontSize = 12 };
            var details = new StackPanel();
            details.Children.Add(name);
            details.Children.Add(new TextBlock { Text = $"Rumpf {ship.Health} · Fahrt {ship.Speed}", FontSize = 10, Foreground = Brushes.LightGray });
            row.Children.Add(details);
            var command = new TextBlock { Text = order, FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(command, 1);
            row.Children.Add(command);
            var button = new Button { Tag = ship.Id, Style = (Style)FindResource("SeaButton"), Padding = new Thickness(4, 4, 4, 4), Margin = new Thickness(0, 0, 0, 3), Content = row,
                ToolTip = $"{ship.Health} / 100 Rumpf · Fahrt {ship.Speed} von {ship.MaxSpeed}" };
            if (ship.Id == selectedId) button.BorderBrush = Brushes.Wheat;
            AutomationProperties.SetName(button, $"{name.Text}, {ship.Health} Rumpf, Fahrt {ship.Speed}, {order}");
            button.Click += (_, _) => SelectShip(ship.Id);
            FleetChoices.Children.Add(button);
        }
    }

    private void DrawOrders()
    {
        OrderChoices.Children.Clear();
        var ship = Selected;
        ShipTitle.Text = $"{ship.Name} · Rumpf {ship.Health}/100 · Fahrt {ship.Speed}/{ship.MaxSpeed}";
        var legal = game.LegalOrders(ship.Id);
        var actions = ship.Position.HasValue ? new[] { PirateAction.SailDown, PirateAction.SailUp, PirateAction.TurnLeft, PirateAction.TurnRight, PirateAction.Fire }
            : legal.Select(o => o.Action).Distinct().ToArray();
        foreach (var action in actions)
        {
            var button = new Button { Content = action == PirateAction.Return ? "Randfeld wählen" : ActionName(action), Tag = action, IsEnabled = legal.Any(o => o.Action == action),
                Style = (Style)FindResource("SeaButton"), Padding = new Thickness(4, 6, 4, 6), Margin = new Thickness(0, 0, 4, 4) };
            if (orders.GetValueOrDefault(ship.Id)?.Action == action) button.BorderBrush = Brushes.Wheat;
            if (action == PirateAction.Fire)
                button.ToolTip = "Schießt bei der ersten Gelegenheit. Ein einzelnes Ziel erhält alle 16 Schaden. Nur gleichzeitig sichtbare Ziele teilen den Schaden.";
            button.Click += (_, _) => ChooseOrder(action);
            button.MouseEnter += (_, _) => { if (phase == Phase.Planning) ShowPlanningChart(action); };
            button.MouseLeave += (_, _) => { if (phase == Phase.Planning) ShowPlanningChart(); };
            OrderChoices.Children.Add(button);
        }
        OrderHint.Text = choosingEntry ? "Wähle ein markiertes Randfeld auf der Seekarte."
            : ship.Position.HasValue ? "Helle Felder zeigen die Breitseite. Gestrichelte Kurse zeigen die geplante Fahrt bei freier Bahn."
            : game.MustDeployReserves(side) ? "Du kannst das gewählte Randfeld bis zur Übergabe ändern."
            : "Außerhalb kann das Schiff reparieren oder an einem freien Randfeld zurückkehren.";
    }

    private void ShowPlanningChart(PirateAction? preview = null)
    {
        var planned = Fleet.Where(s => orders.ContainsKey(s.Id)).ToDictionary(s => s.Id, s => orders[s.Id]);
        if (preview.HasValue && Selected.Position.HasValue) planned[selectedId] = new PirateOrder(preview.Value);
        var entries = choosingEntry ? AvailableEntries() : null;
        Chart.SetScene(game.Ships, selectedId, true, entries, planned: planned);
    }

    private IEnumerable<Hex> AvailableEntries()
    {
        var reserved = Fleet.Where(s => s.Id != selectedId)
            .Select(s => orders.GetValueOrDefault(s.Id)?.Entry).OfType<Hex>().ToHashSet();
        return game.LegalOrders(selectedId).Where(o => o.Entry.HasValue)
            .Select(o => o.Entry!.Value).Where(cell => !reserved.Contains(cell));
    }

    private void ChooseOrder(PirateAction action)
    {
        if (phase != Phase.Planning) return;
        if (action == PirateAction.Return)
        {
            choosingEntry = true;
            notice = "Klicke ein markiertes Randfeld an oder wähle es mit den Pfeiltasten und Eingabe.";
            Refresh();
            Chart.Focus();
            return;
        }
        Assign(new PirateOrder(action));
    }

    private void Assign(PirateOrder order)
    {
        if (!game.LegalOrders(selectedId).Contains(order)) return;
        orders[selectedId] = order;
        notice = $"{Selected.Name} · {ActionName(order.Action)}" + (order.Entry is Hex cell ? $" auf {cell.Label}." : ".");
        var next = Fleet.FirstOrDefault(s => !orders.ContainsKey(s.Id));
        if (next != null) selectedId = next.Id;
        choosingEntry = next is not null && game.MustDeployReserves(side);
        Refresh();
    }

    private void SelectShip(int id)
    {
        if (phase != Phase.Planning) return;
        selectedId = id;
        choosingEntry = game.MustDeployReserves(side) && !orders.ContainsKey(id);
        notice = "";
        Refresh();
    }

    private void SelectCell(Hex cell)
    {
        if (phase != Phase.Planning) return;
        if (choosingEntry)
        {
            if (!AvailableEntries().Contains(cell))
            {
                notice = $"Wähle ein freies, markiertes Randfeld für {Selected.Name}.";
                Refresh();
                return;
            }
            Assign(new PirateOrder(PirateAction.Return, cell));
            return;
        }
        var ship = game.Ships.FirstOrDefault(s => !s.IsSunk && s.Position == cell);
        if (ship == null) return;
        if (ship.Side == side) SelectShip(ship.Id);
        else
        {
            notice = $"{ship.Name} auf {cell.Label} · Rumpf {ship.Health}/100 · Fahrt {ship.Speed}/{ship.MaxSpeed} · Kurs {PirateChart.HeadingText(ship.Heading)}";
            Refresh();
        }
    }

    private void Primary_Click(object sender, RoutedEventArgs e)
    {
        switch (phase)
        {
            case Phase.Setup:
                PlanFor(1);
                break;
            case Phase.Planning:
                if (choosingEntry || !Fleet.All(s => orders.ContainsKey(s.Id))) return;
                if (Hotseat && side == 1) { HandoffTo(2); return; }
                beforeRound = game.Ships.ToArray();
                resolvedRound = game.Round;
                game.Resolve(orders);
                orders.Clear();
                phase = Phase.Replay;
                frameIndex = eventIndex = 0;
                Refresh();
                break;
            case Phase.Replay:
                if (game.Outcome != Outcome.InProgress) SetupGame();
                else if (Hotseat) HandoffTo(1);
                else PlanFor(1);
                break;
        }
    }

    private void HandoffTo(int player)
    {
        side = player;
        phase = Phase.Handoff;
        HandoffText.Text = $"Runde {game.Round}. Flotte {FleetName(side)} übernimmt jetzt den PC und plant ihre Befehle.";
        Refresh();
        AcceptHandoff.Focus();
    }
    private void AcceptHandoff_Click(object sender, RoutedEventArgs e) => PlanFor(side);
    private void PrevFrame_Click(object sender, RoutedEventArgs e) => ShowFrame(frameIndex - 1);
    private void NextFrame_Click(object sender, RoutedEventArgs e) => ShowFrame(frameIndex + 1);
    private void ShowFrame(int index)
    {
        frameIndex = Math.Clamp(index, 0, game.LastFrames.Count - 1);
        eventIndex = 0;
        Refresh();
    }
    private void PrevEvent_Click(object sender, RoutedEventArgs e) { if (eventIndex > 0) eventIndex--; Refresh(); }
    private void NextEvent_Click(object sender, RoutedEventArgs e) { if (eventIndex + 1 < game.LastFrames[frameIndex].Events.Count) eventIndex++; Refresh(); }

    private bool MayDiscard() => phase == Phase.Setup || game.Outcome != Outcome.InProgress ||
        MessageBox.Show(this, "Das laufende Karibikgefecht beenden?", "Karibikgefecht", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    private void Restart_Click(object sender, RoutedEventArgs e) { if (MayDiscard()) SetupGame(); }
    private void Back_Click(object sender, RoutedEventArgs e) { if (MayDiscard()) { allowClose = true; Close(); } }
    protected override void OnClosing(CancelEventArgs e)
    {
        if (!allowClose && ready && !MayDiscard()) e.Cancel = true;
        base.OnClosing(e);
    }

    private void Rules_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Window { Title = "Karibikgefecht · Spielregeln", Width = 555, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Background, Foreground = Foreground, ShowInTaskbar = false };
        var content = new StackPanel { Margin = new Thickness(22) };
        foreach (var (heading, body) in new[] {
            ("Befehle geben", "Jede Seite führt ein bis fünf Schiffe mit je 100 Rumpfpunkten. Du gibst jedem Schiff einen Befehl. Beide Seiten führen ihre Befehle gemeinsam aus."),
            ("Segel und Ruder", "Segel ändern die Fahrt um eine Stufe zwischen 0 und 3. Ruder drehen den Bug um 60° nach links oder rechts. Die Fahrt bestimmt, wie viele Felder das Schiff anschließend geradeaus zieht."),
            ("Kanonen", "Vor den Manövern und nach jedem Schritt prüft die Mannschaft die vier seitlichen Hexreihen bis zu drei Felder weit. Pro Reihe zählt das vorderste Schiff. Beim ersten Gegner in Schusslinie feuert sie sofort. Ein einzelnes Ziel erhält alle 16 Schaden. Nur gleichzeitig sichtbare Ziele teilen den Schaden. Zwei links und eins rechts erhalten 4, 4 und 8. Danach sind die Kanonen für diese Runde verbraucht."),
            ("Schäden und Rückkehr", "Das rammende Schiff verliert 10 Rumpfpunkte, das gerammte 10 bis 30. Das gilt auch innerhalb der eigenen Flotte. Unter 50 Rumpfpunkten ist höchstens Fahrt 2 möglich, unter 25 höchstens Fahrt 1. Bei 0 sinkt das Schiff. Außerhalb repariert es 5 Punkte pro Reparaturrunde oder kehrt per Befehl auf ein freies Randfeld zurück."),
            ("Reserve und Sieg", "Sobald deine Seite nur noch Schiffe außerhalb hat, setzt du sie in der nächsten Runde alle am Kartenrand ein. Wähle für jedes ein eigenes freies Randfeld. Beanspruchen beide Flotten dasselbe Feld, kann ein Schiff auf ein anderes freies Randfeld ausweichen. Wer die gesamte gegnerische Flotte versenkt, gewinnt. Sinken beide letzten Schiffe gleichzeitig, gibt es ein Unentschieden.") })
        {
            content.Children.Add(new TextBlock { Text = heading, FontFamily = new FontFamily("Georgia"), FontSize = 17, FontWeight = FontWeights.Bold });
            content.Children.Add(new TextBlock { Text = body, FontSize = 13, Margin = new Thickness(0, 3, 0, 11), TextWrapping = TextWrapping.Wrap });
        }
        var close = new Button { Content = "Zurück zum Gefecht", Style = (Style)FindResource("GoldButton"), IsCancel = true };
        content.Children.Add(close);
        dialog.Content = content;
        dialog.ShowDialog();
    }
}
