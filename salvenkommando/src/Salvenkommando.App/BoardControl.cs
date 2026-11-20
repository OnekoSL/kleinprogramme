using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Input;
using System.Windows.Media;
using Salvenkommando.Core;

namespace Salvenkommando.App;

public sealed class BoardControl : FrameworkElement
{
    private const double Axis = 26;
    private static readonly double RootThree = Math.Sqrt(3);
    private static readonly Vector[] HexCorners =
    [
        new(0, -1), new(RootThree / 2, -.5), new(RootThree / 2, .5),
        new(0, 1), new(-RootThree / 2, .5), new(-RootThree / 2, -.5)
    ];
    public FleetBoard? Board { get; private set; }
    public bool RevealShips { get; private set; }
    public bool Interactive { get; private set; }
    public bool IsTargetBoard { get; set; }
    public IReadOnlyList<Cell> Selected { get; private set; } = Array.Empty<Cell>();
    public IReadOnlyList<Cell> Recent { get; private set; } = Array.Empty<Cell>();
    public IReadOnlyList<Cell> Preview { get; set; } = Array.Empty<Cell>();
    public bool PreviewValid { get; set; }
    private Cell? hover;
    private Cell keyboardCell = new(0, 0);
    public event Action<Cell>? CellPressed;
    public event Action<Cell?>? HoverChanged;
    public event Action? RotateRequested;

    public BoardControl()
    {
        Focusable = true;
        Cursor = Cursors.Cross;
        AutomationProperties.SetName(this, "Seegebiet");
        AutomationProperties.SetHelpText(this, "Mit Pfeiltasten navigieren. Auf Hexfeldern führen Pos1 nach Nordost und Ende nach Südwest. Leertaste oder Eingabe wählt ein Feld. R dreht ein Schiff.");
    }

    public void Configure(FleetBoard board, bool revealShips, bool interactive,
        IReadOnlyList<Cell>? selected = null, IReadOnlyList<Cell>? recent = null)
    {
        Board = board;
        RevealShips = revealShips;
        Interactive = interactive;
        Selected = selected ?? Array.Empty<Cell>();
        Recent = recent ?? Array.Empty<Cell>();
        if (!board.Contains(keyboardCell)) keyboardCell = new Cell(board.Size / 2, board.Size / 2);
        if (hover is Cell oldHover && !board.Contains(oldHover)) hover = null;
        Cursor = interactive ? Cursors.Cross : Cursors.Arrow;
        InvalidateVisual();
    }

    public string Describe(Cell c)
    {
        if (Board is null) return c.Label;
        string status = "unbeschossen";
        var ship = Board.ShipAt(c);
        if (Board.Shots.Contains(c)) status = ship is null ? "Wasser" : Board.IsSunk(ship) ? "versenkt" : "Treffer";
        else if (Selected.Contains(c)) status = "markiert";
        else if (RevealShips && ship is not null) status = ship.Type.Name;
        return $"{c.Label}, {status}";
    }

    internal void Activate(Cell cell)
    {
        if (Interactive && Board?.Contains(cell) == true) CellPressed?.Invoke(cell);
    }

    private bool Hexagonal => Board?.Shape == BoardShape.Hexagon;
    private double HexRadius => Math.Min((ActualWidth - 34) / (RootThree * Board!.Size),
        (ActualHeight - 32) / (1.5 * (Board.Size - 1) + 2));
    private double Step => Hexagonal ? RootThree * HexRadius : (Math.Min(ActualWidth, ActualHeight) - Axis - 2) / (Board?.Size ?? 12);
    private Point CellCenter(Cell cell)
    {
        if (!Hexagonal) return new Point(Axis + (cell.Column + .5) * Step, Axis + (cell.Row + .5) * Step);
        int middle = Board!.Size / 2;
        double row = cell.Row - middle, column = cell.Column - middle;
        return new Point(ActualWidth / 2 + Step * (column + row / 2), ActualHeight / 2 + 1.5 * HexRadius * row);
    }
    private void DrawCell(DrawingContext dc, Cell cell, Brush? fill, Pen? pen, double inset = 0, double rounding = 0)
    {
        var p = CellCenter(cell);
        if (Hexagonal)
        {
            double radius = Math.Max(.1, HexRadius - inset);
            var hex = new StreamGeometry();
            using (var context = hex.Open())
            {
                context.BeginFigure(p + HexCorners[0] * radius, true, true);
                for (int i = 1; i < HexCorners.Length; i++)
                    context.LineTo(p + HexCorners[i] * radius, true, false);
            }
            hex.Freeze();
            dc.DrawGeometry(fill, pen, hex);
        }
        else
        {
            double half = Math.Max(.1, Step / 2 - inset);
            dc.DrawRoundedRectangle(fill, pen, new Rect(p.X - half, p.Y - half, 2 * half, 2 * half), rounding, rounding);
        }
    }
    private static SolidColorBrush Brush(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

    protected override Size MeasureOverride(Size availableSize)
    {
        double side = Math.Min(availableSize.Width, availableSize.Height);
        if (double.IsInfinity(side)) side = 440;
        return new Size(side, side);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (Board is null || Step <= 0) return;
        int size = Board.Size;
        double step = Step;
        var line = Hexagonal ? new Pen(Brush("#466779"), .9) : new Pen(Brush("#294453"), .65);
        var muted = Brush("#A1B8C3");
        var darkSea = Brush("#102C3B");
        var lightSea = Brush("#112F3F");
        double labelSize = Math.Clamp(step * .65, 8, 11);
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        foreach (var cell in Board.Cells)
        {
            DrawCell(dc, cell, (cell.Row + cell.Column) % 2 == 0 ? darkSea : lightSea, line);
            if (Hexagonal) DrawHexLabels(dc, cell, muted, labelSize);
        }
        if (!Hexagonal)
        {
            for (int i = 0; i < size; i++)
            {
                DrawText(dc, ((char)('A' + i)).ToString(), new Point(Axis + (i + .5) * step, 11), muted, labelSize);
                DrawText(dc, (i + 1).ToString(), new Point(11, Axis + (i + .5) * step), muted, labelSize);
            }
        }
        foreach (var ship in Board.Ships)
        {
            bool sunk = Board.IsSunk(ship);
            if (!RevealShips && !sunk) continue;
            DrawShip(dc, ship, sunk, step);
        }
        foreach (var cell in Preview.Where(Board.Contains))
        {
            DrawCell(dc, cell, Brush(PreviewValid ? "#506DE1CE" : "#50FF8E77"), new Pen(Brush(PreviewValid ? "#6DE1CE" : "#FF8E77"), 1.4), 2, 3);
        }
        foreach (var cell in Board.Shots)
        {
            var center = CellCenter(cell);
            var ship = Board.ShipAt(cell);
            if (ship is null)
                dc.DrawEllipse(Brush(Recent.Contains(cell) ? "#CDDDE5" : "#698B9D"), null, center, step * .09, step * .09);
            else
            {
                var pen = new Pen(Brush("#FFA08A"), 2.5);
                double d = step * .18;
                dc.DrawLine(pen, new Point(center.X - d, center.Y - d), new Point(center.X + d, center.Y + d));
                dc.DrawLine(pen, new Point(center.X - d, center.Y + d), new Point(center.X + d, center.Y - d));
            }
            if (Recent.Contains(cell))
            {
                DrawCell(dc, cell, null, new Pen(Brush(ship is null ? "#507080" : "#C8806C"), 1), 2);
            }
        }
        for (int i = 0; i < Selected.Count; i++)
        {
            DrawCell(dc, Selected[i], Brush("#584626"), new Pen(Brush("#F6BD70"), 1.4), 2, 3);
            DrawText(dc, (i + 1).ToString("00"), CellCenter(Selected[i]), Brush("#FFDAA2"), Math.Clamp(step * .45, 8, 12));
        }
        Cell? pointer = hover ?? (IsKeyboardFocused ? keyboardCell : null);
        if (Interactive && pointer.HasValue && Board.Contains(pointer.Value))
        {
            DrawCell(dc, pointer.Value, null, new Pen(Brush("#D7F5EF"), 1.8), 1);
        }
    }

    private void DrawHexLabels(DrawingContext dc, Cell cell, Brush color, double fontSize)
    {
        var p = CellCenter(cell);
        if (!Board!.Contains(new Cell(cell.Row - 1, cell.Column)))
        {
            var above = cell.Row == 0 ? new Point(p.X, p.Y - HexRadius - 6)
                : new Point(p.X - Step / 2 - 6, p.Y - HexRadius * .35);
            DrawText(dc, ((char)('A' + cell.Column)).ToString(), above, color, fontSize);
        }
        if (!Board.Contains(new Cell(cell.Row, cell.Column + 1)))
            DrawText(dc, (cell.Row + 1).ToString(), new Point(p.X + Step / 2 + 8, p.Y), color, fontSize);
    }

    private void DrawShip(DrawingContext dc, Ship ship, bool sunk, double step)
    {
        var origin = CellCenter(ship.Cells[0]);
        var span = CellCenter(ship.Cells[^1]) - origin;
        double half = step * .34;
        dc.PushTransform(new TranslateTransform(origin.X, origin.Y));
        dc.PushTransform(new RotateTransform(Math.Atan2(span.Y, span.X) * 180 / Math.PI));
        dc.DrawRoundedRectangle(Brush(sunk ? "#653C3C" : "#376475"), new Pen(Brush(sunk ? "#C07669" : "#7FB5BC"), 1.2),
            new Rect(-half, -half, span.Length + 2 * half, 2 * half), step * .25, step * .25);
        var deck = Brush(sunk ? "#895249" : "#558B99");
        for (int index = 0; index < ship.Cells.Count; index++)
            dc.DrawRoundedRectangle(deck, null, new Rect(index * step - half / 2, -half / 2, half, half), 2, 2);
        dc.Pop();
        dc.Pop();
    }

    private void DrawText(DrawingContext dc, string text, Point center, Brush brush, double fontSize)
    {
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface("Consolas"), fontSize, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(formatted, new Point(center.X - formatted.Width / 2, center.Y - formatted.Height / 2));
    }

    private Cell? HitCell(Point p)
    {
        if (Board is null || Step <= 0) return null;
        if (Hexagonal)
        {
            // Invert the axial projection and round all three cube coordinates together.
            double dr = (p.Y - ActualHeight / 2) / (1.5 * HexRadius);
            double dq = (p.X - ActualWidth / 2) / Step - dr / 2;
            double ds = -dq - dr;
            int r = (int)Math.Round(dr), q = (int)Math.Round(dq), s = (int)Math.Round(ds);
            double er = Math.Abs(dr - r), eq = Math.Abs(dq - q), es = Math.Abs(ds - s);
            if (eq > er && eq > es) q = -r - s;
            else if (er > es) r = -q - s;
            var hex = new Cell(Board.Size / 2 + r, Board.Size / 2 + q);
            return Board.Contains(hex) ? hex : null;
        }
        if (p.X < Axis || p.Y < Axis) return null;
        var cell = new Cell((int)((p.Y - Axis) / Step), (int)((p.X - Axis) / Step));
        return Board.Contains(cell) ? cell : null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var cell = HitCell(e.GetPosition(this));
        if (cell == hover) return;
        hover = cell;
        ToolTip = cell.HasValue ? Describe(cell.Value) : null;
        HoverChanged?.Invoke(cell);
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        hover = null; HoverChanged?.Invoke(null); InvalidateVisual();
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Interactive) return;
        Focus();
        if (e.ChangedButton == MouseButton.Right) { RotateRequested?.Invoke(); return; }
        var cell = HitCell(e.GetPosition(this));
        if (cell.HasValue) { keyboardCell = cell.Value; Activate(cell.Value); }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Interactive || Board is null) return;
        int r = keyboardCell.Row, c = keyboardCell.Column;
        switch (e.Key)
        {
            case Key.Left: c--; break;
            case Key.Right: c++; break;
            case Key.Up: r--; break;
            case Key.Down: r++; break;
            case Key.Home when Hexagonal: r--; c++; break;
            case Key.End when Hexagonal: r++; c--; break;
            case Key.Space:
            case Key.Enter: Activate(keyboardCell); e.Handled = true; return;
            default: return;
        }
        var next = new Cell(r, c);
        if (Board.Contains(next)) keyboardCell = next;
        hover = keyboardCell;
        HoverChanged?.Invoke(keyboardCell);
        InvalidateVisual();
        e.Handled = true;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new BoardPeer(this);

    private sealed class BoardPeer(BoardControl owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => "Seegebiet";
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override List<AutomationPeer> GetChildrenCore() => owner.Board is null ? new() :
            owner.Board.Cells.Select(cell => (AutomationPeer)new CellPeer(owner, cell)).ToList();
    }

    private sealed class CellPeer(BoardControl owner, Cell cell) : AutomationPeer, IInvokeProvider
    {
        public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Invoke ? this : null;
        public void Invoke() => owner.Dispatcher.Invoke(() => owner.Activate(cell));
        protected override string GetNameCore() => owner.Describe(cell);
        protected override string GetAutomationIdCore() => $"{(owner.IsTargetBoard ? "Ziel" : "Flotte")}-{cell.Label}";
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
        protected override string GetClassNameCore() => "Seefeld";
        protected override List<AutomationPeer> GetChildrenCore() => new();
        protected override bool IsEnabledCore() => owner.Interactive;
        protected override Rect GetBoundingRectangleCore() => Rect.Empty;
        protected override Point GetClickablePointCore() => new(double.NaN, double.NaN);
        protected override string GetHelpTextCore() => "Feld auswählen";
        protected override string GetItemStatusCore() => "";
        protected override string GetItemTypeCore() => "";
        protected override string GetLocalizedControlTypeCore() => "Seefeld";
        protected override string GetAcceleratorKeyCore() => "";
        protected override string GetAccessKeyCore() => "";
        protected override AutomationPeer? GetLabeledByCore() => null;
        protected override AutomationOrientation GetOrientationCore() => AutomationOrientation.None;
        protected override bool HasKeyboardFocusCore() => owner.IsKeyboardFocused && owner.keyboardCell == cell;
        protected override bool IsContentElementCore() => true;
        protected override bool IsControlElementCore() => true;
        protected override bool IsKeyboardFocusableCore() => owner.Interactive;
        protected override bool IsOffscreenCore() => !owner.IsVisible;
        protected override bool IsPasswordCore() => false;
        protected override bool IsRequiredForFormCore() => false;
        protected override void SetFocusCore() { owner.keyboardCell = cell; owner.Focus(); owner.InvalidateVisual(); }
    }
}
