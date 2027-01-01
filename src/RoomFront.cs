using Godot;
using System;
using System.Collections.Generic;
using Inn = Room; // (Main has a Room() of its own)

/// The fronts, in the street: a shop front put over the wall of a house that's there already, with a name on it, lit windows and a door that says it can be gone in at. Where each one goes is in Found below,
/// written there by --fronts, which reads what's drawn (how high the wall is) as well as what's bumped into. A place with nothing in Found gets the best wall that can be had without that, every time the game starts
public partial class Main
{
    /// where the middle of the front is, which way it looks, and how wide it can be
    record struct Wall(double X, double Y, double A, double L, double? Door = null) { /* where along it the door is */ public double Dz => Door ?? DoorAt(L); }
    readonly Dictionary<string, Wall> walls_ = new(); readonly List<(Spot s, OmniLight3D l, Node3D n)> fronts = new();

    void FrontsFind()
    {
        var used = new HashSet<(double, double)>(); foreach (var p in Inn.Places) if (Found.TryGetValue(p.id, out var w)) { walls_[p.id] = w; used.Add((Math.Round(w.X / 60), Math.Round(w.Y / 60))); }
        foreach (var p in Inn.Places)
        {
            if (!walls_.TryGetValue(p.id, out var w)) { var l = Sides(p.x, p.y, 1500); foreach (var (q, _) in l) if (used.Add((Math.Round(q.X / 60), Math.Round(q.Y / 60)))) { w = q; break; } if (w.L == 0) { GD.Print($"no wall for {p.id}"); continue; } walls_[p.id] = w; }
            double ca = Math.Cos(w.A), sa = Math.Sin(w.A), z = w.Dz, x = w.X + ca * 14 - sa * z, y = w.Y + sa * 14 + ca * z; Push(ref x, ref y, 7.5, false); spots.Add(new Spot { Id = p.id, Kind = p.kind, Name = p.name, Town = p.town, X = x, Y = y, Face = w.A + Math.PI, Inside = true }); if (p.id == "dermies") DermieFence(w); if (p.id == "veils") VeilYard(w);
        }
    }
    static readonly Wall TuneWall = new(7003.2, -8658.7, -2.9208, 112);
    static double DoorAt(double l) => Math.Min(l, 84) * .5 - 15;
    /// the walls about there that would take a front, the best first: long enough, looking on to a road that isn't at the very foot of them, nothing before them, and near enough level
    List<(Wall w, double bad)> Sides(double x, double y, double far, Func<Wall, double> more = null)
    {
        var had = new HashSet<Feel.Box>(); var l = new List<(Wall, double)>(); for (double a = -far; a <= far; a += 200) for (double b = -far; b <= far; b += 200) foreach (var o in feel.BoxesBy(x + a, y + b)) if (!o.Low && had.Add(o)) for (int s = 0; s < 4; s++)
        {
            double an = o.A + s * HalfPi, deep = s % 2 == 0 ? o.W : o.H, len = s % 2 == 0 ? o.H : o.W, c = Math.Cos(an), q = Math.Sin(an), X = o.X + c * deep / 2, Y = o.Y + q * deep / 2; if (len < 66 || deep < 30 || Far(X, Y, x, y) > far) continue; double half = Math.Min(len, 84) / 2 - 2, road = -1; bool ok = true; int at = 0; double lo = 1e9, hi = -1e9;
            for (double u = -half; u <= half && ok; u += half / 4) for (double v = 7; v < 34; v += 8) { double px_ = X + c * v - q * u, py_ = Y + q * v + c * u; if (feel.Inside(px_, py_, 5) || feel.Wet(px_, py_, 6)) { ok = false; break; } if (v < 16) { double g = feel.Ground(px_, py_); lo = Math.Min(lo, g); hi = Math.Max(hi, g); if (feel.OnCars(px_, py_, -4)) at++; if (feel.OnCars(px_, py_, -26)) { ok = false; break; } } foreach (var t0 in feel.TreesBy(px_, py_)) if (Far(t0.X, t0.Y, px_, py_) < t0.Trunk + 6) ok = false; }
            if (!ok) continue; for (double v = 10; v < 260; v += 6) if (feel.OnCars(X + c * v, Y + q * v, 0) || feel.Edge(X + c * v, Y + q * v) < 0) { road = v; break; } else if (feel.Inside(X + c * v, Y + q * v, 1)) break; if (road < 0 || hi - lo > 11) continue; var w = new Wall(X, Y, an, len); double bad = Far(X, Y, x, y) / 100 + Math.Abs(road - 45) / 14 + (hi - lo) * 1.1 + (len < 84 ? 4 : 0) + Math.Min(at, 4) * 2; l.Add((w, bad + (more?.Invoke(w) ?? 0)));
        }
        l.Sort((a, b) => a.Item2.CompareTo(b.Item2)); return l;
    }
    /// --fronts (or --fronts=pub_derry: a couple of dozen for the one place): the best walls near each place wished for, with how high what's drawn there goes, ready to be put in Found
    void FrontsTell()
    {
        var s = new Solid(feel, ProjectSettings.GlobalizePath("res://data/valley/")); var used = new HashSet<(double, double)>(); foreach (var p in Inn.Places)
        {
            if (args["fronts"] is { Length: > 0 } one_ && one_ != p.id) continue; bool lots = args["fronts"] != ""; var l = Sides(p.x, p.y, 2200); if (l.Count > 60) l.RemoveRange(60, l.Count - 60); var tall = s.Walls(l.ConvertAll(q => (q.w.X, q.w.Y, q.w.A, Math.Min(q.w.L, 84)))); var m = new List<(Wall w, double bad, double h, double off)>(); for (int i = 0; i < l.Count; i++) m.Add((l[i].w, l[i].bad + Math.Max(0, 44 - tall[i].h) * .9 + Math.Abs(tall[i].off) * 2.5 + (1 - tall[i].full) * 40 + tall[i].stuck * 5, tall[i].h, tall[i].off)); m.Sort((a, b) => a.bad.CompareTo(b.bad)); bool one = false; int n = 0;
            foreach (var (w, bad, h, off) in m) { bool take = !one && used.Add((Math.Round(w.X / 60), Math.Round(w.Y / 60))); if (take || lots) { one = true; GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"        [\"{p.id}\"] = new({w.X + Math.Cos(w.A) * off:0.0}, {w.Y + Math.Sin(w.A) * off:0.0}, {CarSim.WrapA(w.A):0.0000}, {w.L:0}),   // wall {h:0} high, drawn {off:0.0} out, bad {bad:0.0}")); } if (n++ > (lots ? 24 : 3) && one) break; }
        }
    }

    void FrontsMake(Texture2DArray sheet)
    {
        frontMat = new ShaderMaterial { Shader = world.Sh("room") }; frontMat.SetShaderParameter("stuff", sheet); frontMat.SetShaderParameter("box", Vector4.Zero); int no = 0; foreach (var p in Inn.Places)
        {
            if (!walls_.TryGetValue(p.id, out var w)) continue; var k = new Kit(); float L = (float)Math.Min(w.L, 84); double g = feel.Ground(w.X + Math.Cos(w.A) * 8, w.Y + Math.Sin(w.A) * 8), low = g, high = g; for (double u = -L / 2; u <= L / 2; u += L / 8) { double h = feel.Ground(w.X + Math.Cos(w.A) * 7 - Math.Sin(w.A) * u, w.Y + Math.Sin(w.A) * 7 + Math.Cos(w.A) * u); low = Math.Min(low, h); high = Math.Max(high, h); } double dz = w.Dz, gd = feel.Ground(w.X + Math.Cos(w.A) * 7 - Math.Sin(w.A) * dz, w.Y + Math.Sin(w.A) * 7 + Math.Cos(w.A) * dz); if (p.id == "dermies") { DermieFront(k, (float)dz, (float)(gd - low) + 8, no++); DermieGarden(k, w, gd); } else if (p.id == "veils") VeilFront(k, w, gd, (float)(gd - low) + 8); else { Front(k, p.kind, p.name, p.style, p.paint, p.trim, L, (float)dz, (float)(gd - low) + 6, no++); Flags(k, w, L, gd); }
            var n = new Node3D { Transform = new Transform3D(new Basis(Vector3.Up, (float)-w.A), new Vector3((float)w.X, (float)gd, (float)w.Y)) }; root.AddChild(n); n.AddChild(new MeshInstance3D { Mesh = k.Mesh(), MaterialOverride = frontMat, VisibilityRangeEnd = 420 }); var l = new OmniLight3D { LightColor = new Color(1, .8f, .52f), OmniRange = 9, LightEnergy = 1.6f, Visible = false, DistanceFadeEnabled = true, DistanceFadeBegin = 60, DistanceFadeLength = 20, Position = P(w.X + Math.Cos(w.A) * 13 - Math.Sin(w.A) * dz * .4, gd + 33, w.Y + Math.Sin(w.A) * 13 + Math.Cos(w.A) * dz * .4) }; AddChild(l); fronts.Add((SpotOf(p.id), l, n));
        }
        YardsMake(); TunePlace();
    }
    // where there's only grass before it, flags are laid out to the path, over whatever the ground does, and nothing grows through them
    void Flags(Kit k, Wall w, float L, double gd)
    {
        double c = Math.Cos(w.A), s = Math.Sin(w.A); (double x, double y) At(double v, double u) => (w.X + c * v - s * u, w.Y + s * v + c * u); bool Paved(double v, double u) { var (x, y) = At(v, u); return feel.OnSide(x, y, 4) || feel.Edge(x, y) < 6; } int green = 0; for (int i = -2; i <= 2; i++) { var (x, y) = At(14, i * L / 5); if (!feel.Bare(x, y) && !Paved(14, i * L / 5)) green++; } if (green < 2) return; var m = Kit.Of(Stuff.Flags, "b4ab9a", .15f); const int N = 10; float du = (L + 2) / N; const float dv = 5; float far = 0;
        Vector3 P(float v, float u) { var (x, y) = At(v, u); return new(v, (float)(feel.Ground(x, y) - gd) + .4f, u); } for (int j = 0; j < 9; j++) for (int i = 0; i < N; i++) { float v = 1 + j * dv, u = -L / 2 - 1 + i * du; if (j > 3 && Paved(v, u + du / 2)) continue; far = Math.Max(far, v + dv); var a = P(v, u); var b = P(v + dv, u); var d = P(v + dv, u + du); var e = P(v, u + du); k.Quad(a, b, d, e, (e - a).Cross(b - a).Normalized(), m, new(a.X / 42, a.Z / 42), new(b.X / 42, b.Z / 42), new(d.X / 42, d.Z / 42), new(e.X / 42, e.Z / 42)); }
        for (float u = -L / 2 + 8; u < L / 2; u += 16) { var (ax, ay) = At(4, u); var (bx, by) = At(far - 6, u); feel.Flag(ax, ay, bx, by, 14); }
    }
    float frontDusk = -1; void Fronts(double dt) { float n = Mathf.Clamp(night, 0, 1), k = .35f + .65f * n; if (Math.Abs(k - frontDusk) < .004f) return; frontDusk = k; frontMat.SetShaderParameter("dusk", k); frontMat.SetShaderParameter("day", new Vector3(.5f, .55f, .62f) * (1 - n)); foreach (var (_, l, _) in fronts) { l.Visible = n > .25f; l.LightEnergy = 1.6f * n; } }

    // x comes out into the street, z goes along it, 0 the ground at the door. deep: how far down it has to go to meet the ground at its lowest
    static void Front(Kit k, string kind, string name, int style, string paint, string trim, float L, float dz, float deep, int no)
    {
        const float H = 41, sill = 12; var body = Kit.Of(Stuff.Paint, paint, .45f); var dark = body with { C = body.C * .55f }; var gold = Kit.Of(Stuff.Paint, trim, .4f); var wood = Kit.Of(Stuff.Wood, "5a3018", .5f); bool plain = kind is "home" or "garda" or "bingo"; float h2 = L / 2, d0 = dz - 11, d1 = dz + 11; Rect2 W(string id, int w, int h, string g, string rim, params (string, float, string, char)[] l) => Art.Words(id, w, h, g, rim, l);
        // the back of it, against the wall, and down to the lowest of the ground
        k.Box(.6f, -deep, 0, 2.2f, H + deep, L, plain ? Kit.Of(Stuff.Plaster, kind == "garda" ? "d8dcd8" : kind == "home" ? "efe6d2" : "e4d4b4", .1f) : dark, 0, .2f); k.Box(1.4f, -deep, 0, 3.2f, deep + 1, L + .6f, Kit.Of(Stuff.Stone, "8a8478", .15f), 0, .3f);
        // posts, and the stall under the windows
        void Post(float z, float w) { k.Box(2.3f, 0, z, 2.2f, H, w, body, 0, .3f); k.Box(2.8f, 0, z, 2.6f, 4, w + .8f, body, 0, .3f); k.Box(3.5f, 6, z, .5f, H - 12, w * .5f, gold with { C = body.C * 1.25f }, 0, .2f); k.Box(2.9f, H - 4.4f, z, 2.8f, 1.2f, w + 1, gold, 0, .3f); k.Box(3.2f, H - 3.2f, z, 3.4f, 3.4f, w + .6f, body, 0, .5f); }
        Post(-h2 + 1.8f, 3.6f); Post(h2 - 1.8f, 3.6f); if (d0 > -h2 + 8) Post(d0 - 1.6f, 3); if (d1 < h2 - 7) Post(d1 + 1.6f, 3);
        // the windows: lit from inside, a sight of who's in, and what's on
        void Pane(float a, float b, int s) { float w = b - a, m = (a + b) / 2; if (w < 8) return; k.Box(1.9f, 0, m, 1.6f, sill, w, body, 0, .2f); int n = Math.Max(1, (int)(w / 14)); for (int i = 0; i < n; i++) k.Box(2.7f, 2, a + (i + .5f) * w / n, .5f, sill - 4, w / n - 2.4f, body with { C = body.C * 1.3f }, 0, .2f); k.Box(2.7f, sill - .8f, m, 3.4f, 1.5f, w, gold, 0, .4f); k.Card(2, sill + 11, m, w, H - 9.4f - sill - 2, 0, Art.Glimpse(kind, no * 5 + s), 1.55f, .75f, 6); for (int i = 0; i <= n; i++) k.Box(2.3f, sill, a + i * w / n, 1, H - 9 - sill, .9f, gold, 0, .2f); k.Box(2.3f, H - 15.5f, m, 1, .8f, w, gold, 0, .2f); k.Box(2.3f, H - 9.6f, m, 1, 1, w, gold, 0, .2f); if (s == 0) { var (one, two) = Boast(kind, style); k.Card(3.05f, sill + 4.6f, m, Math.Min(w - 3, 24), 6.4f, 0, W($"boast {kind} {style}", 260, 70, "101410", trim, (one, .36f, trim, 'f'), (two, .24f, "ffffff", 'h')), .5f, .3f, 6); } }
        Pane(-h2 + 3.6f, d0 > -h2 + 8 ? d0 - 3 : d0, 0); Pane(d1 < h2 - 7 ? d1 + 3 : d1, h2 - 3.6f, 1);
        // the door: panelled, a lit pane in the top of it, a step, a mat, and a sign over it that's never off
        k.Box(1.5f, -deep, dz, 9, deep + .9f, 23, Kit.Of(Stuff.Stone, "a49a88", .2f), 0, .4f); k.Box(4, .9f, dz, 5, .25f, 13, Kit.Of(Stuff.Cloth, "3a3026", .05f)); foreach (int s in new[] { -1, 1 }) k.Box(2.4f, .8f, dz + s * 10.4f, 2.6f, 31.5f, 1.8f, gold, 0, .4f); k.Box(1.9f, .9f, dz, 1.2f, 30, 19.4f, Kit.Of(Stuff.Wood, kind == "garda" ? "1c3a7c" : kind == "post" ? "1c6a3a" : "7a2f1c", .6f)); foreach (int s in new[] { -1, 1 }) { k.Box(2.6f, 3, dz + s * 4.6f, .7f, 9.6f, 7, Kit.Of(Stuff.Wood, "8a4a28", .6f), 0, .3f); k.Card(2.65f, 21.4f, dz + s * 4.6f, 7, 14.4f, 0, Art.Glimpse(kind, no * 5 + 3), 1.9f, .8f, 6); k.Box(2.8f, 14, dz + s * 4.6f, .8f, .8f, 7.6f, Inn.Brass); k.Box(3, 12, dz + s * 1, .9f, 6, .7f, Inn.Brass); } k.Box(2.8f, 1.6f, dz, .8f, 28.6f, .7f, gold); k.Card(2.9f, 33.2f, dz, 18.6f, 3.6f, 0, W(kind == "club" ? "come svet" : kind == "home" ? "come home" : kind == "garda" ? "come garda" : "come on in", 230, 46, "0f2a14", null, (kind == "club" ? "ГУРНИ · PUSH" : kind == "home" ? "HOME. MIND THE STEP" : kind == "garda" ? "WALK IN. TRY WALKIN' OUT" : "OSCAILTE · COME ON IN", .6f, "9affa8", 'b')), 2.1f, .3f, 6);
        // the name, across the whole of it, with a cornice over and lamps leaning out to light it
        k.Box(2.7f, H - .8f, 0, 3.4f, 10.4f, L, body, 0, .5f); k.Box(3.6f, H + 9.2f, 0, 6, 1.8f, L + 2.4f, body, 0, .7f); k.Box(3.2f, H + 8, 0, 4.6f, 1.4f, L + 1, gold, 0, .5f); k.Box(3.2f, H - 1.6f, 0, 4.2f, 1, L + .6f, gold, 0, .4f); float nw = L - 5; k.Card(4.5f, H + 3.6f, 0, nw, 8, 0, W("sign " + name + kind, (int)(nw * 9), 72, paint, null, (name, .74f, trim, kind is "pub" or "shop" or "home" ? 's' : 'f')), .55f, .3f, 6); for (float z = -L / 2 + 10; z < L / 2 - 5; z += (L - 20) / 3) { k.Pipe(.35f, Inn.Brass, 6, new(4, H + 10.6f, z), new(7, H + 13.4f, z), new(10.4f, H + 12.6f, z)); k.Tip(10.6f, H + 10.4f, z, Vector3.Back, -.35f); k.Turned(0, 0, 0, Kit.Of(Stuff.Metal, "1f4a34", .5f), 12, 2.6f, 0, 1.2f, 2, .6f, 2.8f); k.Turned(0, .1f, 0, Kit.Of(0, "fff0c8", .1f, 2.4f, 5), 12, 2.4f, 0, 1.1f, 1.6f); k.Back(); }
        // hung out over the path, to be seen from down the street
        float hz = -h2 + 2; k.Pipe(.45f, Inn.Iron, 6, new(1, 34, hz), new(17, 34, hz)); k.Pipe(.3f, Inn.Iron, 5, new(1, 29, hz), new(6, 32, hz), new(12, 34, hz)); foreach (float x in new[] { 6f, 15 }) k.Pipe(.2f, Inn.Iron, 4, new(x, 34, hz), new(x, 32.6f, hz)); k.Box(10.5f, 21, hz, 13, 11.6f, 1.1f, gold, 0, .5f); foreach (int s in new[] { -1, 1 }) k.Card(10.5f, 26.8f, hz + s * .62f, 12, 10.6f, s * HalfPi, Hung(kind, paint, trim), .9f, .4f, 6);
        if (kind == "garda") { k.Pipe(.5f, Inn.Iron, 6, new(3, 37, d1 + 3.4f), new(8, 37, d1 + 3.4f)); k.Ball(8, 34.4f, d1 + 3.4f, 2.5f, Kit.Of(0, "3a78ff", .6f, 2.6f, 5), 12); } if (kind is "pub" or "home" or "shop") foreach (float z in new[] { d0 - 6, -h2 + 10 }) { k.Turned(7, -deep, z, Kit.Of(Stuff.Quarry, "a8583a", .2f), 12, 2, 0, 2.6f, deep + 4.6f, 2.8f, deep + 5, 2.2f, deep + 5); var r = new Random(no + (int)z); for (int i = 0; i < 16; i++) k.Ball(7 + (r.NextSingle() - .5f) * 4.4f, 5.4f + r.NextSingle() * 3.6f, z + (r.NextSingle() - .5f) * 4.4f, .7f + r.NextSingle() * .5f, Kit.Of(0, i % 3 == 0 ? new[] { "e8405a", "ffd84a", "f0f0f0", "c050c0" }[r.Next(4)] : "2f6a2a", .2f), 6); }
    }
    static (string, string) Boast(string kind, int s) => kind switch { "club" => ("КАФА · РАКИЈА · СОБЕ", "ring bell"), "pub" => s switch { 0 => ("MUSIC, IF YE CAN CALL IT THAT", "Fridays, or till he falls"), 1 => ("STOUT · TAY · ABUSE", "no phones, no poets"), 2 => ("FRESH CATCH: A COLD", "families warned"), 3 => ("POOL · DARTS · REGRET", "carvery, if ye carve it"), _ => ("COCKTAILS (STOUT, WI' AN UMBRELLA)", "smart dress. or a shirt") }, "chipper" => ("CHIPS TILL LATE", "salad till never"), "shop" => ("SALE", "most of it was ours"), "post" => ("STAMPS · PENSIONS · NEWS", "mostly other people's"), "bookies" => ("BIG WINS INSIDE", "none so far"), "guns" => ("RODS · WELLIES · BANGS", "it was a sheep, Barney"), "garda" => ("DEZZIE: WE KNOW IT'S YOU", "come in and save us the diesel"), "bingo" => ("BINGO THE NIGHT", "and every night, God help us"), _ => ("NO HAWKERS, NO BAILIFFS", "NO DEPARTMENT O' PENSIONS") };
    static Rect2 Hung(string kind, string paint, string trim) => Art.Put("hung " + kind + paint, 150, 132, (p, w, h) => { p.DrawRect(new Rect2(0, 0, w, h), new Color(paint)); p.DrawRect(new Rect2(5, 5, w - 10, h - 10), new Color(trim), false, 5); p.Pic("at_" + kind, w / 2, h / 2 - 10, 42); p.Text(Piece.Bold, kind switch { "pub" => "BAR", "chipper" => "CHIPS", "post" => "POST", "guns" => "GUNS", "garda" => "GARDA", "bookies" => "BETS", "bingo" => "BINGO", "club" => "СОБЕ", "home" => "HOME", _ => "SHOP" }, w / 2, h - 13, 23, new Color(trim), .5f); });
}

public static partial class Stamp
{
    /// the kinds of place, for the maps and the signs
    public static readonly string[] Kinds = { "pub", "chipper", "shop", "post", "bookies", "guns", "garda", "bingo", "home", "boat", "fish", "drum", "club" };
    static void Places(Action<string, int, (Far, Color)[]> S)
    {
        void P(string k, Color ground, params (Far, Color)[] l) { var a = new List<(Far, Color)> { (Disc(0, 0, .97f), Ink), (Disc(0, 0, .86f), Cream), (Disc(0, 0, .78f), ground) }; a.AddRange(l); S("at_" + k, 160, a.ToArray()); } var white = new Color("fbf6e8"); var stout = new Color("1c0c06");
        P("club", new Color("4a4c44"), (Or(But(Disc(0, -.32f, .24f), Disc(0, -.32f, .12f)), Box(0, .18f, .055f, .36f, .02f), Box(.11f, .48f, .11f, .05f, .01f), Box(.10f, .30f, .09f, .05f, .01f)), new Color("c8c0a4")));
        P("drum", new Color("6a4a1c"), (Box(0, 0, .34f, .50f, .08f), white), (Or(Bar(-.34f, -.17f, .34f, -.17f, .04f), Bar(-.34f, .17f, .34f, .17f, .04f)), new Color("6a4a1c")));
        P("fish", new Color("1c6a62"), (Or(Poly(.03f, -.60f, -.02f, -.34f, -.20f, .02f, -.25f, .30f, -.06f, .56f, -.30f, .48f, 0, .56f, .30f, .30f, .06f, .02f, .25f, -.34f, .20f)), white), (Disc(-.36f, -.05f, .05f), new Color("1c6a62")));
        P("boat", new Color("1f6f9a"), (Poly(.03f, -.56f, .12f, .56f, .12f, .34f, .46f, -.34f, .46f), white), (Poly(.02f, -.04f, -.52f, -.04f, .02f, .40f, .02f), white), (Bar(-.10f, -.55f, -.10f, .1f, .035f), white));
        P("pub", new Color("8a2a1c"), (Poly(.03f, -.30f, -.46f, .30f, -.46f, .22f, .54f, -.22f, .54f), white), (Poly(.02f, -.25f, -.18f, .25f, -.18f, .185f, .49f, -.185f, .49f), stout), (Box(0, -.32f, .31f, .13f, .08f), white), (But(Disc(.34f, .02f, .23f), Disc(.34f, .02f, .13f)), white));
        P("chipper", new Color("1c5a8a"), (Or(Bar(-.24f, -.5f, -.18f, .1f, .07f), Bar(-.05f, -.58f, -.05f, .1f, .07f), Bar(.14f, -.52f, .1f, .1f, .07f), Bar(.31f, -.42f, .24f, .1f, .07f)), new Color("ffd040")), (Poly(.03f, -.42f, -.12f, .42f, -.12f, .28f, .54f, -.28f, .54f), white), (Bar(-.2f, .2f, .2f, .2f, .06f), Red));
        P("shop", new Color("2c6a3a"), (But(Poly(.03f, -.46f, -.12f, .46f, -.12f, .32f, .46f, -.32f, .46f), Or(Bar(-.16f, .02f, -.12f, .34f, .03f), Bar(0, .02f, 0, .34f, .03f), Bar(.16f, .02f, .12f, .34f, .03f))), white), (But(But(Disc(0, -.12f, .38f), Disc(0, -.12f, .29f)), Box(0, .2f, .6f, .3f, 0)), white)); P("post", new Color("1c7a40"), (Box(0, 0, .52f, .35f, .05f), white), (Or(Bar(-.46f, -.28f, 0, .08f, .035f), Bar(.46f, -.28f, 0, .08f, .035f)), new Color("1c7a40")));
        P("bookies", new Color("5a1f6a"), (Or(But(But(Disc(0, -.06f, .5f), Disc(0, -.04f, .28f)), Box(0, .42f, .3f, .42f, 0)), Box(-.4f, .3f, .11f, .24f, .03f), Box(.4f, .3f, .11f, .24f, .03f)), new Color("ffd84a"))); P("guns", new Color("4a5424"), (Turn(Box(0, 0, .17f, .5f, .05f), 28), Red), (Turn(Box(0, .36f, .2f, .16f, .03f), 28), new Color("ffd84a")));
        P("garda", new Color("1c3a8a"), (Star(.6f, .27f, .04f), new Color("ffd84a")), (Disc(0, .05f, .17f), new Color("1c3a8a"))); P("bingo", new Color("a01c6a"), (Disc(0, 0, .52f), white), (Disc(0, 0, .30f), new Color("ffd84a")), (Or(Bar(-.06f, -.12f, .04f, -.17f, .04f), Bar(.04f, -.17f, .04f, .16f, .045f)), Ink)); P("home", new Color("c86a1c"), (Or(Poly(.03f, 0, -.54f, .56f, -.02f, -.56f, -.02f), Box(0, .22f, .38f, .28f, .02f)), white), (Box(0, .3f, .11f, .2f, .02f), new Color("6a2a10")));
    }
}
