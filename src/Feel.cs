using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// What cars and people feel: how high the ground is, where the road is, where the water is and what's in the way, for the whole valley. In the browser game's units (x east, y south), and by its own
/// sums (meshH, deckH, roadEdge, onSide, inRiver, landAt, inBuilding), so what's driven here goes as it does there. Nothing in it changes once it's made, so any thread may ask
public partial class Feel
{
    public record struct Box(double X, double Y, double W, double H, double A) { public bool Low; /* 0 for everybody, 1 only on the bottom deck of the bridge, 2 only on the top one, 3 only on the river (Levels.cs) */ public byte On; public Front F; public double Top; } public class Front { public double Ox, Oz, Tx, Tz, Nx, Nz, L, Deep; } public record struct Tree(double X, double Y, double R) { public double Trunk; } // (Trunk: how far out the wood goes at leg height. R is the size of all of it)
    record struct Pt(double X, double Y, double Hw); record struct Seg(double Ax, double Ay, double Bx, double By, double Hw, bool Foot, int Vil, int Code); class Bridge { public double W, L, Z0, Z1, D0, D1; } record struct Span(double Ax, double Ay, double Bx, double By, double L, double S, Bridge B); record struct Plate(double X, double Y, double Ca, double Sa, double L, double W, double Z); record struct Bank(double Ax, double Ay, double Bx, double By, double Nx, double Ny, double Z); record struct Strip(double Ax, double Ay, double Bx, double By, double W);
    class Poly { public double[] P, B; public double Z; public int Kind; public List<double[]> Holes = new(); } public record Town(string Name, double X, double Y, double R, string Tag);
    /// things put in by box, and got back by point
    public class Grid<T> { readonly double c; readonly Dictionary<long, List<T>> m = new(); static readonly List<T> none = new(); public Grid(double cell) { c = cell; } public void Put(T o, double x0, double y0, double x1, double y1) { for (int i = (int)Math.Floor(x0 / c); i <= (int)Math.Floor(x1 / c); i++) for (int j = (int)Math.Floor(y0 / c); j <= (int)Math.Floor(y1 / c); j++) { long k = (long)i * 1000003 + j; if (!m.TryGetValue(k, out var l)) m[k] = l = new(); l.Add(o); } } public void Drop(Predicate<T> p) { foreach (var l in m.Values) l.RemoveAll(p); } public List<T> At(double x, double y) => m.TryGetValue((long)Math.Floor(x / c) * 1000003 + (long)Math.Floor(y / c), out var l) ? l : none; }

    public readonly Pack Base; public readonly float[] H; public readonly int NX, NY; public const double Step = 80; /* the map's north-west corner, from the map itself */
    public static double X0 { get; private set; } public static double Y0 { get; private set; } public readonly double[] At; public readonly System.Text.Json.JsonElement Drives; public readonly List<Town> Towns = new(); public int Boxes; public readonly float[] TreeData; public readonly int Trees;
    readonly Grid<Pt> lap = new(600); readonly Grid<Seg> side = new(500); readonly Grid<Span> spans = new(512); readonly List<Plate> plates = new(); readonly Grid<Bank> banks = new(400); readonly Grid<Box> boxes = new(400); readonly Grid<Box> fronts = new(400); readonly Grid<Tree> trees = new(400); readonly Grid<Strip> strips = new(320); readonly Grid<Poly> land = new(600); readonly List<Poly> polys = new(); readonly bool[] wetAt; readonly int wx, wy; const double WC = 100;
    readonly byte[] kept; readonly double keptX, keptY; readonly int keptW, keptH; static double D(System.Text.Json.JsonElement e) => e.GetDouble(); static double[] Ds(System.Text.Json.JsonElement e) { var r = new double[e.GetArrayLength()]; int i = 0; foreach (var v in e.EnumerateArray()) r[i++] = v.GetDouble(); return r; }
    static double[] BoxOf(double[] p) { var b = new[] { 1e9, 1e9, -1e9, -1e9 }; for (int i = 0; i < p.Length; i += 2) { b[0] = Math.Min(b[0], p[i]); b[1] = Math.Min(b[1], p[i + 1]); b[2] = Math.Max(b[2], p[i]); b[3] = Math.Max(b[3], p[i + 1]); } return b; }
    static bool In(double x, double y, double[] P) { bool c = false; for (int i = 0, j = P.Length - 2; i < P.Length; j = i, i += 2) if ((P[i + 1] > y) != (P[j + 1] > y) && x < (P[j] - P[i]) * (y - P[i + 1]) / (P[j + 1] - P[i + 1]) + P[i]) c = !c; return c; }
    static double SegT(double x, double y, double ax, double ay, double bx, double by) { double dx = bx - ax, dy = by - ay, l = dx * dx + dy * dy; return Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (l == 0 ? 1 : l), 0, 1); }
    static double SegD(double x, double y, double ax, double ay, double bx, double by) { double t = SegT(x, y, ax, ay, bx, by), u = ax + (bx - ax) * t - x, v = ay + (by - ay) * t - y; return Math.Sqrt(u * u + v * v); }

    /// how thick the trunk of each sort of tree is, as a part of its size, measured from what's drawn (--walls=odd). The last is a bush, which gives
    static readonly double[] Thick = { 0.21, 0.185, 0.155, 0.125, 0.157, 0.25 };
    /// asDrawn: with the boxes cut to what's drawn (data/walls.gz). Without, it's as the browser game has it, for the tests
    public Feel(bool asDrawn = true)
    {
        Drives = Pack.Open("feel.gz").J.GetProperty("drives"); Base = Pack.Open("base.gz"); var J = Base.J; At = Ds(J.GetProperty("at")); { var b = J.GetProperty("box"); X0 = D(b[0]); Y0 = D(b[1]); } var g = J.GetProperty("ground"); NX = g.GetProperty("nx").GetInt32(); NY = g.GetProperty("ny").GetInt32(); H = Base.Floats(g.GetProperty("h"));
        int many = J.GetProperty("boxes").GetArrayLength(); var low = asDrawn ? Task.Run(() => LoadLows(many)) : Task.CompletedTask;   // (walls and hedges: Lows.cs)
        foreach (var q in J.GetProperty("lap").EnumerateArray()) lap.Put(new Pt(D(q[0]), D(q[1]), D(q[2])), D(q[0]), D(q[1]), D(q[0]), D(q[1]));
        foreach (var r in J.GetProperty("side").EnumerateArray()) { double hw = D(r[0]); int code = r[1].GetInt32(), vil = r[4].GetInt32(); bool foot = r[3].GetInt32() == 1; var p = Ds(r[5]); for (int i = 2; i < p.Length; i += 2) { var s = new Seg(p[i - 2], p[i - 1], p[i], p[i + 1], hw, foot, vil, code); side.Put(s, Math.Min(s.Ax, s.Bx) - 235, Math.Min(s.Ay, s.By) - 235, Math.Max(s.Ax, s.Bx) + 235, Math.Max(s.Ay, s.By) + 235); if (foot) Pave(s.Ax, s.Ay, s.Bx, s.By, (hw + 32) * 2); } }
        foreach (var b in J.GetProperty("bridges").EnumerateArray()) { var B = new Bridge { W = D(b[0]), L = D(b[1]), Z0 = D(b[2]), Z1 = D(b[3]), D0 = D(b[4]), D1 = D(b[5]) }; var p = Ds(b[6]); double run = 0; for (int i = 2; i < p.Length; i += 2) { double l = Math.Sqrt((p[i] - p[i - 2]) * (p[i] - p[i - 2]) + (p[i + 1] - p[i - 1]) * (p[i + 1] - p[i - 1])), w = B.W; spans.Put(new Span(p[i - 2], p[i - 1], p[i], p[i + 1], l, run, B), Math.Min(p[i], p[i - 2]) - w, Math.Min(p[i + 1], p[i - 1]) - w, Math.Max(p[i], p[i - 2]) + w, Math.Max(p[i + 1], p[i - 1]) + w); run += l; } }
        foreach (var d in J.GetProperty("decks").EnumerateArray()) plates.Add(new Plate(D(d[0]), D(d[1]), Math.Cos(D(d[2])), Math.Sin(D(d[2])), D(d[3]), D(d[4]), D(d[5])));
        var cut = asDrawn ? Cuts(J.GetProperty("boxes").GetArrayLength()) : null; int no = -1; foreach (var e in J.GetProperty("boxes").EnumerateArray()) { no++; var b = Ds(e); var q = new Box(b[0], b[1], b[2], b[3], b[4]) { Low = ((int)b[5] & 1) != 0 }; if (b.Length > 8) q.F = new Front { Ox = b[8], Oz = b[9], Tx = b[10], Tz = b[11], Nx = b[12], Nz = b[13], L = b[14], Deep = b[15] }; if (q.F != null) { double r = (q.W + q.H) / 2 + 100; fronts.Put(q, q.X - r, q.Y - r, q.X + r, q.Y + r); } if (cut != null && cut.TryGetValue(no, out var l)) { foreach (var p in l) Add(p with { Low = q.Low }); Boxes += l.Length; } else { Add(q); Boxes++; } }
        g = J.GetProperty("trees"); TreeData = Base.Floats(g.GetProperty("t")); Trees = g.GetProperty("n").GetInt32(); for (int i = 0; i < Trees; i++) { double x = TreeData[i * 10], y = TreeData[i * 10 + 2]; trees.Put(new Tree(x, y, TreeData[i * 10 + 3]) { Trunk = TreeData[i * 10 + 3] * (asDrawn ? Thick[Math.Clamp((int)TreeData[i * 10 + 5], 0, 5)] : 0.3) }, x - 80, y - 80, x + 80, y + 80); }
        foreach (var l in J.GetProperty("land").EnumerateArray()) { var q = new Poly { Kind = l[0].GetInt32(), P = Ds(l[1]) }; q.B = BoxOf(q.P); land.Put(q, q.B[0], q.B[1], q.B[2], q.B[3]); } foreach (var t in J.GetProperty("towns").EnumerateArray()) Towns.Add(new Town(t[0].GetString(), D(t[1]), D(t[2]), D(t[3]), t[0].GetString() == "ST JOHNSTON" ? "A land worth fighting for - King James II" : t[4].GetString()));   // (Levi's words)
        if (Pack.Has(J, "fields2")) Towns.Add(new Town("LISMONAGHAN", -140300, 4300, 3000, "Over the bridge, and up, and up"));   // (the estates south of Letterkenny: only houses, so the map-maker has no town there)
        foreach (var f in J.GetProperty("paths").EnumerateArray()) { var p = Ds(f[1]); for (int i = 2; i < p.Length; i += 2) Pave(p[i - 2] * 7.5, p[i - 1] * 7.5, p[i] * 7.5, p[i + 1] * 7.5, 12); } foreach (var f in J.GetProperty("burns").EnumerateArray()) { var p = Ds(f); for (int i = 4; i < p.Length; i += 4) Pave(p[i - 4] * 7.5, p[i - 3] * 7.5, p[i] * 7.5, p[i + 1] * 7.5, p[i + 2] * 7.5); }
        g = J.GetProperty("kept"); kept = Base.Bytes(g.GetProperty("d")); keptX = D(g.GetProperty("x0")); keptY = D(g.GetProperty("y0")); keptW = g.GetProperty("w").GetInt32(); keptH = g.GetProperty("h").GetInt32();
        foreach (var w in J.GetProperty("water").EnumerateArray()) { var q = new Poly { Kind = w.GetProperty("kind").GetInt32(), Z = D(w.GetProperty("z")), P = Ds(w.GetProperty("p")) }; q.B = BoxOf(q.P); foreach (var o in w.GetProperty("holes").EnumerateArray()) q.Holes.Add(Ds(o)); polys.Add(q); }
        // the water: which hundreds are in it, and its banks (the edges with water on one side only)
        wx = (int)((NX - 1) * Step / WC) + 1; wy = (int)((NY - 1) * Step / WC) + 1; wetAt = new bool[wx * wy]; void Fill(double[] P, double[] b, bool v) { for (int j = Math.Max(0, (int)Math.Ceiling((b[1] - Y0) / WC)); j < wy && Y0 + j * WC < b[3]; j++) { double y = Y0 + j * WC; var xs = new List<double>(); for (int i = 0, k = P.Length - 2; i < P.Length; k = i, i += 2) if ((P[i + 1] > y) != (P[k + 1] > y)) xs.Add((P[k] - P[i]) * (y - P[i + 1]) / (P[k + 1] - P[i + 1]) + P[i]); xs.Sort(); for (int k = 0; k + 1 < xs.Count; k += 2) for (int i = Math.Max(0, (int)Math.Ceiling((xs[k] - X0) / WC)); i < wx && X0 + i * WC <= xs[k + 1]; i++) wetAt[j * wx + i] = v; } }
        foreach (var q in polys) Fill(q.P, q.B, true); foreach (var q in polys) foreach (var o in q.Holes) Fill(o, BoxOf(o), false); var found = new List<Bank>[polys.Count];
        Parallel.For(0, polys.Count, n => { var q = polys[n]; var l = found[n] = new(); void Edge(double[] P, double sg) { for (int i = 0, j = P.Length - 2; i < P.Length; j = i, i += 2) { double ax = P[j], ay = P[j + 1], bx = P[i], by = P[i + 1], len = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)); if (len < 0.1) continue; double nx = (by - ay) / len * sg, ny = -(bx - ax) / len * sg, mx = (ax + bx) / 2 + nx * 6, my = (ay + by) / 2 + ny * 6; if (sg > 0 && polys.Exists(o => o != q && mx > o.B[0] && mx < o.B[2] && my > o.B[1] && my < o.B[3] && In(mx, my, o.P))) continue; l.Add(new Bank(ax, ay, bx, by, nx, ny, q.Z)); } } Edge(q.P, 1); foreach (var o in q.Holes) Edge(o, -1); });
        foreach (var l in found) foreach (var e in l) banks.Put(e, Math.Min(e.Ax, e.Bx) - 260, Math.Min(e.Ay, e.By) - 260, Math.Max(e.Ax, e.Bx) + 260, Math.Max(e.Ay, e.By) + 260);
        low.Wait();
        void Pave(double ax, double ay, double bx, double by, double w) { double r = w * 0.5 + 4; strips.Put(new Strip(ax, ay, bx, by, w), Math.Min(ax, bx) - r, Math.Min(ay, by) - r, Math.Max(ax, bx) + r, Math.Max(ay, by) + r); }
    }
    /// how high, on the ground's own triangles
    public double Land(double x, double y)
    {
        double c = Math.Clamp((x - X0) / Step, 0, NX - 1.0001), r = Math.Clamp((y - Y0) / Step, 0, NY - 1.0001); int ci = (int)c, ri = (int)r, k = ri * NX + ci; double fx = c - ci, fy = r - ri;
        return fx >= fy ? H[k] * (1 - fx) + H[k + 1] * (fx - fy) + H[k + NX + 1] * fy : H[k] * (1 - fy) + H[k + NX] * (fy - fx) + H[k + NX + 1] * fx;
    }
    static double Top(Bridge b, double s) { double t = Math.Clamp(s / b.L, 0, 1), e = Math.Min(260, b.L * 0.45); return b.Z0 + (b.Z1 - b.Z0) * t + b.D0 * Math.Max(0, 1 - t * b.L / e) + b.D1 * Math.Max(0, 1 - (1 - t) * b.L / e); }
    public double Deck(double x, double y)
    {
        double h = -1e9; foreach (var d in plates) { double X = x - d.X, Y = y - d.Y; if (Math.Abs(X * d.Ca + Y * d.Sa) <= d.L / 2 && Math.Abs(-X * d.Sa + Y * d.Ca) <= d.W / 2) { h = d.Z; break; } }
        foreach (var g in spans.At(x, y)) { double dx = g.Bx - g.Ax, dy = g.By - g.Ay, l = g.L == 0 ? 1 : g.L, u = ((x - g.Ax) * dx + (y - g.Ay) * dy) / l, v = Math.Abs((x - g.Ax) * dy - (y - g.Ay) * dx) / l; if (v > g.B.W || u < -3 || u > l + 3) continue; h = Math.Max(h, Top(g.B, g.S + u)); } if (!ByLevels(x, y)) return h; double b = LowDeck(x, y); return eyed && Level(x, y, eye) < 2 ? b : Math.Max(h, b);
    }
    public double Ground(double x, double y) => y < RoomY ? RoomZ : Math.Max(Land(x, y) + (mounds.Count == 0 || x > moundX ? 0 : OnMound(x, y)), Deck(x, y));
    /// the raised middles of the big roundabouts (Rounds.cs)
    readonly List<(double x, double y, double r)> mounds = new(); double moundX = -1e9; public void Mound(double x, double y, double r) { mounds.Add((x, y, r)); moundX = Math.Max(moundX, x + r); }
    double OnMound(double x, double y) { foreach (var m in mounds) { double d = (x - m.x) * (x - m.x) + (y - m.y) * (y - m.y); if (d < m.r * m.r) return Roundabouts.Up(Math.Sqrt(d), m.r); } return 0; }
    /// how far outside the road's edge (less than 0: on it): the lap of the first two villages
    public double Edge(double x, double y) { double best = 600 * 2 - 85; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) foreach (var p in lap.At(x + a * 600, y + b * 600)) { double d = Math.Sqrt((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y)) - p.Hw; if (d < best) best = d; } return best; }
    public bool OnSide(double x, double y, double m) { foreach (var s in side.At(x, y)) if (SegD(x, y, s.Ax, s.Ay, s.Bx, s.By) < s.Hw + m) return true; return false; }
    /// on a road that cars use
    public bool OnTar(double x, double y, double m) { foreach (var s in side.At(x, y)) if (!s.Foot && s.Code <= 3 && SegD(x, y, s.Ax, s.Ay, s.Bx, s.By) < s.Hw + m) return true; return false; }
    /// any road a car goes on, big or small (OnTar has only the big ones)
    public bool OnCars(double x, double y, double m) { foreach (var s in side.At(x, y)) if (!s.Foot && s.Hw >= 28 && SegD(x, y, s.Ax, s.Ay, s.Bx, s.By) < s.Hw + m) return true; return false; }
    public double SideClear(double x, double y) { double best = 999; foreach (var s in side.At(x, y)) best = Math.Min(best, SegD(x, y, s.Ax, s.Ay, s.Bx, s.By) - s.Hw - (s.Vil >= 0 ? 28 : 0)); return best; }
    /// on a road, near enough
    public bool OnRoad(double x, double y) => OnSide(x, y, 8) || Edge(x, y) < 8;
    public IEnumerable<(Godot.Vector2 a, Godot.Vector2 b, float hw, int code)> RoadsBy(double x, double y) { foreach (var s in side.At(x, y)) yield return (new((float)s.Ax, (float)s.Ay), new((float)s.Bx, (float)s.By), (float)s.Hw, s.Code); }
    /// the boxes that don't fit what's drawn, and what goes in their place (nothing, if nothing is drawn there): made by --walls=make, from src/Solid.cs
    static Dictionary<int, Box[]> Cuts(int boxes)
    {
        const string at = "res://data/walls.gz"; if (!Godot.FileAccess.FileExists(at)) return null; using var z = new System.IO.Compression.GZipStream(new System.IO.MemoryStream(Godot.FileAccess.GetFileAsBytes(at)), System.IO.Compression.CompressionMode.Decompress); using var r = new System.IO.BinaryReader(z); if (r.ReadInt32() != boxes) { Godot.GD.PushError("data/walls.gz is for another map: make it again with --walls=make"); return null; }
        int n = r.ReadInt32(); var d = new Dictionary<int, Box[]>(n); while (n-- > 0) { int k = r.ReadInt32(); var l = new Box[r.ReadUInt16()]; for (int i = 0; i < l.Length; i++) l[i] = new Box(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); d[k] = l; } return d;
    }
    /// more to bump into, and more to walk over: only while the game is starting, before anything else asks
    /// takes away whatever boxes have their middles there. (Only while the map is being made)
    public void Drop(double x, double y, double r) { foreach (var g in new[] { boxes, onLow, onWater }) g.Drop(b => Math.Abs(b.X - x) < r && Math.Abs(b.Y - y) < r && b.Low); }
    public void Add(Box b) { double r = (b.W + b.H) / 2 + 100; void In(Grid<Box> g) => g.Put(b, b.X - r, b.Y - r, b.X + r, b.Y + r); if (b.On is 0 or 2) In(boxes); if (!ByLevels(b.X, b.Y)) return; if (b.On is 0 or 1) In(onLow); if (b.On is 0 or 3) In(onWater); }
    public void Add(double ax, double ay, double bx, double by, double w, double z0, double z1) { double l = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)); spans.Put(new Span(ax, ay, bx, by, l, 0, new Bridge { W = w, L = l, Z0 = z0, Z1 = z1 }), Math.Min(ax, bx) - w, Math.Min(ay, by) - w, Math.Max(ax, bx) + w, Math.Max(ay, by) + w); }
    public List<Box> BoxesBy(double x, double y) => y < RoomY ? rooms.At(x, y) : BoxesOn(x, y);
    /// the insides of buildings (Rooms.cs): all that is north of here is one of those, with a floor of its own that high up. Top: how high over the floor each thing in them stands
    public const double RoomY = -66000, RoomZ = 6000; readonly Grid<Box> rooms = new(120); public void Indoor(Box b) { double ca = Math.Abs(Math.Cos(b.A)), sa = Math.Abs(Math.Sin(b.A)), w = (b.W * ca + b.H * sa) / 2 + 60, h = (b.W * sa + b.H * ca) / 2 + 60; rooms.Put(b, b.X - w, b.Y - h, b.X + w, b.Y + h); }
    /// is something in there, that comes up as high as h
    public bool Hits(double x, double y, double h, double pad) { foreach (ref readonly var b in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(rooms.At(x, y))) { if (b.Top < h) continue; double ca = Math.Cos(b.A), sa = Math.Sin(b.A), X = x - b.X, Y = y - b.Y; if (Math.Abs(X * ca + Y * sa) < b.W / 2 + pad && Math.Abs(-X * sa + Y * ca) < b.H / 2 + pad) return true; } return false; }
    public List<Tree> TreesBy(double x, double y) => trees.At(x, y);
    public bool Inside(double x, double y, double pad) { foreach (ref readonly var b in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(BoxesBy(x, y))) { double far = (b.W + b.H) / 2 + pad * 1.5; if (Math.Abs(x - b.X) > far || Math.Abs(y - b.Y) > far) continue; double ca = Math.Cos(b.A), sa = Math.Sin(b.A), X = x - b.X, Y = y - b.Y; if (Math.Abs(X * ca + Y * sa) < b.W / 2 + pad && Math.Abs(-X * sa + Y * ca) < b.H / 2 + pad) return true; } return false; }
    /// how far from the nearest bank, less than 0 in the water (only right within 260 of one: past that, 999 either way), and how high that water is
    public double Water(double x, double y, out double z)
    {
        double bd = 1e9, s = 0; z = 0; foreach (var q in banks.At(x, y)) { double t = SegT(x, y, q.Ax, q.Ay, q.Bx, q.By), dx = x - q.Ax - (q.Bx - q.Ax) * t, dy = y - q.Ay - (q.By - q.Ay) * t, d = Math.Sqrt(dx * dx + dy * dy), o = dx * q.Nx + dy * q.Ny; if (d < bd - 0.01 || d < bd + 0.01 && Math.Abs(o) > Math.Abs(s)) { bd = d; s = o; z = q.Z; } } if (bd < 260) return s < 0 ? -bd : bd;
        int i = (int)Math.Round((x - X0) / WC), j = (int)Math.Round((y - Y0) / WC); return i >= 0 && j >= 0 && i < wx && j < wy && wetAt[j * wx + i] ? -999 : 999;
    }
    public bool Wet(double x, double y, double m) => Water(x, y, out _) < m && Deck(x, y) < -1e8 && (m > 0 || !OnSide(x, y, 0));
    /// for the tests: by the shapes themselves, and places near the banks
    public bool InWater(double x, double y) { foreach (var q in polys) if (x > q.B[0] && x < q.B[2] && y > q.B[1] && y < q.B[3] && In(x, y, q.P) && !q.Holes.Exists(o => In(x, y, o))) return true; return false; }
    public IEnumerable<(double, double)> ByWater(int n, Random r) { while (n-- > 0) { var q = polys[r.Next(polys.Count)]; int i = r.Next(q.P.Length / 2) * 2; yield return (q.P[i] + (r.NextDouble() - .5) * 300, q.P[i + 1] + (r.NextDouble() - .5) * 300); } }
    /// ground (or a bridge) that is that far below the water: some small roads run out into the river
    public bool Under(double x, double y, double m) => Water(x, y, out double z) < -5 && Ground(x, y) < z - m;
    public int LandAt(double x, double y) { var g = land.At(x, y); for (int i = g.Count - 1; i >= 0; i--) { var l = g[i]; if (x > l.B[0] && x < l.B[2] && y > l.B[1] && y < l.B[3] && In(x, y, l.P)) return l.Kind; } return 0; }
    public bool InTown(double x, double y) { int l = LandAt(x, y); if (l == 1 || l == 15) return true; for (int i = 0; i < Towns.Count; i++) { var v = Towns[i]; double d = Math.Sqrt((v.X - x) * (v.X - x) + (v.Y - y) * (v.Y - y)); if (d < (i < 2 ? 2600 : v.R * 0.8)) return true; } return false; }
    /// flags laid (before a door): no grass comes up there
    public void Flag(double ax, double ay, double bx, double by, double w) { double r = w * 0.5 + 4; strips.Put(new Strip(ax, ay, bx, by, w), Math.Min(ax, bx) - r, Math.Min(ay, by) - r, Math.Max(ax, bx) + r, Math.Max(ay, by) + r); }
    /// where nothing grows: paths, burns, gardens, and what the circuit keeps clear
    public bool Bare(double x, double y)
    {
        foreach (var q in strips.At(x, y)) if (SegD(x, y, q.Ax, q.Ay, q.Bx, q.By) < q.W * 0.5 + 4) return true; int i = (int)Math.Round((x - keptX) / 20), j = (int)Math.Round((y - keptY) / 20); if (i >= 0 && j >= 0 && i < keptW && j < keptH && kept[j * keptW + i] != 0) return true;
        foreach (var b in fronts.At(x, y)) { double u = (x - b.F.Ox) * b.F.Tx + (y - b.F.Oz) * b.F.Tz, v = (x - b.F.Ox) * b.F.Nx + (y - b.F.Oz) * b.F.Nz; if (u > -4 && u < b.F.L + 4 && v > -3 && v < b.F.Deep) return true; } return false;
    }
    public static bool PushOut(ref double px, ref double py, double x, double y, double hw, double hh, double a, double r)
    {
        double ca = Math.Cos(a), sa = Math.Sin(a), X = px - x, Y = py - y, lx = X * ca + Y * sa, ly = -X * sa + Y * ca, ox = hw + r - Math.Abs(lx), oy = hh + r - Math.Abs(ly); if (ox <= 0 || oy <= 0) return false;
        if (ox < oy) lx = (lx < 0 ? -1 : 1) * (hw + r); else ly = (ly < 0 ? -1 : 1) * (hh + r); px = x + lx * ca - ly * sa; py = y + lx * sa + ly * ca; return true;
    }
}
