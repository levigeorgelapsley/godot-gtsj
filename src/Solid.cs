using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Threading.Tasks;

/// What is really drawn, against what is bumped into. Reads the squares in data/valley the way Valley.Make does, but only the shapes, and without the graphics card
public partial class Solid
{
    const double Sq = 2560; readonly Feel feel; readonly string dir; readonly int NX, NY; readonly (int at, int n)[] index; readonly JsonElement mats; readonly Pack matPack;
    public Solid(Feel f, string valley) { feel = f; dir = valley; using (var r = new BinaryReader(File.OpenRead(dir + "index.bin"))) { NX = r.ReadInt32(); NY = r.ReadInt32(); index = new (int, int)[NX * NY]; for (int i = 0; i < index.Length; i++) index[i] = (r.ReadInt32(), r.ReadInt32()); } matPack = Pack.Open("mats.gz"); mats = matPack.J.GetProperty("mats"); matPack.Drop(); }
    static int Unzig(int z) => (z >> 1) ^ -(z & 1);
    delegate void Lump(string what, float[] p, int[] ix);

    // every shape of a square, in the game's own units, with its material (and whether it's a door or a lump with many copies)
    void Square(int k, Lump to)
    {
        var (at, n) = index[(k >> 8) * NY + (k & 255)]; if (n == 0) return; var sq = new byte[n]; using (var f = File.OpenRead(Valley.FileOf(dir, k, at))) { f.Position = at < 0 ? -1 - at : at; f.ReadExactly(sq, 0, n); } var b = new byte[BitConverter.ToInt32(sq, 0)]; if (!BrotliDecoder.TryDecompress(sq.AsSpan(4), b, out _)) throw new Exception("brotli");
        int jl = BitConverter.ToInt32(b, 0); using var doc = JsonDocument.Parse(new ReadOnlyMemory<byte>(b, 4, jl)); var J = doc.RootElement; var H = new int[10]; int p = 4 + jl, q = 0; foreach (var h in J.GetProperty("heaps").EnumerateArray()) { H[q++] = p; p += h.GetInt32(); }
        var own = J.GetProperty("mats"); string Kind(JsonElement g, string more) { int i = g.GetProperty("m").GetInt32(); var m = i < 0 ? own[-i - 1] : mats[i]; return $"{Pack.S(m, "kind")}/{Pack.S(m, "sort")}/ro{Pack.F(m, "ro")}{(Pack.F(m, "see", 1) < 1 ? "/see" : "")}{(Pack.B(m, "cast") ? "/cast" : "")}{more}"; }
        (float[], int[]) Shape(JsonElement g)
        {
            int n = g.GetProperty("n").GetInt32(), m = g.GetProperty("i").GetInt32(), cs = g.TryGetProperty("cs", out var ce) ? ce.GetInt32() : 0; bool uv = g.TryGetProperty("uk", out _), wide = g.TryGetProperty("w", out _); float k = g.GetProperty("k").GetSingle(); int a0 = H[0], a1 = H[1], a6 = H[6], a7 = H[7]; H[0] += n * 3; H[1] += n * 3; H[2] += n * 3; if (uv) { H[3] += n * 2; H[4] += n * 2; } H[5] += n * cs; H[6] += m; H[7] += wide ? m * 2 : m;
            var o = g.GetProperty("o"); var P = new float[n * 3]; for (int a = 0; a < 3; a++) { float mid = o[a].GetSingle(); int w = 0; for (int i = 0; i < n; i++) { w = (short)(w + Unzig(b[a0++] | b[a1++] << 8)); P[i * 3 + a] = w * k + mid; } }
            var I = new int[m]; int top = 0; for (int i = 0; i < m; i++) { int d = b[a6++] | b[a7++] << 8; if (wide) d |= b[a7++] << 16; int v = top - d + 1; if (v >= top) top = v + 1; I[i] = v; } return (P, I);
        }
        foreach (var g in J.GetProperty("meshes").EnumerateArray()) { var (P, I) = Shape(g); to(Kind(g, g.TryGetProperty("door", out _) ? "/door" : ""), P, I); }
        foreach (var g in J.GetProperty("many").EnumerateArray())
        {
            var (P, I) = Shape(g); int c = g.GetProperty("count").GetInt32(); var x = new float[c * 12]; Buffer.BlockCopy(b, H[8], x, 0, c * 48); H[8] += c * 48; if (g.TryGetProperty("col", out _)) H[8] += c * 12; string kind = Kind(g, "/many");
            for (int i = 0; i < c; i++) { var Q = new float[P.Length]; for (int j = 0; j < P.Length; j += 3) for (int r = 0; r < 3; r++) { int o = i * 12 + r * 4; Q[j + r] = x[o] * P[j] + x[o + 1] * P[j + 1] + x[o + 2] * P[j + 2] + x[o + 3]; } to(kind, Q, I); }
        }
    }

    /// for the fronts (RoomFront.cs): how high what is drawn along each of those walls goes, how far out it is, and how much of the wall there is at all
    public (double h, double off, double full, int stuck)[] Walls(List<(double X, double Y, double A, double L)> l)
    {
        var o = new (double h, double off, double full, int stuck)[l.Count]; var tri = new Dictionary<int, List<float[]>>(); for (int w = 0; w < l.Count; w++)
        {
            var q = l[w]; int i = (int)Math.Floor((q.X - Feel.X0) / Sq), j = (int)Math.Floor((q.Y - Feel.Y0) / Sq); double c = Math.Cos(q.A), s = Math.Sin(q.A), g = feel.Ground(q.X + c * 8, q.Y + s * 8); var top = new double[9]; var inWay = new bool[9]; var outs = new List<double>(); for (int a = i - 1; a <= i + 1; a++) for (int b = j - 1; b <= j + 1; b++)
            {
                if (a < 0 || b < 0 || a >= NX || b >= NY) continue; int k = a << 8 | b; if (!tri.TryGetValue(k, out var t)) { tri[k] = t = new(); Square(k, (what, p, ix) => { for (int n = 0; n + 2 < ix.Length; n += 3) { var f = new float[9]; for (int v = 0; v < 3; v++) for (int z = 0; z < 3; z++) f[v * 3 + z] = p[ix[n + v] * 3 + z]; t.Add(f); } }); }
                foreach (var f in t) { if (Math.Abs(f[0] - q.X) > 200 || Math.Abs(f[2] - q.Y) > 200) continue; double n0 = 0; double lo = 1e9, hi = -1e9, ul = 1e9, uh = -1e9, vl = 1e9, vh = -1e9; for (int v = 0; v < 3; v++) { double x = f[v * 3] - q.X, y = f[v * 3 + 2] - q.Y, u = -x * s + y * c, d = x * c + y * s, h = f[v * 3 + 1] - g; lo = Math.Min(lo, h); hi = Math.Max(hi, h); ul = Math.Min(ul, u); uh = Math.Max(uh, u); vl = Math.Min(vl, d); vh = Math.Max(vh, d); } for (int e = 0; vh > 3 && vl < 26 && hi > 7 && lo < 44 && hi - lo + vh - vl > 1.5 && e < 9; e++) { double u = (e / 8.0 - .5) * q.L; if (u >= ul - 4 && u <= uh + 4 && (vh - vl < 8 || (vl + vh) / 2 < 26)) inWay[e] = true; } if (hi - lo < 4 || vh - vl > 1.5 || vl < -7 || vh > 7 || hi < 8) continue; n0 = (vl + vh) / 2; for (int e = 0; e < 9; e++) { double u = (e / 8.0 - .5) * q.L * .94; if (u >= ul - 1 && u <= uh + 1) { top[e] = Math.Max(top[e], hi); outs.Add(n0); } } }
            }
            Array.Sort(top); int full = 0; foreach (double v in top) if (v > 10) full++; outs.Sort(); o[w] = (top[4], outs.Count > 0 ? outs[outs.Count * 3 / 4] : 0, full / 9.0, Array.FindAll(inWay, z => z).Length);
        }
        return o;
    }

    // the part of a triangle that is between lo and hi over the ground, seen from above
    const double Lo = 5, Hi = 26;
    int Cut(float[] p, int a, int b, int c, double[] o, double lo, double hi)
    {
        Span<double> s = stackalloc double[30], d = stackalloc double[30]; int n = 3; void No() { } No(); int[] v = { a, b, c }; double mx = 1e9, mn = -1e9; for (int i = 0; i < 3; i++) { int q = v[i] * 3; double h = p[q + 1] - feel.Ground(p[q], p[q + 2]); s[i * 3] = p[q]; s[i * 3 + 1] = p[q + 2]; s[i * 3 + 2] = h; mx = Math.Min(mx, h); mn = Math.Max(mn, h); } if (mx > hi || mn < lo) return 0;
        for (int side = 0; side < 2; side++) { int m = 0; for (int i = 0; i < n; i++) { int j = (i + 1) % n; double hi0 = s[i * 3 + 2], hj = s[j * 3 + 2], e0 = side == 0 ? hi0 - lo : hi - hi0, e1 = side == 0 ? hj - lo : hi - hj; if (e0 >= 0) { for (int z = 0; z < 3; z++) d[m * 3 + z] = s[i * 3 + z]; m++; } if (e0 >= 0 != e1 >= 0) { double t = e0 / (e0 - e1); for (int z = 0; z < 3; z++) d[m * 3 + z] = s[i * 3 + z] + (s[j * 3 + z] - s[i * 3 + z]) * t; m++; } } n = m; for (int i = 0; i < n * 3; i++) s[i] = d[i]; if (n == 0) return 0; }
        for (int i = 0; i < n; i++) { o[i * 2] = s[i * 3]; o[i * 2 + 1] = s[i * 3 + 1]; } return n;
    }

    public void Kinds(Action<string> say)
    {
        var all = new ConcurrentDictionary<string, double[]>(); var had = new ConcurrentDictionary<string, string>(); int sq = 0;
        Parallel.For(0, index.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, w => { int i = w / NY, j = w % NY; if (index[w].n == 0) return; var o = new double[40]; System.Threading.Interlocked.Increment(ref sq);
            Square(i * 256 + j, (what, p, ix) => { var r = all.GetOrAdd(what, _ => new double[5]); double len = 0, free = 0; for (int t = 0; t + 2 < ix.Length; t += 3) { int n = Cut(p, ix[t], ix[t + 1], ix[t + 2], o, Lo, Hi); if (n == 0) continue; double x = 0, y = 0, l = 0; for (int q = 0; q < n; q++) { x += o[q * 2] / n; y += o[q * 2 + 1] / n; int e = (q + 1) % n; l = Math.Max(l, Math.Sqrt(Math.Pow(o[q * 2] - o[e * 2], 2) + Math.Pow(o[q * 2 + 1] - o[e * 2 + 1], 2))); } len += l; if (!feel.Inside(x, y, 4)) { free += l; if (l > 20) had.TryAdd(what, $"{x:0},{y:0}"); } } lock (r) { r[0]++; r[1] += ix.Length / 3; r[2] += len; r[3] += free; } }); });
        say($"{sq} squares. kind/sort/order: lumps, triangles, metres of it at leg height, of them not in any box, one such place"); var l = new List<KeyValuePair<string, double[]>>(all); l.Sort((a, b) => b.Value[3].CompareTo(a.Value[3])); foreach (var (k, r) in l) say($"  {k}: {r[0]:0}, {r[1]:0}, {r[2] / 7.5:0}, {r[3] / 7.5:0}, {had.GetValueOrDefault(k)}");
    }

    // ---------------------------------------------------------------- one box, looked down on: what's drawn in it at leg height, and what's over that
    const double C = 3, Rim = 15; const int Wide = 2;   // (a square of the picture; how far round the box it goes; half of what's too narrow to walk into, in squares)
    class Plan { public Feel.Box B; public double Base, Top; public int Flags, No, N, M; public byte[] G; /* 1 drawn at leg height, 2 something above, 4 of it that's a wall */ public byte[] S; public bool In(int i, int j) => i >= 0 && j >= 0 && i < N && j < M; }
    readonly List<Plan> plans = new(); Feel.Grid<Plan> by;
    static bool Counts(string what) { if (what.StartsWith("hedge") || what.StartsWith("detail") || what.StartsWith("ground") || what.Contains("/see") && !what.Contains("Standard") || what.Contains("Basic")) return false; int i = what.IndexOf("/ro") + 3, e = what.IndexOf('/', i); double ro = double.Parse(e < 0 ? what[i..] : what[i..e]); return ro is 0 or -48 or 1; }
    void Look(Action<string> say)
    {
        by = new(300); int no = 0; foreach (var e in feel.Base.J.GetProperty("boxes").EnumerateArray()) { double V(int i) => e[i].GetDouble(); var p = new Plan { B = new(V(0), V(1), V(2), V(3), V(4)), Flags = (int)V(5), Base = V(6), Top = V(7), No = no++ }; p.N = (int)Math.Ceiling((p.B.W + Rim * 2) / C); p.M = (int)Math.Ceiling((p.B.H + Rim * 2) / C); p.G = new byte[p.N * p.M]; plans.Add(p); double ca = Math.Abs(Math.Cos(p.B.A)), sa = Math.Abs(Math.Sin(p.B.A)), w = p.B.W / 2 + Rim, h = p.B.H / 2 + Rim, rx = w * ca + h * sa, ry = w * sa + h * ca; by.Put(p, p.B.X - rx, p.B.Y - ry, p.B.X + rx, p.B.Y + ry); }
        Parallel.For(0, index.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, w => { if (index[w].n == 0) return; var o = new double[40]; var near = new HashSet<Plan>(); Square(w / NY * 256 + w % NY, (what, p, ix) => { if (!Counts(what)) return; for (int t = 0; t + 2 < ix.Length; t += 3) { double x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9; for (int q = 0; q < 3; q++) { int v = ix[t + q] * 3; x0 = Math.Min(x0, p[v]); x1 = Math.Max(x1, p[v]); y0 = Math.Min(y0, p[v + 2]); y1 = Math.Max(y1, p[v + 2]); } near.Clear(); for (double x = x0; ; x += 300) { x = Math.Min(x, x1); for (double y = y0; ; y += 300) { y = Math.Min(y, y1); foreach (var pl in by.At(x, y)) near.Add(pl); if (y >= y1) break; } if (x >= x1) break; } if (near.Count == 0) continue; int n = Cut(p, ix[t], ix[t + 1], ix[t + 2], o, Lo, Hi); foreach (var pl in near) Mark(pl, o, n, 1); n = Cut(p, ix[t], ix[t + 1], ix[t + 2], o, Hi, 1e6); foreach (var pl in near) Mark(pl, o, n, 2); } }); });
        Parallel.ForEach(plans, p => p.S = Shut(p));
    }
    // a flat piece put into the picture: every square it touches, near enough
    static void Mark(Plan p, double[] o, int n, byte what)
    {
        if (n == 0) return; double ca = Math.Cos(p.B.A), sa = Math.Sin(p.B.A), hw = p.B.W / 2 + Rim, hh = p.B.H / 2 + Rim; Span<double> q = stackalloc double[n * 2]; double x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9; for (int i = 0; i < n; i++) { double x = o[i * 2] - p.B.X, y = o[i * 2 + 1] - p.B.Y, u = (x * ca + y * sa + hw) / C, v = (-x * sa + y * ca + hh) / C; q[i * 2] = u; q[i * 2 + 1] = v; x0 = Math.Min(x0, u); x1 = Math.Max(x1, u); y0 = Math.Min(y0, v); y1 = Math.Max(y1, v); }
        if (x1 < 0 || y1 < 0 || x0 >= p.N || y0 >= p.M) return; lock (p) { for (int i = 0; i < n; i++) { int j = (i + 1) % n; double ax = q[i * 2], ay = q[i * 2 + 1], dx = q[j * 2] - ax, dy = q[j * 2 + 1] - ay; int m = (int)(Math.Max(Math.Abs(dx), Math.Abs(dy)) * 2) + 1; for (int k = 0; k <= m; k++) { int a = (int)Math.Floor(ax + dx * k / m), b = (int)Math.Floor(ay + dy * k / m); if (p.In(a, b)) p.G[b * p.N + a] |= what; } }
            for (int b = Math.Max(0, (int)y0); b <= Math.Min(p.M - 1, (int)y1); b++) { double y = b + 0.5, l = 1e9, r = -1e9; for (int i = 0; i < n; i++) { int j = (i + 1) % n; double ay = q[i * 2 + 1], by = q[j * 2 + 1]; if (ay > y != by > y) { double x = q[i * 2] + (q[j * 2] - q[i * 2]) * (y - ay) / (by - ay); l = Math.Min(l, x); r = Math.Max(r, x); } } for (int a = Math.Max(0, (int)Math.Ceiling(l - 0.5)); a <= Math.Min(p.N - 1, (int)Math.Floor(r - 0.5)); a++) p.G[b * p.N + a] |= what; } }
    }
    static byte[] Fat(byte[] g, int N, int M, int r) { var t = new byte[g.Length]; var o = new byte[g.Length]; for (int j = 0; j < M; j++) for (int i = 0; i < N; i++) if (g[j * N + i] != 0) for (int k = Math.Max(0, i - r); k <= Math.Min(N - 1, i + r); k++) t[j * N + k] = 1; for (int j = 0; j < M; j++) for (int i = 0; i < N; i++) if (t[j * N + i] != 0) for (int k = Math.Max(0, j - r); k <= Math.Min(M - 1, j + r); k++) o[k * N + i] = 1; return o; }
    // what can't be got to from outside without squeezing through a gap too narrow for anybody
    static byte[] Shut(Plan p)
    {
        int N = p.N, M = p.M; var g = new byte[N * M]; for (int i = 0; i < g.Length; i++) g[i] = (byte)(p.G[i] & 1); var f = Fat(g, N, M, Wide); var open = new byte[N * M]; var q = new Stack<int>(); void Go(int i, int j) { if (i < 0 || j < 0 || i >= N || j >= M) return; int k = j * N + i; if (f[k] != 0 || open[k] != 0) return; open[k] = 1; q.Push(k); }
        for (int i = 0; i < N; i++) { Go(i, 0); Go(i, M - 1); } for (int j = 0; j < M; j++) { Go(0, j); Go(N - 1, j); } while (q.TryPop(out int k)) { int i = k % N, j = k / N; Go(i - 1, j); Go(i + 1, j); Go(i, j - 1); Go(i, j + 1); } open = Fat(open, N, M, Wide); for (int i = 0; i < g.Length; i++) g[i] = (byte)(open[i] == 0 || g[i] != 0 ? 1 : 0); return g;
    }
    // of the box itself: squares of it, squares of those that are open, and of the open ones, how many have something overhead
    static (int all, int open, int under, int drawn) Count(Plan p) { int a = 0, o = 0, u = 0, d = 0; double r = Rim / C; for (int j = 0; j < p.M; j++) for (int i = 0; i < p.N; i++) { if (i < r || j < r || i + 1 > p.N - r || j + 1 > p.M - r) continue; a++; int k = j * p.N + i; if ((p.G[k] & 1) != 0) d++; if (p.S[k] == 0) { o++; if ((p.G[k] & 2) != 0) u++; } } return (Math.Max(1, a), o, u, d); }
    static string Draw(Plan p) { var s = new System.Text.StringBuilder(); for (int j = 0; j < p.M; j += 2) { s.Append("    "); for (int i = 0; i < p.N; i++) { int k = j * p.N + i; bool inb = i * C >= Rim && j * C >= Rim && (i + 1) * C <= p.N * C - Rim && (j + 1) * C <= p.M * C - Rim; s.Append((p.G[k] & 1) != 0 ? '#' : p.S[k] != 0 ? 'x' : (p.G[k] & 2) != 0 ? 'o' : inb ? '.' : ' '); } s.Append('\n'); } return s.ToString(); }

    public void Before(Action<string> say)
    {
        Look(say); var how = new SortedDictionary<string, (int n, double open)>(); double area = 0, empty = 0; var bad = new List<(double a, Plan p, string s)>(); foreach (var p in plans) { var (a, o, u, d) = Count(p); double q = C * C / 56.25; area += a * q; empty += o * q; string s = d == 0 ? "nothing drawn" : o > a * 0.95 ? "hardly anything drawn" : o > a * 0.5 ? "over half empty" : o > a * 0.2 ? "a fifth to a half empty" : o * q > 12 ? "less, but over 12 square metres" : "fits"; if (s != "fits") bad.Add((o * q, p, s)); s += $" (flags {p.Flags}{(p.Base > feel.Ground(p.B.X, p.B.Y) + 20 && p.Base != 0 ? ", base up in the air" : "")}{(o > 0 && u > o / 2 ? ", mostly under a roof" : "")})"; var w = how.GetValueOrDefault(s); how[s] = (w.n + 1, w.open + o * q); }
        say($"{plans.Count} boxes, {area:0} square metres, {empty:0} of them empty ground"); foreach (var (k, v) in how) say($"  {k}: {v.n}, {v.open:0} square metres"); bad.Sort((x, y) => y.a.CompareTo(x.a)); foreach (var (a, p, s) in bad.GetRange(0, Math.Min(bad.Count, 25))) say($"  {a:0} square metres at {p.B.X:0},{p.B.Y:0}: box {p.No}, {p.B.W:0} by {p.B.H:0}, {s}, flags {p.Flags}, base {p.Base:0}, top {p.Top:0}, ground {feel.Ground(p.B.X, p.B.Y):0}"); var seen = new Dictionary<string, int>(); foreach (var (a, p, s) in bad) { int n = seen[s] = seen.GetValueOrDefault(s) + 1; if (n % 40 == 5 && n < 200 && p.N < 130) say($"  {s}: box {p.No} at {p.B.X:0},{p.B.Y:0} flags {p.Flags} base {p.Base:0} ground {feel.Ground(p.B.X, p.B.Y):0}\n{Draw(p)}"); }
    }
    // what there is, of any sort, in the boxes with nothing solid drawn in them
    public void Odd(Action<string> say)
    {
        Look(say); var none = plans.FindAll(p => Count(p).drawn == 0); by = new(300); var had = new ConcurrentDictionary<Plan, ConcurrentDictionary<string, double>>(); foreach (var p in none) { had[p] = new(); double e = p.B.W / 2 + p.B.H / 2; by.Put(p, p.B.X - e, p.B.Y - e, p.B.X + e, p.B.Y + e); }
        Parallel.For(0, index.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, w => { var o = new double[40]; Square(w / NY * 256 + w % NY, (what, p, ix) => { for (int t = 0; t + 2 < ix.Length; t += 3) { int a = ix[t] * 3; if (by.At(p[a], p[a + 2]).Count == 0) continue; int n = Cut(p, ix[t], ix[t + 1], ix[t + 2], o, .7, 60); if (n == 0) continue; double x = 0, y = 0, h = 0; for (int q = 0; q < n; q++) { x += o[q * 2] / n; y += o[q * 2 + 1] / n; } for (int q = 0; q < 3; q++) { int v = ix[t + q] * 3; h = Math.Max(h, p[v + 1] - feel.Ground(p[v], p[v + 2])); } foreach (var pl in by.At(x, y)) { double ca = Math.Cos(pl.B.A), sa = Math.Sin(pl.B.A), X = x - pl.B.X, Y = y - pl.B.Y; if (Math.Abs(X * ca + Y * sa) < pl.B.W / 2 && Math.Abs(-X * sa + Y * ca) < pl.B.H / 2) had[pl].AddOrUpdate(what, h, (_, z) => Math.Max(z, h)); } } }); });
        var sum = new Dictionary<string, (int n, double x, double y, double w, double h)>(); foreach (var (p, d) in had) { var l = new List<string>(); foreach (var (k, h) in d) l.Add($"{k} up to {(h < 5 ? "ankle" : h < 26 ? "chest" : "over")}"); l.Sort(); string s = $"flags {p.Flags}: " + (l.Count == 0 ? "nothing at all" : string.Join("; ", l)); var v = sum.GetValueOrDefault(s); sum[s] = (v.n + 1, p.B.X, p.B.Y, p.B.W, p.B.H); } var r = new List<KeyValuePair<string, (int n, double x, double y, double w, double h)>>(sum); r.Sort((a, b) => b.Value.n.CompareTo(a.Value.n)); foreach (var (k, v) in r.GetRange(0, Math.Min(40, r.Count))) say($"  {v.n} {k} (one at {v.x:0},{v.y:0}, {v.w:0} by {v.h:0})");
        // trees: how wide they are at leg height, their size being 1
        var T = feel.Base.J.GetProperty("trees"); int no = 0; var many = new int[20]; var tall = new double[20]; var wide = new double[20]; for (int i = 0; i < feel.Trees; i++) { int q = (int)feel.TreeData[i * 10 + 5]; many[q]++; wide[q] += feel.TreeData[i * 10 + 3]; tall[q] += feel.TreeData[i * 10 + 4]; } foreach (var s in T.GetProperty("sorts").EnumerateArray()) { var g = s.GetProperty("g"); var p = feel.Base.Floats(g.GetProperty("p")); float k = g.GetProperty("k").GetSingle(); var o = Pack.Fs(g.GetProperty("o")); double R = wide[no] / many[no], F = tall[no] / many[no]; var line = $"  tree {no}: {many[no]} of them, size {R:0}, height x {F:0.00}: how far out (as a part of its size) points are, by height: "; for (int b = 0; b < 8; b++) { double lo = b * 6, hi = lo + 6, far = 0, sumr = 0; int n = 0; for (int i = 0; i < p.Length; i += 3) { double x = p[i] * k + o[0], y = (p[i + 1] * k + o[1]) * R * F, z = p[i + 2] * k + o[2], d = Math.Sqrt(x * x + z * z); if (y < lo || y >= hi) continue; n++; far = Math.Max(far, d); sumr += d; } line += $"{lo:0}: {sumr / Math.Max(1, n):0.000}/{far:0.000} ({n}) "; } say(line); no++; }
        // the water: does the quick sum agree with the shapes themselves
        var rn = new Random(3); int wrong = 0, dry = 0, all = 0; string eg = ""; foreach (var (x, y) in feel.ByWater(200000, rn)) { bool quick = feel.Wet(x, y, -10) || feel.Under(x, y, 8), true_ = feel.InWater(x, y); all++; if (quick && !true_) { wrong++; if (wrong < 9) eg += $" {x:0},{y:0}"; } if (!quick && true_) dry++; } say($"near the banks: {all} places tried; put back on the road though on dry land {wrong}{eg}; in the water by the shapes and let be {dry} (some are bridges, roads and the shallows)");
    }
    // ---------------------------------------------------------------- the boxes cut to fit, into data/walls.gz
    // the biggest whole rectangle of what's shut that takes in most of what isn't covered yet, over and over
    static List<Feel.Box> Pieces(Plan p)
    {
        int N = p.N, M = p.M, r = (int)(Rim / C), i0 = r, j0 = r, i1 = (int)Math.Ceiling((Rim + p.B.W) / C), j1 = (int)Math.Ceiling((Rim + p.B.H) / C); var left = new bool[N * M]; int todo = 0; for (int j = j0; j < j1; j++) for (int i = i0; i < i1; i++) if (p.S[j * N + i] != 0) { left[j * N + i] = true; todo++; } var l = new List<Feel.Box>(); double ca = Math.Cos(p.B.A), sa = Math.Sin(p.B.A); var sum = new int[(N + 1) * (M + 1)]; var up = new int[N];
        while (todo > 0 && l.Count < 200)
        {
            for (int j = 0; j < M; j++) { int run = 0; for (int i = 0; i < N; i++) { run += left[j * N + i] ? 1 : 0; sum[(j + 1) * (N + 1) + i + 1] = sum[j * (N + 1) + i + 1] + run; } } Array.Clear(up); int best = 0, a0 = 0, a1 = 0, b0 = 0, b1 = 0;
            for (int j = j0; j < j1; j++) { for (int i = i0; i < i1; i++) up[i] = p.S[j * N + i] != 0 ? up[i] + 1 : 0; for (int i = i0; i < i1; i++) { int h = up[i]; for (int k = i; k < i1 && h > 0; k++) { h = Math.Min(h, up[k]); if (h == 0) break; int t = j + 1 - h, got = sum[(j + 1) * (N + 1) + k + 1] - sum[t * (N + 1) + k + 1] - sum[(j + 1) * (N + 1) + i] + sum[t * (N + 1) + i]; if (got > best) { best = got; a0 = i; a1 = k + 1; b0 = t; b1 = j + 1; } } } }
            for (int j = b0; j < b1; j++) for (int i = a0; i < a1; i++) if (left[j * N + i]) { left[j * N + i] = false; todo--; }
            double x0 = Math.Max(a0 * C - Rim, 0) - p.B.W / 2, x1 = Math.Min(a1 * C - Rim, p.B.W) - p.B.W / 2, y0 = Math.Max(b0 * C - Rim, 0) - p.B.H / 2, y1 = Math.Min(b1 * C - Rim, p.B.H) - p.B.H / 2, mx = (x0 + x1) / 2, my = (y0 + y1) / 2; l.Add(new Feel.Box(p.B.X + mx * ca - my * sa, p.B.Y + mx * sa + my * ca, x1 - x0, y1 - y0, p.B.A));
        }
        return l;
    }
    // (the sides of a bridge are let be: they stand on its edge, and the ground there is the river's)
    static bool Misfit(Plan p) { if ((p.Flags & 2) != 0) return false; var (_, o, _, d) = Count(p); return d == 0 || o * C * C > 170; }
    public void Make(string file, Action<string> say)
    {
        Look(say); var bad = plans.FindAll(Misfit); var made = new List<Feel.Box>[bad.Count]; Parallel.For(0, bad.Count, i => made[i] = Count(bad[i]).drawn == 0 ? new() : Pieces(bad[i])); int n = 0, gone = 0, most = 0; foreach (var l in made) { n += l.Count; most = Math.Max(most, l.Count); if (l.Count == 0) gone++; }
        using (var w = new BinaryWriter(new GZipStream(File.Create(file), CompressionLevel.SmallestSize))) { w.Write(plans.Count); w.Write(bad.Count); for (int i = 0; i < bad.Count; i++) { w.Write(bad[i].No); w.Write((ushort)made[i].Count); foreach (var b in made[i]) { w.Write((float)b.X); w.Write((float)b.Y); w.Write((float)b.W); w.Write((float)b.H); w.Write((float)b.A); } } } say($"{file}: {gone} boxes taken away, {bad.Count - gone} cut into {n} pieces (the most, {most}); {new FileInfo(file).Length / 1024} KB");
    }

    // ---------------------------------------------------------------- the two tests
    /// walls drawn that can be walked through: how many metres of them (each stretch counted once for each of its two sides), and the worst places
    public static (double all, double free, string worst) Through(Solid s, Feel now)
    {
        double all = 0, free = 0; var at = new ConcurrentDictionary<(int, int), double>(); var gate = new object(); Parallel.For(0, s.index.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, w => { if (s.index[w].n == 0) return; var o = new double[40]; double a = 0, f = 0; s.Square(w / s.NY * 256 + w % s.NY, (what, p, ix) => { if (!(what.StartsWith("render") || what.StartsWith("stone") || what.StartsWith("metal") || what.StartsWith("window") || what.StartsWith("slate"))) return; for (int t = 0; t + 2 < ix.Length; t += 3) { int n = s.Cut(p, ix[t], ix[t + 1], ix[t + 2], o, 12, 13); if (n < 2) continue; double l = 0; int i0 = 0, i1 = 0; for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) { double d = Math.Sqrt(Math.Pow(o[i * 2] - o[j * 2], 2) + Math.Pow(o[i * 2 + 1] - o[j * 2 + 1], 2)); if (d > l) { l = d; i0 = i; i1 = j; } } int m = Math.Max(1, (int)(l / 6)); for (int q = 0; q < m; q++) { double u = (q + .5) / m, x = o[i0 * 2] + (o[i1 * 2] - o[i0 * 2]) * u, y = o[i0 * 2 + 1] + (o[i1 * 2 + 1] - o[i0 * 2 + 1]) * u; a += l / m; if (now.Inside(x, y, 5)) continue; f += l / m; at.AddOrUpdate(((int)Math.Floor(x / 100), (int)Math.Floor(y / 100)), l / m, (_, v) => v + l / m); } } }); lock (gate) { all += a; free += f; } });
        var r = new List<KeyValuePair<(int, int), double>>(at); r.Sort((x, y) => y.Value.CompareTo(x.Value)); string e = ""; for (int i = 0; i < Math.Min(8, r.Count); i++) e += $" {r[i].Key.Item1 * 100 + 50},{r[i].Key.Item2 * 100 + 50} ({r[i].Value / 7.5:0} m)"; return (all / 7.5, free / 7.5, e);
    }
    /// somebody (or a car) going in a straight line over ground where nothing is drawn. Nothing ought ever to stop him
    public void Lines(Action<string> say, params (string name, Feel f, double treeFoot, double treeCar)[] tries)
    {
        var rn = new Random(5); var all = feel.Base.J.GetProperty("boxes"); int n = all.GetArrayLength(); by = new(400); plans.Clear(); var home = feel.At; for (int i = 0; i < 500; i++) { double x, y; if (i % 5 == 0) { x = home[0] + (rn.NextDouble() - .5) * 9000; y = home[1] + (rn.NextDouble() - .5) * 9000; } else { var b = all[rn.Next(n)]; if (((int)b[5].GetDouble() & 2) != 0) continue; x = b[0].GetDouble() + (rn.NextDouble() - .5) * 200; y = b[1].GetDouble() + (rn.NextDouble() - .5) * 200; } var p = new Plan { B = new(x, y, 1000, 1000, 0) }; p.N = p.M = (int)Math.Ceiling((1000 + Rim * 2) / C); p.G = new byte[p.N * p.M]; plans.Add(p); by.Put(p, x - 515, y - 515, x + 515, y + 515); }
        Parallel.For(0, index.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, w => { if (index[w].n == 0) return; var o = new double[40]; var near = new HashSet<Plan>(); Square(w / NY * 256 + w % NY, (what, p, ix) => { if (!Counts(what)) return; for (int t = 0; t + 2 < ix.Length; t += 3) { near.Clear(); double x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9; for (int q = 0; q < 3; q++) { int v = ix[t + q] * 3; x0 = Math.Min(x0, p[v]); x1 = Math.Max(x1, p[v]); y0 = Math.Min(y0, p[v + 2]); y1 = Math.Max(y1, p[v + 2]); } for (double x = x0; ; x += 400) { x = Math.Min(x, x1); for (double y = y0; ; y += 400) { y = Math.Min(y, y1); foreach (var pl in by.At(x, y)) near.Add(pl); if (y >= y1) break; } if (x >= x1) break; } if (near.Count == 0) continue; int n = Cut(p, ix[t], ix[t + 1], ix[t + 2], o, Lo, Hi); foreach (var pl in near) Mark(pl, o, n, 1); } }); });
        Parallel.ForEach(plans, p => { var had = new HashSet<Feel.Tree>(); for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) foreach (var t in feel.TreesBy(p.B.X + a * 200, p.B.Y + b * 200)) if (had.Add(t)) { var o = new double[24]; for (int k = 0; k < 12; k++) { o[k * 2] = t.X + Math.Cos(k * Math.PI / 6) * t.Trunk; o[k * 2 + 1] = t.Y + Math.Sin(k * Math.PI / 6) * t.Trunk; } Mark(p, o, 12, 1); } p.S = Shut(p); });
        foreach (var (who, R) in new[] { ("on foot", 7.0), ("a car", 22.0) })
        {
            var clear = new Dictionary<Plan, byte[]>(); foreach (var p in plans) clear[p] = Fat(p.S, p.N, p.M, (int)Math.Ceiling(R / C) + 1); foreach (var (name, f, tf, tc) in tries)
            {
                var r2 = new Random(9); int walks = 0, box = 0, tree = 0; double far = 0; string eg = ""; foreach (var p in plans) for (int k = 0; k < 40; k++) { double x = p.B.X + (r2.NextDouble() - .5) * 390, y = p.B.Y + (r2.NextDouble() - .5) * 390, a = r2.NextDouble() * Math.Tau; bool Open() { int i = (int)((x - p.B.X + 500 + Rim) / C), j = (int)((y - p.B.Y + 500 + Rim) / C); return Math.Abs(x - p.B.X) < 200 && Math.Abs(y - p.B.Y) < 200 && clear[p][j * p.N + i] == 0; } if (!Open() || feel.Deck(x, y) > -1e8) continue; walks++; while (Open()) { bool stop = false; if (f.Inside(x, y, R)) { box++; stop = true; if (name == "now") { foreach (var b in f.BoxesBy(x, y)) { double ca = Math.Cos(b.A), sa = Math.Sin(b.A), u = (x - b.X) * ca + (y - b.Y) * sa, v = -(x - b.X) * sa + (y - b.Y) * ca; if (Math.Abs(u) < b.W / 2 + R && Math.Abs(v) < b.H / 2 + R) { eg += $"\n     {x:0},{y:0} box {b.W:0.0}x{b.H:0.0} low {b.Low} at {u:0},{v:0}"; break; } } } else if (box % 60 == 1 && eg.Length < 150) eg += $" {x:0},{y:0}"; } else foreach (var t in f.TreesBy(x, y)) { double q = (tf == 0 ? t.Trunk : t.R * (R < 10 ? tf : tc)) + R; if ((t.X - x) * (t.X - x) + (t.Y - y) * (t.Y - y) < q * q) { tree++; stop = true; break; } } if (stop) break; x += Math.Cos(a) * 3; y += Math.Sin(a) * 3; far += 3; } }
                say($"  {name}, {who}: {walks} straight lines over open ground, {far / 7500:0.0} km; stopped by a box {box} times, by a tree {tree}: {(box + tree) * 100.0 / walks:0.0} in 100{(eg != "" ? ", as at" + eg : "")}");
            }
        }
    }
}
