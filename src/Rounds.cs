using Godot;
using System;
using System.Collections.Generic;

/// The roundabouts. data/rounds.json has every one there is, with the ring of it and its one-way slips in the order they're driven, out of OpenStreetMap (tools/rounds.pl). The traffic goes round them clockwise and by the right slip (Turn; Dual.cs keeps what's wrong).
/// The three big ones on the way in to Letterkenny are laid out as well (RoundsMake): a mown middle with a kerb, islands between in and out, lanes, places to yield, chevrons; and at the Dry Arch the two railway workers on their arch. The Polestar's poles are in Letterkenny.cs
public class Roundabouts
{
    public sealed class Ring { public string Name; public double X, Y, R; public List<double[]> Ways = new(), Slips = new(); public readonly List<int> At = new(); public double Hw, In; public int Turned; }
    public readonly List<Ring> All = new(); public static readonly string[] Laid = { "Polestar Roundabout", "Dry Arch Roundabout", "Pluck Roundabout" };
    public Roundabouts() { using var d = System.Text.Json.JsonDocument.Parse(FileAccess.GetFileAsString("res://data/rounds.json")); foreach (var e in d.RootElement.EnumerateArray()) { var r = new Ring { Name = e.GetProperty("name").GetString(), X = e.GetProperty("x").GetDouble(), Y = e.GetProperty("y").GetDouble(), R = e.GetProperty("r").GetDouble() }; foreach (var (k, l) in new[] { ("ring", r.Ways), ("slips", r.Slips) }) foreach (var w in e.GetProperty(k).EnumerateArray()) { var a = new double[w.GetArrayLength()]; for (int i = 0; i < a.Length; i++) a[i] = w[i].GetDouble(); l.Add(a); } All.Add(r); } }

    /// says which way each bit of road round them goes. A bit that would leave somebody with nowhere to go on to is let be
    public void Turn(Traffic t)
    {
        var ND = t.ND; foreach (var g in All)
        {
            var segs = new List<(double ax, double ay, double bx, double by, bool ring)>(); double x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9; foreach (var (l, ring) in new[] { (g.Ways, true), (g.Slips, false) }) foreach (var w in l) for (int i = 0; i + 3 < w.Length; i += 2) { segs.Add((w[i], w[i + 1], w[i + 2], w[i + 3], ring)); x0 = Math.Min(x0, Math.Min(w[i], w[i + 2])); x1 = Math.Max(x1, Math.Max(w[i], w[i + 2])); y0 = Math.Min(y0, Math.Min(w[i + 1], w[i + 3])); y1 = Math.Max(y1, Math.Max(w[i + 1], w[i + 3])); }
            var near = new HashSet<int>(); for (double x = x0 - 1000; x <= x1 + 1000; x += 1000) for (double y = y0 - 1000; y <= y1 + 1000; y += 1000) foreach (int i in t.By.At(x, y)) if (ND[i].X > x0 - 30 && ND[i].X < x1 + 30 && ND[i].Y > y0 - 30 && ND[i].Y < y1 + 30) near.Add(i);
            var turned = new List<(int a, int b)>(); foreach (int i in near) foreach (int j in ND[i].To)
            {
                if (j < i && near.Contains(j)) continue; var a = ND[i]; var b = ND[j]; double mx = (a.X + b.X) / 2, my = (a.Y + b.Y) / 2, dx = b.X - a.X, dy = b.Y - a.Y, l = Math.Sqrt(dx * dx + dy * dy), best = 24, way = 0, against = 24; bool on = false; if (l < 1) continue;
                foreach (var s in segs) { double ux = s.bx - s.ax, uy = s.by - s.ay, L = Math.Sqrt(ux * ux + uy * uy); if (L < 1) continue; double c = (dx * ux + dy * uy) / L / l; if (Math.Abs(c) < .8) continue; double u = Math.Clamp(((mx - s.ax) * ux + (my - s.ay) * uy) / L / L, 0, 1), d = Math.Sqrt(Math.Pow(s.ax + ux * u - mx, 2) + Math.Pow(s.ay + uy * u - my, 2)); if (d < best) { if (way != 0 && way != Math.Sign(c)) against = best; best = d; way = Math.Sign(c); on = s.ring; } else if (way != 0 && Math.Sign(c) != way) against = Math.Min(against, d); }
                if (way == 0 || !on && against - best < 5) continue; // (in and out on top of each other, where a slip begins: either)
                var (p, q) = way > 0 ? (i, j) : (j, i); turned.Add((p, q)); t.Two.OneWay(p, q); if (on) { g.Turned++; foreach (int k in new[] { p, q }) if (!g.At.Contains(k)) { g.At.Add(k); g.Hw = Math.Max(g.Hw, ND[k].Hw); } }
            }
            // (where one of them comes to nothing the far end has to stay open: a slip that stops at the edge of the map, or one the map-maker joined up some other way)
            bool more = true; for (int go = 0; go < 60 && more; go++) { more = false; foreach (var (p, q) in turned) if (!t.Two.Wrong(p, q) && t.Two.Wrong(q, p)) { bool open = false, from = false; foreach (int k in ND[q].To) open |= k != p && !t.Two.Wrong(q, k); foreach (int k in ND[p].To) from |= k != q && !t.Two.Wrong(k, p); if (!open || !from) { t.Two.BothWays(p, q); more = true; } } }
            g.In = g.R - g.Hw;
        }
    }
    /// is that the middle of one of the three, or its kerb? Nobody goes for a walk there
    public bool Middle(double x, double y) { foreach (var g in Mounds) if ((x - g.X) * (x - g.X) + (y - g.Y) * (y - g.Y) < (g.In + 16) * (g.In + 16)) return true; return false; }
    public readonly List<Ring> Mounds = new();
    /// how much higher the middle stands than the land under it: up a kerb, and then a gentle rise
    public const double Kerb = 2.6, Rise = 9; public static double Up(double d, double r) => d >= r ? 0 : Math.Min(1, (r - d) / 4) * Kerb + Rise * Math.Pow(1 - d / r * (d / r), 2);
}

public partial class Main
{
    void RoundsMake()
    {
        ShaderMaterial M(float r, float g, float b, float lift = 0, float grain = 1) { var m = new ShaderMaterial { Shader = world.Sh("plain2") }; m.SetShaderParameter("col", new Vector4(r, g, b, 1)); m.SetShaderParameter("grain", grain); m.SetShaderParameter("lift", lift); return m; }
        var grass = M(.075f, .15f, .032f); var kerb = M(.36f, .355f, .33f); var slab = M(.17f, .165f, .155f); var steel = M(.42f, .44f, .45f, 0, .35f); var bright = M(.62f, .64f, .66f, 0, .2f); var stone = M(.25f, .235f, .20f); var paint = M(.72f, .72f, .68f, .0035f, .5f); var red = M(.52f, .02f, .02f, 0, 0); var white = M(.85f, .85f, .85f, 0, 0); var black = M(.015f, .015f, .017f, 0, 0); var yellow = M(.85f, .56f, .02f, 0, 0); var blue = M(.02f, .10f, .45f, 0, 0); var shrub = M(.045f, .10f, .028f); var bloom = M(.55f, .06f, .10f); var gold = M(.75f, .45f, .04f);
        foreach (var g in traffic.Ring.All)
        {
            if (Array.IndexOf(Roundabouts.Laid, g.Name) < 0 || g.At.Count < 6) continue; traffic.Ring.Mounds.Add(g); feel.Mound(g.X, g.Y, g.In); feel.Flag(g.X - 1, g.Y, g.X + 1, g.Y, g.In * 2 + 4);
            var h = new Dictionary<ShaderMaterial, City.Heap>(); City.Heap H(ShaderMaterial m) => h.TryGetValue(m, out var q) ? q : h[m] = new(); var mid = new Vector3((float)g.X, (float)feel.Land(g.X, g.Y), (float)g.Y); double ro = g.R + g.Hw, ri = g.In; var up = Vector3.Up;
            Vector3 G(double x, double y, double z) => new Vector3((float)x, (float)(feel.Ground(x, y) + z), (float)y) - mid; Vector3 P(double a, double r, double z) => G(g.X + Math.Cos(a) * r, g.Y + Math.Sin(a) * r, z); Vector3 O(double a) => new((float)Math.Cos(a), 0, (float)Math.Sin(a));
            // the middle: a kerb round it, and grass up to the top
            const int N = 72; for (int i = 0; i < N; i++)
            {
                double a = Math.Tau * i / N, b = Math.Tau * (i + 1) / N; Vector3 Low(double q) { double x = g.X + Math.Cos(q) * ri, y = g.Y + Math.Sin(q) * ri; return new Vector3((float)x, (float)feel.Land(x, y), (float)y) - mid; } var la = Low(a); var lb = Low(b); H(kerb).Quad(la - up * 6, lb - up * 6, lb + up * 2.6f, la + up * 2.6f, O(a)); H(kerb).Quad(la + up * 2.6f, lb + up * 2.6f, P(b, ri - 4, .1), P(a, ri - 4, .1), up);
                double[] rr = { ri - 4, ri * .8, ri * .6, ri * .4, ri * .2, 0 }; for (int k = 0; k < 5; k++) H(grass).Quad(P(a, rr[k], .2), P(b, rr[k], .2), P(b, rr[k + 1], .2), P(a, rr[k + 1], .2), up, k % 2 == 0 ? 1 : .93f);   // (the stripes of the mower)
            }
            // the paint round it: along by the kerb, and between the two lanes
            void Arc(double a, double b, double r, double w) { int n = Math.Max(1, (int)(Math.Abs(b - a) * r / 14)); for (int i = 0; i < n; i++) { double q = a + (b - a) * i / n, s = a + (b - a) * (i + 1) / n; H(paint).Quad(P(q, r - w, .5), P(s, r - w, .5), P(s, r + w, .5), P(q, r + w, .5), up); } }
            Arc(0, Math.Tau, ri + 7, .8); int dash = (int)(Math.Tau * g.R / 46); for (int i = 0; i < dash; i++) Arc(Math.Tau * i / dash, Math.Tau * (i + .5) / dash, g.R, 1.1);
            // the ways in and out: where each crosses a circle of that size
            double? Cross(double[] w, double r) { for (int i = 0; i + 3 < w.Length; i += 2) { double ax = w[i] - g.X, ay = w[i + 1] - g.Y, bx = w[i + 2] - g.X, by = w[i + 3] - g.Y, da = Math.Sqrt(ax * ax + ay * ay), db = Math.Sqrt(bx * bx + by * by); if (da > r != db > r) { double u = (r - da) / (db - da); return Math.Atan2(ay + (by - ay) * u, ax + (bx - ax) * u); } } return null; }
            bool Inward(double[] w) { int n = w.Length; return Far(w[n - 2], w[n - 1], g.X, g.Y) < Far(w[0], w[1], g.X, g.Y); }
            foreach (var w in g.Slips)
            {
                if (!Inward(w) || Cross(w, ro + 6) is not { } at) continue; double[] other = null; double sep = 1.2; foreach (var o in g.Slips) if (!Inward(o) && Cross(o, ro + 6) is { } b) { double d = CarSim.WrapA(at - b); if (Math.Abs(d) < sep) { sep = Math.Abs(d); other = o; } }
                // (driving in with the middle ahead, his left is where the angle grows)
                double wide = (g.Hw - 5) / ro, right = at - wide; if (other != null && Cross(other, ro + 6) is { } ob) right = Math.Max(right, at + CarSim.WrapA(ob - at) / 2 + 5 / ro); double left = at + wide; while (left < at + 1.1 && feel.OnTar(g.X + Math.Cos(left) * (ro + 6), g.Y + Math.Sin(left) * (ro + 6), -6)) left += .01;
                foreach (double r in new[] { ro + 2, ro + 7 }) { int n = Math.Max(3, (int)((left - right) * ro / 13)); for (int i = 0; i < n; i++) Arc(right + (left - right) * (i + .15) / n, right + (left - right) * (i + .72) / n, r, 1.2); }
                // two lanes in, and what's between in and out: a low island where there's room for one, or else a line
                for (int k = 0; k < 7; k++) if (Cross(w, ro + 20 + k * 26) is { } l0 && Cross(w, ro + 33 + k * 26) is { } l1) { double r0 = ro + 20 + k * 26, r1 = r0 + 13; H(paint).Quad(P(l0 - .9 / r0, r0, .5), P(l0 + .9 / r0, r0, .5), P(l1 + .9 / r1, r1, .5), P(l1 - .9 / r1, r1, .5), up); }
                if (other != null) for (int k = 0; k < 14; k++)
                {
                    double r0 = ro + 18 + k * 10, r1 = r0 + 10; if (Cross(w, r0) is not { } a0 || Cross(w, r1) is not { } a1 || Cross(other, r0) is not { } b0 || Cross(other, r1) is not { } b1) break; double s0 = CarSim.WrapA(b0 - a0), s1 = CarSim.WrapA(b1 - a1), h0 = Math.Abs(s0) * r0 / 2 - 14, h1 = Math.Abs(s1) * r1 / 2 - 14, m0 = a0 + s0 / 2, m1 = a1 + s1 / 2; if (!feel.OnTar(g.X + Math.Cos(m0) * r0, g.Y + Math.Sin(m0) * r0, -4)) break;
                    if (h0 < 5 || h1 < 5) { H(paint).Quad(P(m0 - 1.1 / r0, r0, .5), P(m0 + 1.1 / r0, r0, .5), P(m1 + 1.1 / r1, r1, .5), P(m1 - 1.1 / r1, r1, .5), up); continue; } h0 = Math.Min(h0, 34) * Math.Min(1, .5 + k * .5); h1 = Math.Min(h1, 34);
                    Vector3 E(double m, double off, double r, double z) => P(m + off / r, r, z); H(slab).Quad(E(m0, -h0, r0, 1.5), E(m0, h0, r0, 1.5), E(m1, h1, r1, 1.5), E(m1, -h1, r1, 1.5), up); foreach (int z in new[] { -1, 1 }) H(kerb).Quad(E(m0, z * h0, r0, -4), E(m1, z * h1, r1, -4), E(m1, z * h1, r1, 1.5), E(m0, z * h0, r0, 1.5), new Vector3((float)-Math.Sin(m0), 0, (float)Math.Cos(m0)) * z); if (k != 0) continue; H(kerb).Quad(E(m0, -h0, r0, -4), E(m0, h0, r0, -4), E(m0, h0, r0, 1.5), E(m0, -h0, r0, 1.5), -O(m0));
                }
                // chevrons across from him, pointing the way he's to go; and a yield sign on his left
                { var o = O(at); var to = new Vector3(-o.Z, 0, o.X); var foot = P(at, ri - 16, 0); foreach (int z in new[] { -1, 1 }) H(steel).Pole(foot + to * z * 18 - up * 3, foot + to * z * 18 + up * 20, .8f, .8f, 6); var c = foot + up * 14 + o * 1.2f; H(black).Block(c - to * 27 - up * 6, c + to * 27 - up * 6, -o, 1, 12); for (int i = 0; i < 4; i++) { var p = c + o * .15f + to * (i * 13 - 17); foreach (int z in new[] { -1, 1 }) H(yellow).Quad(p + to * 5, p + to * 0, p - to * 5 + up * z * 5, p + up * z * 5, o); } }
                { double q = left + 8 / ro, r = ro + 26; for (int i = 0; i < 30 && feel.OnTar(g.X + Math.Cos(q) * r, g.Y + Math.Sin(q) * r, 6); i++) q += 4 / ro; var o = O(at); var to = new Vector3(-o.Z, 0, o.X); var foot = P(q, r, 0); H(steel).Pole(foot - up * 3, foot + up * 36, .7f, .7f, 6); var c = foot + up * 33 + o; void Tri(ShaderMaterial m, float s, float f) => H(m).Tri(c + o * f - to * s + up * s * .58f, c + o * f + to * s + up * s * .58f, c + o * f - up * s * 1.15f, o * Math.Sign(f + .01f)); Tri(red, 9, 0); Tri(white, 5.6f, .15f); Tri(steel, 9, -.2f); }
            }
            if (g.Name.StartsWith("Dry Arch")) Arch(); else if (g.Name.StartsWith("Pluck")) Beds(); foreach (var (m, q) in h) if (q.Any) root.AddChild(new MeshInstance3D { Mesh = q.Mesh(), MaterialOverride = m, Position = mid, VisibilityRangeEnd = m == paint ? 900 : 4000, CastShadow = m == paint || m == grass || m == slab || m == kerb ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On });

            // low shrubs in a ring, with flowers between, about a bare top
            void Beds() { var d = new Random(14); for (int i = 0; i < 46; i++) { double a = Math.Tau * (i + d.NextDouble() * .5) / 46, r = 44 + d.NextDouble() * 22; var at = P(a, r, -1); float s = 5 + (float)d.NextDouble() * 4; H(shrub).Pole(at, at + up * s * .7f, s, s * 1.05f, 8, .9f); H(shrub).Pole(at + up * s * .7f, at + up * s * 1.25f, s * 1.05f, s * .5f, 8, 1.1f); H(shrub).Pole(at + up * s * 1.25f, at + up * s * 1.4f, s * .5f, .1f, 8, 1.2f); } for (int i = 0; i < 150; i++) { double a = d.NextDouble() * Math.Tau, r = 72 + d.NextDouble() * 9; var at = P(a, r, 0); H(shrub).Pole(at, at + up * 2.2f, .3f, .3f, 4); H(i % 3 == 0 ? gold : bloom).Pole(at + up * 2, at + up * 3, 1.1f, .5f, 5); } }
            // the two railway workers, in steel, setting the last stone in the arch. Twice life size, like everybody
            void Arch()
            {
                var b = P(0, 0, 0); var x = new Vector3((float)Math.Cos(.35), 0, (float)Math.Sin(.35)); var z = new Vector3(-x.Z, 0, x.X); const float A = 46, B = 34, T = 16, D = 13; Vector3 S(double q, float o, float s) => b + x * (float)(Math.Cos(q) * (A + o)) + up * (float)(Math.Sin(q) * (B + 14 + o)) + z * s; var d = new Random(5);
                for (int row = -1; row < 15; row++) { double q0 = Math.PI * row / 14 + .008, q1 = Math.PI * (row + 1) / 14 - .008; if (row == 7) continue; if (row is < 0 or > 13) continue; float k = .82f + (float)d.NextDouble() * .4f, o = (float)d.NextDouble() * 1.6f; foreach (int s in new[] { -1, 1 }) H(stone).Quad(S(q0, 0, s * D), S(q1, 0, s * D), S(q1, T + o, s * D), S(q0, T + o, s * D), z * s, k); H(stone).Quad(S(q0, T + o, -D), S(q0, T + o, D), S(q1, T + o, D), S(q1, T + o, -D), S((q0 + q1) / 2, 9, 0) - S((q0 + q1) / 2, 0, 0), k * 1.1f); H(stone).Quad(S(q0, 0, -D), S(q0, 0, D), S(q1, 0, D), S(q1, 0, -D), S((q0 + q1) / 2, 0, 0) - S((q0 + q1) / 2, 9, 0), k * .7f); foreach (var (q, w) in new[] { (q0, -1f), (q1, 1f) }) H(stone).Quad(S(q, 0, -D), S(q, 0, D), S(q, T + o, D), S(q, T + o, -D), (S(q + w * .1, 5, 0) - S(q, 5, 0)), k * .6f); }
                foreach (int s in new[] { -1, 1 }) H(stone).Block(b + x * s * (A + T / 2 + 1) - z * (D + 2) - x * 11 - up * 12, b + x * s * (A + T / 2 + 1) + z * (D + 2) - x * 11 - up * 12, x, 22, 14.5f, .9f);
                float top = B + 14 + T; var gap = b + up * (top + 3); H(stone).Block(gap - x * 6 - z * 8 + up * 3, gap + x * 6 - z * 8 + up * 3, z, 16, 13, 1.25f);   // (the last stone, still in the air)
                foreach (int s in new[] { -1, 1 })
                {
                    double at = Math.PI / 2 - s * .52; var f = S(at, T + 1, 0); var to = -x * s; void L(Vector3 p, Vector3 q, float r0, float r1) => H(bright).Pole(p, q, r0, r1, 9); void Ball(Vector3 c, float r) { for (int i = 0; i < 6; i++) { double u = Math.PI * i / 6 - Math.PI / 2, v = Math.PI * (i + 1) / 6 - Math.PI / 2; H(bright).Pole(c + up * (float)Math.Sin(u) * r, c + up * (float)Math.Sin(v) * r, Math.Max(.05f, (float)Math.Cos(u) * r), Math.Max(.05f, (float)Math.Cos(v) * r), 10); } }
                    var hip = f + up * 15 - to * 5; foreach (int e in new[] { -1, 1 }) { var foot = f + z * e * 4.5f + to * (e * s * 3.5f) - up * 1; var knee = (foot + hip) / 2 + to * 4.5f + z * e * 1.5f; L(foot, knee, 1.5f, 1.9f); L(knee, hip + z * e * 2, 2, 2.7f); L(foot - to * 1.5f, foot + to * 4, 1.5f, 1.2f); } var neck = hip + up * 13 + to * 8; L(hip - up * 1, (hip + neck) / 2, 3.3f, 3.6f); L((hip + neck) / 2, neck, 3.7f, 3.9f); Ball(neck, 3.8f); var head = neck + up * 6.2f + to * 2; L(neck + up * 2, head, 1.5f, 1.5f); Ball(head, 3); L(head + up * 1.6f - to * .5f, head + up * 2.6f - to * .5f, 3.5f, 2.8f); L(head + up * 1.7f + to * 2, head + up * 1.5f + to * 4.6f, 1.6f, .9f);
                    foreach (int e in new[] { -1, 1 }) { var sh = neck + z * e * 4; var hand = gap - x * -s * 6.5f + z * e * 6 + up * 7; var el = (sh + hand) / 2 - up * 3.5f; Ball(sh, 2); L(sh, el, 1.7f, 1.4f); L(el, hand, 1.4f, 1.1f); Ball(hand, 1.4f); }
                }
                feel.Add(new Feel.Box(g.X + x.X * (A + 9), g.Y + x.Z * (A + 9), 24, 32, .35)); feel.Add(new Feel.Box(g.X - x.X * (A + 9), g.Y - x.Z * (A + 9), 24, 32, .35));
            }
        }
    }

    // ---- --rounds (--headless --fixed-fps 60): every one goes one way, you can come in by any road and leave by any other, and a crowd of traffic does it for a minute at each of the three
    double roT; int roBad, roN = -1; double roWrong, roAll, roStill, roGo; readonly HashSet<Car> roThrough = new(); readonly List<Roundabouts.Ring> roDo = new(); void RoIs(string s, bool ok) { GD.Print($"  {s}: {(ok ? "yes" : "NO")}"); if (!ok) roBad++; }
    void RoundsTest(double dt)
    {
        var ND = traffic.ND; var T = traffic.Two; if (roN < 0)
        {
            int whole = 0, had = 0; foreach (var g in traffic.Ring.All)
            {
                if (g.At.Count < 4) continue; had++; int s = g.At[0]; bool Reach(int from, Func<int, bool> to, bool stay) { var seen = new HashSet<int> { from }; var q = new Queue<int>(); q.Enqueue(from); while (q.TryDequeue(out int i)) { if (to(i) && i != from) return true; if (seen.Count > 900) return false; foreach (int j in ND[i].To) if (!T.Wrong(i, j) && (!stay || g.At.Contains(j)) && seen.Add(j)) q.Enqueue(j); } return false; }
                int one = 0, both = 0; foreach (int i in g.At) foreach (int j in ND[i].To) if (g.At.Contains(j) && i < j) { if (T.Wrong(i, j) != T.Wrong(j, i)) one++; else both++; } bool all = true; foreach (int i in g.At) if (i != s) all &= Reach(s, k => k == i, true) && Reach(i, k => k == s, true); if (all && both == 0) whole++; else GD.Print($"    {(g.Name == "" ? "one with no name" : g.Name)} at {g.X:0},{g.Y:0}: {one} bits one way, {both} not, {(all ? "" : "not ")}joined all round"); if (Array.IndexOf(Roundabouts.Laid, g.Name) >= 0) { RoIs($"{g.Name}: {one} bits, all clockwise and joined all round, {g.Hw:0} from the middle of the road to the edge, the green {g.In:0} across the half", all && both == 0 && one > 5 && g.In > 90); roDo.Add(g); }
            }
            RoIs($"{whole} of the {had} on the map go all round one way", whole >= had * .9); RoIs("all three are laid", traffic.Ring.Mounds.Count == 3 && roDo.Count == 3); int stuck = 0; for (int i = 0; i < ND.Count; i++) { if (ND[i].To.Length == 0) continue; bool ok = false; foreach (int j in ND[i].To) ok |= !T.Wrong(i, j); if (!ok) { stuck++; if (stuck < 6) GD.Print($"    nowhere to go from {ND[i].X:0},{ND[i].Y:0}"); } } RoIs($"nobody is left with nowhere to go ({stuck})", stuck == 0);
            foreach (var (f, to) in new[] { ("LETTERKENNY", "LIFFORD"), ("LETTERKENNY", "ST JOHNSTON"), ("LIFFORD", "LETTERKENNY"), ("DERRY", "LETTERKENNY"), ("LETTERKENNY", "DERRY"), ("STRABANE", "DERRY") }) { var A = feel.Towns.Find(v => v.Name == f); var B = feel.Towns.Find(v => v.Name == to); var w = traffic.Route(Near(A.X, A.Y), Near(B.X, B.Y)); int wr = 0; for (int i = 0; i + 1 < w.Count; i++) if (T.Wrong(w[i], w[i + 1])) { wr++; GD.Print($"    wrong at {ND[w[i]].X:0},{ND[w[i]].Y:0} to {ND[w[i + 1]].X:0},{ND[w[i + 1]].Y:0}, bit {i}"); } RoIs($"the way from {f} to {to} goes round them all the right way ({w.Count} bits, {wr} wrong)", w.Count > 50 && wr == 0); }
            roN = 0; Go(); return;
        }
        void Go() { var g = roDo[roN]; roT = roWrong = roAll = roStill = roGo = 0; roThrough.Clear(); px = g.X + g.R + g.Hw + 60; py = g.Y + g.R + g.Hw + 60; int k = 0; foreach (var d in drivers) { int i = traffic.Some(g.X, g.Y, g.R + 250, 2300, _ => true); if (i >= 0 && k++ < 16) traffic.Put(d, i); } }
        roT += dt; { var g = roDo[roN]; foreach (var d in drivers) { int a = d.Way[0], b = d.Way[1]; if (!(g.At.Contains(a) && g.At.Contains(b))) continue; double h = Math.Atan2(ND[b].Y - ND[a].Y, ND[b].X - ND[a].X); roAll += dt; roGo += Math.Abs(d.C.Sim.Speed) * dt; if (Math.Abs(d.C.Sim.Speed) < 8) roStill += dt; if (T.Wrong(a, b) || Math.Cos(d.C.Sim.Angle - h) < -.3) roWrong += dt; roThrough.Add(d.C); } if (roT < 60) return; RoIs($"{g.Name}, a minute of traffic: {roThrough.Count} cars went round it, {roWrong / Math.Max(.1, roAll) * 100:0.0} in 100 of the time the wrong way, at a stand {roStill / Math.Max(.1, roAll) * 100:0}", roThrough.Count > 5 && roWrong < roAll * .02 && roStill < roAll * .4); int inside = 0; foreach (var w in folk) if (w.B.Root.Visible && Far(w.X, w.Y, g.X, g.Y) < g.In) inside++; RoIs($"nobody out for a walk in the middle of it ({inside})", inside == 0); }
        if (++roN < roDo.Count) { Go(); return; } GD.Print(roBad == 0 ? "rounds: all as it should be" : $"rounds: {roBad} WRONG"); args.Remove("rounds"); GetTree().Quit();
    }
}
