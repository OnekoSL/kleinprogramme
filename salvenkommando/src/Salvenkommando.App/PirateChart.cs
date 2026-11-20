using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Salvenkommando.Core;

namespace Salvenkommando.App;

/// <summary>Axial hexes are drawn and hit-tested using the same transform.</summary>
public sealed class PirateChart : FrameworkElement
{
    private static readonly Hex[] Water = PirateGame.Cells.ToArray();
    private static readonly Brush Sea = BrushOf("#205459"), Surround = BrushOf("#142F36"), SeaEdge = BrushOf("#A2BFAB");
    private static readonly Brush Paper = BrushOf("#F7DEAB"), Blue = BrushOf("#8BD9FF"), Red = BrushOf("#FFA487");
    private static readonly Brush Ink = BrushOf("#142D34"), Outline = BrushOf("#608687"), White = BrushOf("#F7EED8");
    private static readonly Brush Entry = BrushOf("#4F887C"), Line = BrushOf("#85A6A0"), Selected = BrushOf("#FBCF77");
    private static readonly Brush Arcs = BrushOf("#4F858C"), ArcLine = BrushOf("#9BC3C2"), Shadow = BrushOf("#1B414D"), Track = BrushOf("#F6DDA4");
    private static readonly string[] Headings = { "O", "SO", "SW", "W", "NW", "NO" };
    private IReadOnlyList<PirateShip> ships = Array.Empty<PirateShip>(), previous = Array.Empty<PirateShip>();
    private HashSet<Hex> entries = new();
    private IReadOnlyDictionary<int, PirateOrder>? courses;
    private IReadOnlyList<PirateShot> shots = Array.Empty<PirateShot>();
    private int? selected;
    private bool arcs;
    private Hex? cursor;
    private double radius, x0, y0;
    private static readonly double RootThree = Math.Sqrt(3);
    public event Action<Hex>? CellSelected;

    public static string HeadingText(int heading) => Headings[heading];

    public void SetScene(IReadOnlyList<PirateShip> fleet, int? active = null, bool showArcs = false,
        IEnumerable<Hex>? entryCells = null, IReadOnlyList<PirateShip>? prior = null,
        IReadOnlyDictionary<int, PirateOrder>? planned = null, IReadOnlyList<PirateShot>? fired = null)
    {
        ships = fleet;
        bool newSelection = selected != active;
        selected = active;
        arcs = showArcs;
        courses = planned;
        shots = fired ?? Array.Empty<PirateShot>();
        entries = entryCells?.ToHashSet() ?? new HashSet<Hex>();
        previous = prior ?? Array.Empty<PirateShip>();
        if (active.HasValue && ships.FirstOrDefault(s => s.Id == active)?.Position is Hex position)
            cursor = position;
        else if (entries.Count > 0 && (newSelection || cursor is not Hex cell || !entries.Contains(cell)))
            cursor = entries.OrderBy(h => h.R).ThenBy(h => h.Q).First();
        InvalidateVisual();
    }

    private static Brush BrushOf(string color)
    {
        var result = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
        result.Freeze();
        return result;
    }

    private Point Center(Hex cell) => new(x0 + RootThree * radius * (cell.Q + cell.R * 0.5), y0 + radius * 1.5 * cell.R);
    private static StreamGeometry Shape(IEnumerable<Point> vertices)
    {
        var pts = vertices.ToArray();
        var result = new StreamGeometry();
        using (var ctx = result.Open())
        {
            ctx.BeginFigure(pts[0], true, true);
            ctx.PolyLineTo(pts[1..], true, true);
        }
        result.Freeze();
        return result;
    }

    private static StreamGeometry Hexagon(Point p, double r) => Shape(Enumerable.Range(0, 6).Select(i =>
    {
        double theta = (i * 60 - 90) * Math.PI / 180;
        return new Point(p.X + r * Math.Cos(theta), p.Y + r * Math.Sin(theta));
    }));

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 10 || h < 10) return;
        dc.DrawRoundedRectangle(Surround, new Pen(Outline, 1), new Rect(0, 0, w, h), 5, 5);
        double logicalWidth = RootThree * (2 * PirateGame.Radius + 1);
        double logicalHeight = 3 * PirateGame.Radius + 2;
        radius = Math.Max(.1, Math.Min((w - 44) / logicalWidth, (h - 42) / logicalHeight));
        x0 = w / 2 - RootThree * radius * (PirateGame.Center.Q + PirateGame.Center.R * .5);
        y0 = h / 2 - 1.5 * radius * PirateGame.Center.R;

        var target = ships.FirstOrDefault(s => s.Id == selected);
        var firingArc = new HashSet<Hex>();
        if (arcs && target?.Position is Hex origin)
            foreach (int offset in new[] { 1, 2, 4, 5 })
            {
                var cell = origin;
                for (int distance = 0; distance < PirateGame.CannonRange; distance++)
                {
                    cell = cell.Neighbor((target.Heading + offset) % 6);
                    if (!PirateGame.Contains(cell)) break;
                    firingArc.Add(cell);
                    if (ships.Any(s => s.Position == cell && !s.IsSunk)) break;
                }
            }

        DrawCompass(dc, new Point(w - 37, 34));
        var hexBorder = new Pen(Outline, .7);
        var arcBorder = new Pen(ArcLine, 1);
        var outerBorder = new Pen(SeaEdge, 1.7);
        foreach (var cell in Water)
        {
            var p = Center(cell);
            var fill = entries.Contains(cell) ? Entry : firingArc.Contains(cell) ? Arcs : Sea;
            dc.DrawGeometry(fill, firingArc.Contains(cell) ? arcBorder : hexBorder, Hexagon(p, radius - .3));
            if (entries.Contains(cell)) dc.DrawEllipse(Paper, null, p, 2, 2);
            if (!PirateGame.IsEdge(cell)) continue;
            for (int direction = 0; direction < 6; direction++)
            {
                if (PirateGame.Contains(cell.Neighbor(direction))) continue;
                double angle = direction * Math.PI / 3;
                var a = new Vector(Math.Cos(angle - Math.PI / 6), Math.Sin(angle - Math.PI / 6));
                var b = new Vector(Math.Cos(angle + Math.PI / 6), Math.Sin(angle + Math.PI / 6));
                dc.DrawLine(outerBorder, p + radius * a, p + radius * b);
            }
            if (!PirateGame.Contains(cell.Neighbor(4)))
            {
                var aboveColumn = cell.R == 0 ? new Point(p.X, p.Y - radius - 6)
                    : new Point(p.X - RootThree / 2 * radius - 9, p.Y - .35 * radius);
                Label(dc, ((char)('A' + cell.Q)).ToString(), aboveColumn, 10, White);
            }
            if (!PirateGame.Contains(cell.Neighbor(0)))
                Label(dc, (cell.R + 1).ToString(CultureInfo.CurrentCulture), new Point(p.X + RootThree / 2 * radius + 9, p.Y), 10, White);
        }

        if (courses != null)
            foreach (var ship in ships)
                if (courses.TryGetValue(ship.Id, out var course)) DrawCourse(dc, ship, course);
        foreach (var ship in ships)
        {
            var old = previous.FirstOrDefault(p => p.Id == ship.Id);
            if (old?.Position is Hex a && ship.Position is Hex b && a != b)
                dc.DrawLine(new Pen(Track, 2.5) { DashStyle = DashStyles.Dot }, Center(a), Center(b));
        }
        foreach (var shot in shots)
            dc.DrawLine(new Pen(Selected, 2.3) { DashStyle = DashStyles.Dash }, Center(shot.From), Center(shot.To));
        foreach (var ship in ships.Where(s => !s.IsSunk && s.Position.HasValue))
        {
            var p = Center(ship.Position!.Value);
            if (ship.Id == selected)
                dc.DrawGeometry(null, new Pen(Selected, 2.3), Hexagon(p, radius - 1.4));
            DrawShip(dc, p, ship);
            if (previous.Any(s => s.Id == ship.Id && s.Health > ship.Health))
                dc.DrawGeometry(null, new Pen(Red, 2), Hexagon(p, radius * .88));
        }
        foreach (var hits in shots.GroupBy(shot => shot.To))
        {
            var p = Center(hits.Key);
            dc.DrawEllipse(null, new Pen(Selected, 2.2), p, radius * .81, radius * .81);
            DrawCannonDamage(dc, p, hits.Sum(hit => hit.Damage));
        }
        if (target is not null && courses?.GetValueOrDefault(target.Id)?.Action == PirateAction.Fire)
            foreach (var hit in PirateGame.BroadsideHits(target, ships))
                DrawCannonDamage(dc, Center(hit.Target.Position!.Value), hit.Damage);
        if (IsKeyboardFocused)
            dc.DrawGeometry(null, new Pen(White, 2) { DashStyle = DashStyles.Dash }, Hexagon(Center(cursor ?? PirateGame.Center), radius - 2));
    }

    private void DrawCannonDamage(DrawingContext dc, Point p, int damage)
    {
        var label = $"−{damage}";
        var text = new FormattedText(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI Semibold"), Math.Clamp(radius * .5, 11, 15), Ink, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var box = new Rect(p.X - text.Width / 2 - 3, p.Y + radius * .65, text.Width + 6, text.Height);
        dc.DrawRoundedRectangle(Selected, null, box, 3, 3);
        dc.DrawText(text, new Point(box.X + 3, box.Y));
    }

    private void DrawCourse(DrawingContext dc, PirateShip ship, PirateOrder order)
    {
        if (order.Entry is Hex entry)
        {
            dc.DrawGeometry(null, new Pen(Track, 2) { DashStyle = DashStyles.Dash }, Hexagon(Center(entry), radius * .78));
            return;
        }
        if (ship.Position is not Hex start) return;
        var forecast = PirateCaptain.Project(ship, order.Action);
        var pen = new Pen(Track, 2) { DashStyle = DashStyles.Dash };
        var prior = start;
        for (int i = 1; i <= forecast.Speed; i++)
        {
            var from = Center(prior);
            if (forecast.Positions[i] is not Hex next)
            {
                var beyond = Center(prior.Neighbor(forecast.Heading));
                var edge = from + (beyond - from) * .62;
                dc.DrawLine(pen, from, edge);
                dc.DrawLine(new Pen(Track, 3), edge, edge - (beyond - from) * .10);
                break;
            }
            var to = Center(next);
            dc.DrawLine(pen, from, to);
            dc.DrawEllipse(Track, new Pen(Ink, 1), to, 3, 3);
            prior = next;
        }
    }

    private void DrawShip(DrawingContext dc, Point p, PirateShip ship)
    {
        double r = radius;
        var color = ship.Side == 1 ? Blue : Red;
        dc.PushTransform(new TranslateTransform(p.X, p.Y));
        dc.PushTransform(new RotateTransform(60 * ship.Heading));
        dc.PushTransform(new ScaleTransform(r, r));
        dc.DrawGeometry(color, new Pen(Ink, .08), Shape(new[] { new Point(-.66, -.27), new Point(.18, -.32),
            new Point(.77, 0), new Point(.18, .32), new Point(-.66, .27), new Point(-.74, 0) }));
        dc.DrawLine(new Pen(Ink, .07), new Point(-.51, 0), new Point(.53, 0));
        dc.DrawGeometry(White, new Pen(Ink, .045), Shape(new[] { new Point(.12, -.37), new Point(.41, .02),
            new Point(.12, .35), new Point(.02, .02) }));
        dc.DrawGeometry(color, new Pen(Ink, .045), Shape(new[] { new Point(-.36, -.34), new Point(-.10, .01),
            new Point(-.36, .29), new Point(-.44, .01) }));
        dc.Pop(); dc.Pop(); dc.Pop();
        var id = new Point(p.X - r * .47, p.Y - r * .47);
        double badge = Math.Clamp(r * .32, 4, 9.5);
        dc.DrawEllipse(color, new Pen(Shadow, .9), id, badge, badge);
        Label(dc, ship.Name.Split(' ')[^1], id, badge * 1.53, Ink);
        var bar = new Rect(p.X - .43 * r, p.Y + .55 * r, r * .86, 2.6);
        dc.DrawRectangle(Ink, null, bar);
        dc.DrawRectangle(ship.Health < 50 ? Selected : color, null, new Rect(bar.X, bar.Y, bar.Width * ship.Health / 100, bar.Height));
    }

    private void DrawCompass(DrawingContext dc, Point center)
    {
        dc.DrawEllipse(null, new Pen(Line, .8), center, 11, 11);
        dc.DrawGeometry(Paper, null, Shape(new[] { new Point(center.X, center.Y - 15), new Point(center.X + 3, center.Y), new Point(center.X - 3, center.Y) }));
        dc.DrawLine(new Pen(Line, 1), new Point(center.X, center.Y + 14), center);
        dc.DrawLine(new Pen(Line, .8), new Point(center.X - 14, center.Y), new Point(center.X + 14, center.Y));
        Label(dc, "N", new Point(center.X, center.Y - 23), 10, Paper);
    }

    private void Label(DrawingContext dc, string value, Point center, double size, Brush color)
    {
        var text = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), size, color, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(text, new Point(center.X - text.Width / 2, center.Y - text.Height / 2));
    }

    private Hex? CellAt(Point p)
    {
        if (radius <= 0) return null;
        double r = (p.Y - y0) / (1.5 * radius);
        double q = (p.X - x0) / (RootThree * radius) - r * .5;
        double s = -q - r;
        int qr = (int)Math.Round(q), rr = (int)Math.Round(r), sr = (int)Math.Round(s);
        double dq = Math.Abs(qr - q), dr = Math.Abs(rr - r), ds = Math.Abs(sr - s);
        if (dq > dr && dq > ds) qr = -rr - sr;
        else if (dr > ds) rr = -qr - sr;
        var cell = new Hex(qr, rr);
        return PirateGame.Contains(cell) ? cell : null;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        if (CellAt(e.GetPosition(this)) is Hex cell) { cursor = cell; CellSelected?.Invoke(cell); InvalidateVisual(); }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (CellAt(e.GetPosition(this)) is not Hex cell) { ToolTip = null; return; }
        var ship = ships.FirstOrDefault(s => s.Position == cell && !s.IsSunk);
        ToolTip = ship is null ? cell.Label : $"{ship.Name} · {cell.Label} · {ship.Health} / 100 · Fahrt {ship.Speed} · Kurs {HeadingText(ship.Heading)}";
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var cell = cursor ?? PirateGame.Center;
        int dir = e.Key switch { Key.Right => 0, Key.Down => 1, Key.End => 2, Key.Left => 3, Key.Up => 4, Key.Home => 5, _ => -1 };
        if (dir >= 0)
        {
            var next = cell.Neighbor(dir);
            if (PirateGame.Contains(next)) cursor = next;
        }
        else if (e.Key is Key.Space or Key.Enter) CellSelected?.Invoke(cell);
        else return;
        e.Handled = true;
        InvalidateVisual();
    }
}
