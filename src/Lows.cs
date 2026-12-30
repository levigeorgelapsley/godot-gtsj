using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;

/// The field walls, garden walls, hedges, fences and gates: long low things, each kept as the line down its middle. The map never said where they are, so they're read back out of what's drawn
/// (--walls=lows writes data/lows.gz): each sort was built to its own pattern, and has one flat piece along it that nothing else has the size of
public partial class Solid
{
    enum Line { Wall, Hedge, Fence, Gate, Garden }
    struct Bit { public double Ax, Ay, Bx, By, W, H; public Line T; }
    // a run of them end to end, on its way to being as few straight ones as will do
    class Run { public readonly List<(double x, double y)> P = new(); public double W, H, L; public Line T; }

    // two triangles one after the other with a side shared: the four corners in order, the shared ones being the first and the third
    static bool Four(float[] p, int[] ix, int t, Span<double> q)
    {
        Span<int> a = stackalloc int[3], b = stackalloc int[3]; for (int i = 0; i < 3; i++) { a[i] = ix[t + i] * 3; b[i] = ix[t + 3 + i] * 3; } int na = -1, nb = -1, had = 0;
        static bool Same(float[] p, int i, int j) => i == j || Math.Abs(p[i] - p[j]) < .02 && Math.Abs(p[i + 1] - p[j + 1]) < .02 && Math.Abs(p[i + 2] - p[j + 2]) < .02;
        for (int i = 0; i < 3; i++) { bool s = false; for (int j = 0; j < 3; j++) s |= Same(p, a[i], b[j]); if (s) had++; else na = i; } for (int j = 0; j < 3; j++) { bool s = false; for (int i = 0; i < 3; i++) s |= Same(p, a[i], b[j]); if (!s) nb = j; } if (had != 2 || na < 0 || nb < 0) return false;
        Span<int> o = stackalloc int[] { a[(na + 2) % 3], a[na], a[(na + 1) % 3], b[nb] }; for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) q[i * 3 + k] = p[o[i] + k]; return true;
    }

    // which sort of line that piece is part of, if it's one
    bool Is(string what, Span<double> q, out Bit r)
    {
        r = default; double U(Span<double> q, int i) => q[i * 3 + 1] - feel.Ground(q[i * 3], q[i * 3 + 2]); static double D(Span<double> q, int i, int j) => Math.Sqrt((q[i * 3] - q[j * 3]) * (q[i * 3] - q[j * 3]) + (q[i * 3 + 2] - q[j * 3 + 2]) * (q[i * 3 + 2] - q[j * 3 + 2]));
        static Bit Along(Span<double> q, int a, int d, int b, int c, double w, double h, Line t) => new() { Ax = (q[a * 3] + q[d * 3]) / 2, Ay = (q[a * 3 + 2] + q[d * 3 + 2]) / 2, Bx = (q[b * 3] + q[c * 3]) / 2, By = (q[b * 3 + 2] + q[c * 3 + 2]) / 2, W = w, H = h, T = t };
        double ab = D(q, 0, 1), bc = D(q, 1, 2), cd = D(q, 2, 3), da = D(q, 3, 0);
        if (what.StartsWith("hedge"))
        {
            // the lid of it: from one slice across to the next (the first and last corners are the one slice)
            if (Math.Abs(q[1] - q[10]) > 4 || Math.Abs(q[4] - q[7]) > 4) return false; double h = (U(q, 0) + U(q, 1) + U(q, 2) + U(q, 3)) / 4; if (h < 7 || h > 40 || da < 4 || da > 30 || bc < 4 || bc > 30 || ab > 60 || cd > 60 || ab + cd < 4) return false; r = Along(q, 0, 3, 1, 2, (da + bc) / 2, h / .86, Line.Hedge); return true;
        }
        // turned so that the long way is from the first corner to the second
        if (bc + da > ab + cd) { Span<double> z = stackalloc double[12]; for (int i = 0; i < 12; i++) z[i] = q[(i + 3) % 12]; z.CopyTo(q); (ab, bc, cd, da) = (bc, cd, da, ab); }
        double w = (bc + da) / 2, l = (ab + cd) / 2; if (l < 4 || l > 420) return false; double u0 = U(q, 0), u1 = U(q, 1), u2 = U(q, 2), u3 = U(q, 3), u = (u0 + u1 + u2 + u3) / 4;
        if (Math.Abs(w - 7.6) < .12 && Math.Abs(bc - da) < .15 && Math.Abs(u0 - 11.5) < .4 && Math.Abs(u1 - 11.5) < .4 && Math.Abs(u2 - 11.5) < .4 && Math.Abs(u3 - 11.5) < .4) { r = Along(q, 0, 3, 1, 2, 9, 16, Line.Wall); return true; }
        if (Math.Abs(w - 5.4) < .12 && Math.Abs(bc - da) < .15 && l < 37 && Math.Max(Math.Max(q[1], q[4]), Math.Max(q[7], q[10])) - Math.Min(Math.Min(q[1], q[4]), Math.Min(q[7], q[10])) < .1 && u > 12.8 && u < 24) { r = Along(q, 0, 3, 1, 2, 5.4, 14, Line.Garden); return true; }
        if (Math.Abs(w - .9) < .1 && Math.Abs(bc - da) < .1 && l > 20 && Math.Abs(q[1] - q[10]) < .1 && u > 18.6 && u < 22) { r = Along(q, 0, 3, 1, 2, 5, 20, Line.Gate); double dx = (r.Bx - r.Ax) / l, dy = (r.By - r.Ay) / l; r.Ax -= dx * 5.5; r.Ay -= dy * 5.5; r.Bx += dx * 5.5; r.By += dy * 5.5; return true; }
        if (w < .08 && l < 62) { double t0 = Math.Abs(q[1] - q[10]), t1 = Math.Abs(q[4] - q[7]), a = Math.Min(u0, u3), b = Math.Min(u1, u2); if (Math.Abs(t0 - t1) < .1 && (Math.Abs(t0 - .3) < .07 && Math.Abs(a - 6) < .3 && Math.Abs(b - 6) < .3 || Math.Abs(t0 - 1) < .07 && Math.Abs(a - 4) < .3 && Math.Abs(b - 4) < .3)) { r = Along(q, 0, 3, 1, 2, 3, 13, Line.Fence); return true; } }
        return false;
    }

    static double Off((double x, double y) p, (double x, double y) a, (double x, double y) b) { double dx = b.x - a.x, dy = b.y - a.y, l = dx * dx + dy * dy, t = l < 1e-9 ? 0 : Math.Clamp(((p.x - a.x) * dx + (p.y - a.y) * dy) / l, 0, 1), u = a.x + dx * t - p.x, v = a.y + dy * t - p.y; return Math.Sqrt(u * u + v * v); }
    static void Few(List<(double x, double y)> p, int a, int b, double most, List<int> keep) { double d = 0; int k = -1; for (int i = a + 1; i < b; i++) { double o = Off(p[i], p[a], p[b]); if (o > d) { d = o; k = i; } } if (d > most && k > 0) { Few(p, a, k, most, keep); keep.Add(k); Few(p, k, b, most, keep); } }

    /// every one of them that's drawn, into a file
    public void Lows(string file, Action<string> say)
    {
        var by = new List<Bit>[index.Length]; var names = Enum.GetNames<Line>(); var pieces = new long[5]; var metres = new double[5]; var road = new double[5]; var inBox = new double[5]; var kinds = new System.Collections.Concurrent.ConcurrentDictionary<string, int>(); string eg = ""; var gate = new object();
        Parallel.For(0, index.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, w =>
        {
            if (index[w].n == 0) return; var out_ = by[w] = new(); var runs = new Run[5]; var gates = new HashSet<(int, int)>();
            void End(int t)
            {
                if (runs[t] is not { } r) return; runs[t] = null; var keep = new List<int> { 0 }; Few(r.P, 0, r.P.Count - 1, t == (int)Line.Hedge ? 2.2 : .6, keep); keep.Add(r.P.Count - 1);
                for (int i = 1; i < keep.Count; i++) { var (a, b) = (r.P[keep[i - 1]], r.P[keep[i]]); double l = Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y)); if (l < 1) continue; int n = (int)Math.Ceiling(l / 400); for (int k = 0; k < n; k++) out_.Add(new Bit { Ax = a.x + (b.x - a.x) * k / n, Ay = a.y + (b.y - a.y) * k / n, Bx = a.x + (b.x - a.x) * (k + 1) / n, By = a.y + (b.y - a.y) * (k + 1) / n, W = r.W / r.L, H = r.H / r.L, T = r.T }); }
            }
            Square(w / NY * 256 + w % NY, (what, p, ix) =>
            {
                if (what.StartsWith("detail") || what.StartsWith("ground") || what.EndsWith("/many")) return; Span<double> q = stackalloc double[12];
                for (int t = 0; t + 5 < ix.Length; t += 3)
                {
                    if (!Four(p, ix, t, q) || !Is(what, q, out var b)) continue; int T = (int)b.T; double l = Math.Sqrt((b.Ax - b.Bx) * (b.Ax - b.Bx) + (b.Ay - b.By) * (b.Ay - b.By)); if (l < .5) continue; if (b.T == Line.Gate && !gates.Add(((int)Math.Round((b.Ax + b.Bx) / 8), (int)Math.Round((b.Ay + b.By) / 8)))) continue; t += 3;
                    double mx = (b.Ax + b.Bx) / 2, my = (b.Ay + b.By) / 2; bool bad = false; lock (gate) { kinds.AddOrUpdate(names[T] + " in " + what, 1, (_, n) => n + 1); pieces[T]++; metres[T] += l / 7.5; if (feel.OnCars(mx, my, 6)) { road[T] += l / 7.5; bad = true; if (eg.Length < 400) eg += $" {names[T]} {mx:0},{my:0}"; } else if (feel.Inside(mx, my, -1)) { inBox[T] += l / 7.5; bad = true; } } if (bad) { End(T); continue; }
                    var r = runs[T]; if (r != null) { var e = r.P[^1]; double d0 = Math.Abs(e.x - b.Ax) + Math.Abs(e.y - b.Ay), d1 = Math.Abs(e.x - b.Bx) + Math.Abs(e.y - b.By); if (d0 < 1.2) { } else if (d1 < 1.2) (b.Ax, b.Ay, b.Bx, b.By) = (b.Bx, b.By, b.Ax, b.Ay); else { End(T); r = null; } } if (r == null) { runs[T] = r = new Run { T = b.T }; r.P.Add((b.Ax, b.Ay)); }
                    r.P.Add((b.Bx, b.By)); r.W += b.W * l; r.H += b.H * l; r.L += l;
                }
                for (int i = 0; i < 5; i++) End(i);
            });
        });
        int n = 0; var len = new int[5]; var wide = new double[5]; var high = new double[5]; foreach (var l in by) if (l != null) { n += l.Count; foreach (var b in l) { len[(int)b.T]++; wide[(int)b.T] += b.W; high[(int)b.T] += b.H; } }
        using (var o = new BinaryWriter(new GZipStream(File.Create(file), CompressionLevel.SmallestSize))) { o.Write(feel.Base.J.GetProperty("boxes").GetArrayLength()); o.Write(n); foreach (var l in by) if (l != null) foreach (var b in l) { int x = (int)Math.Round(b.Ax * 4), y = (int)Math.Round(b.Ay * 4); o.Write(x); o.Write(y); o.Write((short)((int)Math.Round(b.Bx * 4) - x)); o.Write((short)((int)Math.Round(b.By * 4) - y)); o.Write((byte)b.T); o.Write((byte)Math.Clamp(Math.Round(b.W * 4), 1, 255)); o.Write((byte)Math.Clamp(Math.Round(b.H * 4), 1, 255)); } }
        for (int i = 0; i < 5; i++) say($"  {names[i]}: {pieces[i]} pieces, {metres[i] / 1000:0.0} km; {len[i]} lines, {wide[i] / Math.Max(1, len[i]):0.0} wide, {high[i] / Math.Max(1, len[i]):0.0} high; left out as on a road {road[i]:0} m, as in a building {inBox[i]:0} m"); foreach (var (k, v) in kinds) say($"    {k}: {v}"); say($"{file}: {n} lines, {new FileInfo(file).Length / 1024} KB. On the road, some of them:{eg}");
    }
}

public partial class Feel
{
    /// one length of wall (T 0), hedge (1), fence (2), gate (3) or garden wall (4), kept small: there are half a million
    public readonly struct Low
    {
        public readonly float Ax, Ay, Bx, By; public readonly byte T, W4, H4; public Low(float ax, float ay, float bx, float by, byte t, byte w, byte h) { Ax = ax; Ay = ay; Bx = bx; By = by; T = t; W4 = w; H4 = h; }
        /// half how thick it is; how high
        public double Half => W4 / 8.0; public double H => H4 / 4.0;
        /// how far it is to the line down its middle, and the nearest place on that
        public double Far(double x, double y, out double qx, out double qy) { double dx = Bx - Ax, dy = By - Ay, l = dx * dx + dy * dy, t = l < 1e-6 ? 0 : Math.Clamp(((x - Ax) * dx + (y - Ay) * dy) / l, 0, 1); qx = Ax + dx * t; qy = Ay + dy * t; return Math.Sqrt((x - qx) * (x - qx) + (y - qy) * (y - qy)); }
        public Box AsBox => new((Ax + Bx) / 2, (Ay + By) / 2, Math.Sqrt((Bx - Ax) * (Bx - Ax) + (By - Ay) * (By - Ay)), W4 / 4.0, Math.Atan2(By - Ay, Bx - Ax)) { Low = true };
    }
    Low[] lows = Array.Empty<Low>(); int[] lowAt = { 0 }, lowIn = Array.Empty<int>(); int lowW, lowH; const double LowC = 160, LowPad = 46; public int Lows => lows.Length; public double LowMs;
    // which are near each square of the ground, one after another in one long list: half a million little lists would be a lot to look after
    // (--nolows: without any, to see what they are to blame for)
    void LoadLows(int boxes)
    {
        const string at = "res://data/lows.gz"; if (!Godot.FileAccess.FileExists(at) || Array.IndexOf(Godot.OS.GetCmdlineUserArgs(), "--nolows") >= 0) return; long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); using (var z = new GZipStream(new MemoryStream(Godot.FileAccess.GetFileAsBytes(at)), CompressionMode.Decompress)) using (var r = new BinaryReader(new BufferedStream(z, 1 << 16)))
        {
            if (r.ReadInt32() != boxes) { Godot.GD.PushError("data/lows.gz is for another map: make it again with --walls=lows"); return; }
            lows = new Low[r.ReadInt32()]; for (int i = 0; i < lows.Length; i++) { int x = r.ReadInt32(), y = r.ReadInt32(); int bx = x + r.ReadInt16(), by = y + r.ReadInt16(); byte t = r.ReadByte(), w = r.ReadByte(), h = r.ReadByte(); lows[i] = new Low(x / 4f, y / 4f, bx / 4f, by / 4f, t, w, h); }
        }
        lowW = (int)((NX - 1) * Step / LowC) + 1; lowH = (int)((NY - 1) * Step / LowC) + 1; lowAt = new int[lowW * lowH + 1]; double r0 = LowC * .7072;
        void Each(Action<int, int> to) { for (int k = 0; k < lows.Length; k++) { ref readonly var l = ref lows[k]; double m = l.Half + LowPad; int i0 = Math.Max(0, (int)((Math.Min(l.Ax, l.Bx) - m - X0) / LowC)), i1 = Math.Min(lowW - 1, (int)((Math.Max(l.Ax, l.Bx) + m - X0) / LowC)), j0 = Math.Max(0, (int)((Math.Min(l.Ay, l.By) - m - Y0) / LowC)), j1 = Math.Min(lowH - 1, (int)((Math.Max(l.Ay, l.By) + m - Y0) / LowC)); for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) if (l.Far(X0 + (i + .5) * LowC, Y0 + (j + .5) * LowC, out _, out _) < m + r0) to(j * lowW + i, k); } }
        Each((c, _) => lowAt[c + 1]++); for (int i = 0; i < lowW * lowH; i++) lowAt[i + 1] += lowAt[i]; lowIn = new int[lowAt[^1]]; var fill = (int[])lowAt.Clone(); Each((c, k) => lowIn[fill[c]++] = k); LowMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }
    public ref readonly Low LowNo(int i) => ref lows[i];
    /// cuts any wall or hedge near there back to the longest bit of it that's clear of what `there` says. One with nothing left is put away off the map
    public void LowsCut(double x0, double y0, double x1, double y1, Func<double, double, bool> there)
    {
        var l = new HashSet<int>(); for (double x = x0; x < x1 + LowC; x += LowC) for (double y = y0; y < y1 + LowC; y += LowC) foreach (int i in LowsBy(x, y)) l.Add(i);
        foreach (int i in l) { var w = lows[i]; int n = (int)Math.Ceiling(Math.Sqrt((w.Bx - w.Ax) * (w.Bx - w.Ax) + (w.By - w.Ay) * (w.By - w.Ay)) / 4) + 1, a = 0, best = 0, at = 0; for (int k = 0; k <= n; k++) { if (there(w.Ax + (w.Bx - w.Ax) * (double)k / n, w.Ay + (w.By - w.Ay) * (double)k / n)) { a = k + 1; continue; } if (k - a > best) { best = k - a; at = a; } } if (best == n) continue; float f = at / (float)n, t = (at + best) / (float)n; lows[i] = best < 2 ? new Low(-1e7f, -1e7f, -1e7f, -1e7f, w.T, w.W4, w.H4) : new Low(w.Ax + (w.Bx - w.Ax) * f, w.Ay + (w.By - w.Ay) * f, w.Ax + (w.Bx - w.Ax) * t, w.Ay + (w.By - w.Ay) * t, w.T, w.W4, w.H4); }
    }
    /// the ones that come within LowPad of there, and maybe some that don't
    public ReadOnlySpan<int> LowsBy(double x, double y) { int i = (int)Math.Floor((x - X0) / LowC), j = (int)Math.Floor((y - Y0) / LowC); if (i < 0 || j < 0 || i >= lowW || j >= lowH) return default; int c = j * lowW + i; return new(lowIn, lowAt[c], lowAt[c + 1] - lowAt[c]); }
    /// how far to the side of the nearest (less than 0: in it), so far as LowPad; past that, 999
    /// (hard: hedges don't count, for a car that will go through one)
    public double LowNear(double x, double y, bool hard = false) { double d = 999; foreach (int i in LowsBy(x, y)) { ref readonly var l = ref lows[i]; if (hard && l.T == 1) continue; d = Math.Min(d, l.Far(x, y, out _, out _) - l.Half); } return d < LowPad ? d : 999; }
    /// a building or anything else solid, or one of these
    public bool Shut(double x, double y, double pad, bool hard = false) => Inside(x, y, pad) || LowNear(x, y, hard) < pad;
    public bool LowBetween(double ax, double ay, double bx, double by, double pad, bool hard = false) { double d = Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by)); int n = (int)(d / 14) + 1; for (int k = 0; k <= n; k++) if (LowNear(ax + (bx - ax) * k / n, ay + (by - ay) * k / n, hard) < pad) return true; return false; }
    /// out of any he's in; which: the last that moved him (-1: none did)
    public bool PushLow(ref double x, ref double y, double r, out int which)
    {
        which = -1; foreach (int i in LowsBy(x, y)) { ref readonly var l = ref lows[i]; double d = l.Far(x, y, out double qx, out double qy), m = l.Half + r; if (d >= m) continue; if (d < .01) { double lx = l.Bx - l.Ax, ly = l.By - l.Ay, ll = Math.Max(1e-6, Math.Sqrt(lx * lx + ly * ly)); x = qx - ly / ll * m; y = qy + lx / ll * m; } else { x = qx + (x - qx) / d * m; y = qy + (y - qy) / d * m; } which = i; } return which >= 0;
    }
}

/// Over a wall. Nobody on foot is held by one for long: he leans on it a moment, gets a leg up and he's across, if there's anywhere to land. Somebody out for a walk goes round by the gate if he can (Walk.cs)
public partial class Main
{
    class Hop { public double X, Y, X0, Y0, X1, Y1, Top, T, Len; public bool Soft; }
    partial class Walker { internal Hop Over; /* till when he goes over things and not round */ internal double Climbs = -99; }
    /// the wall that Push last put somebody out of
    int lowHit = -1; Hop meOver; double overUp, overU, overTo;
    static readonly string[] Heaves = { "Me hip!", "Hhhnnngh", "Up she goes", "I was a gymnast, once", "Oul' knees, don't fail me" };

    // pushing on against it, for long enough: over he goes. (A Hop with no length yet is only him leaning)
    void LeanOn(ref Hop h, double x, double y, double a, bool tries, double need, double r, double dt)
    {
        ref readonly var l = ref feel.LowNo(lowHit); double d = l.Far(x, y, out double qx, out double qy); if (d < .01 || !tries) { h = null; return; } double nx = (qx - x) / d, ny = (qy - y) / d; if (nx * Math.Cos(a) + ny * Math.Sin(a) < .3) { h = null; return; }
        if (h == null || (h.X - x) * (h.X - x) + (h.Y - y) * (h.Y - y) > 100) h = new Hop(); h.X = x; h.Y = y; if ((h.T += dt) < need) return;
        // the first clear ground on the other side: there may be a ditch, or another wall
        for (double u = l.Half + r + 1; u < l.Half + 46; u += 5) { double X = qx + nx * u, Y = qy + ny * u; if (feel.Inside(X, Y, 1)) break; /* (a shed: not through that) */ if (feel.Inside(X, Y, r) || feel.LowNear(X, Y) < r || !Bare(X, Y, r)) continue; if (feel.Wet(X, Y, -4)) break; h.X0 = x; h.Y0 = y; h.X1 = X; h.Y1 = Y; h.Top = l.H; h.Soft = l.T == 1; h.T = 0; h.Len = .34 + l.H * .013 + u * .004; if (h.Soft) At("bump", x, y, .12f, 1.8f); return; } h.T = -1;   // (nowhere to land: try again in a second)
    }
    // one frame of it. False: he isn't at it (or he was knocked off it, or taken somewhere else)
    bool Over(ref Hop h, ref double x, ref double y, People.Body b, double dt)
    {
        if (h == null || h.Len == 0) return false; if ((h.X - x) * (h.X - x) + (h.Y - y) * (h.Y - y) > 64) { h = null; return false; }
        h.T = Math.Min(1, h.T + dt / h.Len); double u = Ease((h.T - .12) / .8); x = h.X = h.X0 + (h.X1 - h.X0) * u; y = h.Y = h.Y0 + (h.Y1 - h.Y0) * u; b.Lift = Rises(h); if (h.T >= 1) h = null; return true;
        static double Ease(double q) { q = Math.Clamp(q, 0, 1); return q * q * (3 - 2 * q); }
    }
    static double Rises(Hop h) { double q = h.T < .42 ? h.T / .42 : h.T > .6 ? (1 - h.T) / .4 : 1; q = Math.Clamp(q, 0, 1); return Math.Max(4, h.Top - 5) * q * q * (3 - 2 * q); }
    // him: the same, and seen doing it. A leg up, a lean over it, and down
    bool MeOver(double dt)
    {
        var was = meOver; double w = was?.T ?? 0; bool go = was != null && was.Len > 0; if (go && was.T == 0) { wind = Math.Max(0, wind - .05); if (rnd2.NextDouble() < .1) Say(One(Heaves, rnd2)); else if (rnd2.NextDouble() < .4) Grunt(); }
        if (!Over(ref meOver, ref px, ref py, me, dt)) { overUp = overU = 0; return false; } double u = Math.Min(1, w + dt / was.Len), g = feel.Ground(px, py); overUp = Rises(was) * (u < 1 ? 1 : 0); double to = overTo = Math.Atan2(was.Y1 - was.Y0, was.X1 - was.X0); overU = u < 1 ? u : 0; if (!first) pface += CarSim.WrapA(to - pface) * Math.Min(1, dt * 14); pvx = Math.Cos(to) * 50; pvy = Math.Sin(to) * 50;
        me.Show(px, py, g, pface, 20, dt); if (first || u >= 1) return true; var m = me.Take(); Clamber(m); me.Lay(m, px, g + overUp, py); return true;
    }
    // his legs and his back on the way over (and the same with a gun in his hands: Guns.cs)
    void Clamber(Transform3D[] m)
    {
        double u = overU, to = overTo; var f = new Vector3((float)Math.Cos(to), 0, (float)Math.Sin(to)); float k = Mathf.Sin((float)Math.Min(1, u * 1.1) * Mathf.Pi); Vector3 a = Limbs.Ankle(m, false), c = Limbs.Ankle(m, true); Limbs.Stoop(m, f, .75f * k, 0, 0);
        float k0 = Mathf.Clamp(Mathf.Sin((float)Math.Clamp(u * 1.5, 0, 1) * Mathf.Pi), 0, 1), k1 = Mathf.Clamp(Mathf.Sin((float)Math.Clamp(u * 1.5 - .5, 0, 1) * Mathf.Pi), 0, 1); Rag.Leg(m, false, a + (Vector3.Up * 7 + f * 7) * k0, f); Rag.Leg(m, true, c + (Vector3.Up * 6 - f * 3) * k1, f);
    }
}
