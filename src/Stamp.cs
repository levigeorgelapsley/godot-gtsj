using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// The little pictures on the display, cut out in code as road signs are: flat shapes with a dark edge. Each is worked out once, when the game starts, big enough for a 4K screen, and shrunk by the graphics card
public static partial class Stamp
{
    public static readonly Color Ink = new("15190f"), Cream = new("f6efdc"), Whin = new("f7bd1c"), Green = new("0e6b3f"), Leaf = new("4cb563"), Red = new("d5382a"), Blue = new("2a62e8"), Paper = new("ece3c4");
    public static readonly Dictionary<string, Texture2D> All = new();
    // how far outside a shape a place is (less than 0: in it). The picture runs from -1 to 1 both ways, y down
    public delegate float Far(float x, float y);
    static float L(float x, float y) => MathF.Sqrt(x * x + y * y);
    static Far Disc(float cx, float cy, float r) => (x, y) => L(x - cx, y - cy) - r;
    static Far Bar(float ax, float ay, float bx, float by, float r) => (x, y) => { float dx = bx - ax, dy = by - ay, t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1); return L(x - ax - dx * t, y - ay - dy * t) - r; };
    static Far Box(float cx, float cy, float w, float h, float r) => (x, y) => { float qx = Math.Abs(x - cx) - w + r, qy = Math.Abs(y - cy) - h + r; return L(Math.Max(qx, 0), Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0) - r; };
    static Far Poly(float r, params float[] p) => (x, y) => { float d = 1e9f; bool c = false; for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2) { float ex = p[j] - p[i], ey = p[j + 1] - p[i + 1], wx = x - p[i], wy = y - p[i + 1], t = Math.Clamp((wx * ex + wy * ey) / (ex * ex + ey * ey), 0, 1); d = Math.Min(d, L(wx - ex * t, wy - ey * t)); if ((p[i + 1] > y) != (p[j + 1] > y) && x < ex * (y - p[i + 1]) / ey + p[i]) c = !c; } return (c ? -d : d) - r; };
    static Far Or(params Far[] f) => (x, y) => { float d = 1e9f; foreach (var q in f) d = Math.Min(d, q(x, y)); return d; };
    static Far But(Far a, Far b) => (x, y) => Math.Max(a(x, y), -b(x, y));
    static Far Out(Far a, float w) => (x, y) => a(x, y) - w;
    static Far Turn(Far a, float deg, float k = 1, float ox = 0, float oy = 0) { float c = MathF.Cos(deg * MathF.PI / 180), s = MathF.Sin(deg * MathF.PI / 180); return (x, y) => a(((x - ox) * c + (y - oy) * s) / k, (-(x - ox) * s + (y - oy) * c) / k) * k; }
    static Far Star(float R, float r, float round) { var p = new float[20]; for (int i = 0; i < 10; i++) { float a = -MathF.PI / 2 + i * MathF.PI / 5, q = i % 2 == 0 ? R : r; p[i * 2] = MathF.Cos(a) * q; p[i * 2 + 1] = MathF.Sin(a) * q + .06f; } return Poly(round, p); }

    public static void Cut()
    {
        var made = new List<(string k, int n, (Far f, Color c)[] l)>(); void S(string k, int n, params (Far, Color)[] l) => made.Add((k, n, l)); var shade = new Color(0, 0, 0, .45f); static Color A(Color c, float a) => new(c.R, c.G, c.B, a);
        var star = Star(.68f, .31f, .07f); S("star", 160, (Turn(Out(star, .13f), 0, 1, .05f, .09f), shade), (Out(star, .13f), Ink), (star, Whin), (But(star, Turn(Out(star, .02f), 0, 1, -.07f, -.09f)), new Color("d98f0a"))); S("star0", 160, (Out(star, .08f), A(Ink, .62f)), (But(Out(star, .0f), Out(star, -.07f)), A(Cream, .75f)));
        // the yellow sign that warns of whatever he has in his hands
        var sign = Turn(Box(0, 0, .60f, .60f, .1f), 45); S("sign", 320, (Turn(sign, 0, 1, .03f, .05f), shade), (sign, Ink), (Out(sign, -.035f), Whin), (Out(sign, -.075f), Ink), (Out(sign, -.105f), Whin));
        var fist = Or(Bar(-.42f, -.30f, -.42f, .12f, .125f), Bar(-.15f, -.36f, -.15f, .12f, .125f), Bar(.12f, -.34f, .12f, .12f, .125f), Bar(.38f, -.26f, .38f, .12f, .115f), Box(-.01f, .16f, .50f, .22f, .12f), Poly(.03f, -.34f, .3f, .34f, .3f, .28f, .72f, -.28f, .72f)); var thumb = Bar(-.46f, .16f, .10f, .20f, .115f);
        S("fists", 192, (But(But(fist, Out(But(thumb, Box(-.6f, .1f, .16f, .3f, .01f)), .045f)), Or(Bar(-.285f, -.5f, -.285f, .02f, .022f), Bar(-.015f, -.5f, -.015f, .02f, .022f), Bar(.255f, -.5f, .255f, .02f, .022f), Bar(-.4f, .55f, .4f, .55f, .025f))), Ink), (thumb, Ink));
        var gun = Or(Bar(-.12f, -.10f, .90f, -.10f, .035f), Bar(-.12f, -.02f, .90f, -.02f, .035f), Box(.28f, .035f, .22f, .06f, .04f), Box(-.17f, -.03f, .16f, .11f, .03f), Poly(.03f, -.28f, -.09f, -.40f, -.04f, -.90f, .10f, -.90f, .38f, -.80f, .38f, -.42f, .14f, -.24f, .07f), But(Disc(-.16f, .13f, .10f), Disc(-.16f, .13f, .055f)), Bar(.86f, -.17f, .86f, -.13f, .02f)); S("gun", 224, (Turn(gun, -24, .98f, .02f, -.02f), Ink));
        var shell = Box(0, 0, .38f, .84f, .07f); S("shell", 160, (Turn(Out(shell, .08f), 0, 1, .05f, .06f), shade), (Out(shell, .08f), Ink), (shell, Red), (Box(-.19f, -.12f, .07f, .60f, .05f), new Color("ee6a50")), (Box(0, .60f, .38f, .24f, .04f), new Color("e2ac3a")), (Box(0, .81f, .44f, .06f, .03f), new Color("a9761c")), (Box(0, -.70f, .38f, .025f, 0), A(Ink, .5f))); S("shell0", 160, (Out(shell, .08f), A(Ink, .55f)), (But(shell, Out(shell, -.08f)), A(Cream, .6f)));
        // on the map
        var arrow = Poly(.05f, 0, -.80f, .58f, .66f, 0, .36f, -.58f, .66f); S("him", 160, (Out(arrow, .13f), Ink), (arrow, Whin)); var car = Or(Box(0, .12f, .56f, .25f, .1f), Poly(.06f, -.40f, -.06f, -.27f, -.42f, .27f, -.42f, .40f, -.06f), Box(-.38f, .40f, .12f, .16f, .05f), Box(.38f, .40f, .12f, .16f, .05f)); car = But(car, Or(Poly(.02f, -.27f, -.12f, -.20f, -.33f, .20f, -.33f, .27f, -.12f), Disc(-.36f, .12f, .08f), Disc(.36f, .12f, .08f)));
        S("car", 160, (Disc(0, 0, .96f), Ink), (Disc(0, 0, .84f), Cream), (car, Ink)); S("blue", 96, (Disc(0, 0, .95f), Ink), (Disc(0, 0, .76f), Colors.White), (Disc(0, 0, .60f), Blue)); S("red", 96, (Disc(0, 0, .95f), Ink), (Disc(0, 0, .76f), Colors.White), (Disc(0, 0, .60f), Red));
        var pin = Or(Disc(0, -.30f, .44f), Poly(.02f, -.36f, -.06f, .36f, -.06f, 0, .84f)); S("pin", 192, (Out(pin, .10f), Ink), (pin, Red), (Disc(0, -.30f, .18f), Cream)); S("north", 96, (Disc(0, 0, .95f), Ink), (Poly(.03f, 0, -.72f, .52f, .52f, 0, .26f, -.52f, .52f), Cream));
        // the jobs: one going, one on the side, where to go, somebody against him, a car to follow or stop, somebody to help
        var ask = Or(Box(0, -.18f, .11f, .42f, .08f), Disc(0, .52f, .13f)); S("job", 160, (Disc(0, 0, .96f), Ink), (Disc(0, 0, .84f), Whin), (ask, Ink)); S("side", 128, (Disc(0, 0, .96f), Ink), (Disc(0, 0, .82f), new Color("7fc4e6")), (Disc(0, 0, .30f), Ink)); var dia = Turn(Box(0, 0, .56f, .56f, .1f), 45); S("goal", 128, (Out(dia, .13f), Ink), (dia, Whin), (Disc(0, 0, .22f), Ink)); var tri = Poly(.05f, -.62f, -.50f, .62f, -.50f, 0, .62f); S("foe", 128, (Out(tri, .17f), Ink), (tri, Red)); S("target", 128, (Disc(0, 0, .96f), Ink), (Disc(0, 0, .80f), Red), (Disc(0, 0, .54f), Cream), (Disc(0, 0, .28f), Red)); S("mate", 128, (Disc(0, 0, .96f), Ink), (Disc(0, 0, .80f), Leaf), (Disc(0, -.22f, .22f), Cream), (Box(0, .34f, .38f, .22f, .16f), Cream));
        var heart = Or(Disc(-.30f, -.22f, .36f), Disc(.30f, -.22f, .36f), Poly(.04f, -.60f, -.02f, .60f, -.02f, 0, .70f)); S("heart", 96, (Out(heart, .16f), Ink), (heart, Colors.White)); var bolt = Poly(.05f, .22f, -.80f, -.50f, .12f, -.06f, .12f, -.22f, .80f, .50f, -.14f, .08f, -.14f); S("bolt", 96, (Out(bolt, .16f), Ink), (bolt, Whin)); var lung = Or(Bar(-.7f, -.35f, .35f, -.35f, .11f), Bar(-.55f, .02f, .62f, .02f, .11f), Bar(-.7f, .39f, .2f, .39f, .11f)); S("puff", 96, (Out(lung, .16f), Ink), (lung, Whin));
        Places((k, n, l) => S(k, n, l)); foreach (var (k, b, n) in Work(made)) { using var i = Image.CreateFromData(n, n, false, Image.Format.Rgba8, b); i.GenerateMipmaps(); All[k] = ImageTexture.CreateFromImage(i); GC.KeepAlive(b); }
    }
    static List<(string, byte[], int)> Work(List<(string k, int n, (Far f, Color c)[] l)> made)
    {
        var o = new (string, byte[], int)[made.Count]; Parallel.For(0, made.Count, m => { var (k, n, l) = made[m]; var b = new byte[n * n * 4]; float px = 2f / n; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float x = (i + .5f) * px - 1, y = (j + .5f) * px - 1, r = 0, g = 0, u = 0, a = 0; foreach (var (f, c) in l) { float s = Math.Clamp(.5f - f(x, y) / px, 0, 1) * c.A; if (s <= 0) continue; float t = s + a * (1 - s); r = (c.R * s + r * a * (1 - s)) / t; g = (c.G * s + g * a * (1 - s)) / t; u = (c.B * s + u * a * (1 - s)) / t; a = t; } int at = (j * n + i) * 4; if (a <= 0) { r = Ink.R; g = Ink.G; u = Ink.B; } b[at] = (byte)(r * 255); b[at + 1] = (byte)(g * 255); b[at + 2] = (byte)(u * 255); b[at + 3] = (byte)(a * 255); } o[m] = (k, b, n); });
        return new(o);
    }
}

/// A piece of the display that is only drawn again when something in it changes
public partial class Piece : Control
{
    public Action<Piece> On; long said = long.MinValue; public Piece() { MouseFilter = MouseFilterEnum.Ignore; }
    /// made while player 2 was the one playing, it's his, and it's drawn with him changed over (Halves.cs): it's long after his turn that things are drawn
    public static bool Two; public static Action Change; readonly bool his = Two; public override void _Draw() { bool turn = his != Two && Change != null; if (turn) Change(); try { On?.Invoke(this); } finally { if (turn) Change(); } }
    /// draws it again if what it shows isn't what it showed
    public void Say(long what) { if (what == said) return; said = what; QueueRedraw(); }

    // ---- lettering: Bahnschrift, that every Windows 10 and 11 has, cut to the letters road signs use; if it's missing, whatever plain letters there are
    public static Font Plain, Bold, Tight, Slim;
    public static void Fonts()
    {
        Font F(int weight, int width) { var s = new SystemFont { FontNames = new[] { "Bahnschrift", "DIN Alternate", "Segoe UI", "Arial", "Noto Sans", "sans-serif" }, FontWeight = weight, GenerateMipmaps = false, MultichannelSignedDistanceField = false }; var ts = TextServerManager.GetPrimaryInterface(); var d = new Godot.Collections.Dictionary { [ts.NameToTag("wght")] = weight, [ts.NameToTag("wdth")] = width }; var v = new FontVariation { BaseFont = s, VariationOpentype = d }; GC.KeepAlive(d); return v; }
        Plain = F(400, 100); Bold = F(700, 100); Tight = F(700, 75); Slim = F(500, 80);
    }
    public static float Wide(Font f, string s, int size) => f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X;
    /// letters with their feet at y. where: 0 from x, .5 about it, 1 up to it
    public float Text(Font f, string s, float x, float y, int size, Color c, float where = 0, int edge = 0, Color? rim = null) { float w = Wide(f, s, size); var at = new Vector2(x - w * where, y); if (edge > 0) DrawStringOutline(f, at, s, HorizontalAlignment.Left, -1, size, edge, rim ?? Stamp.Ink); DrawString(f, at, s, HorizontalAlignment.Left, -1, size, c); return w; }
    static readonly Dictionary<(Color, float, Color, float), StyleBoxFlat> plates = new();
    /// a plate with round corners, and a line round it if it's wanted
    public void Plate(Rect2 r, Color c, float round, float line = 0, Color? of = null) { var k = (c, round, of ?? c, line); if (!plates.TryGetValue(k, out var s)) { s = new StyleBoxFlat { BgColor = c, BorderColor = of ?? c, AntiAliasing = true, AntiAliasingSize = .8f }; s.SetCornerRadiusAll((int)round); s.CornerDetail = 12; s.SetBorderWidthAll((int)line); plates[k] = s; } DrawStyleBox(s, r); }
    public void Pic(string k, float x, float y, float half, Color? c = null) => DrawTextureRect(Stamp.All[k], new Rect2(x - half, y - half, half * 2, half * 2), false, c);
    // one way on the controller's cross (D-pad): the cross itself is drawn, with that arm of it lit and an arrow on it, since the word "Right" told nobody which button it was
    public const string PadRight = "\u0001R", PadLeft = "\u0001L", PadUp = "\u0001U", PadDown = "\u0001D"; public static bool Cross(string s) => s.Length == 2 && s[0] == '\u0001';
    float Dpad(char way, float x, float y, float w)
    {
        var c = new Vector2(x + w / 2, y); float a = w * .175f, r = w * .5f; void Arms(float g, float dy, Color k) { Plate(new Rect2(c.X - r - g, c.Y - a - g + dy, (r + g) * 2, (a + g) * 2), k, w * .1f + g); Plate(new Rect2(c.X - a - g, c.Y - r - g + dy, (a + g) * 2, (r + g) * 2), k, w * .1f + g); }
        Arms(1.5f, w * .06f, Stamp.Ink); Arms(1.5f, 0, Stamp.Ink); Arms(-1, 0, Colors.White); var d = way switch { 'R' => Vector2.Right, 'L' => Vector2.Left, 'U' => Vector2.Up, _ => Vector2.Down }; var n = new Vector2(-d.Y, d.X); float i = a * .92f, o = r + w * .05f; var m = c + d * (i + o) / 2; var half = (d * (o - i) / 2).Abs() + (n * (a + w * .04f)).Abs();
        Plate(new Rect2(m - half, half * 2), Stamp.Whin, w * .1f, Math.Max(1.5f, w * .045f), Stamp.Ink); var tip = m + d * w * .12f; DrawColoredPolygon(new[] { tip, m - d * w * .075f + n * w * .13f, m - d * w * .075f - n * w * .13f }, Stamp.Ink); return w;
    }
    /// how wide Key would make it
    public static float KeyWide(string s, float h) => Cross(s) ? h * 1.16f : Math.Max(h, Wide(Bold, s, (int)(h * .58f)) + h * .55f);
    /// a key, or a button of the controller; says how wide it came out
    public float Key(string s, float x, float y, float h = 34) { if (Cross(s)) return Dpad(s[1], x, y, h * 1.16f); int z = (int)(h * .58f); float w = Math.Max(h, Wide(Bold, s, z) + h * .55f); Plate(new Rect2(x, y - h / 2 + 3, w, h), Stamp.Ink, 6); Plate(new Rect2(x, y - h / 2, w, h - 1), Colors.White, 6, 2, Stamp.Ink); Text(Bold, s, x + w / 2, y + z * .35f - 1, z, Stamp.Ink, .5f); return w; }
}
