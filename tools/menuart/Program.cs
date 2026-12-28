// Draws the pictures of the menu: dotnet run -- <Resources\menu> [preview folder]
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

string to = args[0]; Directory.CreateDirectory(to);
Color ink = C("020403"), panel = C("07100A"), edge = C("1D5A33"), text = C("E6FFED"), quiet = C("4E8F63");
Color green = C("2BE36B"), pale = C("C9FFDA"), deep = C("178A42");
var made = new Dictionary<string, Bitmap>();

// Buttons look like clips on a timeline: 480 x 111 is twice the size of a menu button.
Button("record", "RECORD", green, "dot", true);
Button("stoprecording", "STOP RECORDING", pale, "square", true);
Button("play", "PLAY", green, "play");
Button("pause", "PAUSE", green, "pause");
Button("stop", "STOP", green, "square");
Button("takes", "TAKES", deep, "person", false, true);
Button("bind", "RECORD BUTTON", deep, "stick", false, true);
Button("settings", "SETTINGS", deep, "sliders", false, true);
Button("saving", "SAVE / LOAD", deep, "disk", false, true);
Button("gore", "GORE", deep, "drop", false, true);
Button("updates", "UPDATES", deep, "refresh", false, true);
Button("check", "CHECK NOW", deep, "refresh");
Button("install", "INSTALL UPDATE", green, "disk");
Button("voice", "VOICE", deep, "mic", false, true);
Button("music", "MUSIC", deep, "note", false, true);
Button("removelast", "REMOVE LAST TAKE", deep, "undo");
Button("clear", "CLEAR SCENE", deep, "cross");
Button("save", "SAVE", green, "disk");

Header("timeline", "TIMELINE", green);
Header("takes", "TAKES", green);
Header("actor", "ACTOR", green);
Header("bind", "RECORD BUTTON", green);
Header("settings", "SETTINGS", green);
Header("saving", "SAVE / LOAD", green);
Header("gore", "GORE", green);
Header("updates", "UPDATES", green);
Header("voice", "VOICE", green);
Header("music", "MUSIC", green);
Background();

foreach (var (name, picture) in made) picture.Save(Path.Combine(to, name + ".png"), ImageFormat.Png);
Console.WriteLine($"{made.Count} pictures, {made.Keys.Sum(k => new FileInfo(Path.Combine(to, k + ".png")).Length) / 1024} KB");
if (args.Length > 1) Preview(args[1]);

static Color C(string hex) => Color.FromArgb(255, Convert.ToInt32(hex[..2], 16), Convert.ToInt32(hex[2..4], 16), Convert.ToInt32(hex[4..], 16));
static Color Mix(Color a, Color b, float f) => Color.FromArgb(255, (int)(a.R + (b.R - a.R) * f), (int)(a.G + (b.G - a.G) * f), (int)(a.B + (b.B - a.B) * f));
static Graphics On(Bitmap b) { var g = Graphics.FromImage(b); g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.InterpolationMode = InterpolationMode.HighQualityBicubic; return g; }
static Font F(float px) => new("Bahnschrift SemiBold", px, FontStyle.Regular, GraphicsUnit.Pixel);
static GraphicsPath Round(RectangleF r, float d) { var p = new GraphicsPath(); p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }

// Transparent pixels keep the color next to them, otherwise the edges get a dark or white rim when the picture is shown smaller.
Bitmap New(int w, int h, Color around) { var b = new Bitmap(w, h, PixelFormat.Format32bppArgb); using var g = Graphics.FromImage(b); g.Clear(Color.FromArgb(1, around)); return b; }

void Button(string name, string label, Color color, string icon, bool solid = false, bool opens = false)
{
    Color body = solid ? color : panel;
    var b = New(480, 111, body); using var g = On(b);
    var r = new RectangleF(3, 3, 474, 105); using var shape = Round(r, 26);
    using (var fill = new LinearGradientBrush(r, Mix(body, Color.White, solid ? 0.08f : 0.045f), Mix(body, ink, solid ? 0.16f : 0.2f), 90f)) g.FillPath(fill, shape);
    g.SetClip(shape);
    using (var tab = new SolidBrush(solid ? Mix(color, ink, 0.22f) : color)) g.FillRectangle(tab, 0, 0, 94, 111);
    // Frame marks along the bottom, like on a clip.
    using (var tick = new Pen(solid ? Mix(color, ink, 0.45f) : edge, 3)) for (int i = 0; i < 24; i++) g.DrawLine(tick, 112 + i * 16, 108, 112 + i * 16, i % 4 == 0 ? 93 : 100);
    g.ResetClip();
    using (var line = new Pen(solid ? Mix(color, Color.White, 0.35f) : edge, 3)) g.DrawPath(line, shape);
    Icon(g, icon, 48.5f, 55.5f, ink);

    float size = 40, room = opens ? 300 : 350; using var measure = StringFormat.GenericTypographic;
    while (g.MeasureString(label, F(size), 2000, measure).Width > room) size -= 1;
    using var font = F(size); var box = g.MeasureString(label, font, 2000, measure);
    using (var brush = new SolidBrush(solid ? ink : text)) g.DrawString(label, font, brush, 114, 51 - box.Height / 2, measure);
    if (opens) using (var arrow = new Pen(quiet, 6) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) g.DrawLines(arrow, new[] { new PointF(438, 36), new PointF(451, 50), new PointF(438, 64) });
    made["button_" + name] = b;
}

void Icon(Graphics g, string icon, float x, float y, Color c)
{
    var s = g.Save(); g.TranslateTransform(x, y);
    using var f = new SolidBrush(c); using var p = new Pen(c, 7) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    switch (icon)
    {
        case "dot": g.FillEllipse(f, -19, -19, 38, 38); break;
        case "square": g.FillPath(f, Round(new RectangleF(-17, -17, 34, 34), 8)); break;
        case "play": g.FillPolygon(f, new[] { new PointF(-14, -21), new PointF(21, 0), new PointF(-14, 21) }); break;
        case "pause": g.FillRectangle(f, -17, -20, 12, 40); g.FillRectangle(f, 5, -20, 12, 40); break;
        case "person": g.FillEllipse(f, -10, -25, 20, 20); g.FillPie(f, -22, -1, 44, 48, 180, 180); break;
        case "stick": g.DrawEllipse(p, -21, -21, 42, 42); g.FillEllipse(f, -10, -10, 20, 20); break;
        case "sliders": foreach (var (yy, kx) in new[] { (-16, 8), (0, -9), (16, 4) }) { g.DrawLine(p, -20, yy, 20, yy); g.FillEllipse(f, kx - 8, yy - 8, 16, 16); } break;
        case "disk":
            g.DrawLine(p, 0, -20, 0, 6); g.DrawLines(p, new[] { new PointF(-11, -5), new PointF(0, 7), new PointF(11, -5) });
            g.DrawLines(p, new[] { new PointF(-21, 8), new PointF(-21, 20), new PointF(21, 20), new PointF(21, 8) }); break;
        case "drop": using (var d = new GraphicsPath()) { d.AddBezier(0, -26, 4, -14, 18, -4, 18, 8); d.AddArc(-18, -10, 36, 36, 0, 180); d.AddBezier(-18, 8, -18, -4, -4, -14, 0, -26); d.CloseFigure(); g.FillPath(f, d); } break;
        case "mic": g.FillPath(f, Round(new RectangleF(-9, -25, 18, 32), 18)); g.DrawArc(p, -18, -20, 36, 34, 15, 150); g.DrawLine(p, 0, 14, 0, 23); break;
        case "note": g.FillEllipse(f, -20, 8, 17, 14); g.FillEllipse(f, 5, 3, 17, 14); g.DrawLines(p, new[] { new PointF(-6.5f, 14), new PointF(-6.5f, -16), new PointF(18.5f, -21), new PointF(18.5f, 9) }); break;
        case "refresh": g.DrawArc(p, -18, -18, 36, 36, 20, 280); g.FillPolygon(f, new[] { new PointF(4, -25), new PointF(24, -20), new PointF(9, -4) }); break;
        case "undo": g.DrawArc(p, -17, -14, 34, 34, 200, 250); g.DrawLines(p, new[] { new PointF(-21, -18), new PointF(-17, -4), new PointF(-3, -8) }); break;
        case "cross": g.DrawLine(p, -14, -14, 14, 14); g.DrawLine(p, 14, -14, -14, 14); break;
    }
    g.Restore(s);
}

// 1196 x 200, twice the header of the menu. The red line is the playhead.
void Header(string name, string label, Color color)
{
    var b = New(1196, 200, ink); using var g = On(b); using var typo = StringFormat.GenericTypographic;
    using var font = F(name == "timeline" ? 100 : 82); var box = g.MeasureString(label, font, 4000, typo);
    float left = 598 - box.Width / 2, at = left + box.Width * 0.5f;
    using (var brush = new SolidBrush(text)) g.DrawString(label, font, brush, left, 58 - box.Height / 2, typo);
    using (var minor = new Pen(edge, 4)) using (var major = new Pen(quiet, 4))
        for (int i = -34; i <= 34; i++) { float x = 598 + i * 16; g.DrawLine(i % 5 == 0 ? major : minor, x, 160, x, i % 5 == 0 ? 138 : 149); }
    using (var bar = new SolidBrush(color)) { g.FillPath(bar, Round(new RectangleF(598 - 34 * 16, 124, 34 * 16 * 0.62f + 34 * 16, 8), 8)); }
    float head = 598 + 34 * 16 * 0.62f;
    using (var f = new SolidBrush(text)) { g.FillPolygon(f, new[] { new PointF(head - 13, 110), new PointF(head + 13, 110), new PointF(head + 13, 124), new PointF(head, 138), new PointF(head - 13, 124) }); g.FillRectangle(f, head - 2.5f, 128, 5, 40); }
    made["header_" + name] = b;
}

// Faint tracks with clips on them, darker where the buttons are.
void Background()
{
    var b = new Bitmap(1024, 1024, PixelFormat.Format32bppArgb); using var g = On(b); var rnd = new Random(11);
    using (var fill = new LinearGradientBrush(new Rectangle(0, 0, 1024, 1024), C("050B07"), C("010201"), 90f)) g.FillRectangle(fill, 0, 0, 1024, 1024);
    Color[] colors = { green, deep, green, quiet, deep, green };
    for (int row = 0; row < 14; row++)
    {
        float y = 14 + row * 72;
        using (var lane = new SolidBrush(row % 2 == 0 ? C("050A07") : C("030604"))) g.FillRectangle(lane, 0, y - 6, 1024, 66);
        float x = rnd.Next(-120, 30);
        while (x < 1024)
        {
            float w = rnd.Next(90, 330); var r = new RectangleF(x, y, w, 54); var c = colors[(row + rnd.Next(2)) % 6];
            using (var clip = Round(r, 16)) { using var f = new SolidBrush(Mix(C("040805"), c, 0.1f)); g.FillPath(f, clip); using var p = new Pen(Mix(C("040805"), c, 0.2f), 2); g.DrawPath(p, clip); }
            using (var wave = new Pen(Mix(C("040805"), c, 0.2f), 3)) for (float i = 14; i < w - 12; i += 8) { float h = 4 + (float)(Math.Abs(Math.Sin(i * 0.05 + row)) * 13 + rnd.NextDouble() * 5); g.DrawLine(wave, x + i, y + 27 - h, x + i, y + 27 + h); }
            x += w + rnd.Next(8, 70);
        }
    }
    using (var path = new GraphicsPath()) { path.AddEllipse(150, 40, 724, 944); using var dark = new PathGradientBrush(path) { CenterColor = Color.FromArgb(215, 1, 3, 2), SurroundColors = new[] { Color.FromArgb(0, 1, 3, 2) } }; g.FillPath(dark, path); }
    made["background"] = b;
}

// The menu the way BoneLib lays it out: a 1024 page, the list 705 x 706 with its middle 59 below the middle.
void Preview(string folder)
{
    Directory.CreateDirectory(folder);
    Page("main", "timeline", new[] { "3 actors, 0:24", "record", "play", "pause", "stop", "takes", "bind", "settings", "saving", "gore", "updates" }, 53);
    Page("recording", "timeline", new[] { "Recording  0:07", "stoprecording", "play", "pause", "stop", "takes", "bind", "settings", "saving", "gore", "updates" }, 53);
    Page("updates", "updates", new[] { "Version 0.7.2", "0.7.3 is out", "check", "install", "Install By Itself: Off", "Check At Start: On" });
    Page("takes", "takes", new[] { "3 actors", "removelast", "clear", "voice", "music", "save" });
    void Page(string name, string header, string[] items, float spacing = 60)
    {
        using var b = new Bitmap(1024, 1024); using var g = On(b); g.Clear(Color.FromArgb(38, 40, 44));
        g.SetClip(new RectangleF(160, 218, 705, 706)); g.DrawImage(made["background"], 0, 59, 1024, 1024);
        float y = 218 + 50 + 3.47f - 27.75f; foreach (var i in items)
        {
            if (made.TryGetValue("button_" + i, out var pic)) g.DrawImage(pic, 474 - 120 + 37, y, 240, 55.5f);
            else { using var f = new Font("Arial", 16, GraphicsUnit.Pixel); using var br = new SolidBrush(text); var m = g.MeasureString(i, f); g.DrawString(i, f, br, 511 - m.Width / 2, y + 28 - m.Height / 2); }
            y += spacing + 6.94f; // the spacing plus the 6.94 the list thinks a button is high
        }
        g.ResetClip(); g.DrawImage(made["header_" + header], 213, 118, 598, 100);
        using var cut = b.Clone(new Rectangle(150, 100, 724, 830), b.PixelFormat); cut.Save(Path.Combine(folder, "menu_" + name + ".png"));
    }
}
