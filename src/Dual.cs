using Godot;
using System;
using System.Collections.Generic;

/// The dual carriageway to Letterkenny. The map has its two sides as two roads near each other, and that was all it had: traffic went both ways on each. Here each pair is found, and which way each side goes worked out (keep left, so the other side is always on the driver's right).
/// Traffic.cs keeps to it (Wrong), with a slow lane and a fast one, and DualMake lays what lies between: kerbs, grass and a crash barrier, arrows on the tar and signs at the ends
public class Dual
{
    /// one side, as the points of the road in the order they're driven. Off: how far the other side's middle is from each, to the right (0: it isn't there)
    public sealed class Side { public readonly List<int> At = new(); public readonly List<double> Off = new(); public double Long; public int Other = -1; }
    public readonly List<Side> Sides = new(); readonly HashSet<long> wrong = new(), on = new(); static long K(int a, int b) => (long)a * 1000003 + b;
    /// is it against the traffic to go from a to b?
    public bool Wrong(int a, int b) => wrong.Contains(K(a, b)); /* (the roundabouts: Rounds.cs) */ public void OneWay(int a, int b) { wrong.Add(K(b, a)); wrong.Remove(K(a, b)); } public void BothWays(int a, int b) { wrong.Remove(K(a, b)); wrong.Remove(K(b, a)); } /* is that bit of road one side of it? */ public bool On(int a, int b) => on.Contains(K(a, b)); public bool Any => Sides.Count > 0;
    const double Near = 95, Far = 430;

    public Dual(Traffic t, Func<double, double, bool> about)
    {
        var ND = t.ND; bool Big(int i) => ND[i].Code == 0 && about(ND[i].X, ND[i].Y); double Ang(int a, int b) => Math.Atan2(ND[b].Y - ND[a].Y, ND[b].X - ND[a].X);
        // the big roads there, cut into strands that go straight on through the junctions
        var used = new HashSet<long>(); var strands = new List<List<int>>(); int Next(int a, int b) { int got = -1; double best = .6; double h = Ang(a, b); foreach (int j in ND[b].To) { if (j == a || !Big(j) || used.Contains(K(b, j))) continue; double u = Math.Abs(CarSim.WrapA(Ang(b, j) - h)); if (u < best) { best = u; got = j; } } return got; }
        for (int i = 0; i < ND.Count; i++) if (Big(i)) foreach (int j in ND[i].To) { if (!Big(j) || used.Contains(K(i, j))) continue; var l = new LinkedList<int>(); l.AddLast(i); l.AddLast(j); used.Add(K(i, j)); used.Add(K(j, i)); int a = i, b = j, n; while ((n = Next(a, b)) >= 0) { l.AddLast(n); used.Add(K(b, n)); used.Add(K(n, b)); a = b; b = n; } a = j; b = i; while ((n = Next(a, b)) >= 0) { l.AddFirst(n); used.Add(K(b, n)); used.Add(K(n, b)); a = b; b = n; } if (l.Count > 6) strands.Add(new(l)); }
        // what runs beside each bit: another strand going the same way or the opposite, not too near and not too far
        var by = new Feel.Grid<(int s, int k)>(500); for (int s = 0; s < strands.Count; s++) for (int k = 0; k + 1 < strands[s].Count; k++) { var a = ND[strands[s][k]]; var b = ND[strands[s][k + 1]]; by.Put((s, k), Math.Min(a.X, b.X) - Far, Math.Min(a.Y, b.Y) - Far, Math.Max(a.X, b.X) + Far, Math.Max(a.Y, b.Y) + Far); }
        for (int s = 0; s < strands.Count; s++)
        {
            var S = strands[s]; var off = new double[S.Count]; double vote = 0; for (int k = 0; k + 1 < S.Count; k++)
            {
                var a = ND[S[k]]; var b = ND[S[k + 1]]; double h = Math.Atan2(b.Y - a.Y, b.X - a.X), l = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y)), mx = (a.X + b.X) / 2, my = (a.Y + b.Y) / 2, got = 0, least = Far; foreach (var (o, q) in by.At(mx, my)) { if (o == s && Math.Abs(q - k) < 30) continue; var c = ND[strands[o][q]]; var d = ND[strands[o][q + 1]]; double g = Math.Atan2(d.Y - c.Y, d.X - c.X), turn = Math.Abs(CarSim.WrapA(g - h)); turn = Math.Min(turn, Math.PI - turn); if (turn > .32) continue; double L = Math.Sqrt((d.X - c.X) * (d.X - c.X) + (d.Y - c.Y) * (d.Y - c.Y)); if (L < 1) continue; double u = ((mx - c.X) * (d.X - c.X) + (my - c.Y) * (d.Y - c.Y)) / L; if (u < -5 || u > L + 5) continue; double fx = c.X + (d.X - c.X) * u / L - mx, fy = c.Y + (d.Y - c.Y) * u / L - my, right = -Math.Sin(h) * fx + Math.Cos(h) * fy; if (Math.Abs(right) > Near && Math.Abs(right) < least) { least = Math.Abs(right); got = right; } }
                off[k] = got; vote += Math.Sign(got) * l;
            }
            // the ends of it that have nothing beside them are ordinary road again
            int from = 0, to = S.Count - 2; bool Beside(int k) { int n = 0; for (int i = Math.Max(0, k); i < Math.Min(off.Length, k + 6); i++) if (off[i] != 0 && Math.Sign(off[i]) == Math.Sign(vote)) n++; return n >= 5; } while (from < to && !Beside(from)) from++; while (to > from && !Beside(to - 5)) to--; double len = 0, with = 0; for (int k = from; k <= to; k++) { double l = Math.Sqrt(Math.Pow(ND[S[k + 1]].X - ND[S[k]].X, 2) + Math.Pow(ND[S[k + 1]].Y - ND[S[k]].Y, 2)); len += l; if (Math.Sign(off[k]) == Math.Sign(vote)) with += l; }
            if (len < 2500 || with < len * .6) continue; var side = new Side { Long = len }; if (vote > 0) for (int k = from; k <= to + 1; k++) { side.At.Add(S[k]); side.Off.Add(k <= to && off[k] > 0 ? off[k] : 0); } else for (int k = to + 1; k >= from; k--) { side.At.Add(S[k]); side.Off.Add(k > from && off[k - 1] < 0 ? -off[k - 1] : 0); } Sides.Add(side); for (int k = 0; k + 1 < side.At.Count; k++) { int a = side.At[k], b = side.At[k + 1]; wrong.Add(K(b, a)); on.Add(K(a, b)); on.Add(K(b, a)); }
        }
    }
}
public partial class Main
{
    // what's between the two sides, where their tar meets: a kerb, grass, and a steel barrier with a rail each way. It stops for every road that crosses, and for a gap to turn in every quarter of a mile
    const double HalfMid = 11; int dualGaps, dualBars;
    void DualMake()
    {
        var D = traffic.Two; if (!D.Any) return; var ND = traffic.ND; ShaderMaterial M(float r, float g, float b, float lift = 0, float grain = 1) { var m = new ShaderMaterial { Shader = world.Sh("plain2") }; m.SetShaderParameter("col", new Vector4(r, g, b, 1)); m.SetShaderParameter("grain", grain); m.SetShaderParameter("lift", lift); return m; }
        var grass = M(.085f, .135f, .035f); var kerb = M(.36f, .355f, .33f); var steel = M(.42f, .44f, .45f, 0, .35f); var paint = M(.72f, .72f, .68f, .0035f, .5f); var red = M(.52f, .02f, .02f, 0, 0); var white = M(.85f, .85f, .85f, 0, 0); var h = new Dictionary<ShaderMaterial, City.Heap>(); Vector3 mid = default; void Begin(Vector3 at) { mid = at; h.Clear(); } City.Heap H(ShaderMaterial m) => h.TryGetValue(m, out var q) ? q : h[m] = new();
        void End() { foreach (var (m, q) in h) if (q.Any) root.AddChild(new MeshInstance3D { Mesh = q.Mesh(), MaterialOverride = m, Position = mid, VisibilityRangeEnd = m == paint ? 700 : 1700, CastShadow = m == steel || m == red ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off }); }
        Vector3 G(double x, double y, double up) => new((float)x, (float)(feel.Ground(x, y) + up), (float)y);
        for (int s = 0; s < D.Sides.Count; s++)
        {
            var S = D.Sides[s]; int n = S.At.Count; var X = new double[n]; var Y = new double[n]; var A = new double[n]; var O = new double[n]; for (int i = 0; i < n; i++) { X[i] = ND[S.At[i]].X; Y[i] = ND[S.At[i]].Y; } for (int i = 0; i < n; i++) { int a = Math.Max(0, i - 1), b = Math.Min(n - 1, i + 1); A[i] = Math.Atan2(Y[b] - Y[a], X[b] - X[a]); double sum = 0; int c = 0; for (int j = Math.Max(0, i - 3); j <= Math.Min(n - 1, i + 3); j++) if (S.Off[j] > 0) { sum += S.Off[j]; c++; } O[i] = c > 0 ? sum / c : 0; }
            var cross = new bool[n]; for (int i = 0; i < n; i++) foreach (int j in ND[S.At[i]].To) if (!D.On(S.At[i], j) && ND[j].Code <= 3) for (int k = Math.Max(0, i - 2); k <= Math.Min(n - 1, i + 2); k++) cross[k] = true;
            // (a road joining the other side has to have its gap too)
            foreach (var T in D.Sides) if (T != S) foreach (int q in T.At) { bool j2 = false; foreach (int j in ND[q].To) if (!D.On(q, j) && ND[j].Code <= 3) j2 = true; if (!j2) continue; for (int i = 0; i < n; i++) if (Far(X[i], Y[i], ND[q].X, ND[q].Y) < O[i] + 120) cross[i] = true; }
            bool Narrow(int i) => O[i] is > 90 and < 192; bool Laid(int i) => i >= 2 && i + 3 < n && Narrow(i) && Narrow(i + 1) && !cross[i] && !cross[i + 1] && i % 26 != 13; (double x, double y) At(int i, double left) => (X[i] + Math.Sin(A[i]) * left, Y[i] - Math.Cos(A[i]) * left);
            for (int from = 0; from < n - 1; from += 12)
            {
                Begin(G(X[from], Y[from], 0)); for (int i = from; i < Math.Min(from + 12, n - 1); i++)
                {
                    // the paint: between the lanes, and along by the middle; and an arrow in each lane now and then
                    Vector3 L(int k, double left, double t = 0) { var a = At(k, left); var b = At(k + 1, left); return G(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, .5) - mid; } void Line(double left, double t0, double t1, double w) => H(paint).Quad(L(i, left - w, t0), L(i, left + w, t0), L(i, left + w, t1), L(i, left - w, t1), Vector3.Up);
                    if (Narrow(i) && Narrow(i + 1) && i > 0) { if (!cross[i]) { Line(7, .2, .75, 1.3); if (Laid(i)) Line(-(O[i] / 2 - HalfMid - 5), 0, 1, 1.1); } }
                    if (i % 16 == 5 && !cross[i]) foreach (double lane in new[] { 45.0, -Fast(O[i]) }) { double r = 1; H(paint).Quad(L(i, lane - r, .15), L(i, lane + r, .15), L(i, lane + r, .6), L(i, lane - r, .6), Vector3.Up); H(paint).Tri(L(i, lane - 4.6, .6), L(i, lane + 4.6, .6), L(i, lane, .95), Vector3.Up); }
                    // the middle, laid from the one side only
                    if (s % 2 != 0 || !Laid(i)) continue; Vector3 C(int k, double left, double up) { var (x, y) = At(k, -O[k] / 2 + left); double g = Math.Max(feel.Ground(x, y), Math.Max(feel.Ground(At(k, -O[k] / 2 - HalfMid).x, At(k, -O[k] / 2 - HalfMid).y), feel.Ground(At(k, -O[k] / 2 + HalfMid).x, At(k, -O[k] / 2 + HalfMid).y))); return new Vector3((float)x, (float)(g + up), (float)y) - mid; }
                    float K = 2.6f; H(grass).Quad(C(i, -HalfMid + 2, K), C(i, HalfMid - 2, K), C(i + 1, HalfMid - 2, K), C(i + 1, -HalfMid + 2, K), Vector3.Up); var side = new Vector3((float)Math.Sin(A[i]), 0, (float)-Math.Cos(A[i])); foreach (int z in new[] { -1, 1 }) { double e = HalfMid * z, f = (HalfMid - 2) * z; H(kerb).Quad(C(i, e, K), C(i, f, K), C(i + 1, f, K), C(i + 1, e, K), Vector3.Up); H(kerb).Quad(C(i, e, -5), C(i + 1, e, -5), C(i + 1, e, K), C(i, e, K), side * z); }
                    var along = (C(i + 1, 0, 0) - C(i, 0, 0)).Normalized(); foreach (var (open, k, w) in new[] { (!Laid(i - 1), i, -along), (!Laid(i + 1), i + 1, along) }) if (open) H(kerb).Quad(C(k, -HalfMid, -5), C(k, HalfMid, -5), C(k, HalfMid, K), C(k, -HalfMid, K), w);
                    H(steel).Block(C(i, -1, 0) - along, C(i, -1, 0) + along, side, 2, 11.5f, .8f); foreach (int z in new[] { -1, 1 }) { var a = C(i, 1.2 * z, 7); var b = C(i + 1, 1.2 * z, 7); H(steel).Block(a, b, side * z, 1.1f, 1.7f, 1.05f); H(steel).Block(a + Vector3.Up * 1.7f, b + Vector3.Up * 1.7f, side * z, .5f, 1.3f, .75f); H(steel).Block(a + Vector3.Up * 3, b + Vector3.Up * 3, side * z, 1.1f, 1.7f, 1.05f); }
                    var (ax, ay) = At(i, -O[i] / 2); var (bx, by) = At(i + 1, -O[i + 1] / 2); feel.Add(new Feel.Box((ax + bx) / 2, (ay + by) / 2, Far(ax, ay, bx, by) + 2, 7, Math.Atan2(by - ay, bx - ax)) { Low = true }); dualBars++; if (!Laid(i + 1)) dualGaps++;
                }
                End();
            }
            // no entry, at the end that nobody is to come in by: a red round with a white bar, each side of the road
            Begin(G(X[n - 1], Y[n - 1], 0)); foreach (double left in new[] { 98.0, -(O[n - 4] > 0 ? O[n - 4] / 2 : 98) }) { var (x, y) = At(n - 4, left); var foot = G(x, y, -3) - mid; var on = new Vector3((float)Math.Cos(A[n - 4]), 0, (float)Math.Sin(A[n - 4])); var across = new Vector3(-on.Z, 0, on.X); H(steel).Pole(foot, foot + Vector3.Up * 37, .7f, .7f, 6); var c = foot + Vector3.Up * 38 + on * .9f; void Disc(ShaderMaterial m, float r, Vector3 at, Vector3 face) { for (int i = 0; i < 20; i++) { float a = i * MathF.Tau / 20, b = (i + 1) * MathF.Tau / 20; H(m).Tri(at, at + (across * MathF.Cos(a) + Vector3.Up * MathF.Sin(a)) * r, at + (across * MathF.Cos(b) + Vector3.Up * MathF.Sin(b)) * r, face); } } Disc(white, 7.4f, c, on); Disc(red, 6.8f, c + on * .1f, on); Disc(steel, 7.4f, c - on * .1f, -on); H(white).Quad(c + on * .2f - across * 4.6f - Vector3.Up * 1.1f, c + on * .2f + across * 4.6f - Vector3.Up * 1.1f, c + on * .2f + across * 4.6f + Vector3.Up * 1.1f, c + on * .2f - across * 4.6f + Vector3.Up * 1.1f, on); } End();
        }
    }
    /// how far to the right of the middle of its own side the fast lane is, with the other side so far off
    public static double Fast(double off) => off <= 0 ? 34 : Math.Clamp(off / 2 - 34, 16, 40);
    /// --dual: what was found. --dual=drive (with --headless --fixed-fps 60): a crowd of traffic out there for two minutes, and does it keep to its own side
    void DualTell() { foreach (var s in traffic.Two.Sides) { var a = traffic.ND[s.At[0]]; var b = traffic.ND[s.At[^1]]; GD.Print($"side: {s.At.Count} points, {s.Long:0} long, from {a.X:0},{a.Y:0} to {b.X:0},{b.Y:0}"); } GD.Print($"{dualBars} lengths of barrier, {dualGaps} gaps in it"); }
}
public partial class Main
{
    double duT, duWrong, duAll, duSum, duStill; int duFast; bool duOn; readonly HashSet<Car> duGone = new();
    /// --dual=drive: 24 cars put on it, two minutes of them
    void DualDrive(double dt)
    {
        var D = traffic.Two; if (!duOn) { duOn = true; int k = 0; foreach (var d in drivers) { var S = D.Sides[k % 2]; int at = 40 + k * 16 % (S.At.Count - 90); traffic.Put(d, S.At[at]); d.C.Sim.Speed = 200; k++; } var m = traffic.ND[D.Sides[0].At[240]]; px = m.X + 300; py = m.Y - 260; } duT += dt;
        foreach (var d in drivers) { int a = d.Way[0], b = d.Way[1]; if (!D.On(a, b)) continue; var n = traffic.ND[a]; var q = traffic.ND[b]; double h = Math.Atan2(q.Y - n.Y, q.X - n.X); duAll += dt; duSum += Math.Abs(d.C.Sim.Speed) * dt; if (D.Wrong(a, b) || Math.Cos(d.C.Sim.Angle - h) < -.3) duWrong += dt; if (Math.Abs(d.C.Sim.Speed) < 12) duStill += dt; if (d.FastK > .8) { duFast++; duGone.Add(d.C); } }
        if (duT < 110) return; int bad = 0; void Is(string s, bool ok) { GD.Print($"  {s}: {(ok ? "yes" : "NO")}"); if (!ok) bad++; } Is($"the two sides found, and a barrier between ({D.Sides.Count} sides, {dualBars} lengths)", D.Sides.Count == 2 && dualBars > 300); Is($"nobody goes the wrong way up it ({duWrong / duAll * 100:0.0} in 100 of the time)", duWrong < duAll * .01); Is($"they get on with it: {duSum / duAll * .19:0} km/h, at a stand {duStill / duAll * 100:0.0} in 100", duSum / duAll > 200 && duStill < duAll * .06); Is($"some in the fast lane ({duGone.Count} of {drivers.Count} cars)", duGone.Count > 3);
        foreach (var (f, t) in new[] { ("LETTERKENNY", "MANORCUNNINGHAM"), ("MANORCUNNINGHAM", "LETTERKENNY") }) { var A = feel.Towns.Find(v => v.Name == f); var B = feel.Towns.Find(v => v.Name == t); var w = traffic.Route(Near(A.X, A.Y), Near(B.X, B.Y)); int wr = 0, used = 0; for (int i = 0; i + 1 < w.Count; i++) { if (D.Wrong(w[i], w[i + 1])) wr++; if (D.On(w[i], w[i + 1])) used++; } Is($"the way from {f} to {t} goes by the right side of it ({used} bits, {wr} wrong)", used > 100 && wr == 0); }
        GD.Print(bad == 0 ? "dual: all as it should be" : $"dual: {bad} WRONG"); GetTree().Quit();
    }
}
