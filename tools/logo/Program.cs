// Draws the logo files: dotnet run -- <folder>
using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Drawing.Text;
string to = args[0]; Directory.CreateDirectory(to);
Color ink = Color.FromArgb(4, 8, 5), edge = Color.FromArgb(14, 72, 36), pale = Color.FromArgb(230, 255, 237), green = Color.FromArgb(43, 227, 107);

Graphics On(Bitmap b) { var g = Graphics.FromImage(b); g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.AntiAlias; return g; }
GraphicsPath Round(float x, float y, float w, float h, float d) { var p = new GraphicsPath(); p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90); p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90); p.CloseFigure(); return p; }
void Save(string name, int w, int h, Action<Graphics> draw) { using var b = new Bitmap(w, h, PixelFormat.Format32bppArgb); using (var g = On(b)) draw(g); b.Save(Path.Combine(to, name + ".png"), ImageFormat.Png); }

// A play button made of three timeline tracks, 740 x 544. The mark is drawn with its middle at x, y.
void Mark(Graphics g, float x, float y, float size, float strength = 1) {
  var s = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(size, size); g.TranslateTransform(-510, -512);
  Color C(int r, int gr, int b) => Color.FromArgb(255, (int)(ink.R + (r - ink.R) * strength), (int)(ink.G + (gr - ink.G) * strength), (int)(ink.B + (b - ink.B) * strength));
  using var fade = new LinearGradientBrush(new Rectangle(100, 0, 800, 1024), ink, pale, 0f) { InterpolationColors = new ColorBlend { Colors = new[] { C(11, 58, 30), C(20, 122, 60), C(43, 227, 107), C(178, 255, 160) }, Positions = new[] { 0f, 0.32f, 0.68f, 1f } } };
  using var p = new Pen(fade, 22) { LineJoin = LineJoin.Round };
  foreach (var track in new[] {
    new[] { new PointF(329, 251), new(445, 251), new(658, 385), new(329, 385) },
    new[] { new PointF(151, 443), new(755, 443), new(862, 512), new(755, 581), new(151, 581) },
    new[] { new PointF(247, 639), new(658, 639), new(445, 773), new(247, 773) } }) { g.FillPolygon(fade, track); g.DrawPolygon(p, track); }
  g.Restore(s); }

void Name(Graphics g, float x, float y, float size) {
  using var typo = StringFormat.GenericTypographic; using var big = new Font("Bahnschrift SemiBold", size, GraphicsUnit.Pixel); using var small = new Font("Bahnschrift SemiBold", size * 0.47f, GraphicsUnit.Pixel); using var w = new SolidBrush(pale); using var q = new SolidBrush(green);
  g.DrawString("TIMELINE", big, w, x, y - size * 0.86f, typo); float width = g.MeasureString("TIMELINE", big, 9999, typo).Width;
  // Spread out to the same width as the word above it.
  const string under = "OVERHAUL"; float letters = under.Sum(c => g.MeasureString(c.ToString(), small, 999, typo).Width), space = (width - letters) / (under.Length - 1), at = x;
  foreach (char c in under) { g.DrawString(c.ToString(), small, q, at, y + size * 0.2f, typo); at += g.MeasureString(c.ToString(), small, 999, typo).Width + space; } }

Save("icon", 1024, 1024, g => { using var tile = Round(16, 16, 992, 992, 380); using var k = new SolidBrush(ink); g.FillPath(k, tile); using var e = new Pen(edge, 12); g.DrawPath(e, tile); Mark(g, 512, 512, 1); });
Save("mark-transparent", 1600, 1200, g => Mark(g, 800, 600, 2));
Save("logo-transparent", 2100, 640, g => { Mark(g, 420, 320, 1); Name(g, 880, 320, 250); });
Save("logo-black", 2100, 640, g => { g.Clear(ink); Mark(g, 420, 320, 1); Name(g, 880, 320, 250); });
Save("banner", 1280, 400, g => { g.Clear(ink); Mark(g, 1130, 200, 1.05f, 0.16f); Mark(g, 250, 200, 0.43f); Name(g, 470, 200, 118); });
foreach (int s in new[] { 256, 64, 32 }) { using var full = new Bitmap(Path.Combine(to, "icon.png")); Save("icon-" + s, s, s, g => g.DrawImage(full, 0, 0, s, s)); }
Console.WriteLine(string.Join(", ", Directory.GetFiles(to, "*.png").Select(Path.GetFileName)));
