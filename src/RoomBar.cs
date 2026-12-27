using Godot;
using System;
using System.Collections.Generic;
using static Kit;

/// Bottles, glasses, taps and beer mats for the rooms made of photographs (RoomPhoto.cs): turned from their real measurements, in cm, 15 units to the metre.
/// The glass goes in shapes of its own (B the bottles, G the glasses: shaders/pubglass.gdshader looks through it, pubshine.gdshader is the light on it); what's in it, the labels and the caps go in with the room (K)
public partial class Room
{
    /// a few of them that stand near one another. K: labels, caps, foam, stout, handles; G: glass; Ale: drink that's seen through
    public class Lot { public readonly Kit K = new() { Photo = true }, G = new() { Photo = true }, Ale = new() { Photo = true }, /* badges and beer mats, off a sheet of their own */ Print = new() { Photo = true }, /* pictures and the clock's face, off another */ Hung = new() { Photo = true }, /* the match */ Match = new() { Photo = true }, /* the street through a window */ Panes = new() { Photo = true }, Flames = new() { Photo = true }; /* close up, or from over the room; or only for the shadows */ public bool Fine, Dark; public Vector3 Mid; public void Go(Transform3D at) => K.At = G.At = Ale.At = Print.At = Hung.At = Match.At = Panes.At = Flames.At = at; public int Tris => K.Tris + G.Tris + Ale.Tris + Print.Tris + Hung.Tris + Match.Tris + Panes.Tris + Flames.Tris; }
    readonly List<(Transform3D at, Vector3 where, Action<Lot> on)> props = new(); public readonly List<(Lot fine, Lot far)> Lots = new(); /* all of them, for their shadows */ public Lot Shades; public const float Close = 40;
    void Prop(float x, float y, float z, Action<Lot> on) => props.Add((K.At, K.At * new Vector3(x, y, z), on));
    /// everything on the shelves and tables made, in lots, each of them twice over. On any thread
    public Room Stock()
    {
        if (props.Count == 0) return this; var by = new Dictionary<(int, int, bool), List<int>>(); for (int i = 0; i < props.Count; i++) { var w = props[i].where; var k = ((int)MathF.Floor(w.X / 28), (int)MathF.Floor(w.Z / 28), w.Y > 35); if (!by.TryGetValue(k, out var l)) by[k] = l = new(); l.Add(i); }
        Lot Make(IEnumerable<int> l, bool fine, bool dark = false) { var q = new Lot { Fine = fine, Dark = dark }; foreach (int i in l) { q.Go(props[i].at); props[i].on(q); q.Mid += props[i].where; } if (!dark) { q.G.Ready(); q.Ale.Ready(); } q.K.Ready(); q.Print.Ready(); q.Hung.Ready(); q.Match.Ready(); q.Panes.Ready(); q.Flames.Ready(); return q; }
        foreach (var l in by.Values) Lots.Add((Make(l, true), Make(l, false))); Shades = Make(System.Linq.Enumerable.Range(0, props.Count), false, true); return this;
    }
    // how many sides, and no more rings than it takes: a line goes if it's within that many cm of the ones beside it
    static int Sides(Lot q, int n) => q.Fine ? n : n > 30 ? 14 : 10;
    static float[] Rings(Lot q, List<Vector2> l, float k = 1)
    {
        float most = q.Fine ? .012f : .16f; var keep = new bool[l.Count]; keep[0] = keep[^1] = true; void Cut(int a, int b) { int at = -1; float far = most; var d = l[b] - l[a]; float n = d.Length(); for (int i = a + 1; i < b; i++) { float e = n < 1e-4f ? l[i].DistanceTo(l[a]) : Math.Abs(d.Cross(l[i] - l[a])) / n; if (e > far) { far = e; at = i; } } if (at < 0) return; keep[at] = true; Cut(a, at); Cut(at, b); }
        Cut(0, l.Count - 1); var o = new List<Vector2>(); for (int i = 0; i < l.Count; i++) if (keep[i]) o.Add(l[i]); return InCm(o, k);
    }
    const float Cm = .15f; readonly Random br = new(23); int lastSort = -1, lastFill = -1; readonly Queue<int> lastLabels = new(); float Br(float a, float b) => a + (b - a) * br.NextSingle();
    /// no photograph on it: paper, foam, stout
    public static M Bare(string c, float gloss = 0) => Of(100 + Photo.None, c, gloss);
    static readonly M Chrome = Of(100 + Photo.Handle + Photo.Bare, "d2d6da", .88f);
    static M Clear(string perCm) => new(0, new Color(perCm), 0, .3f, 8);

    // body: how far out, how high the shoulder starts and the neck does, how far out the neck is, how high it all is, how deep the hollow under it; dome: round-shouldered; bulb: a swelling in the neck
    record struct Sort(float R, float Shoulder, float Neck, float NeckR, float High, float Punt, bool Dome, float Bulb, float LabelLow, float LabelHigh);
    static readonly Sort[] Sorts = {
        /* whiskey */ new(4.2f, 17.5f, 22, 1.45f, 29.5f, .8f, true, 0, 4, 13.5f), /* tall spirit */ new(3.75f, 17, 25.5f, 1.4f, 32, .6f, false, 0, 4.5f, 14), /* dumpy malt */ new(5, 13.5f, 17, 1.6f, 23.5f, 1, true, .35f, 3, 10.5f),
        /* wine */ new(3.75f, 18.5f, 23.5f, 1.4f, 30.5f, 2.8f, true, 0, 5, 14), /* gin */ new(4.3f, 19.5f, 22, 1.5f, 28, .7f, true, 0, 5, 14.5f), /* liqueur */ new(4.1f, 11, 21, 1.5f, 28.5f, .8f, false, .3f, 2.6f, 9.6f), /* port */ new(3.8f, 19.5f, 22.5f, 1.5f, 29, 2.2f, true, .45f, 5, 14) };
    // glass: what comes through a cm of it. drink: what comes through a cm of that; which sorts it goes in, and which labels go on it
    static readonly (Color glass, Color drink, int[] sorts, int[] labels)[] Kinds = {
        /* whiskey */ (new(.93f, .97f, .94f), new(.975f, .90f, .66f), new[] { 0, 2, 1 }, new[] { 0, 1, 10 }), /* and in brown */ (new(.72f, .36f, .08f), new(.975f, .90f, .66f), new[] { 0, 6 }, new[] { 0, 10, 11 }), /* dark rum */ (new(.93f, .97f, .94f), new(.93f, .76f, .46f), new[] { 2, 0 }, new[] { 5, 12 }), /* gin in green */ (new(.22f, .68f, .30f), new(.985f, .99f, .98f), new[] { 4, 1 }, new[] { 2 }), /* and in blue */ (new(.40f, .72f, .90f), new(.985f, .99f, .99f), new[] { 4, 1 }, new[] { 7 }),
        /* red wine */ (new(.10f, .38f, .12f), new(.80f, .30f, .32f), new[] { 3, 6 }, new[] { 3 }), /* tonic wine */ (new(.10f, .38f, .12f), new(.88f, .55f, .30f), new[] { 6, 3 }, new[] { 9 }), /* vodka */ (new(.93f, .97f, .96f), new(.988f, .992f, .99f), new[] { 1, 4 }, new[] { 4 }), /* the green stuff */ (new(.93f, .97f, .94f), new(.72f, .95f, .55f), new[] { 5, 1 }, new[] { 6 }), /* cherry */ (new(.93f, .97f, .94f), new(.94f, .52f, .46f), new[] { 5, 1 }, new[] { 8 }), /* brandy */ (new(.93f, .97f, .94f), new(.955f, .83f, .55f), new[] { 2, 5 }, new[] { 11 }) };
    static readonly (string ground, string ink, string trim, string top, string name, string foot, char f)[] Labels = {
        ("ece0c2", "2a1a10", "8a2a1c", "EST. LAST TUESDAY", "OUL' SOAKER", "IRISH WHISKEY · 40%", 's'), ("161412", "e8c868", "c8a050", "TEN YEARS IN A SHED", "THE BLACK GATE", "SINGLE MALT", 's'), ("f2ede0", "1c4a34", "1c4a34", "DISTILLED TWICE, NEARLY", "WET HEDGE", "DRY GIN", 's'), ("e6d8b4", "5a1020", "5a1020", "RESERVA (WE RESERVED IT)", "CHATEAU BALLYNOWHERE", "RED, MOSTLY", 's'),
        ("f4f4f0", "1a3a7a", "b8242a", "FILTERED THROUGH A SOCK", "SPUDOVKA", "VODKA", 'f'), ("5a2410", "f0d8a0", "e0b050", "DARK · STICKY", "CAPTAIN'S EXCUSE", "RUM", 's'), ("dce8c8", "2a5a1c", "2a5a1c", "TASTES LIKE GREEN", "SHAMROCK SHAME", "LIQUEUR", 's'), ("e8f0f4", "1c5a7a", "8ab0c8", "COLD AS HER LOOK", "BLUE HANDS", "GIN", 'f'),
        ("8a1418", "f4e0b0", "f0c060", "CHERRY, ALLEGEDLY", "AUNT PHIL'S RUIN", "CORDIAL", 's'), ("e0cc98", "3a2410", "3a5a2a", "FOR THE CHEST", "HOLY TERROR", "TONIC WINE", 's'), ("1c3a2a", "e8dcb8", "c8a050", "BLENDED BY ACCIDENT", "THE LAST BUS", "WHISKEY", 's'), ("f0e4cc", "7a3a10", "c87a2a", "AGED IN THE HOTPRESS", "BROWN PAPER BAG", "BRANDY", 's'), ("202a4a", "f0e8d0", "c0c8d8", "NAVY STRENGTH", "BAD WEATHER", "RUM", 'f') };
    static Rect2 LabelArt(int i) { var l = Labels[i]; return Art.Put("bottle label " + i, 188, 120, (p, W, H) =>
    {
        var ink = new Color(l.ink); var trim = new Color(l.trim); p.DrawRect(new Rect2(0, 0, W, H), new Color(l.ground)); p.DrawRect(new Rect2(4, 4, W - 8, H - 8), trim, false, 2.5f); p.DrawRect(new Rect2(8, 8, W - 16, H - 16), trim, false, 1); var f = l.f == 'f' ? Art.Fat : Art.Serif;
        void Line(Font k, string s, float y, int size) { while (size > 6 && Piece.Wide(k, s, size) > W - 28) size--; p.Text(k, s, W / 2, y, size, ink, .5f); }
        Line(Art.Serif, l.top, 25, 11); p.DrawRect(new Rect2(W * .2f, 32, W * .6f, 1.4f), trim); Line(f, l.name, 66, 30); p.DrawRect(new Rect2(W * .2f, 78, W * .6f, 1.4f), trim); Line(Art.Serif, l.foot, 100, 15); foreach (int s in new[] { -1, 1 }) p.DrawColoredPolygon(new Vector2[] { new(W / 2 + s * 74, 91), new(W / 2 + s * 78, 95), new(W / 2 + s * 74, 99), new(W / 2 + s * 70, 95) }, trim);
    }); }

    static float[] InCm(List<Vector2> l, float k = 1) { var a = new float[l.Count * 2]; for (int i = 0; i < l.Count; i++) { a[i * 2] = l[i].X * Cm * k; a[i * 2 + 1] = l[i].Y * Cm * k; } return a; }
    static float OutAt(List<Vector2> l, int from, float h) { for (int i = from; i + 1 < l.Count; i++) if (l[i + 1].Y >= h && l[i + 1].Y > l[i].Y) return Mathf.Lerp(l[i].X, l[i + 1].X, Math.Clamp((h - l[i].Y) / (l[i + 1].Y - l[i].Y), 0, 1)); return l[^1].X; }

    void RealBottle(float x, float y, float z)
    {
        int kind, sort, label, fill; do { kind = br.Next(Kinds.Length); sort = Kinds[kind].sorts[br.Next(Kinds[kind].sorts.Length)]; label = Kinds[kind].labels[br.Next(Kinds[kind].labels.Length)]; } while (sort == lastSort || lastLabels.Contains(label)); lastLabels.Enqueue(label); if (lastLabels.Count > 4) lastLabels.Dequeue(); do fill = br.Next(6); while (fill == lastFill); lastSort = sort; lastFill = fill; var (glass, drink, _, _) = Kinds[kind]; var s = Sorts[sort]; float big = Br(.96f, 1.05f), full = br.NextSingle(), face = Br(-.45f, .45f); int stop = br.Next(3), colour = br.Next(2); var art = LabelArt(label); Prop(x, y, z, l => Draw(l, x, y, z, s, glass, drink, label, art, (fill + full) / 6, big, face, stop, colour));
    }
    static void Draw(Lot q, float x, float y, float z, Sort s, Color glass, Color drink, int label, Rect2 art, float fill, float big, float face, int stop, int colour)
    {
        int Seg = Sides(q, 28); Kit K = q.K, B = q.G;
        // the glass, from the middle of the hollow under it round the heel, up the side and over the lip
        var o = new List<Vector2> { new(0, s.Punt), new(s.R * .35f, s.Punt * .82f), new(s.R * .62f, s.Punt * .35f), new(s.R * .76f, .04f), new(s.R * .84f, 0), new(s.R * .94f, .14f), new(s.R * .99f, .5f), new(s.R, 1) }; int side = o.Count - 1; o.Add(new(s.R, s.Shoulder));
        for (int i = 1; i <= 9; i++) { float t = i / 9f, k = s.Dome ? MathF.Pow(Math.Max(0, 1 - MathF.Pow(t, 2.1f)), .62f) : .5f + .5f * MathF.Cos(MathF.PI * t); if (s.Dome) k = Mathf.Lerp(k, .5f + .5f * MathF.Cos(MathF.PI * t), .3f); o.Add(new(s.NeckR + (s.R - s.NeckR) * k, Mathf.Lerp(s.Shoulder, s.Neck, t))); }
        float up = s.High - 1.7f; if (s.Bulb > 0) for (int i = 1; i < 6; i++) o.Add(new(s.NeckR + s.Bulb * MathF.Sin(MathF.PI * i / 6), Mathf.Lerp(s.Neck, up, i / 6f))); o.Add(new(s.NeckR, up)); o.Add(new(s.NeckR + .28f, up + .15f)); o.Add(new(s.NeckR + .34f, up + .45f)); o.Add(new(s.NeckR + .3f, up + .8f)); o.Add(new(s.NeckR + .05f, up + .95f)); o.Add(new(s.NeckR + .05f, s.High - .2f)); o.Add(new(s.NeckR - .1f, s.High)); o.Add(new(s.NeckR - .35f, s.High));
        B.Deep = h => { h /= Cm * big; return h < 2 ? Mathf.Lerp(1.5f, .32f, MathF.Sqrt(Math.Max(0, h / 2))) : h > s.Neck ? .42f : .32f; }; B.Turned(x, y, z, new M(0, glass, 0, .3f, 8), Seg, Rings(q, o, big)); B.Deep = null;
        // what's in it: the inside of the glass, up as far as there's any
        const float Wall = .34f; float low = s.Punt + .7f, most = Mathf.Lerp(s.Shoulder, s.Neck, .8f), top = Mathf.Lerp(low + 1.5f, most, fill); var d = new List<Vector2> { new(0, low), new(s.R * .5f, s.Punt * .55f + .7f), new(s.R * .84f, .95f), new(s.R - Wall - .08f, 1.3f), new(s.R - Wall, 1.9f) }; if (top > s.Shoulder) d.Add(new(s.R - Wall, s.Shoulder)); foreach (var e in o) if (e.Y > s.Shoulder + .01f && e.Y < top - .15f) d.Add(new(e.X - Wall, e.Y)); float rim = OutAt(o, side, top) - Wall; d.Add(new(rim, top)); d.Add(new(rim - .18f, top - .1f)); d.Add(new(0, top - .1f));
        q.Ale.Turned(x, y, z, new M(0, drink, .85f, s.R * big, 7), Seg, Rings(q, d, big));
        // paper: one to the front of it and a band round the neck; and what stops it
        K.Wrap(x, y, z, (s.R * big + .03f) * Cm, s.LabelLow * big * Cm, s.LabelHigh * big * Cm, face, Math.Min(3.6f, (s.LabelHigh - s.LabelLow) * 188 / 120 / s.R), art); var trim = Bare(Labels[label].trim, .1f);
        if (s.Bulb == 0) { float a = s.Neck + .8f, b = Math.Min(up - .4f, a + 2.4f); K.Turned(x, y, z, trim, Seg, InCm(new() { new(s.NeckR + .03f, a), new(s.NeckR + .03f, b) }, big)); }
        if (stop > 0) K.Turned(x, y, z, colour == 0 ? trim with { Gloss = .45f } : Bare("1a1816", .5f), Seg, InCm(new() { new(s.NeckR + .1f, s.High - .85f), new(s.NeckR + .16f, s.High - .75f), new(s.NeckR + .16f, s.High + .35f), new(s.NeckR + .04f, s.High + .5f), new(0, s.High + .5f) }, big));
        else { K.Turned(x, y, z, Bare("b08a58"), 16, InCm(new() { new(s.NeckR - .36f, s.High - .3f), new(s.NeckR - .36f, s.High + .5f) }, big)); K.Turned(x, y, z, Bare("2a1a10", .4f), Seg, InCm(new() { new(0, s.High + .45f), new(s.NeckR + .05f, s.High + .45f), new(s.NeckR + .12f, s.High + .6f), new(s.NeckR + .12f, s.High + 1.4f), new(s.NeckR, s.High + 1.6f), new(0, s.High + 1.6f) }, big)); }
    }

    // a glass: the outside, then over the rim and down the inside (Gloss .5: the shine only)
    static void Shell(Lot q, float x, float y, float z, int seg, Vector2[] outer, Vector2[] inner) { var g = q.G; float thick = inner[^1].Y; g.Deep = h => { h /= Cm; return h < thick ? 1.1f : .24f; }; g.Turned(x, y, z, new M(0, new Color(.95f, .975f, .965f), 1, .24f, 8), seg, Rings(q, new(outer))); g.Turned(x, y, z, new M(0, new Color(.95f, .975f, .965f), .5f, .24f, 8), seg, Rings(q, new(inner))); g.Deep = null; }
    // 20 oz: 15.2 cm high, 6 across the foot and 8.8 at the widest, 2.4 mm thick, 1.8 cm of glass in the bottom of it
    static readonly Vector2[] PintOut = { new(0, .25f), new(2.2f, .22f), new(2.55f, 0), new(2.85f, .05f), new(3, .35f), new(3, 1), new(2.98f, 2), new(3.06f, 3.4f), new(3.28f, 5), new(3.6f, 6.8f), new(3.92f, 8.6f), new(4.18f, 10.2f), new(4.34f, 11.6f), new(4.4f, 12.8f), new(4.37f, 14), new(4.3f, 15.05f) };
    static readonly Vector2[] PintIn = { new(4.3f, 15.05f), new(4.25f, 15.17f), new(4.17f, 15.2f), new(4.09f, 15.15f), new(4.06f, 15.03f), new(4.13f, 14), new(4.16f, 12.8f), new(4.1f, 11.6f), new(3.94f, 10.2f), new(3.68f, 8.6f), new(3.36f, 6.8f), new(3.04f, 5), new(2.82f, 3.4f), new(2.7f, 2.5f), new(2.3f, 2), new(1.4f, 1.82f), new(0, 1.8f) };
    static float PintAt(float h) { for (int i = PintIn.Length - 1; i > 0; i--) if (PintIn[i - 1].Y >= h) return Mathf.Lerp(PintIn[i].X, PintIn[i - 1].X, Math.Clamp((h - PintIn[i].Y) / Math.Max(.01f, PintIn[i - 1].Y - PintIn[i].Y), 0, 1)); return 4.06f; }
    /// a pint, in lots: head and stout, the glass, and lager
    public static void RealPint(Lot q, float x, float y, float z, float full, bool lager)
    {
        int Seg = Sides(q, 40); Kit k = q.K, dr = q.Ale; Shell(q, x, y, z, Seg, PintOut, PintIn); float head = full > .3f ? lager ? 1.1f : 1.7f : 0, top = full > .95f ? 15.05f : 2.4f + 12.2f * full, beer = top - head; const float Off = .05f;
        var d = new List<Vector2> { new(0, 1.86f), new(1.4f, 1.88f), new(2.25f, 2.06f), new(2.62f, 2.5f) }; foreach (float h in new[] { 3.4f, 5, 6.8f, 8.6f, 10.2f, 11.6f, 12.8f }) if (h < beer - .2f) d.Add(new(PintAt(h) - Off, h)); d.Add(new(PintAt(beer) - Off, beer)); if (head == 0) d.Add(new(0, beer)); if (lager) dr.Turned(x, y, z, new M(0, new Color(.985f, .925f, .60f), .8f, 3.6f, 7), Seg, Rings(q, d)); else k.Turned(x, y, z, Bare("0e0604", .85f), Seg, Rings(q, d));
        if (head == 0) return; float e = PintAt(top) - Off, dome = full > .95f ? .55f : .06f; k.Turned(x, y, z, Bare(lager ? "f3ead2" : "e6d8b8"), Seg, Rings(q, new() { new(PintAt(beer) - Off, beer), new(PintAt((beer + top) / 2) - Off, (beer + top) / 2), new(e, top - .08f), new(e - .12f, top + dome * .25f), new(e * .86f, top + dome * .62f), new(e * .6f, top + dome * .9f), new(e * .3f, top + dome), new(0, top + dome) }));
    }
    static readonly Vector2[] TumblerOut = { new(0, .2f), new(2.6f, .16f), new(3.1f, 0), new(3.5f, .08f), new(3.68f, .5f), new(3.72f, 1.4f), new(3.9f, 5), new(4.05f, 8.4f) }, TumblerIn = { new(4.05f, 8.4f), new(4, 8.54f), new(3.9f, 8.58f), new(3.8f, 8.52f), new(3.77f, 8.38f), new(3.62f, 5), new(3.45f, 2.2f), new(3.1f, 1.7f), new(2, 1.52f), new(0, 1.5f) };
    static void RealTumbler(Lot q, float x, float y, float z) { Shell(q, x, y, z, Sides(q, 36), TumblerOut, TumblerIn); q.Ale.Turned(x, y, z, new M(0, new Color(.96f, .85f, .52f), .85f, 3.4f, 7), Sides(q, 36), Rings(q, new() { new(0, 1.56f), new(2, 1.58f), new(3.02f, 1.75f), new(3.4f, 2.25f), new(3.46f, 3.4f), new(3.3f, 3.32f), new(0, 3.32f) })); }
    // a handle of brass or chrome, and a collar on it that says which beer
    // ---- the taps: four badges on one chrome foot, made in Blender (tools/pub-taps.py), and what's printed (tools/pub-prints.mjs: badges, a row of squares; mats, two; strips for the handles)
    static (float[] v, int[] f)[][] taps, walls, hearth; static readonly object tapGate = new();
    static (float[] v, int[] f)[][] Taps(byte[] packed)
    {
        lock (tapGate) return taps ??= Made(packed ?? Godot.FileAccess.GetFileAsBytes("res://data/pub-taps.gz"), 2);
    }
    /// what Blender made, near and far one after another: six stuffs to each
    static (float[] v, int[] f)[][] Made(byte[] packed, int many)
    {
        using var z = new System.IO.Compression.GZipStream(new System.IO.MemoryStream(packed), System.IO.Compression.CompressionMode.Decompress); using var r = new System.IO.BinaryReader(z); var all = new (float[], int[])[many][]; for (int k = 0; k < many; k++) { all[k] = new (float[], int[])[6]; for (int i = 0; i < 6; i++) { var v = new float[r.ReadInt32() * 8]; var f = new int[r.ReadInt32()]; for (int j = 0; j < v.Length; j++) v[j] = r.ReadSingle(); for (int j = 0; j < f.Length; j++) f[j] = r.ReadInt32(); all[k][i] = (v, f); } } return all;
    }
    static readonly M[] TapStuff = { Chrome, Bare("0c0b0b", .7f), Bare("ebe6da", .7f), Bare("e6dfcf", .05f), Of(100 + Photo.Handle + Photo.Bare, "c67a50", .84f), Of(100 + Photo.Handle + Photo.Bare, "9b9fa3", .7f) };
    static Rect2 Square(int x, int y) => new(x / 4f, y / 4f, .25f, .25f); static Rect2 Strip(int i) => new((i * 128 + 2) / 2048f, 1538 / 2048f, 124 / 2048f, 508 / 2048f);
    static void RealTaps(Lot q)
    {
        var parts = Taps(null)[q.Fine ? 0 : 1]; for (int i = 0; i < parts.Length; i++) q.K.Model(parts[i].v, parts[i].f, TapStuff[i]);
        const float Y = 4.2f, Top = Y + 1.4f; for (int i = 0; i < 4; i++) { float z = (1.5f - i) * 2.1f; q.Print.Round(new(.85f, Y, z), Vector3.Forward, Vector3.Up, Square(i, 0), .755f, Sides(q, 40), new M(0, Colors.White, .85f, .42f, 4), (.4f, a => .02f), (.75f, a => 0)); }
        q.Print.Card(.306f, Top + 1.5f, 3.15f, .4f, 1.6f, 0, Strip(0), 0, .7f); q.Print.Wrap(.1f, Top, 1.05f, .315f, .5f, 2.1f, 0, 1.27f, Strip(1), .7f); q.Print.Card(.206f, Top + 1.85f, -3.15f, .34f, 1.36f, 0, Strip(3), 0, .7f);
    }
    // ---- what hangs on the walls and from the ceiling: made in Blender (tools/pub-walls.py), and what's in the frames and on the clock (tools/pub-wall-art.mjs) and on the telly (tools/pub-telly.py)
    static (float[] v, int[] f)[][] Walls(byte[] packed) { lock (tapGate) return walls ??= Made(packed ?? Godot.FileAccess.GetFileAsBytes("res://data/pub-walls.gz"), 16); }
    const int AClock = 4, ATelly = 5, ALamp = 6, ASconce = 7, Lit = 4;
    static readonly M[] WallStuff = { Of(100 + Photo.Handle + Photo.Bare, "a58448", .6f), Of(Stuff.Wood, "3a1c0e", .85f), Of(100 + Photo.Handle + Photo.Bare, "b98a42", .8f), Bare("0b0b0c", .72f), Of(100 + Photo.None, "ffdca8", .9f, .95f, 8), Of(100 + Photo.None, "ff2a18", .3f, 3) };
    /// one of them, where K stands. The lit glass throws no shadow: the light's inside it
    static void Fitting(Lot q, int which, float size = 1) => Put(q, Walls(null)[which * 2 + (q.Fine ? 0 : 1)], WallStuff, size, Lit);
    static void Put(Lot q, (float[] v, int[] f)[] parts, M[] stuff, float size = 1, int lit = -1) { for (int i = 0; i < parts.Length; i++) { if (parts[i].f.Length == 0 || stuff[i] == default || q.Dark && i == lit) continue; var v = parts[i].v; if (size != 1) { v = (float[])v.Clone(); for (int j = 0; j < v.Length; j++) if (j % 8 is < 3 or > 5) v[j] *= size; } q.K.Model(v, parts[i].f, stuff[i]); } }
    static Rect2 OnWalls(float x, float y, float w, float h) => new((x + 1.5f) / 2048, (y + 1.5f) / 2048, (w - 3) / 2048, (h - 3) / 2048);
    /// what's in each frame, and how big it is: Donegal, all four of them
    static readonly (Rect2 art, float w, float h)[] Framed = { (OnWalls(0, 0, 696, 1000), 10.8f, 15.5f), (OnWalls(700, 0, 696, 1000), 11.6f, 15.5f), (OnWalls(0, 1004, 1016, 760), 17.4f, 13), (OnWalls(1024, 1004, 1016, 760), 13.4f, 10) };
    static void RealPic(Lot q, int k) { Fitting(q, k); if (q.Dark) return; var (art, w, h) = Framed[k]; q.Hung.Card(.45f, 0, 0, w + .1f, h + .1f, 0, art, 0, .8f); q.Hung.Card(1.34f, -h / 2 - 1.02f, 0, 7.5f, .99f, 0, OnWalls(k * 504, 1772, 500, 66), 0, .6f); }
    static void RealClock(Lot q) { Fitting(q, AClock); if (!q.Dark) q.Hung.Round(new(1, 0, 0), Vector3.Forward, Vector3.Up, OnWalls(1404, 0, 640, 640), 4.2f, Sides(q, 48), new M(0, new Color(.97f, .98f, 1), .85f, .2f, 4), (4.2f, a => 0)); }
    static void RealTelly(Lot q, float w) { float s = w / 30; Fitting(q, ATelly, s); if (q.Dark) return; q.Match.Tip(4 * s, 0, 0, Vector3.Back, -.14f); q.Match.Pane(.86f * s, -.06f * s, 0, 29.2f * s, 16.5f * s, 0, 7, Colors.White, 1.15f); q.Match.Back(); }
    // ---- the windows, the fireplace and the ashtrays (tools/pub-hearth.py), the street outside (tools/pub-street.py, tools/pub-panes.mjs) and the flames (tools/pub-fire.py)
    static (float[] v, int[] f)[][] Hearth(byte[] packed) { lock (tapGate) return hearth ??= Made(packed ?? Godot.FileAccess.GetFileAsBytes("res://data/pub-hearth.gz"), 6); }
    static readonly M Polished = Of(100 + Photo.Handle + Photo.Bare, "b98a42", .8f);
    static readonly M[] WindowStuff = { Bare("e6dfcd", .72f), Polished, Bare("0c0b0a", .1f), default, default, default }, HearthStuff = { Bare("0d0d0e", .5f), Polished, Of(Stuff.Wood, "3a1c0e", .8f), Of(100 + Photo.None, "0a0706", .1f, 1, 10), Bare("0b0a0a", .55f), default }, TrayStuff = { default, default, Bare("5a5651"), Bare("b48a5e", .12f), Bare("ddd8cb", .1f), Bare("37332f") };
    static Rect2 Etched(int k) => new((k * 683 + 1) / 2048f, 1367 / 2048f, 680 / 2048f, 282 / 2048f);
    /// a sash window, 27 by 24. etched: 0 the pub's name, 1 nothing written, 2 the snug
    static void RealWindow(Lot q, int etched) { Put(q, Hearth(null)[q.Fine ? 0 : 1], WindowStuff); if (q.Dark) return; void Glass(float x, float y0, float y1, Rect2 art) => q.Panes.Card(x, (y0 + y1) / 2, 0, 24.8f, y1 - y0, 0, art, 1, .9f, 9); Glass(.32f, 12.4f, 23, new(.02f, 1700 / 2048f, .02f, .02f)); Glass(.74f, 1.6f, 11.9f, Etched(etched)); }
    /// what's in and about the fireplace: iron front, basket, coals, shelf, fender, scuttle. The brick is the room's own
    static void RealHearth(Lot q) { Put(q, Hearth(null)[q.Fine ? 2 : 3], HearthStuff, 1, 3); if (!q.Dark) q.Flames.Card(4.1f, 10.6f, 0, FlameWide, 12, 0, new(0, 0, 1, 1), 1, 0, 0); }
    public const float FlameWide = 11;
    static void RealTray(Lot q, float x, float y, float z, float turn) { var parts = Hearth(null)[q.Fine ? 4 : 5]; foreach (var k in new[] { q.K, q.G }) k.Tip(x, y, z, Vector3.Up, turn); Put(q, parts, TrayStuff); for (int i = 0; i < 2; i++) q.G.Model(parts[i].v, parts[i].f, new M(0, new Color(.95f, .975f, .965f), i == 0 ? 1 : .5f, i == 0 ? .9f : .3f, 8)); q.K.Back(); q.G.Back(); }
    // a beer mat: 94 mm across and 1.4 thick, a bit curled. written: for a pint, that leaves the edge of it to be read
    readonly Random mats = new(31); int lastMat = -1;
    void RealMat(float x, float y, float z, bool written) { int k; do k = written ? mats.Next(5) : 5 + mats.Next(3); while (k == lastMat); lastMat = k; float turn = mats.NextSingle() * MathF.Tau, curl = mats.NextSingle() * .07f, way = mats.NextSingle() * 6; Prop(x, y, z, q => { var u = new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn)); var v = Vector3.Up.Cross(u); var o = new Vector3(x, y, z); float Up(float a) => (.14f + curl * (1 + MathF.Cos(2 * a + way)) / 2) * Cm; int n = Sides(q, 44); var m = new M(0, Colors.White, 0, 0, 4); q.Print.Round(o, u, v, Square(k % 4, 1 + k / 4), 5.01f * Cm, n, m, (3.4f * Cm, a => .14f * Cm), (4.6f * Cm, Up), (4.7f * Cm, a => Up(a) - .03f * Cm)); q.K.Turned(x, y, z, Bare("b9ab8c"), n, 4.68f * Cm, 0, 4.7f * Cm, .11f * Cm); }); }
}
