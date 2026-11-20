using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Salvenkommando.App;
using Salvenkommando.Core;

// Development-only rendering of the real WPF components, without desktop input,
// screen capture, or showing a window. This does not control the user's game.
internal static partial class Program
{
    private static readonly string OutputRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "verification", "visual"));
    private static string Output = OutputRoot;
    private static readonly List<string> Report = new();

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            Directory.CreateDirectory(Output);
            var app = new App();
            app.InitializeComponent();
            if (args.Contains("--pirates"))
            {
                VerifyPirates();
                return 0;
            }
            if (args.Contains("--hex"))
            {
                VerifyClassicHex();
                return 0;
            }
            var modes = new[] { ("salvenmodus", 20), ("schadensmodus", 17), ("feste-salve", 5) };
            for (int index = 0; index < modes.Length; index++)
            {
                Output = Path.Combine(OutputRoot, modes[index].Item1);
                Directory.CreateDirectory(Output);
                Report.Add($"MODE {modes[index].Item1}");
                VerifyMode(index, modes[index].Item2);
            }
            File.WriteAllLines(Path.Combine(OutputRoot, "verification.txt"), Report);
            Console.WriteLine($"PASS: all three firing modes, all three AI levels and 105 WPF layout checks. Images: {OutputRoot}");
            VerifyClassicHex();
            VerifyPirates();
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static void VerifyMode(int firingIndex, int initialQuota)
    {
            var window = new MainWindow();
            var root = (FrameworkElement)window.Content;
            var firingBox = (ComboBox)window.FindName("FiringModeBox");
            var originalFleet = ((BoardControl)window.FindName("OwnBoard")).Board;
            firingBox.SelectedIndex = 2;
            firingBox.SelectedIndex = 0;
            firingBox.SelectedIndex = firingIndex;
            if (!ReferenceEquals(originalFleet, ((BoardControl)window.FindName("OwnBoard")).Board))
                throw new Exception("Changing the firing mode reset the placed fleet.");
            Report.Add("PASS Mode selection preserves placed ships.");
            for (int size = 0; size < 3; size++)
            {
                ((ComboBox)window.FindName("SizeBox")).SelectedIndex = size;
                RenderLayoutMatrix(window, $"aufstellung-{10 + size * 2}");
            }
            ((ComboBox)window.FindName("SizeBox")).SelectedIndex = 1;
            Render(root, window.Background, 1360, 860, "01-aufstellung.png");
            foreach (string name in new[] { "ModeBox", "FiringModeBox", "SizeBox", "DifficultyBox" })
            {
                var combo = (ComboBox)window.FindName(name);
                combo.ApplyTemplate();
                var popup = (Popup)combo.Template.FindName("PART_Popup", combo);
                var dropdown = (FrameworkElement)popup.Child;
                Render(dropdown, Brushes.White, Math.Max(180, combo.ActualWidth), combo.Items.Count * 36 + 8, $"02-{name}.png");
                RecordTextColors(combo, name);
                RecordTextColors(dropdown, name + " dropdown");
            }
            RecordTextColors((FrameworkElement)window.FindName("PrimaryButton"), "PrimaryButton");
            Click(window, "PrimaryButton");
            AssertCaptainLevel(window, Difficulty.Tactical);
            if (firingBox.IsEnabled) throw new Exception("Firing rules can change during a game.");
            Click(window, "FillButton");
            AssertText(window, "Counter", $"{initialQuota:00} / {initialQuota:00}");
            RenderLayoutMatrix(window, "salve");
            Render(root, window.Background, 1360, 860, "03-salve-markiert.png");
            Click(window, "PrimaryButton");
            AssertText(window, "RoundLabel", "RUNDE 02");
            AssertComputerSalvo(window, initialQuota, "Tactical");
            Render(root, window.Background, 1360, 860, "04-salve-ausgewertet.png");
            Render(root, window.Background, 1030, 720, "05-kleines-fenster.png");
            Click(window, "FillButton");
            Click(window, "PrimaryButton");
            AssertLogRound(window, "RUNDE 02");
            Click(window, "PreviousLogButton");
            AssertLogRound(window, "RUNDE 01");
            Click(window, "NextLogButton");
            AssertLogRound(window, "RUNDE 02");
            RenderLayoutMatrix(window, "protokoll");

            var twoPlayer = new MainWindow();
            var twoRoot = (FrameworkElement)twoPlayer.Content;
            ((ComboBox)twoPlayer.FindName("ModeBox")).SelectedIndex = 1;
            ((ComboBox)twoPlayer.FindName("FiringModeBox")).SelectedIndex = firingIndex;
            RenderLayoutMatrix(twoPlayer, "zwei-spieler");
            Render(twoRoot, twoPlayer.Background, 1360, 860, "06-zwei-spieler.png");
            Click(twoPlayer, "PrimaryButton");
            AssertText(twoPlayer, "HandoffTitle", "Spieler 2 übernimmt.");
            if (((FrameworkElement)twoPlayer.FindName("MainContent")).Visibility != Visibility.Hidden)
                throw new Exception("Fleet is not hidden during handoff.");
            Render(twoRoot, twoPlayer.Background, 1360, 860, "07-verdeckte-uebergabe.png");
            var ready = Descendants((FrameworkElement)twoPlayer.FindName("Handoff")).OfType<Button>().Single();
            ready.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, ready));
            if (((ComboBox)twoPlayer.FindName("FiringModeBox")).IsEnabled)
                throw new Exception("Player two can change the agreed firing rules.");
            Click(twoPlayer, "PrimaryButton");
            AssertText(twoPlayer, "HandoffDetail", $"Beide Flotten stehen. Plane deine erste Salve mit {initialQuota} Zielen.");
            ready.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, ready));
            Click(twoPlayer, "FillButton");
            Click(twoPlayer, "PrimaryButton");
            ready.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, ready));
            AssertText(twoPlayer, "Counter", $"00 / {initialQuota:00}");
            Click(twoPlayer, "FillButton");
            Click(twoPlayer, "PrimaryButton");
            AssertText(twoPlayer, "PhaseLabel", "RUNDENERGEBNIS");
            RenderLayoutMatrix(twoPlayer, "rundenergebnis");
            Render(twoRoot, twoPlayer.Background, 1360, 860, "08-zwei-spieler-ergebnis.png");

            foreach (int level in new[] { 0, 2 })
            {
                var solo = new MainWindow();
                ((ComboBox)solo.FindName("FiringModeBox")).SelectedIndex = firingIndex;
                ((ComboBox)solo.FindName("DifficultyBox")).SelectedIndex = level;
                Click(solo, "PrimaryButton");
                AssertCaptainLevel(solo, (Difficulty)level);
                var captain = ReadPrivate(solo, "computerCaptain");
                var pending = ReadPrivate(solo, "computerSalvo");
                if (((ComboBox)solo.FindName("DifficultyBox")).IsEnabled)
                    throw new Exception("Difficulty can change during a game.");
                Click(solo, "FillButton");
                Click(solo, "ClearTargetsButton");
                Click(solo, "FillButton");
                if (!ReferenceEquals(pending, ReadPrivate(solo, "computerSalvo")))
                    throw new Exception("Changing human targets replanned the computer salvo.");
                AssertText(solo, "Counter", $"{initialQuota:00} / {initialQuota:00}");
                Click(solo, "PrimaryButton");
                AssertText(solo, "RoundLabel", "RUNDE 02");
                AssertComputerSalvo(solo, initialQuota, ((Difficulty)level).ToString());
                Click(solo, "FillButton");
                Click(solo, "PrimaryButton");
                AssertText(solo, "RoundLabel", "RUNDE 03");
                if (!ReferenceEquals(captain, ReadPrivate(solo, "computerCaptain")))
                    throw new Exception("The computer lost its strategy memory between rounds.");
                Report.Add($"PASS {(Difficulty)level}: fixed pending salvo and persistent captain across two rounds.");
                if (level == 2)
                    Render((FrameworkElement)solo.Content, solo.Background, 984, 680, "09-admiral-kleines-fenster.png");
            }
    }

    private static object ReadPrivate(object instance, string name) => instance.GetType()
        .GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(instance)!;

    private static void AssertCaptainLevel(MainWindow window, Difficulty expected)
    {
        var captain = ReadPrivate(window, "computerCaptain");
        if ((Difficulty)ReadPrivate(captain, "difficulty") != expected)
            throw new Exception($"Difficulty selection did not create a {expected} captain.");
        Report.Add($"PASS Difficulty selection: {expected}.");
    }

    private static void AssertComputerSalvo(MainWindow window, int expected, string level)
    {
        var board = ((BoardControl)window.FindName("OwnBoard")).Board!;
        if (board.Shots.Count != expected) throw new Exception($"{level} computer fired {board.Shots.Count} shots instead of {expected}.");
        Report.Add($"PASS {level} computer fired {expected} shots in the first round.");
    }

    private static void Click(Window window, string name)
    {
        var button = (Button)window.FindName(name);
        if (!button.IsEnabled) throw new Exception($"{name} is disabled.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, button));
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }

    private static void AssertText(MainWindow window, string name, string expected)
    {
        string value = ((TextBlock)window.FindName(name)).Text;
        if (value != expected) throw new Exception($"{name}: expected '{expected}', got '{value}'");
        Report.Add($"PASS {name}: {value}");
    }

    private static void AssertLogRound(MainWindow window, string expected)
    {
        var panel = (StackPanel)window.FindName("LogPanel");
        string value = ((TextBlock)panel.Children[0]).Text;
        if (value != expected) throw new Exception($"Log: expected '{expected}', got '{value}'");
        Report.Add($"PASS Log navigation: {value}");
    }

    private static void RenderLayoutMatrix(MainWindow window, string phase)
    {
        var root = (FrameworkElement)window.Content;
        // Client sizes: the smallest allowed outer window minus the window frame,
        // a small laptop, the standard size, and a maximized full-HD window.
        foreach (var (width, height) in new[] { (984, 680), (1030, 720), (1264, 680), (1360, 860), (1904, 1000) })
        {
            Render(root, window.Background, width, height, $"layout-{phase}-{width}x{height}.png");
            var elements = Descendants((FrameworkElement)window.FindName("MainContent"))
                .OfType<FrameworkElement>().Where(e => e is Button or ComboBox or BoardControl or TextBlock).Where(IsShown).ToArray();
            var viewport = new Rect(0, 0, width, height);
            viewport.Inflate(1, 1);
            foreach (var element in elements)
            {
                Rect bounds = element.TransformToAncestor(root).TransformBounds(new Rect(element.RenderSize));
                if (!viewport.Contains(bounds))
                    throw new Exception($"{phase} {width}x{height}: {element.Name}/{element.GetType().Name} extends outside the window: {bounds}");
            }
            var boardBounds = new[] { "OwnBoard", "EnemyBoard" }.Select(name =>
            {
                var board = (BoardControl)window.FindName(name);
                return board.TransformToAncestor(root).TransformBounds(new Rect(board.RenderSize));
            }).ToArray();
            foreach (var board in boardBounds)
            {
                if (board.Width < 190 || Math.Abs(board.Width - board.Height) > 1)
                    throw new Exception($"{phase} {width}x{height}: invalid board size {board}");
                foreach (var button in elements.OfType<Button>())
                {
                    var buttonBounds = button.TransformToAncestor(root).TransformBounds(new Rect(button.RenderSize));
                    var intersection = Rect.Intersect(board, buttonBounds);
                    if (!intersection.IsEmpty && intersection.Width > 1 && intersection.Height > 1)
                        throw new Exception($"{phase} {width}x{height}: {button.Name} overlaps a board.");
                }
            }
            if (Descendants((FrameworkElement)window.FindName("MainContent")).OfType<ScrollViewer>().Any())
                throw new Exception("The game surface contains a scrolling region.");
            Report.Add($"PASS Layout {phase} {width}x{height}: both complete boards and all controls/text inside the viewport; no scroll area.");
        }
    }

    private static bool IsShown(FrameworkElement element)
    {
        for (DependencyObject? current = element; current is not null; current = VisualTreeHelper.GetParent(current))
            if (current is UIElement ui && ui.Visibility != Visibility.Visible) return false;
        return true;
    }

    private static void Render(FrameworkElement root, Brush background, double width, double height, string name)
    {
        root.Width = width;
        root.Height = height;
        root.Measure(new Size(width, height));
        root.Arrange(new Rect(0, 0, width, height));
        root.UpdateLayout();
        root.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(background, null, new Rect(0, 0, width, height));
            context.DrawRectangle(new VisualBrush(root) { ViewboxUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(0, 0, width, height), Stretch = Stretch.Fill }, null, new Rect(0, 0, width, height));
        }
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(width), (int)Math.Ceiling(height), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(Path.Combine(Output, name));
        encoder.Save(stream);
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        yield return root;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in Descendants(VisualTreeHelper.GetChild(root, i))) yield return child;
    }

    private static void RecordTextColors(FrameworkElement root, string label)
    {
        foreach (var text in Descendants(root).OfType<TextBlock>().Where(t => !string.IsNullOrWhiteSpace(t.Text)))
            Report.Add($"{label}: {text.Text} / foreground {text.Foreground}");
    }
}
