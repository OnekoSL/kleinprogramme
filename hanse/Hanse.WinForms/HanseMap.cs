using System.Drawing.Drawing2D;
using Hanse.Engine;
namespace Hanse.WinForms;

/// <summary>Lokale Seekarte mit separat gezeichneten, bedienbaren Häfen und Handelswegen.</summary>
public class HanseMap : Control
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public GameEngine? Engine { get; set; }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Auswahl { get; set; } = "hamburg";
    public event Action<string>? StadtGewaehlt;
    private readonly ToolTip _tip = new();
    private readonly Image _seekarte;
    private readonly Dictionary<string, RectangleF> _namen = new();
    private string? _hover;
    // Normierte Positionen in der lokalen Bildvorlage, unabhängig von der Fenstergröße.
    private static readonly Dictionary<string, PointF> Orte = new()
    {
        ["bruegge"] = new(.102f, .900f), ["hamburg"] = new(.365f, .774f),
        ["luebeck"] = new(.390f, .752f), ["bergen"] = new(.284f, .280f),
        ["stockholm"] = new(.618f, .405f), ["danzig"] = new(.628f, .744f),
        ["riga"] = new(.772f, .550f), ["nowgorod"] = new(.972f, .400f)
    };
    private static readonly PointF[] Sund = [new(.440f,.721f), new(.447f,.665f), new(.446f,.594f), new(.407f,.470f), new(.310f,.500f)];
    private static readonly Dictionary<string, PointF[]> Wege = new()
    {
        ["bergen"] = [.. Sund, new(.248f,.365f)],
        ["hamburg"] = [.. Sund, new(.302f,.610f), new(.319f,.715f), new(.346f,.755f)],
        ["bruegge"] = [.. Sund, new(.236f,.713f), new(.166f,.813f), new(.095f,.869f)],
        ["stockholm"] = [new(.478f,.692f), new(.554f,.585f), new(.615f,.463f)],
        ["danzig"] = [new(.478f,.711f), new(.571f,.693f), new(.626f,.714f)],
        ["riga"] = [new(.487f,.691f), new(.631f,.625f), new(.719f,.509f), new(.752f,.521f)],
        ["nowgorod"] = [new(.487f,.691f), new(.644f,.504f), new(.771f,.373f), new(.887f,.344f)]
    };
    public HanseMap()
    {
        using var stream = typeof(HanseMap).Assembly.GetManifestResourceStream("Hanse.WinForms.Assets.hanse-seekarte.png")
            ?? throw new InvalidOperationException("Die lokale Seekarte fehlt.");
        using var original = Image.FromStream(stream);
        _seekarte = new Bitmap(original);
        DoubleBuffered = true; ResizeRedraw = true; BackColor = Color.FromArgb(244, 233, 204);
        AccessibleName = "Hansekarte – Häfen auswählen";
    }
    private RectangleF Kartenflaeche
    {
        get
        {
            float faktor = Math.Min((float)Math.Max(1, Width) / _seekarte.Width, (float)Math.Max(1, Height - 22) / _seekarte.Height);
            float w = _seekarte.Width * faktor, h = _seekarte.Height * faktor;
            return new((Width - w) / 2, 0, w, h);
        }
    }
    private PointF Punkt(PointF p)
    {
        var r = Kartenflaeche; return new(r.X + p.X * r.Width, r.Y + p.Y * r.Height);
    }
    internal PointF HafenPosition(string id) => Punkt(Orte[id]);
    internal string? HafenTreffer(Point p)
    {
        // Eng benachbarte Häfen (Hamburg/Lübeck): zunächst den nächsten Punkt wählen.
        var nah = Orte.Keys.Select(id => (id, p: HafenPosition(id))).OrderBy(x => Math.Pow(p.X-x.p.X, 2) + Math.Pow(p.Y-x.p.Y, 2)).First();
        if (Math.Pow(p.X-nah.p.X, 2) + Math.Pow(p.Y-nah.p.Y, 2) <= 14 * 14) return nah.id;
        return _namen.FirstOrDefault(x => x.Value.Contains(p)).Key;
    }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e); var id = HafenTreffer(e.Location); if (id != null) StadtGewaehlt?.Invoke(id);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e); var id = HafenTreffer(e.Location); Cursor = id == null ? Cursors.Default : Cursors.Hand;
        if (id == _hover) return;
        _hover = id;
        _tip.SetToolTip(this, id == null || Engine == null ? "Wähle einen Hafen für deine nächste Handelsfahrt" :
            $"{Engine.NameStadt(id)} · Kontor Stufe {Engine.Stufe(id)} · {Engine.KontorVorteil(id)} · zur Auswahl anklicken");
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(_seekarte, Kartenflaeche);
        using var ink = new SolidBrush(Color.FromArgb(75, 54, 34));
        using var muted = new SolidBrush(Color.FromArgb(72, 101, 101));
        using var paper = new SolidBrush(Color.FromArgb(232, 249, 240, 215));
        using var titleFont = new Font("Georgia", 10, FontStyle.Bold);
        using var seaFont = new Font("Georgia", 9, FontStyle.Italic);
        using var smallFont = new Font("Segoe UI", 8);
        using var nameFont = new Font("Segoe UI", 9, FontStyle.Bold);
        g.DrawString("Die Hanse", titleFont, ink, 10, 8);
        g.DrawString("Nordsee", seaFont, muted, Punkt(new(.075f,.460f)));
        g.DrawString("Ostsee", seaFont, muted, Punkt(new(.630f,.575f)));
        _namen.Clear();
        if (Engine is { } en)
        {
            PointF[] Route(string id) => new[] { Orte["luebeck"] }.Concat(Wege[id]).Append(Orte[id]).Select(Punkt).ToArray();
            foreach (var id in en.Stand.Spieler.Kontore.Where(x => Wege.ContainsKey(x)))
            {
                using var linie = new Pen(Color.FromArgb(145, 117, 96, 67), 1.2f) { DashStyle = DashStyle.Dot, LineJoin = LineJoin.Round };
                g.DrawLines(linie, Route(id));
            }
            foreach (var gruppe in en.Stand.Schiffe.Where(x => x.Auftrag != null).GroupBy(x => x.Auftrag!.Ziel))
            {
                if (!Wege.ContainsKey(gruppe.Key)) continue;
                var punkte = Route(gruppe.Key);
                using var route = new Pen(Color.FromArgb(35, 112, 114), 2) { LineJoin = LineJoin.Round };
                g.DrawLines(route, punkte);
                // Kleine Plakette am Zielabschnitt, keine breiten Balken über der Geografie.
                var a = punkte[^2]; var b = punkte[^1]; var mitte = new PointF((a.X+b.X)/2, (a.Y+b.Y)/2);
                var zahl = gruppe.Count().ToString(); var size = g.MeasureString(zahl, smallFont);
                var rect = new RectangleF(mitte.X-size.Width/2-2, mitte.Y-size.Height/2, size.Width+4, size.Height);
                g.FillEllipse(paper, rect); g.DrawString(zahl, smallFont, ink, rect.X+2, rect.Y);
            }
            foreach (var (id, _) in Orte)
            {
                var p = HafenPosition(id); int stufe = en.Stufe(id); float r = 4 + stufe;
                if (id == Auswahl)
                {
                    using var ring = new Pen(Color.FromArgb(164, 93, 36), 2);
                    g.DrawEllipse(ring, p.X-r-4, p.Y-r-4, 2*r+8, 2*r+8);
                }
                using var fill = new SolidBrush(stufe > 0 ? Color.FromArgb(34, 104, 106) : Color.FromArgb(152, 93, 67));
                g.FillEllipse(fill, p.X-r, p.Y-r, 2*r, 2*r); g.DrawEllipse(Pens.Ivory, p.X-r, p.Y-r, 2*r, 2*r);
                if (stufe > 0)
                {
                    string zahl = stufe.ToString(); var z = g.MeasureString(zahl, smallFont);
                    g.DrawString(zahl, smallFont, Brushes.Ivory, p.X-z.Width/2, p.Y-z.Height/2);
                }
                string name = en.NameStadt(id); var size = g.MeasureString(name, nameFont);
                // Hamburg links unterhalb, Lübeck rechts oberhalb: beide Namen bleiben lesbar.
                var label = id switch
                {
                    "hamburg" => new PointF(p.X-size.Width-6, p.Y+8),
                    "luebeck" => new PointF(p.X+9, p.Y-size.Height-5),
                    "nowgorod" => new PointF(p.X-size.Width-9, p.Y-size.Height-6),
                    "bergen" or "stockholm" => new PointF(p.X+9, p.Y-size.Height/2),
                    _ => new PointF(p.X-size.Width/2, p.Y+9)
                };
                var rect = new RectangleF(Math.Clamp(label.X, 2, Math.Max(2, Width-size.Width-4)), Math.Clamp(label.Y, 2, Math.Max(2, Height-size.Height-23)), size.Width+2, size.Height);
                _namen[id] = rect; g.FillRectangle(paper, rect); g.DrawString(name, nameFont, ink, rect.Location);
            }
        }
        g.DrawString("● Kontor 1–3    ━ auf See    ··· Handelsweg", smallFont, ink, 10, Height-20);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { _tip.Dispose(); _seekarte.Dispose(); }
        base.Dispose(disposing);
    }
}
