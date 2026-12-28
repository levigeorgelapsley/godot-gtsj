using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

/// --handfit: how much of each hand is inside what it's holding, counted corner by corner, for every weapon held, aimed and loaded
public partial class People
{
    public partial class Body { public List<(Vector3 at, int bone, int[] b, float[] w)> HandCorners() => Of.HandCorners(Kind); }
    internal List<(Vector3 at, int bone, int[] b, float[] w)> HandCorners(int k)
    {
        var a = kinds[k].Lod[0].SurfaceGetArrays(0); var V = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var C = a[(int)Mesh.ArrayType.Color].AsColorArray(); var B = a[(int)Mesh.ArrayType.Custom3].AsByteArray(); var o = new List<(Vector3, int, int[], float[])>();
        for (int i = 0; i < V.Length; i++) { var b = new int[] { B[i * 4], B[i * 4 + 1], B[i * 4 + 2], B[i * 4 + 3] }; var w = new[] { C[i].R, C[i].G, C[i].B, C[i].A }; int m = Array.IndexOf(w, w.Max()); if (b[m] is >= 18 and <= 25) o.Add((V[i], b[m], b, w)); } return o;
    }
}
public partial class Main
{
    int hfN, hfW, hfH; Transform3D[] fpM; Vector3 fpB; List<(Vector3 at, int bone, int[] b, float[] w)> hfC; readonly Dictionary<int, Vector3[]> hfT = new();
    static readonly string[] hfHow = { "rest", "aim", "load .2", "load .25", "load .28", "load .31", "load .35", "load .4", "load .5", "load .6", "load .65", "load .68", "load .71", "load .75", "load .8", "swing" };
    static float ToTri(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var n = (b - a).Cross(c - a); if (n.LengthSquared() > 1e-12f) { n = n.Normalized(); var q = p - n * n.Dot(p - a); if ((b - a).Cross(q - a).Dot(n) >= 0 && (c - b).Cross(q - b).Dot(n) >= 0 && (a - c).Cross(q - c).Dot(n) >= 0) return Math.Abs(n.Dot(p - a)); }
        float E(Vector3 u, Vector3 v) { var d = v - u; float k = d.LengthSquared() < 1e-12f ? 0 : Math.Clamp((p - u).Dot(d) / d.LengthSquared(), 0, 1); return p.DistanceTo(u + d * k); } return Math.Min(E(a, b), Math.Min(E(b, c), E(c, a)));
    }
    /// how deep a spot is in the shape, or less than nothing: how far off it
    static float Deep(Vector3 p, Vector3[] f)
    {
        var d = new Vector3(.3713f, .7331f, .5697f).Normalized(); int round = 0; float near = 1e9f; for (int i = 0; i + 2 < f.Length; i += 3)
        {
            Vector3 a = f[i], b = f[i + 1], c = f[i + 2]; near = Math.Min(near, ToTri(p, a, b, c)); Vector3 e1 = b - a, e2 = c - a, h = d.Cross(e2); float k = e1.Dot(h); if (Math.Abs(k) < 1e-9f) continue; var s = p - a; float u = s.Dot(h) / k; if (u < 0 || u > 1) continue; var q = s.Cross(e1); float v = d.Dot(q) / k; if (v < 0 || u + v > 1) continue; if (e2.Dot(q) / k > 0) round += Math.Sign(k);
        } return round != 0 ? near : -near;
    }
    Vector3[] HfTris(int i) { if (hfT.TryGetValue(i, out var r)) return r; return hfT[i] = arms[i].Mesh.GetFaces(); }
    void HandFit(string only)
    {
        if (!ready || t < .5) return; if (!first) { FirstOn(true); hour = 13; foreach (var a in arms) if (a.Id != "fists") GiveGun(a.Id, 60); hfC = me.HandCorners(); foreach (int r in new[] { 19, 21, 23, 25 }) { var q = hfC.Where(c => c.bone == r).Select(c => c.at).ToList(); if (q.Count > 0) GD.Print($"BONE {r}: {q.Count} corners, x {q.Min(v => v.X):0.000}..{q.Max(v => v.X):0.000} y {q.Min(v => v.Y):0.000}..{q.Max(v => v.Y):0.000} z {q.Min(v => v.Z):0.000}..{q.Max(v => v.Z):0.000}"); } }
        int[] ids = only is null or "" ? RoundThem.Where(i => i != Gid.Fists).ToArray() : Array.ConvertAll(only.Split(','), GunNo); if (hfW >= ids.Length) { GetTree().Quit(); return; } int w = ids[hfW]; string h = hfHow[hfH]; int f = hfN++; void Next() { hfN = 0; if (++hfH >= hfHow.Length) { hfH = 0; hfW++; } }
        var a0 = arms[w]; bool swings = a0.Grip == Grip.Swing; if (h == "swing" != swings && h != "rest" || a0.Grip == Grip.Throw && h != "rest" || w == Gid.Hunting && h == "aim") { Next(); return; }
        stars = 0; life = 100; folk.Clear(); pvx = pvy = 0; gaze = 0; if (f == 0) { weapon = w; loaded[w] = a0.Clip; spare[w] = a0.Most; throwT = -1; fireT = -9; swingT = 9; } rmb = h == "aim"; loadT = h.StartsWith("load") ? a0.Load * double.Parse(h[5..], Inv) : 0; if (h == "swing") { swung = true; swingSide = 1; swingT = .4 * Math.Min(.62, a0.Rate); }
        if (f < 45) return; var to = gun.Transform.AffineInverse(); var tris = HfTris(w).ToList(); if (a0.Part != null) { var pt = a0.ShownPart.Transform; tris.AddRange(a0.Part.GetFaces().Select(v => pt * v)); } var T = tris.ToArray(); float big = gun.Transform.Basis.X.Length();
        foreach (bool right in new[] { true, false }) { var line = ""; int all = 0, bad = 0; float worst = 0, close = 1e9f; for (int part = 0; part < 4; part++) { int n = 0, i = 0; float dp = -1e9f; foreach (var c in hfC) { if (c.bone != 18 + part * 2 + (right ? 1 : 0)) continue; var v = Vector3.Zero; float ws = 0; for (int k = 0; k < 4; k++) if (c.w[k] > 0) { v += fpM[c.b[k]] * c.at * c.w[k]; ws += c.w[k]; } float d = Deep(to * (fpB + v / ws), T) * big; n++; if (d > .06f) i++; dp = Math.Max(dp, d); } all += n; bad += i; worst = Math.Max(worst, dp); close = Math.Min(close, -dp); line += $" {new[] { "palm", "knuckles", "tips", "thumb" }[part]} {i}/{n} {dp:0.00}"; } if (right || close < 4) GD.Print($"FIT {a0.Id} {h} {(right ? "right" : "left")}: {100 * bad / Math.Max(1, all)}% in, {worst:0.00} deep |{line}"); }
        Next();
    }
}
public partial class Main
{
    /// --handfit=solve: the fits themselves, worked out: every grip tried a few hundred ways, for a hand that touches all round and is in nothing. It writes them out to be put into FirstHands.cs
    void HandSolve(string only)
    {
        if (!ready || t < .5) return; hfC = me.HandCorners(); float size = me.Take()[Rag.HaR].Basis.Column1.Length(); var jobs = new List<(string name, bool right, int w, Hold h, Vector3[] tris)>();
        foreach (bool right in new[] { true, false }) foreach (var (w, h) in (right ? grips : others).Where(q => only == "" || only.Split(',').Contains(arms[q.Key].Id)))
        {
            float s = trueSize[w]; var l = arms[w].Mesh.GetFaces().Select(v => v * s).ToList(); if (arms[w].Part != null) l.AddRange(arms[w].Part.GetFaces().Select(v => (v + arms[w].Hinge) * s)); if (!right && w is Gid.Pistol or Gid.Revolver && !right) { float c = h.At.X, f = .34f / s; l.AddRange(new Forge().Plate(.5f + f, .2f, 0, c - .9f, .55f, c + .95f + f, .4f, c + .55f + f, -1.7f, c - 1.1f, -1.7f).Mesh().GetFaces().Select(v => v * s)); }
            jobs.Add(($"{(right ? "grips" : "others")} {arms[w].Id}", right, w, h with { At = h.At * s }, l.ToArray()));
        }
        { float s = trueSize[Gid.Rifle]; jobs.Add(("magazine", false, Gid.Rifle, magazine with { At = magazine.At * s }, arms[Gid.Rifle].Mesh.GetFaces().Select(v => v * s).ToArray())); }
        var said = new string[jobs.Count]; System.Threading.Tasks.Parallel.For(0, jobs.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, j =>
        {
            var (name, right, w, h, tris) = jobs[j]; var mine = hfC.Where(c => c.bone % 2 == (right ? 1 : 0)).Where((c, i) => i % 5 == 0).ToArray(); var m = new Transform3D[34]; var rng = new Random(7);
            (float cost, string line) Cost(float[] f, bool say = false)
            {
                Rag.Hand(m, right, Placed(right, h.At, h.Up, h.On, f, size), f[3], f[4], f[5], f[6]); var deep = new float[] { -9, -9, -9, -9 }; int bad = 0; float cost = 0; foreach (var c in mine) { var v = Vector3.Zero; float ws = 0; for (int k = 0; k < 4; k++) if (c.w[k] > 0 && c.b[k] is >= 18 and <= 25) { v += m[c.b[k]] * c.at * c.w[k]; ws += c.w[k]; } float d = Deep(v / ws, tris); int p = (c.bone - 18) / 2; deep[p] = Math.Max(deep[p], d); if (d > 0) { cost += d * d * 60 + d; if (d > .05f) bad++; } }
                foreach (int p in new[] { 0, 2, 3 }) { float gap = Math.Max(0, -deep[p] - .03f); cost += gap * gap * (p == 0 ? 60 : 25) + gap * 3; } cost += f[1] * f[1] * 2 + (f[0] - (!right && w is Gid.Pistol or Gid.Revolver && !right ? .55f : h.On.Z == 0 ? .25f : 0)) * (f[0] - (!right && w is Gid.Pistol or Gid.Revolver && !right ? .55f : h.On.Z == 0 ? .25f : 0)) * .8f + Math.Max(0, f[5] - .9f) * 3 + (f[3] < .3f ? .5f : 0) + Math.Max(0, .35f - f[4]) * 5; return (cost, say ? $"{100 * bad / mine.Length}% in, deepest {deep.Max():0.00}, off: palm {-deep[0]:0.00} tips {-deep[2]:0.00} thumb {-deep[3]:0.00}" : "");
            }
            bool stick = h.On.Z == 0; float likes = !right && w is Gid.Pistol or Gid.Revolver && !right ? .55f : stick ? .25f : 0, least = likes - .35f; float[] lo = { least, -.5f, .1f, .2f, .3f, 0, -.2f }, hi = { .9f, .5f, 1.4f, 1.7f, 1.8f, 1.2f, 1.3f }; float[] best = null; float bc = 1e9f; for (int go = 0; go < 90; go++) { var f = new float[7]; for (int i = 0; i < 7; i++) f[i] = lo[i] + (hi[i] - lo[i]) * (float)rng.NextDouble(); var c = Cost(f).cost; if (c < bc) (bc, best) = (c, f); }
            for (int go = 0; go < 420; go++) { var f = (float[])best.Clone(); float step = .3f * MathF.Pow(.988f, go) + .01f; for (int i = 0; i < 7; i++) if (rng.NextDouble() < .45) f[i] = Math.Clamp(f[i] + (hi[i] - lo[i]) * step * (float)(rng.NextDouble() * 2 - 1), lo[i], hi[i]); var c = Cost(f).cost; if (c < bc) (bc, best) = (c, f); }
            said[j] = $"SOLVED {name}: {{ {string.Join(", ", best.Select(v => v.ToString("0.00", Inv) + "f"))} }} cost {bc:0.00}, {Cost(best, true).line}";
        });
        GD.Print($"size {size:0.00}"); foreach (var l in said) GD.Print(l); GetTree().Quit();
    }
}
