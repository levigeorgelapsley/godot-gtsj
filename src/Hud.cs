using Godot;
using System;
using System.Collections.Generic;

/// What's written and drawn over the picture. The look: the signs along a Donegal road (the yellow warning diamond, the white town sign, the red round of a speed limit) and a walker's paper map; the lettering is a road sign's too.
/// Everything is laid out on a sheet 1080 high that is stretched to the window, and drawn again only when what it shows changes. MapView.cs is the map, MapBig.cs the big one, Stamp.cs the little pictures
public partial class Main
{
    CanvasLayer below, upon, over; Control face, front; Piece halo, marks, ring, clockTab, speedo, sign, starRow, townSign, caption, prompt, keyCard, bannerP, cross, stopCard, loadCard; ColorRect drain, hurtP; ShaderMaterial drainM, hurtM; MapData map; MapView mini, bigMap; Vector2 page; float scale, dots = 1; double ui, drainK, hurtK, lifeWas = 100, bannerAt = -99, keysTill = 10, starT = -99, seenX, seenY, sayWas = -99, zoomK = 1150; string bigWords = "", smallWords = "", note = ""; double noteAt = -99; int starsWas; bool keysOn, drove, bate, wasReady; float leadK; double quietK = 1;
    /// how near they think he is, for the ring on the map: so far about where he was last seen
    double searchR = 900;
    const float MR = 146, Edge = 46; static readonly StringName kMuch = "much"; long hudTicks, hudFrames;

    void HudMake()
    {
        hud.Text = ""; if (args.ContainsKey("nohud")) hud.Visible = false; dot.Color = Colors.Transparent; Stamp.Cut(); Piece.Fonts(); map = new MapData(feel, traffic, line); CanvasLayer L(int n) { var l = new CanvasLayer { Layer = n }; AddChild(l); return l; } below = L(3); upon = L(5); over = L(7);
        ShaderMaterial M(string s) => new() { Shader = world.Sh(s) }; ColorRect Whole(ShaderMaterial m) { var r = new ColorRect { Material = m, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore }; r.SetAnchorsPreset(Control.LayoutPreset.FullRect); below.AddChild(r); return r; } drain = Whole(drainM = M("drain")); hurtP = Whole(hurtM = M("hurt")); hurtM.SetShaderParameter("g", kept[0]);
        Control F(CanvasLayer l) { var c = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps }; l.AddChild(c); return c; } face = F(upon); front = F(over); Piece P(Action<Piece> on, Control at = null) { var p = new Piece { On = on }; (at ?? face).AddChild(p); return p; }
        halo = P(Halo); mini = new MapView(map, world, false); face.AddChild(mini); ring = P(Ring); marks = P(Marks); clockTab = P(ClockTab); speedo = P(Speedo); sign = P(Sign); starRow = P(StarRow); townSign = P(TownSign); prompt = P(Prompt); caption = P(Caption); keyCard = P(KeyCard); cross = P(Cross); bannerP = P(BannerP, front); BigMake(P); face.MoveChild(north, clockTab.GetIndex()); stopCard = P(StopCard, front); loadCard = P(LoadCard, front); WheelMake(P, Whole); foreach (var p in new[] { bannerP, stopCard, cross, starRow, speedo, townSign, prompt, caption }) p.Visible = false; Fit();
        if (args.TryGetValue("hudshow", out var w) && w is not ("load" or "loading")) loadCard.Visible = false;
    }
    /// big words across the middle for a few seconds (LIFTED, BATE), and small ones under them
    void Banner(string big, string small = "") { bigWords = big; smallWords = small; bannerAt = ui; bannerP.QueueRedraw(); }
    void Note(string s) { note = s; noteAt = ui; caption.QueueRedraw(); }

    // the sheet everything is laid out on: 1080 high, a bit less in a small window so that it can still be read there
    void Fit()
    {
        var v = GetViewport().GetVisibleRect().Size; dots = Math.Max(.2f, GetViewport().GetFinalTransform().Scale.X); float s = 1 + .22f * Math.Clamp((1 - v.Y / 1080 * dots) / .34f, 0, 1); if (page == v / s && scale == s) return; scale = s; page = v / s; foreach (var c in new[] { face, front }) { c.Scale = Vector2.One * s; c.Size = page; }
        foreach (var c in new[] { face, front }) foreach (var k in c.GetChildren()) if (k is Piece p) p.QueueRedraw();
        ring.Position = marks.Position = halo.Position = Vector2.Zero; Turned(caption, new(page.X / 2, page.Y - 64), -.8f); Turned(prompt, new(page.X / 2, page.Y - 138), 0); Turned(bannerP, page / 2, -2.2f); cross.Position = page / 2; static void Turned(Control c, Vector2 at, float deg) { c.Position = at; c.RotationDegrees = deg; }
    }
    Vector2 Hub => new(Edge + MR + 18, page.Y - Edge - MR - 26);

    // ---- drawing, each only when its number has changed
    void Halo(Piece p) { var c = Hub; p.Plate(new Rect2(c.X - MR - 21, c.Y - MR - 15, MR * 2 + 42, MR * 2 + 42), new Color(0, 0, 0, .28f), MR + 21); p.Plate(new Rect2(c.X - MR - 2, c.Y - MR - 2, MR * 2 + 4, MR * 2 + 4), Stamp.Paper, MR + 2); }
    double breath; void Ring(Piece p)
    {
        var c = Hub; float r = MR + 9; void Arc(float a, float b, Color k, float w) => p.DrawArc(c, r, a * MathF.PI / 180, b * MathF.PI / 180, 72, k, w, true); Arc(0, 360, Stamp.Ink, 20); p.DrawArc(c, MR - 1.5f, 0, MathF.Tau, 96, new Color(Stamp.Cream, .9f), 2, true);
        float l = (float)Math.Clamp(life / 100, 0, 1), w = (float)Math.Clamp(breath, 0, 1); var dim = new Color(1, 1, 1, .17f); Arc(122, 252, dim, 10); if (l > .004f) Arc(122, 122 + 130 * l, l < .3f ? Stamp.Red : Stamp.Leaf, 10); Arc(58, -72, dim, 10); if (w > .004f) Arc(58, 58 - 130 * w, w < .15f ? Stamp.Red : Stamp.Whin, 10);
        Vector2 At(float a) => c + new Vector2(MathF.Cos(a * MathF.PI / 180), MathF.Sin(a * MathF.PI / 180)) * r; var h = At(118); var u = At(62); p.Pic("heart", h.X, h.Y, 18, l < .3f ? new Color(1, .36f, .28f) : new Color("5fd07a")); p.Pic(car != null ? "bolt" : "puff", u.X, u.Y, 18);
    }
    readonly List<(Vector2 at, int kind, float turn, float size)> blips = new(); float northA, himA; Vector2 himAt; float ringR; Vector2 ringAt;
    void Marks(Piece p)
    {
        var c = Hub; if (ringR > 0) { p.DrawSetTransform(Vector2.Zero); float r = Math.Min(ringR, MR - 4 - (ringAt - c).Length()); if (r > 6) { p.DrawCircle(ringAt, r, new Color(Stamp.Blue, .10f), true, -1, true); p.DrawArc(ringAt, r, 0, MathF.Tau, 48, new Color(Stamp.Blue, .8f), 2.5f, true); } }
        foreach (var b in blips) p.Pic(b.kind switch { 0 => "car", 1 => "blue", 2 => "red", >= 10 => PlacePic[b.kind - 10], 3 => "pin", _ => MarkPics[b.kind - 4] }, b.at.X, b.at.Y - (b.kind == 3 ? b.size * .75f : 0), b.size); p.DrawSetTransform(himAt, himA); p.Pic("him", 0, 0, 19); p.DrawSetTransform(Vector2.Zero);
    }
    Piece north;
    void ClockTab(Piece p) { var c = Hub; int m = (int)(hour * 60); string s = $"{m / 60:00}:{m % 60:00}"; float y = c.Y + MR + 12; p.Plate(new Rect2(c.X - 42, y - 17, 84, 34), Stamp.Ink, 8, 2, Stamp.Cream); p.Text(Piece.Bold, s, c.X, y + 9, 25, Stamp.Cream, .5f); }
    int gear, kmh; void Speedo(Piece p)
    {
        const float r = 60; float x = Hub.X + MR + 34 + r, y = page.Y - Edge - r - 16; p.Plate(new Rect2(x - r + 3, y - r + 6, r * 2, r * 2), new Color(0, 0, 0, .3f), r); p.Plate(new Rect2(x - r, y - r, r * 2, r * 2), Colors.White, r, 2, Stamp.Ink); p.DrawArc(new(x, y), r - 9, 0, MathF.Tau, 72, car?.Sim.Boosting == true ? Stamp.Whin : Stamp.Red, 13, true);
        p.Text(Piece.Tight, kmh.ToString(), x, y + 13, kmh > 99 ? 50 : 56, Stamp.Ink, .5f); p.Text(Piece.Bold, up ? "mph" : "km/h", x, y + 32, 17, Stamp.Ink, .5f); p.Plate(new Rect2(x - 47, y + r - 13, 94, 30), Stamp.Ink, 7, 2, Stamp.Cream); p.Text(Piece.Bold, gear < 0 ? "REVERSE" : $"GEAR {gear + 1}", x, y + r + 8, 17, Stamp.Cream, .5f);
    }
    // what the other side have on him, small, for when he goes back
    void Kept(Piece p, float y) { float x = page.X - Edge; p.Plate(new Rect2(x - 176, y, 176, 30), new Color(Stamp.Ink, .72f), 7); p.Text(Piece.Bold, Yon.Short, x - 166, y + 21, 17, new Color(Stamp.Cream, .8f)); for (int i = 0; i < 5; i++) p.Pic(4 - i < Yon.Stars ? "star" : "star0", x - 15 - i * 20, y + 15, 11, new Color(1, 1, 1, .8f)); }
    bool blink, starsUp; void StarRow(Piece p)
    {
        if (!starsUp) { Kept(p, Edge + 4); return; } const float s = 31; float x = page.X - Edge - s, y = Edge + s - 8; for (int i = 0; i < 5; i++) { bool on = 4 - i < stars && !(blink && !hunted); float pop = 4 - i == stars - 1 ? (float)Math.Max(0, 1 - (ui - starT) / .35) : 0; p.Pic(on ? "star" : "star0", x - i * 53, y, s * (1 + pop * .7f)); }
        if (Yon.Stars > 0) Kept(p, y + s + (stars > 0 && !hunted ? 62 : 50)); string w = stars == 0 ? this.t - overT < 4 ? "They can't touch ye here" : "Lost them. Good man" : hunted ? Here.See : "Keep the head down"; float wide = Piece.Wide(Piece.Bold, w, 21) + 60, l = page.X - Edge - wide, t = y + s + 6; p.Plate(new Rect2(l, t, wide, 36), Stamp.Ink, 8); if (stars > 0) { p.Plate(new Rect2(l + 12, t + 10, 13, 16), blink ? new Color("6f98ff") : new Color("1a357c"), 4); p.Plate(new Rect2(l + 27, t + 10, 13, 16), blink ? new Color("7c1f17") : new Color("ff6a58"), 4); } p.Text(Piece.Bold, w, stars > 0 ? l + 48 : l + 30, t + 25, 21, Stamp.Cream);
        if (stars > 0 && !hunted) { p.Plate(new Rect2(l, t + 41, wide, 9), Stamp.Ink, 4); float k = (float)Math.Clamp(1 - coolK, 0, 1); if (k > .03f) p.Plate(new Rect2(l + 2, t + 43, (wide - 4) * k, 5), Stamp.Whin, 2); }
    }
    string signFor = ""; void TownSign(Piece p) { var q = feel.Towns.Find(v => v.Name == signFor); if (q == null) return; float w = Math.Max(Piece.Wide(Piece.Bold, q.Name, 58), Piece.Wide(Piece.Plain, q.Tag, 25)) + 92, h = 128; var r = new Rect2(-w / 2, 0, w, h); p.Plate(new Rect2(r.Position + new Vector2(5, 7), r.Size), new Color(0, 0, 0, .35f), 14); p.Plate(r, Colors.White, 14); p.Plate(r.Grow(-6), Colors.White, 9, 5, Stamp.Ink); p.Text(Piece.Bold, q.Name, 0, 69, 58, Stamp.Ink, .5f); p.Text(Piece.Plain, q.Tag, 0, 101, 25, Stamp.Green, .5f); }
    void Caption(Piece p) { float w = Piece.Wide(Piece.Bold, note, 29) + 52; p.Plate(new Rect2(-w / 2 + 4, -26 + 5, w, 52), new Color(0, 0, 0, .3f), 9); p.Plate(new Rect2(-w / 2, -26, w, 52), Stamp.Ink, 9); p.Text(Piece.Bold, note, 0, 10, 29, Stamp.Cream, .5f); }
    string askKey = "", ask = ""; void Prompt(Piece p) { float k = Math.Max(38, Piece.Wide(Piece.Bold, askKey, 22) + 21), w = Piece.Wide(Piece.Bold, ask, 24) + k + 34, x = -w / 2; p.Plate(new Rect2(x, -25, w, 50), new Color(Stamp.Ink, .8f), 9); p.Key(askKey, x + 8, 0, 38); p.Text(Piece.Bold, ask, x + 20 + k, 9, 24, Stamp.Cream); }
    void BannerP(Piece p)
    {
        float w = page.X * .75f + 400, h = 126; p.DrawRect(new Rect2(-w, -h, w * 2, h * 2), new Color(Stamp.Ink, .93f)); foreach (float y in new[] { -h - 15, h - 1 }) { p.DrawRect(new Rect2(-w, y, w * 2, 16), Stamp.Whin); for (float x = -w; x < w; x += 44) p.DrawColoredPolygon(new Vector2[] { new(x, y + 16), new(x + 16, y), new(x + 38, y), new(x + 22, y + 16) }, Stamp.Ink); }
        int z = 200; while (z > 60 && Piece.Wide(Piece.Tight, bigWords, z) > page.X * .8f) z -= 10; bool two = smallWords != ""; p.Text(Piece.Tight, bigWords, 6, (two ? 34 : 70) + 7, z, new Color(0, 0, 0, .6f), .5f); p.Text(Piece.Tight, bigWords, 0, two ? 34 : 70, z, Stamp.Cream, .5f); if (two) p.Text(Piece.Bold, smallWords, 0, 94, 36, Stamp.Whin, .5f);
    }

    // ---- what the keys do
    (string k, string what)[] FootKeys() => !byPad ? new[] { ("W A S D", "Walk"), ("Shift", "Run"), ("F", "Get in a car"), ("E", "Talk, buy, go in a door"), ("Click", "Hit, fire or throw"), ("Q", "Guns. Hold: the lot"), ("Right click", "Aim"), ("R", "Load it") } : new[] { ("L stick", "Walk"), (bottom, "Run"), (top, "Get in a car"), ("Right", "Talk, buy, go in a door"), (rt, "Hit, fire or throw"), (rb, "Guns. Hold: the lot"), (lt, "Aim"), (right, "Load it") };
    (string k, string what)[] CarKeys() => !byPad ? new[] { ("W  S", "Go, and stop or back"), ("A  D", "Steer"), ("Space", "Handbrake"), ("Shift", "Boost"), ("H", "Horn"), ("F", "Get out, once slow"), ("Click", "Fire out the window") } : new[] { (rt + "  " + lt, "Go; stop, or back"), (rb, "Fire out the window"), ("L stick", "Steer"), (bottom, "Handbrake"), (right, "Boost"), (left, "Horn"), (top, "Get out, once slow") };
    (string k, string what)[] RestKeys() => !byPad ? new[] { ("Tab", "The big map"), ("V", "His own eyes"), ("N", "Day or night"), ("G", "Graphics: " + Tiers[tier]), ("M", soundOff ? "Sound: off" : "Sound: on"), ("T", TalkIs), ("F1", "The keys"), ("F11", "Window, or whole screen") } : new[] { (lb, "The big map"), ("R stick in", "His own eyes"), (view, "Day or night"), ("Up", "Graphics: " + Tiers[tier]), ("Down", soundOff ? "Sound: off" : "Sound: on"), ("Left", TalkIs), paused ? ("Right", AimIs) : (start, "Stop the game") };
    static float Card(Piece p, float x, float y, float w, string head, (string k, string what)[] l, float gap = 46, float least = 0) { float h = Math.Max(least, 64 + l.Length * gap); p.Plate(new Rect2(x + 5, y + 7, w, h), new Color(0, 0, 0, .35f), 12); p.Plate(new Rect2(x, y, w, h), Stamp.Paper, 12, 3, Stamp.Ink); p.Plate(new Rect2(x, y, w, 50), Stamp.Ink, 12); p.DrawRect(new Rect2(x, y + 34, w, 18), Stamp.Ink); p.Text(Piece.Bold, head, x + 20, y + 35, 26, Stamp.Whin); float k = 0; foreach (var q in l) k = Math.Max(k, Math.Max(34, Piece.Wide(Piece.Bold, q.k, 19) + 18.7f)); float at = y + 50 + gap / 2 + 5; foreach (var q in l) { p.Key(q.k, x + 18, at); p.Text(Piece.Plain, q.what, x + 34 + k, at + 8, 24, Stamp.Ink); at += gap; } return h; }
    void KeyCard(Piece p) { var l = new List<(string, string)>(car != null ? CarKeys() : FootKeys()) { (byPad ? lb : "Tab", "The big map"), byPad ? (start, "All the buttons") : ("F1", "Hide or show this") }; Card(p, Edge, Edge, 390, car != null ? "IN THE CAR" : "ON FOOT", l.ToArray(), page.Y < 960 ? 39 : 44); }
    void StopCard(Piece p)
    {
        float w = 460, x = page.X / 2 - w * 1.5f - 30, y = page.Y / 2 - 190; float sw = p.Text(Piece.Tight, "STOPPED", x - 6, y - 50, 170, Stamp.Cream); p.Text(Piece.Bold, "The Foyle runs on without ye", x + sw + 24, y - 50, 32, Stamp.Whin); float gap = 47; Card(p, x, y, w, "ON FOOT", FootKeys(), gap, 393); Card(p, x + w + 30, y, w, "IN A CAR", CarKeys(), gap, 393); Card(p, x + w * 2 + 60, y, w, "ANY TIME", RestKeys(), gap, 393);
        y += 74 + 7 * gap + 62; void K(string k, string s) { x += p.Key(k, x, y, 44) + 14; x += p.Text(Piece.Bold, s, x, y + 10, 28, Stamp.Cream) + 60; } if (byPad) { K(start, "Carry on"); K(view, "Quit the game"); } else { K("Click", "Carry on"); K("Esc", "Quit the game"); }
    }
    float near01; void LoadCard(Piece p)
    {
        p.DrawRect(new Rect2(-4, -4, page.X + 8, page.Y + 8), Stamp.Green); p.Plate(new Rect2(Edge, Edge, page.X - Edge * 2, page.Y - Edge * 2), Stamp.Green, 40, 7, Colors.White); float x = page.X / 2 - 700, y = page.Y / 2; p.Text(Piece.Tight, "GRAND THEFT", x + 4, y - 150, 120, Stamp.Whin); int z = 256; p.Text(Piece.Tight, "ST JOHNSTON", x - 6, y + 82, z, Colors.White);
        p.Text(Piece.Tight, ((1 - near01) * 9.4f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), x + 1310, y + 82, 140, Colors.White, 1); p.Text(Piece.Bold, "km", x + 1326, y + 82, 50, Colors.White); p.DrawRect(new Rect2(x, y + 130, 1400, 4), new Color(1, 1, 1, .35f)); p.DrawRect(new Rect2(x, y + 128, 1400 * near01, 8), Stamp.Whin); p.Text(Piece.Plain, "Layin' out the valley, field by field", x, y + 192, 34, Colors.White); float d = 150, sx = x + 1270, sy = y - 250; p.Pic("sign", sx, sy, d); p.Pic("fists", sx, sy + 3, 80); float k = p.Key("Tab", x, page.Y - Edge - 62, 40); k += 14 + p.Text(Piece.Plain, "the map", x + k + 14, page.Y - Edge - 53, 28, Colors.White) + 46; k += p.Key("F1", x + k, page.Y - Edge - 62, 40) + 14; p.Text(Piece.Plain, "the keys, if ye forget", x + k, page.Y - Edge - 53, 28, Colors.White);
    }

    // ---- every frame
    int loadN; void Loading(double raw) { if (args.GetValueOrDefault("hudshow") == "loading" && ++loadN == 4) { GetViewport().GetTexture().GetImage().SavePng(args["shot"]); GetTree().Quit(); return; } ui += raw; Fit(); map.Step(); face.Visible = false; near01 = Math.Max(near01, Math.Min(.97f, valley.Loaded / 17f)); loadCard.Visible = hud.Visible; loadCard.Say((long)(near01 * 94)); }
    static readonly Dictionary<string, string> Asks = new() { ["tractor"] = "Get up on the tractor", ["van"] = "Take the van" };
    void Display(double dt)
    {
        MenuShow(dt); if (args.ContainsKey("hudab")) HudAb(); long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); ui += dt; Fit(); map.Step(); JobsShow(dt); bool on = hud.Visible; if (!wasReady) { wasReady = true; keysTill = ui + 10; if (args.TryGetValue("hudshow", out var w)) HudShow(w); } if (loadCard.Visible && !args.ContainsKey("hudshow")) { float a = loadCard.Modulate.A - (float)dt * 2.5f; if (a <= 0) loadCard.Visible = false; else loadCard.Modulate = new Color(1, 1, 1, a); }
        if (args.TryGetValue("hudstars", out var hs)) { var f = hs.Split(','); stars = int.Parse(f[0]); hunted = f.Length > 1; coolK = .35; } if (args.TryGetValue("hudkept", out var hkp)) Yon.Stars = int.Parse(hkp); blink = ui * 2.6 % 1 < .5; bool quiet = ui - bannerAt < 4.5; quietK = Math.Clamp(quietK + (quiet ? -dt : dt) * 5, 0, 1); face.Visible = on && !bigOpen && !paused && quietK > 0; face.Modulate = new Color(1, 1, 1, (float)quietK);
        // what has just happened
        if (life < lifeWas - .5) hurtK = Math.Min(1, hurtK + .35 + (lifeWas - life) / 60); lifeWas = life; if (meRag != null && life <= 0) { if (!bate) { bate = true; if (ui - bannerAt > 1) Banner("BATE STUPID", "Lie there a minute and think about it"); } } else bate = false;
        if (sayAt != sayWas) { sayWas = sayAt; if (t - sayAt < 1 && !(quiet && life <= 0)) Note(saying); } if (toldAt != toldWas) { toldWas = toldAt; if (t - toldAt < 1) Note("Graphics: " + Tiers[tier]); } if (wetT != wetWas) { wetWas = wetT; if (t - wetT < 1) Note((car?.Sim.X ?? px) < -60000 ? "Fished out o' the Swilly!" : "Fished out o' the Foyle!"); } if (stars != starsWas) { if (stars > starsWas || stars == 0) starT = ui; starsWas = stars; } if (car != null && !drove) { drove = true; keysTill = Math.Max(keysTill, ui + 8); }
        var (x, y) = Street(); if (stars > 0 && (hunted || seenX == 0)) { seenX = x; seenY = y; } Guide(x, y, dt);

        // the picture behind it all
        double much = quiet ? 1 : paused ? .9 : 0; drainK += (much - drainK) * (paused ? 1 : Math.Min(1, dt * 5)); bool dr = on && drainK > .01 && !bigOpen; if (drain.Visible != dr) drain.Visible = dr; if (dr) { drainM.SetShaderParameter(kMuch, (float)drainK); drainM.SetShaderParameter("dark", paused ? .34f : .62f); } hurtK = Math.Max(0, hurtK - dt * .9); double hk = Math.Max(hurtK, life < 30 && life > 0 ? .28 + .10 * Math.Sin(ui * 5) : 0); bool hv = on && hk > .01 && !paused && !bigOpen; if (hurtP.Visible != hv) hurtP.Visible = hv; if (hv) hurtM.SetShaderParameter(kMuch, (float)hk);
        bannerP.Visible = on && quiet && !paused && !bigOpen; if (bannerP.Visible) { float k = (float)Math.Clamp((ui - bannerAt) / .22, 0, 1); bannerP.Scale = Vector2.One * (1 + .5f * (1 - k) * (1 - k)); bannerP.Modulate = new Color(1, 1, 1, Math.Min(k, (float)Math.Clamp((bannerAt + 4.5 - ui) / .4, 0, 1))); }
        stopCard.Visible = paused && !bigOpen && !jobBook; if (stopCard.Visible) stopCard.Say((byPad ? 100 : 0) + tier * 2 + (soundOff ? 1 : 0) + (subtitles ? 50 : 0) + (aimHelp ? 500 : 0) + pad * 1000); if (!face.Visible) { BigShow(dt); Took(t0); return; }

        // the small map: the way he's going is up, and it draws back as he speeds up
        double v = car != null ? Math.Abs(car.Sim.Speed) : 0, up = car == null ? yaw : first || !chase ? car.Sim.Angle : cyaw; zoomK += ((car == null ? 1150 : 1500 + v * 3.6) - zoomK) * Math.Min(1, dt * 1.6); leadK += ((car == null ? 0 : (float)Math.Min(1, v / 500)) * 46 - leadK) * (float)Math.Min(1, dt * 2); var hub = Hub; mini.Middle = hub + new Vector2(0, leadK); mini.Px = x; mini.Py = y; mini.Up = -up - Math.PI / 2; mini.Zoom = MR / zoomK; mini.Modulate = Colors.White.Lerp(new Color(.66f, .72f, .80f), night); mini.Show(MR + leadK + 4, scale * dots, new Vector3(hub.X, hub.Y, MR) * scale);
        blips.Clear(); int turn = 17; void Blip(double bx, double by, int kind, float size, bool always) { var q = mini.On(bx, by) - hub; float l = q.Length(), most = MR - size * .5f; if (l > most) { if (!always) return; q *= (MR + 6) / l; size *= .9f; if (kind == 3) q.Y += size * .5f; } blips.Add((hub + q, kind, 0, size)); turn = turn * 31 + (int)(q.X * 3) * 4001 + (int)(q.Y * 3) * 8 + kind; }
        foreach (var s in spots) if (s.Inside || Array.IndexOf(Stamp.Kinds, s.Kind) >= 0) Blip(s.X, s.Y, 10 + Array.IndexOf(Stamp.Kinds, s.Kind), 12, false);
        if (car != mine) Blip(mine.Sim.X, mine.Sim.Y, 0, 15, true); if (stars > 0) { int g = 0; foreach (var q in Chasers()) Blip(q.x, q.y, (blink ^ (g++ % 2 == 0)) ? 1 : 2, q.car ? 12 : 9, true); } if (wayOn && !goalPin) Blip(wayX, wayY, 3, 19, true); foreach (var m in jobMarks) Blip(m.x, m.y, 4 + m.kind, m.kind < 2 ? 16 : 14, m.always); ringR = 0; if (stars > 0 && !hunted) { bool real = seekR > 0; ringAt = mini.On(real ? seekX : seenX, real ? seekY : seenY); ringR = (float)((real ? seekR : searchR) * mini.Zoom); turn += (int)(ringAt.X * 3) * 77 + (int)(ringAt.Y * 3) * 991; } himAt = mini.Middle; himA = (float)CarSim.WrapA((car?.Sim.Angle ?? pface) - up); marks.Say(turn * 1009L + (int)(himA * 60) * 17 + (int)(leadK * 3));
        double na = mini.Up - Math.PI / 2; var np = hub + new Vector2((float)Math.Cos(na), (float)Math.Sin(na)) * (MR + 9); north.Position = np; north.Rotation = (float)(na + Math.PI / 2);
        breath = car?.Sim.Boost ?? wind; ring.Say((long)Math.Max(0, life) * 4000 + (long)(breath * 300) * 4 + (car != null ? 1 : 0)); clockTab.Say((long)(hour * 60));
        speedo.Visible = car != null; if (car != null) { kmh = (int)(v * (this.up ? .118 : .19)); gear = car.Sim.Speed < -8 ? -1 : motors.TryGetValue(car, out var mo) ? mo.Gear : 0; speedo.Say(kmh * 100 + gear * 2 + (car.Sim.Boosting ? 1 : 0) + (this.up ? 1000000 : 0)); } GunSigns(dt);
        starsUp = stars > 0 || ui - starT < 2.5 && starT > 0; starRow.Visible = starsUp || Yon.Stars > 0; if (starRow.Visible) starRow.Say((starsUp ? 100000000L : 0) + Yon.Stars * 10000000L + (this.up ? 1000000 : 0) + stars * 100000 + (hunted ? 50000 : 0) + (blink ? 25000 : 0) + (long)(coolK * 300) * 40 + (ui - starT < .4 ? (long)((ui - starT) * 60) : 39));
        // a town's own sign as he comes to it
        if (townT != townWas) { townWas = townT; if (town != "") { signFor = town; townSign.QueueRedraw(); signAt = ui; } } float ts = Swell(ui - signAt, 4.6); townSign.Visible = ts > 0 && !quiet; if (townSign.Visible) { townSign.Modulate = new Color(1, 1, 1, ts); townSign.Position = new Vector2(page.X / 2 + (run != null && keyCard.Visible ? 200 : 0), Edge - 26 * (1 - ts)); }
        float cs = Swell(ui - noteAt, 3.2); caption.Visible = cs > 0; if (cs > 0) caption.Modulate = new Color(1, 1, 1, cs); string a1 = "", k1 = ""; if (car == null && !MeDown && jack == null && !quiet) { double bd = 62; Car best = null; foreach (var c in cars) { double d = Math.Sqrt((c.Sim.X - px) * (c.Sim.X - px) + (c.Sim.Y - py) * (c.Sim.Y - py)); if (d < bd && !Burnt(c)) { bd = d; best = c; } } if (best != null) { k1 = byPad ? top : "F"; a1 = best == mine ? "Get into yer own car" : Asks.GetValueOrDefault(best.Kind.Name, Showroom.Of(best.Kind.Name) is { } f ? "Take " + f.Said : "Take the car"); } } if (offerNow != "" && !quiet) { k1 = byPad ? "Right" : "E"; a1 = offerNow; } if (a1 != ask || k1 != askKey) { if (a1 != "") { ask = a1; askKey = k1; prompt.QueueRedraw(); } } prompt.Visible = a1 != "";
        float ks = keysOn ? 1 : (float)Math.Clamp((keysTill - ui) * 3, 0, 1); keyCard.Visible = ks > 0 && !quiet; if (keyCard.Visible) { keyCard.Modulate = new Color(1, 1, 1, ks); keyCard.Say((car != null ? 1 : 0) + (byPad ? 2 + pad * 8 : 0)); } Took(t0);
    }
    double toldWas = -9, wetWas = -9, townWas = -9, signAt = -99; static float Swell(double age, double lasts) => age < 0 || age > lasts ? 0 : (float)Math.Min(Math.Clamp(age / .25, 0, 1), Math.Clamp((lasts - age) / .5, 0, 1));
    // the guards; with --hudstars, three pretend ones as well, to see how they look
    IEnumerable<(double x, double y, bool car)> Chasers() { if (!args.ContainsKey("hudstars")) return Guards(); double x = car?.Sim.X ?? px, y = car?.Sim.Y ?? py; var l = new List<(double x, double y, bool car)>(Guards()) { (x - 420, y + 60, true), (x + 330, y + 480, false), (x + 3000, y + 900, true) }; return l; }
    // --hudab, with --bench: the display on and off a second at a time over the same drive, and what the graphics card and the whole frame take either way
    readonly double[] abGpu = new double[2], abAll = new double[2]; readonly int[] abN = new int[2]; long abLast; void HudAb() { long now = System.Diagnostics.Stopwatch.GetTimestamp(); int was = hud.Visible ? 1 : 0; if (ui % 1 > .15 && ui > 8) { abGpu[was] += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()); abAll[was] += (now - abLast) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; if (++abN[was] % 2000 == 0 && was == 1) GD.Print($"display off, on: graphics card {abGpu[0] / abN[0]:0.00}, {abGpu[1] / abN[1]:0.00} ms; whole frame {abAll[0] / abN[0]:0.00}, {abAll[1] / abN[1]:0.00} ms ({abN[0]}, {abN[1]} frames)"); } abLast = now; hud.Visible = (int)ui % 2 == 0; }
    // --hudtime: what all this costs the processor
    void Took(long t0) { if (!args.ContainsKey("hudtime")) return; hudTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; if (++hudFrames % 600 == 0) { GD.Print($"the display: {hudTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency / 600:0.000} ms a frame"); hudTicks = 0; } }
    // --hudshow=pause, map, far, way, banner, keys, gun, hurt, load, loading: for pictures (--hudstars=3 too, or 3,seen; --hudkept=2 for what the other side have on him; --nohud for none of it), with --hud and --shot
    void HudShow(string w) { if (w == "pause") paused = true; if (w == "banner") Banner("BATE STUPID", "Lie there a minute and think about it"); if (w == "gun") { weapon = 1; shells = 1; } if (w == "keys") keysOn = true; if (w == "caption") { wetT = t; keysTill = 0; } if (w == "hurt") { life = 24; hurtK = 1; } if (w is "map" or "way" or "far") { Mark(w == "far" ? 59317 : 36000, w == "far" ? -46125 : -24000); if (w != "way") BigOpen(true); if (w == "far") bigZoom = .0072; } if (w is not ("load" or "loading")) loadCard.Visible = false; else { loadCard.Visible = true; near01 = .62f; } }

    void Shoot() { if (shotAt > 0 && --shotAt == 0) { GetViewport().GetTexture().GetImage().SavePng(args["shot"]); GetTree().Quit(); } }
    /// what's pressed, before the game itself is asked. True: it's been dealt with
    bool HudKey(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false }) rmb = false;   // (let go of while the game waits: he still lowers it)
        if (menuOpen) { MenuKey(e); return e is not InputEventKey { PhysicalKeycode: Key.F11 }; }
        if (bigOpen) { BigKey(e); return e is not InputEventKey { PhysicalKeycode: Key.F11 }; } var k = e as InputEventKey; bool down = k is { Pressed: true, Echo: false }; bool held = hkHeld ?? Input.MouseMode == Input.MouseModeEnum.Captured;
        if (down && ready && k.PhysicalKeycode == Key.T) { TalkWay(); return true; }
        if (paused) { if (down && CheatKey(k.PhysicalKeycode)) return true; if (down && !jobsOff && BookKey(k.PhysicalKeycode)) return true; if (e is InputEventMouseButton { Pressed: true }) { paused = false; Input.MouseMode = Input.MouseModeEnum.Captured; return true; } if (down && k.PhysicalKeycode == Key.Escape) { if (held) { Input.MouseMode = Input.MouseModeEnum.Visible; return true; } GetTree().Quit(); return true; } if (down && k.PhysicalKeycode == Key.G) { Tier((tier + 1) % 4); return true; } if (down && k.PhysicalKeycode == Key.M) { Mute(); return true; } return e is InputEventKey { PhysicalKeycode: not Key.F11 } or InputEventMouse; }
        if (!down || !ready) return false; if (PartsKey(k.PhysicalKeycode)) return true; if (k.PhysicalKeycode == Key.Escape) { Input.MouseMode = Input.MouseModeEnum.Visible; paused = true; return true; } if (k.PhysicalKeycode == Key.Tab) { BigOpen(true); return true; } if (k.PhysicalKeycode == Key.F1) { bool shown = keyCard.Visible; keysOn = !shown; keysTill = 0; return true; } return false;
    }
}
