using Godot;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

/// What's growing round his feet: game/growth.js of the browser game, by the same sums, so the same plant is in the same place. Only what's near the eye is there at all: patches of 96 units, worked out by another thread as he goes
public partial class Grass : Node3D
{
    const int Clump = 0, Long = 1, Seed = 2, Rush = 3, Heather = 4, Barley = 5, Stub = 6, Spud = 7, Butter = 8, Clover = 9, Ragwort = 10, Nettle = 11, Fern = 12, Gorse = 13, Corn = 14, Parsley = 15; 
    static readonly double[] Dull = { 0.7, 0.7, 0.45, 0.8, 0.75, 0.42, 0.42, 0.8, 0.75, 0.75, 0.7, 0.8, 0.75, 0.5, 0.7, 0.6 }; readonly Feel feel; readonly byte[] lab, near, book, nz; readonly int W, H; readonly double fx, fy; readonly float[] lin = new float[256]; readonly ShaderMaterial mat; readonly Mesh mesh, tuft, broad; readonly ShaderMaterial blades; readonly (ShaderMaterial a, ShaderMaterial b)[] mats; Ring[] rings = Array.Empty<Ring>(); int turn; Task busy; static readonly ParallelOptions two = new() { MaxDegreeOfParallelism = 2 }; readonly ConcurrentQueue<(Ring r, int s, int i, int j, float[] b, int c, float[] b2, int c2)> done = new(); double lx = 1e9, lz = 1e9;
    /// patches round him, N by N of them, each so wide. Near him small ones, thick with plants; past those a wider ring of big ones with fewer, broader tufts, each starting where the one inside gives out
    sealed class Ring { public double Wide; public int N, K, K2; public float From; public MultiMeshInstance3D[] At, Low; public (int, int)[] Slot, Shown; public int[] Has, Drawn; public float Reach => (float)((N - 1) * Wide / 2 - (From > 0 ? 90 : 0)); }
    readonly ConcurrentDictionary<int, ConcurrentBag<float[]>> spare = new(); float[] Room(int n) => spare.TryGetValue(n, out var l) && l.TryTake(out var b) ? b : new float[n]; void Back(float[] b) => spare.GetOrAdd(b.Length, _ => new()).Add(b);
    /// how near him a patch has come up, of how far its ring reaches: under about 0.8 he could have seen it come
    public readonly double[] Late = { 9, 9, 9 }; public override void _ExitTree() { if (Patches > 400) GD.Print($"grass: {Patches} patches, {WorkMs / Patches:0.00} ms each on its own thread; nearest one came up at {Late[0]:0.00} of the inner ring's reach, {Late[1]:0.00} of the outer's"); }
    public double WorkMs; public int Patches; public int Waiting => done.Count;
    // the fields west of the seam, if the map has any, are another picture: looked up by where a patch is
    readonly Grass west, north; readonly double seam = -1e9;
    public Grass(World w, Feel f) : this(w, f, "fields") { if (!Pack.Has(f.Base.J, "fields2")) return; west = new Grass(w, f, "fields2"); seam = Pack.F(f.Base.J, "seam"); if (Pack.Has(f.Base.J, "fields3")) north = new Grass(w, f, "fields3"); }
    Grass(World w, Feel f, string which)
    {
        feel = f; var m = w.MatJ[Pack.I(f.Base.J, which)].GetProperty("f"); var fb = Pack.Fs(m.GetProperty("uFBox")); fx = fb[0]; fy = fb[1]; string N(string k) => m.GetProperty(k).GetString(); lab = w.TexBytes(N("uFLab")); near = w.TexBytes(N("uFNear")); book = w.TexBytes(N("uFBook")); nz = w.TexBytes(N("uFNz")); var z = Pack.Fs(m.GetProperty("uFSize")); W = (int)z[0]; H = (int)z[1]; for (int i = 0; i < 256; i++) { float s = i / 255f; lin[i] = s <= 0.04045f ? s / 12.92f : MathF.Pow((s + 0.055f) / 1.055f, 2.4f); } if (which != "fields") return;
        var P = new List<float>(); var Q = new List<float>(); var T = new List<float>(); var I = new List<int>(); foreach (int a in new[] { 0, 1 }) { int b = P.Count / 3; foreach (var (x, y) in new[] { (-0.5f, 0f), (0.5f, 0f), (0.5f, 1f), (-0.5f, 1f) }) { P.AddRange(new[] { x, y, a }); Q.AddRange(new[] { 0f, 1, 0 }); T.AddRange(new[] { x + 0.5f, y }); } I.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); } mesh = World.Lump(P.ToArray(), Q.ToArray(), 3, T.ToArray(), null, 0, I.ToArray());
        // a tuft: two dozen blades, a triangle each
        tuft = Tuft(26, 4.6, 0.13, 0.22); broad = Tuft(15, 9, 0.28, 0.5); blades = new ShaderMaterial { Shader = w.Sh("sward") };
        mat = new ShaderMaterial { Shader = w.Sh("grass") };  foreach (var o in new[] { mat, blades }) o.SetShaderParameter("uFNz", w.Tex(N("uFNz"), true)); var g = f.Base.J.GetProperty("grass"); mat.SetShaderParameter("map", Pack.Make(g, f.Base.Bytes(g), true)); mats = new[] { (mat, blades), ((ShaderMaterial)mat.Duplicate(), (ShaderMaterial)blades.Duplicate()), ((ShaderMaterial)mat.Duplicate(), (ShaderMaterial)blades.Duplicate()) };
    }
    // a tuft: some blades, a triangle each. CUSTOM0: where the foot of the blade is, and how wide it is, so the shader can broaden it
    static Mesh Tuft(int many, double round, double thin, double thick)
    {
        var P = new List<float>(); var Q = new List<float>(); var T = new List<float>(); var I = new List<int>(); var C = new List<float>(); var rnd = new Random(7); for (int i = 0; i < many; i++) { double a = rnd.NextDouble() * 6.2832, q = Math.Sqrt(rnd.NextDouble()) * round, f2 = rnd.NextDouble() * 3.1416, lean = 0.4 + rnd.NextDouble() * 1.1, wa = rnd.NextDouble() * 6.2832, wd = thin + rnd.NextDouble() * (thick - thin); float bx = (float)(Math.Cos(a) * q), bz = (float)(Math.Sin(a) * q), dx = (float)(Math.Cos(f2) * wd), dz = (float)(Math.Sin(f2) * wd); int b = P.Count / 3; foreach (var (s, y) in new[] { (-1f, 0f), (1f, 0f), (0f, 1f) }) { P.AddRange(new[] { bx + dx * s, y, bz + dz * s }); Q.AddRange(new[] { 0f, 1, 0 }); T.AddRange(new[] { (float)(Math.Cos(wa) * lean), (float)(Math.Sin(wa) * lean) }); C.AddRange(new[] { bx, bz, (float)wd }); } I.AddRange(new[] { b, b + 1, b + 2 }); }
        return World.Lump(P.ToArray(), Q.ToArray(), 3, T.ToArray(), C.ToArray(), 3, I.ToArray());
    }
    public void Quality(int q)
    {
        turn++; foreach (var r in rings) { foreach (var o in r.At) o.Free(); foreach (var o in r.Low) o.Free(); } while (done.TryDequeue(out _)) { } spare.Clear(); lx = 1e9;
        rings = q switch
        {
            // (the third ring is tall plants only. They used to be thick within 77 m and thin past it, and the thin ones went as the thick ones came, so at any speed the verge was always sprouting. Now a plant that is up stays up, and each ring only adds to the one outside it)
            0 => new[] { new Ring { Wide = 96, N = 9, K = 40 } },
            1 => new[] { new Ring { Wide = 96, N = 7, K = 24, K2 = 196 }, new Ring { Wide = 320, N = 9, K = 90, K2 = 256 }, new Ring { Wide = 192, N = 9, K = 150 } },
            2 => new[] { new Ring { Wide = 96, N = 11, K = 20, K2 = 289 }, new Ring { Wide = 320, N = 13, K = 170, K2 = 625 }, new Ring { Wide = 192, N = 15, K = 250 } },
            _ => new[] { new Ring { Wide = 96, N = 13, K = 24, K2 = 400 }, new Ring { Wide = 320, N = 17, K = 220, K2 = 676 }, new Ring { Wide = 192, N = 23, K = 340 } }
        };
        for (int i = 0; i < rings.Length; i++)
        {
            var r = rings[i]; r.From = i == 1 ? rings[0].Reach : 0; int c = r.N * r.N; r.Slot = new (int, int)[c]; Array.Fill(r.Slot, (1 << 30, 0)); r.Shown = new (int, int)[c]; r.Has = new int[c]; r.Drawn = new int[c]; r.At = new MultiMeshInstance3D[c]; r.Low = new MultiMeshInstance3D[r.K2 > 0 ? c : 0]; var m = mats[i]; foreach (var o in new[] { m.a, m.b }) { o.SetShaderParameter("reach", r.Reach); o.SetShaderParameter("from", o == m.a ? 0 : r.From); }
            MultiMeshInstance3D One(Mesh s, Material a, int k) { var o = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = s, InstanceCount = k, VisibleInstanceCount = 0 }, MaterialOverride = a, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; AddChild(o); return o; }
            for (int k = 0; k < c; k++) { r.At[k] = One(mesh, m.a, r.K); if (r.K2 > 0) r.Low[k] = One(i == 0 ? tuft : broad, m.b, r.K2); }
        }
    }
    // the numbers up to n, well mixed, and always the same way
    readonly ConcurrentDictionary<int, int[]> mixed = new(); int[] Mixed(int n) => mixed.GetOrAdd(n, k => { var a = new int[k]; for (int i = 0; i < k; i++) a[i] = i; var r = new Random(5); for (int i = k - 1; i > 0; i--) { int j = r.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); } return a; });
    // how many of a patch's tufts can be seen from x, z
    static void Thin(Ring r, int s, double x, double z) { int c = r.Has[s]; if (c == 0) return; var (i, j) = r.Shown[s]; double dx = Math.Max(0, Math.Abs((i + 0.5) * r.Wide - x) - r.Wide / 2), dz = Math.Max(0, Math.Abs((j + 0.5) * r.Wide - z) - r.Wide / 2), d = (Math.Sqrt(dx * dx + dz * dz) - 40) / r.Reach; int n = (int)Math.Ceiling(c * Math.Clamp((1 - (d - 0.3) / 0.7) / 0.96, 0, 1)); if (n != r.Drawn[s]) { r.Drawn[s] = n; r.Low[s].Visible = n > 0; if (n > 0) r.Low[s].Multimesh.VisibleInstanceCount = n; } }
    static void Give(MultiMeshInstance3D o, float[] b, int c) { o.Visible = c > 0; if (c == 0) return; o.Multimesh.Buffer = b; o.Multimesh.VisibleInstanceCount = c; }
    readonly System.Diagnostics.Stopwatch spent = new(); int told = -1; readonly List<(double d, Ring r, int s, int i, int j)> todo = new();
    public void Follow(double x, double z)
    {
        // what the other thread has finished goes to the card, for a millisecond or so a frame and no more
        spent.Restart(); while (spent.Elapsed.TotalMilliseconds < (done.Count > 60 ? 1.6 : 0.8) && done.TryDequeue(out var q)) { if (told == turn && Array.IndexOf(rings, q.r) is var ri && ri >= 0) { if (Patches > 1000) { double ax = Math.Max(0, Math.Abs((q.i + 0.5) * q.r.Wide - x) - q.r.Wide / 2), az = Math.Max(0, Math.Abs((q.j + 0.5) * q.r.Wide - z) - q.r.Wide / 2); Late[ri] = Math.Min(Late[ri], Math.Sqrt(ax * ax + az * az) / q.r.Reach); } Give(q.r.At[q.s], q.b, q.c); if (q.b2 != null) { Give(q.r.Low[q.s], q.b2, q.c2); q.r.Has[q.s] = q.r.Drawn[q.s] = q.c2; q.r.Shown[q.s] = (q.i, q.j); Thin(q.r, q.s, x, z); } } Back(q.b); if (q.b2 != null) Back(q.b2); }
        if (rings.Length == 0 || told == turn && Math.Abs(x - lx) < 24 && Math.Abs(z - lz) < 24 || busy is { IsCompleted: false }) return; told = turn; lx = x; lz = z; todo.Clear(); foreach (var r in rings) for (int s = 0; s < r.Low.Length; s++) Thin(r, s, x, z);
        foreach (var r in rings) { int n = r.N, i0 = (int)Math.Round(x / r.Wide - n / 2.0), j0 = (int)Math.Round(z / r.Wide - n / 2.0); for (int j = j0; j < j0 + n; j++) for (int i = i0; i < i0 + n; i++) { int s = ((j % n + n) % n) * n + (i % n + n) % n; if (r.Slot[s] != (i, j)) { r.Slot[s] = (i, j); double dx = Math.Max(0, Math.Abs((i + 0.5) * r.Wide - x) - r.Wide / 2), dz = Math.Max(0, Math.Abs((j + 0.5) * r.Wide - z) - r.Wide / 2); todo.Add((Math.Sqrt(dx * dx + dz * dz) / r.Reach, r, s, i, j)); } } }
        if (todo.Count == 0) return; todo.Sort((a, b) => a.d.CompareTo(b.d)); int t = turn; busy = Task.Run(() =>
        {
            try { var w = System.Diagnostics.Stopwatch.StartNew(); Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(todo, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), two, q => { var (_, r, s, i, j) = q; if (t != turn) return; var b = Room(r.K * 16); int c = Fill(i, j, r.Wide, r.K, b); var b2 = r.K2 > 0 ? Room(r.K2 * 16) : null; done.Enqueue((r, s, i, j, b, c, b2, r.K2 > 0 ? Sward(i, j, r.Wide, r.K2, b2) : 0)); System.Threading.Interlocked.Increment(ref Patches); }); WorkMs += w.Elapsed.TotalMilliseconds; } catch (Exception e) { GD.PushError(e.ToString()); }
        });
    }
    static int I32(double v) => (int)(long)v; static double Hash(double a, double b) { unchecked { int h = I32(a) * 374761393 + I32(b) * 668265263; h = (h ^ (int)((uint)h >> 13)) * 1274126177; return (uint)(h ^ (int)((uint)h >> 16)) / 4294967296.0; } }
    /// how far from the edge of its field a place is
    public double Open(double x, double y) { if (north != null && Packer.InNorth(x, y)) return north.Open(x, y); if (x < seam) return west.Open(x, y); int c = Cell(x, y); return c < 0 || near[c * 2 + 1] > 0 ? 0 : near[c * 2] / 2.3; }
    int Cell(double x, double y) { int i = (int)Math.Floor((x - fx) / 40), j = (int)Math.Floor((y - fy) / 40); return i < 0 || j < 0 || i >= W || j >= H ? -1 : j * W + i; }
    static double Mix(double a, double b, double t) => a + (b - a) * t;
    double NzG(double x, double y) { x = ((x / 5200) % 1 + 1) % 1 * 256 - 0.5; y = ((y / 5200) % 1 + 1) % 1 * 256 - 0.5; int i = (int)Math.Floor(x), j = (int)Math.Floor(y); double f = x - i, g = y - j; double h(int a, int b) => nz[((b & 255) * 256 + (a & 255)) * 4 + 1]; return Mix(Mix(h(i, j), h(i + 1, j), f), Mix(h(i, j + 1), h(i + 1, j + 1), f), g) / 255; }
    int Fill(int tx, int tz, double TS, int K, float[] B)
    {
        double X0 = tx * TS, Z0 = tz * TS; if (north != null && Packer.InNorth(X0 + TS / 2, Z0 + TS / 2)) return north.Fill(tx, tz, TS, K, B); if (X0 + TS / 2 < seam) return west.Fill(tx, tz, TS, K, B); if (X0 < Feel.X0 || Z0 < Feel.Y0 || X0 > Feel.X0 + (feel.NX - 1) * 80 || Z0 > Feel.Y0 + (feel.NY - 1) * 80 || feel.Water(X0, Z0, out _) < -150) return 0; int c = 0; bool town = false, asked = false, wide = TS > 100;
        for (int k = 0; k < K; k++)
        {
            double h1 = Hash(tx * 31 + k * 7.7, tz * 17 - k * 3.1), h2 = Hash(tz * 29 + k * 5.3, tx * 13 + k * 9.1), h3 = Hash(tx * 7 + k * 1.9, tz * 5 + k * 11.3), h4 = Hash(tx * 3 - k * 6.1, tz * 11 + k * 2.3), x = (tx + h1) * TS, z = (tz + h2) * TS; int cell = Cell(x, z), id = cell < 0 ? 0 : lab[cell * 2] | lab[cell * 2 + 1] << 8, t = book[id * 4] >> 4; if (t is 13 or 14) continue;
            double edge = feel.Edge(x, z), road = cell >= 0 && near[cell * 2 + 1] > 0 || edge < 90 ? Math.Min(edge, feel.SideClear(x, z)) : 90; if (road < 5) continue; if (road < 43) { if (!asked) { asked = true; town = feel.InTown(X0 + TS / 2, Z0 + TS / 2); } if (town) continue; } double e = cell < 0 ? 110 : near[cell * 2] / 2.3; int g = Clump; double s2 = 7, tall = 0.62, own = 0;
            if (road < 34) { if (h3 < 0.5) { g = Clump; s2 = 8; } else if (h3 < 0.76) { g = Long; s2 = 11; } else if (h3 < 0.87) { g = Seed; s2 = 11; own = 0.3; } else if (h3 < 0.92) { g = Parsley; s2 = 17; own = 1; } else if (h3 < 0.965) { g = Butter; s2 = 10; own = 0.7; } else { g = Nettle; s2 = 14; own = 1; } if (t == 9 && s2 > 9) { g = Clover; s2 = 6; own = 0.7; } }
            else if (e < 27 && t != 9) { if (e < 9) continue; if (h3 < 0.4) { g = Long; s2 = 13; } else if (h3 < 0.62) { g = Nettle; s2 = 17; own = 1; } else if (h3 < 0.78) { g = Fern; s2 = 17; own = 1; } else { g = Seed; s2 = 12; own = 0.3; } }
            else if (t == 4) { if (e < 36) continue; g = Barley; s2 = 17; own = 1; tall = 0.52; }
            else if (t == 2) { g = Stub; s2 = 9; own = 1; if (h3 > 0.93) { g = Clump; own = 0; } }
            else if (t is 5 or 15 or 3) { if (e < 44 || t == 3 && h3 > 0.05) continue; if (t != 3) { double an = book[id * 4 + 2] / 255.0 * Math.PI, dx = -Math.Sin(an), dz = Math.Cos(an), per = t == 5 ? 17 : 7, q = x * dx + z * dz + (NzG(x, z) - 0.5) * 60, o = Math.Floor(q / per + 0.5) * per - q; x += dx * o; z += dz * o; if (t == 15 && h3 < 0.3) continue; } g = t == 5 ? Spud : t == 15 ? Corn : Clump; s2 = t == 5 ? 15 : 7; own = t == 3 ? 0 : 1; }
            else if (t == 6) { double cl = Hash(Math.Floor(x / 34), Math.Floor(z / 34) + 9); if (cl < 0.55 && h3 < 0.75) { g = Rush; s2 = 14; own = 1; tall = 0.72; } else { g = h3 < 0.6 ? Clump : Long; s2 = 9; } }
            else if (t is 7 or 12 or 11) { double cl = Hash(Math.Floor(x / 52), Math.Floor(z / 52) + 5); if (cl < 0.4) { g = Heather; s2 = 13; own = 1; } else if (cl > (t == 11 ? 0.62 : 0.84)) { if (h3 < 0.45) { g = Gorse; s2 = 24; own = 1; } else { g = Fern; s2 = 15; own = 1; } } else { g = h3 < 0.5 ? Seed : Long; s2 = 12; own = 0.25; } }
            else if (t == 10) { if (h3 < 0.55) continue; g = h3 < 0.85 ? Fern : Long; s2 = 15; own = g == Fern ? 1 : 0; }
            else if (t == 9) { if (h3 < 0.2) continue; s2 = 10; tall = 0.06; g = h3 > 0.93 ? Clover : Clump; own = h3 > 0.93 ? 0.6 : 0; }
            else { double pt = Hash(Math.Floor(x / 70), Math.Floor(z / 70) + 3); bool m = t == 8; g = m ? h3 < 0.42 ? Seed : h3 < 0.7 ? Long : h3 < 0.86 ? Butter : Clover : h3 < 0.62 ? Clump : h3 < 0.8 ? Long : pt < 0.3 ? Butter : pt < 0.55 ? Clover : h3 > 0.985 ? Ragwort : Clump; s2 = m ? 10.5 : g == Ragwort ? 17 : g == Long ? 8 : 7; own = g is Butter or Clover ? 0.7 : g == Ragwort ? 1 : g == Seed ? 0.3 : 0; if (g == Clump) { s2 = t == 1 ? 13 : 12; tall = t == 1 ? 0.1 : 0.12 + 0.3 * Math.Max(0, h4 - 0.75); } else if (!m && g != Ragwort) { s2 = 10; tall = 0.24; } if (t == 1 && h3 > 0.8) { g = Clump; own = 0; s2 = 13; tall = 0.1; } }
            if (wide && g is Clump or Clover && s2 < 14 && t is 0 or 1 or 8 or 9) continue; if (feel.Inside(x, z, 7) || feel.Bare(x, z) || feel.Wet(x, z, 14)) continue; if (g is Nettle or Fern or Ragwort && feel.Inside(x, z, 90)) { if (h4 < 0.5) continue; g = Clump; s2 = 9; tall = 0.12; own = 0; } double rare = 0.86 + h4 * 0.28, kk = 1.35 * rare, sz = s2 * (0.72 + h4 * 0.6), ow = rare * Dull[g]; int col = 65536 * 4 + id * 4, w = c++ * 16;
            B[w] = B[w + 5] = B[w + 10] = (float)sz; B[w + 3] = (float)x; B[w + 7] = (float)(feel.Ground(x, z) - 0.5); B[w + 11] = (float)z; B[w + 12] = (float)Mix(lin[book[col]] * 0.53 * kk, ow, own); B[w + 13] = (float)Mix(lin[book[col + 1]] * 0.6 * kk, ow, own); B[w + 14] = (float)Mix(lin[book[col + 2]] * 0.5 * kk, ow * 0.95, own); B[w + 15] = (float)(g + Math.Min(0.95, tall * (0.7 + h3 * 0.6)));
        }
        return c;
    }
    // short grass between the plants, thick, wherever it is grass that grows. (Not in the browser game. The shader thins it out as it gets further off)
    int Sward(int tx, int tz, double TS, int K, float[] B)
    {
        if (north != null && Packer.InNorth((tx + 0.5) * TS, (tz + 0.5) * TS)) return north.Sward(tx, tz, TS, K, B); if ((tx + 0.5) * TS < seam) return west.Sward(tx, tz, TS, K, B); if (feel.Water(tx * TS, tz * TS, out _) < -150) return 0; int c = 0; bool town = false, asked = false; int m = (int)Math.Round(Math.Sqrt(K)); double step = TS / m; foreach (int p in Mixed(m * m))
        {
            int i = p % m, j = p / m;
            double h1 = Hash(tx * 131 + i * 7, tz * 117 + j * 3), h2 = Hash(tz * 129 + j * 5, tx * 113 + i * 9), h3 = Hash(tx * 107 + i, tz * 105 - j * 11), x = tx * TS + (i + h1) * step, z = tz * TS + (j + h2) * step; int cell = Cell(x, z), id = cell < 0 ? 0 : lab[cell * 2] | lab[cell * 2 + 1] << 8, t = book[id * 4] >> 4; if (t is 13 or 14) continue;
            double edge = feel.Edge(x, z), road = cell >= 0 && near[cell * 2 + 1] > 0 || edge < 90 ? Math.Min(edge, feel.SideClear(x, z)) : 90; if (road < 3) continue; bool verge = road < 34; if (road < 43) { if (!asked) { asked = true; town = feel.InTown((tx + 0.5) * TS, (tz + 0.5) * TS); } if (town && road < 34) continue; } double e = cell < 0 ? 110 : near[cell * 2] / 2.3; if (e < 7) continue;
            if (!verge && (t is 2 or 3 or 4 or 5 or 15 || t is 7 or 10 or 11 or 12 && h3 < 0.5) || feel.Inside(x, z, 4) || feel.Bare(x, z) || feel.Wet(x, z, 10)) continue;
            double sz = 0.8 + h3 * 0.4, kk = 1.3 * (0.84 + h2 * 0.32); int col = 65536 * 4 + id * 4, w = c++ * 16; B[w] = B[w + 5] = B[w + 10] = (float)sz; B[w + 3] = (float)x; B[w + 7] = (float)(feel.Ground(x, z) - 0.3); B[w + 11] = (float)z; B[w + 12] = (float)(lin[book[col]] * 0.53 * kk); B[w + 13] = (float)(lin[book[col + 1]] * 0.6 * kk); B[w + 14] = (float)(lin[book[col + 2]] * 0.5 * kk); B[w + 15] = (float)((t == 9 ? 1.6 : t == 1 ? 3.2 : 4.6) * (0.7 + h1 * 0.8) + 16 * t);
        }
        // how early each gives out as it gets further off, the last in the list first (sward.gdshader reads it out of the middle row), so that a patch far off can leave the end of its list undrawn
        for (int i = 0; i < c; i++) B[i * 16 + 5] *= 1 - (i + 0.5f) / c * 0.96f; return c;
    }
}
