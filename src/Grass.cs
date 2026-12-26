using Godot;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

/// What's growing round his feet: game/growth.js of the browser game, by the same sums, so the same plant is in the same place. Only what's near the eye is there at all: patches of 96 units, worked out by another thread as he goes
public partial class Grass : Node3D
{
    const int Clump = 0, Long = 1, Seed = 2, Rush = 3, Heather = 4, Barley = 5, Stub = 6, Spud = 7, Butter = 8, Clover = 9, Ragwort = 10, Nettle = 11, Fern = 12, Gorse = 13, Corn = 14, Parsley = 15; const double TS = 96;
    static readonly double[] Dull = { 0.7, 0.7, 0.45, 0.8, 0.75, 0.42, 0.42, 0.8, 0.75, 0.75, 0.7, 0.8, 0.75, 0.5, 0.7, 0.6 }; readonly Feel feel; readonly byte[] lab, near, book, nz; readonly int W, H; readonly float[] lin = new float[256]; readonly ShaderMaterial mat; readonly Mesh mesh, tuft; readonly ShaderMaterial blades; int n, K, K2; MultiMeshInstance3D[] low = Array.Empty<MultiMeshInstance3D>(); MultiMeshInstance3D[] at = Array.Empty<MultiMeshInstance3D>(); (int, int)[] slot = Array.Empty<(int, int)>(); int turn; Task busy; readonly ConcurrentQueue<(int turn, int s, float[] b, int c, float[] b2, int c2)> done = new(); double lx = 1e9, lz = 1e9;
    public Grass(World w, Feel f)
    {
        feel = f; var m = w.MatJ[Pack.I(f.Base.J, "fields")].GetProperty("f"); string N(string k) => m.GetProperty(k).GetString(); lab = w.TexBytes(N("uFLab")); near = w.TexBytes(N("uFNear")); book = w.TexBytes(N("uFBook")); nz = w.TexBytes(N("uFNz")); var z = Pack.Fs(m.GetProperty("uFSize")); W = (int)z[0]; H = (int)z[1]; for (int i = 0; i < 256; i++) { float s = i / 255f; lin[i] = s <= 0.04045f ? s / 12.92f : MathF.Pow((s + 0.055f) / 1.055f, 2.4f); }
        var P = new List<float>(); var Q = new List<float>(); var T = new List<float>(); var I = new List<int>(); foreach (int a in new[] { 0, 1 }) { int b = P.Count / 3; foreach (var (x, y) in new[] { (-0.5f, 0f), (0.5f, 0f), (0.5f, 1f), (-0.5f, 1f) }) { P.AddRange(new[] { x, y, a }); Q.AddRange(new[] { 0f, 1, 0 }); T.AddRange(new[] { x + 0.5f, y }); } I.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); } mesh = World.Lump(P.ToArray(), Q.ToArray(), 3, T.ToArray(), null, 0, I.ToArray());
        // a tuft: two dozen blades, a triangle each
        P.Clear(); Q.Clear(); T.Clear(); I.Clear(); var rnd = new Random(7); for (int i = 0; i < 26; i++) { double a = rnd.NextDouble() * 6.2832, q = Math.Sqrt(rnd.NextDouble()) * 4.6, f2 = rnd.NextDouble() * 3.1416, lean = 0.4 + rnd.NextDouble() * 1.1, wa = rnd.NextDouble() * 6.2832, wd = 0.13 + rnd.NextDouble() * 0.09; float bx = (float)(Math.Cos(a) * q), bz = (float)(Math.Sin(a) * q), dx = (float)(Math.Cos(f2) * wd), dz = (float)(Math.Sin(f2) * wd); int b = P.Count / 3; foreach (var (s, y) in new[] { (-1f, 0f), (1f, 0f), (0f, 1f) }) { P.AddRange(new[] { bx + dx * s, y, bz + dz * s }); Q.AddRange(new[] { 0f, 1, 0 }); T.AddRange(new[] { (float)(Math.Cos(wa) * lean), (float)(Math.Sin(wa) * lean) }); } I.AddRange(new[] { b, b + 1, b + 2 }); } tuft = World.Lump(P.ToArray(), Q.ToArray(), 3, T.ToArray(), null, 0, I.ToArray()); blades = new ShaderMaterial { Shader = w.Sh("sward") };
        mat = new ShaderMaterial { Shader = w.Sh("grass") }; var g = f.Base.J.GetProperty("grass"); mat.SetShaderParameter("map", Pack.Make(g, f.Base.Bytes(g), true));
    }
    public void Quality(int q)
    {
        turn++; foreach (var o in at) o.Free(); foreach (var o in low) o.Free(); K2 = q > 2 ? 400 : q > 1 ? 289 : 0; (n, K) = q > 2 ? (13, 110) : q > 1 ? (9, 78) : q > 0 ? (5, 60) : (0, 0); at = new MultiMeshInstance3D[n * n]; low = new MultiMeshInstance3D[K2 > 0 ? n * n : 0]; slot = new (int, int)[n * n]; Array.Fill(slot, (1 << 30, 0)); lx = 1e9; mat.SetShaderParameter("reach", (float)(n * TS / 2 - TS / 2)); blades.SetShaderParameter("reach", (float)(n * TS / 2 - TS / 2));
        MultiMeshInstance3D One(Mesh m, Material a, int k) { var o = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = m, InstanceCount = k, VisibleInstanceCount = 0 }, MaterialOverride = a, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(o); return o; }
        for (int i = 0; i < low.Length; i++) low[i] = One(tuft, blades, K2);
        for (int i = 0; i < at.Length; i++) { at[i] = One(mesh, mat, K); }
    }
    public void Follow(double x, double z)
    {
        for (int i = 0; i < 3 && done.TryDequeue(out var q); i++) if (q.turn == turn) { at[q.s].Multimesh.Buffer = q.b; at[q.s].Multimesh.VisibleInstanceCount = q.c; if (q.b2 != null) { low[q.s].Multimesh.Buffer = q.b2; low[q.s].Multimesh.VisibleInstanceCount = q.c2; } }
        if (n == 0 || Math.Abs(x - lx) < 24 && Math.Abs(z - lz) < 24 || busy is { IsCompleted: false }) return; lx = x; lz = z; int i0 = (int)Math.Round(x / TS - n / 2.0), j0 = (int)Math.Round(z / TS - n / 2.0); var todo = new List<(double, int, int, int)>(); for (int j = j0; j < j0 + n; j++) for (int i = i0; i < i0 + n; i++) { int s = ((j % n + n) % n) * n + (i % n + n) % n; if (slot[s] != (i, j)) { slot[s] = (i, j); todo.Add((Math.Pow((i + 0.5) * TS - x, 2) + Math.Pow((j + 0.5) * TS - z, 2), s, i, j)); } }
        if (todo.Count == 0) return; todo.Sort(); int t = turn, k = K, k2 = K2; busy = Task.Run(() => { try { foreach (var (_, s, i, j) in todo) { if (t != turn) return; var b = new float[k * 16]; int c = Fill(i, j, k, b); var b2 = k2 > 0 ? new float[k2 * 16] : null; done.Enqueue((t, s, b, c, b2, k2 > 0 ? Sward(i, j, k2, b2) : 0)); } } catch (Exception e) { GD.PushError(e.ToString()); } });
    }
    static int I32(double v) => (int)(long)v; static double Hash(double a, double b) { unchecked { int h = I32(a) * 374761393 + I32(b) * 668265263; h = (h ^ (int)((uint)h >> 13)) * 1274126177; return (uint)(h ^ (int)((uint)h >> 16)) / 4294967296.0; } }
    int Cell(double x, double y) { int i = (int)Math.Floor((x - Feel.X0) / 40), j = (int)Math.Floor((y - Feel.Y0) / 40); return i < 0 || j < 0 || i >= W || j >= H ? -1 : j * W + i; }
    static double Mix(double a, double b, double t) => a + (b - a) * t;
    double NzG(double x, double y) { x = ((x / 5200) % 1 + 1) % 1 * 256 - 0.5; y = ((y / 5200) % 1 + 1) % 1 * 256 - 0.5; int i = (int)Math.Floor(x), j = (int)Math.Floor(y); double f = x - i, g = y - j; double h(int a, int b) => nz[((b & 255) * 256 + (a & 255)) * 4 + 1]; return Mix(Mix(h(i, j), h(i + 1, j), f), Mix(h(i, j + 1), h(i + 1, j + 1), f), g) / 255; }
    int Fill(int tx, int tz, int K, float[] B)
    {
        double X0 = tx * TS, Z0 = tz * TS; if (X0 < Feel.X0 || Z0 < Feel.Y0 || X0 > Feel.X0 + (feel.NX - 1) * 80 || Z0 > Feel.Y0 + (feel.NY - 1) * 80 || feel.Water(X0, Z0, out _) < -150) return 0; int c = 0; bool town = false, asked = false;
        for (int k = 0; k < K; k++)
        {
            double h1 = Hash(tx * 31 + k * 7.7, tz * 17 - k * 3.1), h2 = Hash(tz * 29 + k * 5.3, tx * 13 + k * 9.1), h3 = Hash(tx * 7 + k * 1.9, tz * 5 + k * 11.3), h4 = Hash(tx * 3 - k * 6.1, tz * 11 + k * 2.3), x = (tx + h1) * TS, z = (tz + h2) * TS; int cell = Cell(x, z), id = cell < 0 ? 0 : lab[cell * 2] | lab[cell * 2 + 1] << 8, t = book[id * 4] >> 4; if (t is 13 or 14) continue;
            double edge = feel.Edge(x, z), road = cell >= 0 && near[cell * 2 + 1] > 0 || edge < 90 ? Math.Min(edge, feel.SideClear(x, z)) : 90; if (road < 5) continue; if (road < 43) { if (!asked) { asked = true; town = feel.InTown(X0 + 48, Z0 + 48); } if (town) continue; } double e = cell < 0 ? 110 : near[cell * 2] / 2.3; int g = Clump; double s2 = 7, tall = 0.62, own = 0;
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
            if (feel.Inside(x, z, 7) || feel.Bare(x, z) || feel.Wet(x, z, 14)) continue; if (g is Nettle or Fern or Ragwort && feel.Inside(x, z, 90)) { if (h4 < 0.5) continue; g = Clump; s2 = 9; tall = 0.12; own = 0; } double rare = 0.86 + h4 * 0.28, kk = 1.35 * rare, sz = s2 * (0.72 + h4 * 0.6), ow = rare * Dull[g]; int col = 65536 * 4 + id * 4, w = c++ * 16;
            B[w] = B[w + 5] = B[w + 10] = (float)sz; B[w + 3] = (float)x; B[w + 7] = (float)(feel.Ground(x, z) - 0.5); B[w + 11] = (float)z; B[w + 12] = (float)Mix(lin[book[col]] * 0.53 * kk, ow, own); B[w + 13] = (float)Mix(lin[book[col + 1]] * 0.6 * kk, ow, own); B[w + 14] = (float)Mix(lin[book[col + 2]] * 0.5 * kk, ow * 0.95, own); B[w + 15] = (float)(g + Math.Min(0.95, tall * (0.7 + h3 * 0.6)));
        }
        return c;
    }
    // short grass between the plants, thick, wherever it is grass that grows. (Not in the browser game. The shader thins it out as it gets further off)
    int Sward(int tx, int tz, int K, float[] B)
    {
        if (feel.Water(tx * TS, tz * TS, out _) < -150) return 0; int c = 0; bool town = false, asked = false; double step = TS / Math.Sqrt(K); int m = (int)(TS / step); for (int j = 0; j < m; j++) for (int i = 0; i < m && c < K; i++)
        {
            double h1 = Hash(tx * 131 + i * 7, tz * 117 + j * 3), h2 = Hash(tz * 129 + j * 5, tx * 113 + i * 9), h3 = Hash(tx * 107 + i, tz * 105 - j * 11), x = tx * TS + (i + h1) * step, z = tz * TS + (j + h2) * step; int cell = Cell(x, z), id = cell < 0 ? 0 : lab[cell * 2] | lab[cell * 2 + 1] << 8, t = book[id * 4] >> 4; if (t is 13 or 14) continue;
            double edge = feel.Edge(x, z), road = cell >= 0 && near[cell * 2 + 1] > 0 || edge < 90 ? Math.Min(edge, feel.SideClear(x, z)) : 90; if (road < 3) continue; bool verge = road < 34; if (road < 43) { if (!asked) { asked = true; town = feel.InTown(tx * TS + 48, tz * TS + 48); } if (town && road < 34) continue; } double e = cell < 0 ? 110 : near[cell * 2] / 2.3; if (e < 7) continue;
            if (!verge && (t is 2 or 3 or 4 or 5 or 15 || t is 7 or 10 or 11 or 12 && h3 < 0.5) || feel.Inside(x, z, 4) || feel.Bare(x, z) || feel.Wet(x, z, 10)) continue;
            double sz = 0.8 + h3 * 0.4, kk = 1.3 * (0.84 + h2 * 0.32); int col = 65536 * 4 + id * 4, w = c++ * 16; B[w] = B[w + 5] = B[w + 10] = (float)sz; B[w + 3] = (float)x; B[w + 7] = (float)(feel.Ground(x, z) - 0.3); B[w + 11] = (float)z; B[w + 12] = (float)(lin[book[col]] * 0.53 * kk); B[w + 13] = (float)(lin[book[col + 1]] * 0.6 * kk); B[w + 14] = (float)(lin[book[col + 2]] * 0.5 * kk); B[w + 15] = (float)((t == 9 ? 1.6 : t == 1 ? 3.2 : 4.6) * (0.7 + h1 * 0.8));
        }
        return c;
    }
}
