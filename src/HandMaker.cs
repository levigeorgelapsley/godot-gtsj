using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;

/// Makes the hands he sees through his own eyes (data/inhand.gz), one pair for each thing he can carry, shaped round it once and for all: --grips=make, with --headless. InHand.cs shows them.
/// A hand is fifteen bones. The palm is laid on the gun where the table says; then every finger is closed, all its joints together, till each bone touches the real surface of the gun (measured from its own triangles) and stops there; the trigger finger and the thumb are put where they're told to go, the nearest way that doesn't go into anything. The other hand is done after it, round the gun and the first hand both.
/// Then one skin is made over the bones, with everything measured in centimetres of him, x the way the gun points, y up, z to his right, and the middle where the gun's own middle is
public static class HandMaker
{
    /// Cm: how many centimetres of him go to one unit of the gun. At: where the middle of the palm is laid (gun units). Along: from the little finger to the first. Back: the way the back of the hand faces. Elbow: in centimetres. Trig: what the first finger's tip goes to; Tip: the thumb's
    public sealed class Grasp { public bool Left; public Vector3 At, Along, Back, Elbow; public Vector3? Trig, Tip; public float Spread = 1, Lift, /* how far the thumb may press into the wood, to get over it */ Press; public bool OnPart; }
    public sealed class Hold { public string Id; public float Cm = 4; public Grasp R, L; }

    struct Cone { public Vector3 A, B; public float Ra, Rb; public int Of; }   // Of: 0 palm, 1 to 4 fingers, 5 thumb, 6 wrist
    static float D(Vector3 p, in Cone c) { var ab = c.B - c.A; float t = Math.Clamp((p - c.A).Dot(ab) / Math.Max(1e-6f, ab.LengthSquared()), 0, 1); return (p - c.A - ab * t).Length() - (c.Ra + (c.Rb - c.Ra) * t); }
    static float Smin(float a, float b, float k) { float h = Math.Max(k - Math.Abs(a - b), 0) / k; return Math.Min(a, b) - h * h * k * .25f; }

    // ---- the gun as a solid: how far each spot is from it, and in or out
    sealed class Solid
    {
        readonly List<Vector3> t = new(); Vector3 lo; float[] g; int n; const float H = .4f; public readonly List<Cone> Also = new();
        public void Add(Mesh m, float cm, Vector3 by) { for (int s = 0; s < m.GetSurfaceCount(); s++) { var a = m.SurfaceGetArrays(s); var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var ix = a[(int)Mesh.ArrayType.Index].AsInt32Array(); if (ix.Length > 0) foreach (int i in ix) t.Add((v[i] + by) * cm); else foreach (var q in v) t.Add((q + by) * cm); GC.KeepAlive(a); } }
        static float ToTri(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            var ab = b - a; var ac = c - a; var ap = p - a; float d1 = ab.Dot(ap), d2 = ac.Dot(ap); if (d1 <= 0 && d2 <= 0) return ap.LengthSquared(); var bp = p - b; float d3 = ab.Dot(bp), d4 = ac.Dot(bp); if (d3 >= 0 && d4 <= d3) return bp.LengthSquared(); float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return (ap - ab * (d1 / (d1 - d3))).LengthSquared();
            var cp = p - c; float d5 = ab.Dot(cp), d6 = ac.Dot(cp); if (d6 >= 0 && d5 <= d6) return cp.LengthSquared(); float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return (ap - ac * (d2 / (d2 - d6))).LengthSquared(); float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return (bp - (c - b) * ((d4 - d3) / (d4 - d3 + d5 - d6))).LengthSquared();
            var nn = ab.Cross(ac); float l = nn.Length(); if (l < 1e-9f) return Math.Min(ap.LengthSquared(), bp.LengthSquared()); float h = ap.Dot(nn) / l; return h * h;
        }
        float Slow(Vector3 p)
        {
            float d = 1e9f; double w = 0; for (int i = 0; i < t.Count; i += 3) { var a = t[i] - p; var b = t[i + 1] - p; var c = t[i + 2] - p; float near = Math.Min(a.LengthSquared(), Math.Min(b.LengthSquared(), c.LengthSquared())), size = Math.Max((a - b).LengthSquared(), Math.Max((b - c).LengthSquared(), (a - c).LengthSquared())); if (Math.Sqrt(near) - Math.Sqrt(size) < Math.Sqrt(d)) d = Math.Min(d, ToTri(p, t[i], t[i + 1], t[i + 2])); float la = a.Length(), lb = b.Length(), lc = c.Length(); w += Math.Atan2(a.Dot(b.Cross(c)), la * lb * lc + a.Dot(b) * lc + b.Dot(c) * la + c.Dot(a) * lb); }
            return MathF.Sqrt(d) * (Math.Abs(w) / Math.Tau > .5 ? -1 : 1);
        }
        /// everything within so far of there worked out beforehand
        public void Round(Vector3 mid, float half) { if (t.Count == 0) return; lo = mid - Vector3.One * half; n = (int)(half * 2 / H) + 2; g = new float[n * n * n]; Parallel.For(0, n, k => { for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) g[(k * n + j) * n + i] = Slow(lo + new Vector3(i, j, k) * H); }); }
        public float Gun(Vector3 p)
        {
            if (g == null) return 1e3f; var q = (p - lo) / H; int i = (int)MathF.Floor(q.X), j = (int)MathF.Floor(q.Y), k = (int)MathF.Floor(q.Z); if (i < 0 || j < 0 || k < 0 || i + 1 >= n || j + 1 >= n || k + 1 >= n) return 5; float x = q.X - i, y = q.Y - j, z = q.Z - k; float G(int a, int b, int c) => g[((k + c) * n + j + b) * n + i + a];
            float L(float a, float b, float u) => a + (b - a) * u; return L(L(L(G(0, 0, 0), G(1, 0, 0), x), L(G(0, 1, 0), G(1, 1, 0), x), y), L(L(G(0, 0, 1), G(1, 0, 1), x), L(G(0, 1, 1), G(1, 1, 1), x), y), z);
        }
        public float At(Vector3 p) { float d = Gun(p); foreach (var c in Also) d = Math.Min(d, D(p, c)); return d; }
        /// how near the skin of that bone comes to it (less than nothing: into it)
        public float Near(in Cone c) { float d = 1e9f; for (int i = 0; i <= 6; i++) { float t = i / 6f; d = Math.Min(d, At(c.A.Lerp(c.B, t)) - (c.Ra + (c.Rb - c.Ra) * t)); } return d; }
        public IEnumerable<Vector3> Skin() { for (int i = 0; i < t.Count; i += 3) { yield return (t[i] + t[i + 1] + t[i + 2]) / 3; yield return (t[i] + t[i + 1]) / 2; yield return (t[i + 1] + t[i + 2]) / 2; yield return t[i]; } }
    }

    // ---- the hand. Its own x goes from the wrist to the knuckles, y out of the back of it, z towards the little finger
    static readonly Vector3[] Knuckle = { new(9.1f, .25f, -3.05f), new(9.5f, .5f, -1), new(9, .35f, 1.05f), new(8.1f, 0, 2.95f) };
    static readonly float[][] Long = { new[] { 4.4f, 2.7f, 2.0f }, new[] { 4.9f, 3.1f, 2.1f }, new[] { 4.5f, 2.9f, 2.1f }, new[] { 3.5f, 2.1f, 1.8f } }; static readonly float[] Fat = { .98f, 1f, .95f, .83f };
    sealed class Pose
    {
        public Vector3 O, X, Y, Z; public bool Left; public readonly float[,] A = new float[4, 3]; public readonly float[] Fan = { -.07f, -.01f, .05f, .12f }; public Vector3[] Thumb = new Vector3[4]; public Vector3 Elbow;
        public Vector3 W(Vector3 p) => O + X * p.X + Y * p.Y + Z * p.Z; public Vector3 V(Vector3 p) => X * p.X + Y * p.Y + Z * p.Z;
        public Vector3 At(int f, int j) { var p = Knuckle[f]; float a = 0; for (int i = 0; i < j; i++) { a += A[f, i]; p += new Vector3(MathF.Cos(a) * MathF.Cos(Fan[f]), -MathF.Sin(a), MathF.Cos(a) * MathF.Sin(Fan[f])) * Long[f][i]; } return W(p); }
        public Cone Bone(int f, int j) { float r = Fat[f], k0 = 1 - j * .1f, k1 = 1 - (j + 1) * .1f; return new Cone { A = At(f, j), B = At(f, j + 1), Ra = r * k0, Rb = r * k1, Of = f + 1 }; }
        public Cone ThumbBone(int j) { float[] r = { 1.55f, 1.2f, 1.08f, .92f }; return new Cone { A = Thumb[j], B = Thumb[j + 1], Ra = r[j], Rb = r[j + 1], Of = 5 }; }
        public IEnumerable<Cone> Palm()
        {
            Cone C(Vector3 a, Vector3 b, float ra, float rb) => new() { A = W(a), B = W(b), Ra = ra, Rb = rb }; yield return C(new(.6f, 0, -1.2f), new(8.7f, .05f, -2.8f), 1.45f, 1.18f); yield return C(new(.6f, .1f, -.4f), new(9.1f, .2f, -1), 1.5f, 1.2f); yield return C(new(.6f, .1f, .4f), new(8.6f, .1f, .95f), 1.5f, 1.15f); yield return C(new(.6f, 0, 1.2f), new(7.7f, -.15f, 2.7f), 1.45f, 1.05f); yield return C(new(1.4f, -.6f, 1.5f), new(5.6f, -.6f, 2.5f), 1.35f, 1.2f);
        }
        public IEnumerable<Cone> All() { foreach (var c in Palm()) yield return c; for (int f = 0; f < 4; f++) for (int j = 0; j < 3; j++) yield return Bone(f, j); for (int j = 0; j < 3; j++) yield return ThumbBone(j); }
    }

    static Pose Close(Solid s, Grasp g, float cm, Action<string> say, string name)
    {
        var p = new Pose { Left = g.Left }; p.Z = -g.Along.Normalized(); p.Y = (g.Back - p.Z * g.Back.Dot(p.Z)).Normalized(); p.X = g.Left ? p.Z.Cross(p.Y) : p.Y.Cross(p.Z); p.Elbow = g.Elbow; var at = g.At * cm; p.O = at - p.X * 6 + p.Y * 1.3f;
        // the palm: out from the gun till it only touches (or in till it does)
        float Deep() { float d = 1e9f; foreach (var c in p.Palm()) d = Math.Min(d, s.Near(c)); return d; } if (!float.IsNaN(g.Lift)) { int go = 0; while (Deep() < -.12f && go++ < 160) p.O += p.Y * .05f; go = 0; while (Deep() > .02f && go++ < 60) p.O -= p.Y * .05f; p.O += p.Y * g.Lift; } float palm = Deep();
        // the fingers, all joints together, till each touches
        float[] most = { 1.55f, 1.85f, 1.2f }, rate = { 1, 1.05f, .62f }; for (int f = 0; f < 4; f++) p.Fan[f] *= g.Spread; for (int f = 0; f < 4; f++)
        {
            p.A[f, 0] = -.25f; p.A[f, 1] = .05f; p.A[f, 2] = .02f; int free = 0; for (int i = 0; i < 400 && free < 3; i++) { bool moved = false; for (int j = free; j < 3; j++) { if (p.A[f, j] >= most[j]) continue; float was = p.A[f, j]; p.A[f, j] += .012f * rate[j]; bool hit = false; for (int k = j; k < 3; k++) if (s.Near(p.Bone(f, k)) < -.06f) { hit = true; if (k > j) { for (int q = free; q <= j; q++) { } } } if (hit) { p.A[f, j] = was; bool own = s.Near(p.Bone(f, j)) < .1f; if (own) free = Math.Max(free, j + 1); } else moved = true; } if (!moved) break; }
        }
        if (g.Trig is { } tr) Reach(s, p, 0, tr * cm);
        Thumbed(s, p, g.Tip is { } tip ? tip * cm : null, g.Press);
        float worst = 1e9f; string where = ""; for (int f = 0; f < 4; f++) for (int j = 0; j < 3; j++) { float d = s.Near(p.Bone(f, j)); if (d < worst) { worst = d; where = $"finger {f + 1} bone {j + 1}"; } } float th = Math.Min(s.Near(p.ThumbBone(1)), s.Near(p.ThumbBone(2))); int touch = 0; for (int f = 0; f < 4; f++) for (int j = 0; j < 3; j++) if (s.Near(p.Bone(f, j)) < .15f) touch++;
        say($"  {name}: palm {palm:0.00} cm off it; deepest finger {worst:0.00} ({where}); thumb {th:0.00}, base {s.Near(p.ThumbBone(0)):0.00}; {touch} of 12 finger bones touching" + (g.Trig is { } q2 ? $"; first finger {p.At(0, 3).DistanceTo(q2 * cm):0.0} cm from the trigger" : "")); return p;
    }
    // a finger put with its tip there, going into nothing on the way
    static void Reach(Solid s, Pose p, int f, Vector3 to)
    {
        float best = 1e9f; var b = new float[4]; float fan0 = p.Fan[f]; for (float fan = -.35f; fan <= .36f; fan += .07f) for (float a = -.3f; a < 1.5f; a += .06f) for (float c = 0; c < 1.8f; c += .07f) { p.Fan[f] = fan; p.A[f, 0] = a; p.A[f, 1] = c; p.A[f, 2] = c * .55f; float miss = p.At(f, 3).DistanceTo(to), d = 0; for (int k = 0; k < 3; k++) d += Math.Max(0, -.04f - s.Near(p.Bone(f, k))); float cost = miss + d * 14 + Math.Abs(fan) * .5f; if (cost < best) { best = cost; b[0] = fan; b[1] = a; b[2] = c; } } p.Fan[f] = b[0]; p.A[f, 0] = b[1]; p.A[f, 1] = b[2]; p.A[f, 2] = b[2] * .55f;
    }
    static readonly Vector3 ThumbFrom = new(2.1f, -.75f, -2.0f); static readonly float[] ThumbLong = { 4.3f, 3.4f, 2.5f };
    static void Thumbed(Solid s, Pose p, Vector3? tip, float press)
    {
        var a = p.W(ThumbFrom); float best = 1e9f; Vector3[] got = null; var rest = new Vector3(.74f, -.28f, -.62f).Normalized(); var end = tip ?? p.W(new(8.2f, -3.4f, -3.2f));
        for (float u = -.9f; u <= .91f; u += .075f) for (float v = -1.05f; v <= 1.06f; v += .075f)
        {
            var d = (new Basis(Vector3.Up, u) * new Basis(new Vector3(.62f, 0, .74f).Normalized(), v) * rest).Normalized(); var b = a + p.V(d) * ThumbLong[0]; var w = end - b; float l = w.Length(), l1 = ThumbLong[1], l2 = ThumbLong[2]; var wn = w / Math.Max(.01f, l); float r = Math.Clamp(l, Math.Abs(l1 - l2) + 1.4f, l1 + l2 - .02f); float ca = (l1 * l1 + r * r - l2 * l2) / (2 * l1 * r), al = MathF.Acos(Math.Clamp(ca, -1, 1));
            for (int turn = 0; turn < 8; turn++) { var side = wn.Cross(Math.Abs(wn.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized().Rotated(wn, turn * MathF.Tau / 8); var c = b + wn.Rotated(side, al) * l1; var e = c + (b + wn * r - c).Normalized() * l2; var T = new[] { a, b, c, e }; float cost = Math.Abs(l - r) * 1.0f + (u * u + v * v) * (press > 0 ? .5f : 1.8f); Cone B(int j) { float[] q = { 1.55f, 1.2f, 1.08f, .92f }; return new Cone { A = T[j], B = T[j + 1], Ra = q[j], Rb = q[j + 1] }; } for (int j = 0; j < 3; j++) cost += Math.Max(0, (j == 0 ? -.3f : -.08f) - press - s.Near(B(j))) * 18; cost += Math.Max(0, (1 - (c - b).Normalized().Dot(p.V(d))) - .35f) * 5; float bend = (e - c).Normalized().Dot((c - b).Normalized()); cost += Math.Max(0, .35f - bend) * 5; cost += Math.Max(0, s.Near(B(2)) - .05f) * 1.2f + Math.Max(0, s.Near(B(1)) - .15f) * 1.4f + Math.Max(0, s.Near(B(0)) - .8f) * .5f; for (int f = 0; f < 2; f++) for (int j = 0; j < 3; j++) { var k = p.Bone(f, j); for (int i = 1; i < 3; i++) { var q = B(i); for (int z = 0; z <= 3; z++) cost += Math.Max(0, -.05f - (D(q.A.Lerp(q.B, z / 3f), k) - 1)) * 6; } } if (cost < best) { best = cost; got = T; } }
        }
        p.Thumb = got;
    }

    // ---- skin over the bones
    sealed class Made { public readonly List<Vector3> P = new(), N = new(); public readonly List<Color> C = new(); public readonly List<int> I = new(); }
    static readonly Color SkinC = new Color("#c98f74").SrgbToLinear(), NailC = new Color("#dcae9c").SrgbToLinear(), WoolC = new Color("#3d3950").SrgbToLinear();
    static Made Skin(Pose p, Solid s, Pose other, Solid still, float reach)
    {
        var all = new List<Cone>(p.All()); var fore = (p.Elbow - p.O).Normalized(); var wrist = new Cone { A = p.W(new(1.2f, 0, 0)), B = p.O + fore * 7, Ra = 2.05f, Rb = 2.3f, Of = 6 }; var web = new Cone { A = p.Thumb[1].Lerp(p.W(new(3, -.2f, -1.6f)), .25f), B = p.W(new(7, -.1f, -2.7f)), Ra = 1.0f, Rb = .9f };
        float F(Vector3 q) { float palm = 1e9f; foreach (var c in all) if (c.Of == 0) palm = Smin(palm, D(q, c), .9f); palm = Smin(palm, D(q, wrist), 1.6f); palm = Smin(palm, D(q, web), 1.1f); float[] f = { 1e9f, 1e9f, 1e9f, 1e9f, 1e9f }; foreach (var c in all) if (c.Of > 0) f[c.Of - 1] = Smin(f[c.Of - 1], D(q, c), .28f); float d = Smin(palm, f[4], 1.3f); for (int i = 0; i < 4; i++) d = Smin(d, f[i], Math.Abs(palm - f[i]) < 3 && palm < f[i] + 1.5f ? .75f : .12f); return d; }
        const float H = .3f; var lo = Vector3.One * 1e9f; var hi = -lo; all.Add(wrist); foreach (var c in all) foreach (var q in new[] { c.A, c.B }) { lo = lo.Min(q - Vector3.One * 3); hi = hi.Max(q + Vector3.One * 3); } all.RemoveAt(all.Count - 1); int nx = (int)((hi.X - lo.X) / H) + 2, ny = (int)((hi.Y - lo.Y) / H) + 2, nz = (int)((hi.Z - lo.Z) / H) + 2; var g = new float[nx * ny * nz]; Parallel.For(0, nz, k => { for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) g[(k * ny + j) * nx + i] = F(lo + new Vector3(i, j, k) * H); });
        // (surface nets: a corner in every box the skin goes through, and a square across every edge it cuts)
        var m = new Made(); var id = new int[nx * ny * nz]; Array.Fill(id, -1); float G(int i, int j, int k) => g[(k * ny + j) * nx + i];
        for (int k = 0; k + 1 < nz; k++) for (int j = 0; j + 1 < ny; j++) for (int i = 0; i + 1 < nx; i++) { int neg = 0; for (int c = 0; c < 8; c++) if (G(i + (c & 1), j + (c >> 1 & 1), k + (c >> 2)) < 0) neg++; if (neg is 0 or 8) continue; var sum = Vector3.Zero; int cuts = 0; for (int c = 0; c < 8; c++) for (int b = 0; b < 3; b++) { int e = c | 1 << b; if (e == c) continue; float a0 = G(i + (c & 1), j + (c >> 1 & 1), k + (c >> 2)), a1 = G(i + (e & 1), j + (e >> 1 & 1), k + (e >> 2)); if (a0 < 0 == a1 < 0) continue; float t = a0 / (a0 - a1); var p0 = new Vector3(c & 1, c >> 1 & 1, c >> 2); var p1 = new Vector3(e & 1, e >> 1 & 1, e >> 2); sum += p0.Lerp(p1, t); cuts++; } id[(k * ny + j) * nx + i] = m.P.Count; m.P.Add(lo + (new Vector3(i, j, k) + sum / cuts) * H); }
        void Sq(int a, int b, int c, int d, bool turn) { if (a < 0 || b < 0 || c < 0 || d < 0) return; if (turn) (b, d) = (d, b); m.I.Add(a); m.I.Add(b); m.I.Add(c); m.I.Add(a); m.I.Add(c); m.I.Add(d); } int Id(int i, int j, int k) => id[(k * ny + j) * nx + i];
        for (int k = 1; k + 1 < nz; k++) for (int j = 1; j + 1 < ny; j++) for (int i = 1; i + 1 < nx; i++) { bool a = G(i, j, k) < 0; if (a != G(i + 1, j, k) < 0) Sq(Id(i, j - 1, k - 1), Id(i, j, k - 1), Id(i, j, k), Id(i, j - 1, k), !a); if (a != G(i, j + 1, k) < 0) Sq(Id(i - 1, j, k - 1), Id(i - 1, j, k), Id(i, j, k), Id(i, j, k - 1), !a); if (a != G(i, j, k + 1) < 0) Sq(Id(i - 1, j - 1, k), Id(i, j - 1, k), Id(i, j, k), Id(i - 1, j, k), !a); }
        var nails = new (Vector3 at, Vector3 up, Vector3 along)[5]; for (int f = 0; f < 4; f++) { var c = p.Bone(f, 2); var al = (c.B - c.A).Normalized(); var up = al.Cross(p.Z).Normalized(); if (up.Dot((p.At(f, 2) - p.At(f, 3)).Cross(p.Z)) > 0) up = -up; var into = (p.At(f, 1) - p.At(f, 0)).Normalized(); up = -(p.Z.Cross(al) * (p.Left ? -1 : 1)).Normalized(); nails[f] = (c.B - al * .25f + up * c.Rb * .8f, up, al); } { var c = p.ThumbBone(2); var al = (c.B - c.A).Normalized(); var b0 = (c.A - p.Thumb[1]).Normalized(); var up = (b0 - al * b0.Dot(al)); up = up.LengthSquared() < 1e-3f ? p.Y : up.Normalized(); nails[4] = (c.B - al * .3f + up * c.Rb * .8f, up, al); }
        var otherC = other == null ? null : new List<Cone>(other.All()); var N = new Vector3[m.P.Count]; var C = new Color[m.P.Count]; Parallel.For(0, m.P.Count, i =>
        {
            var q = m.P[i]; const float e = .1f; var n = new Vector3(F(q + new Vector3(e, 0, 0)) - F(q - new Vector3(e, 0, 0)), F(q + new Vector3(0, e, 0)) - F(q - new Vector3(0, e, 0)), F(q + new Vector3(0, 0, e)) - F(q - new Vector3(0, 0, e))).Normalized(); N[i] = n; float shut = 1; foreach (float far in new[] { .5f, 1.4f }) { var o = q + n * far; float d = Math.Min(F(o), still.Gun(o)); if (otherC != null) foreach (var c in otherC) d = Math.Min(d, D(o, c)); shut *= .42f + .58f * Math.Clamp(d / far, 0, 1); }
            var k = SkinC; float red = 0; for (int f = 0; f < 4; f++) for (int j = 0; j < 3; j++) { float r = q.DistanceTo(p.At(f, j)); red = Math.Max(red, Math.Clamp(1 - Math.Abs(r - Fat[f]) / .7f, 0, 1) * (j == 0 ? .8f : .6f)); } k = k.Lerp(new Color(k.R * 1.02f, k.G * .78f, k.B * .74f), red * .55f); foreach (var (at, u, al) in nails) { var d = q - at; float x = d.Dot(al), y = d.Dot(al.Cross(u)); if (n.Dot(u) > .45f && Math.Abs(d.Dot(u)) < .6f && x * x / .52f + y * y / .3f < 1) k = NailC; }
            C[i] = new Color(k.R * shut, k.G * shut, k.B * shut, k == NailC ? .3f : .13f);
        }); m.N.AddRange(N); m.C.AddRange(C); for (int i = 0; i < m.I.Count; i += 3) { var fn = (m.P[m.I[i + 1]] - m.P[m.I[i]]).Cross(m.P[m.I[i + 2]] - m.P[m.I[i]]); if (fn.Dot(N[m.I[i]] + N[m.I[i + 1]] + N[m.I[i + 2]]) < 0) (m.I[i + 1], m.I[i + 2]) = (m.I[i + 2], m.I[i + 1]); } Sleeve(m, p.O, fore, p, s, reach); return m;
    }
    // a plain tight sleeve, turned round the forearm, that starts at the wrist and runs off out of sight. No cuff
    static void Sleeve(Made m, Vector3 from, Vector3 to, Pose p, Solid s, float reach)
    {
        const int R = 40, S = 44; var u = to.Cross(p.Z).Normalized(); var w = to.Cross(u).Normalized(); int b = m.P.Count; float Rad(float x, float a) { float r = x < .4f ? 2.3f + .55f * MathF.Sqrt(Math.Clamp(x / .4f, 0, 1)) : 2.85f + (x - .4f) * .052f; if (x > .4f) r += .035f * MathF.Sin(a * 22) * Math.Clamp((x - .4f) * .5f, 0, 1) + .10f * MathF.Sin(x * .9f + a * 2) * Math.Clamp((x - 2) * .1f, 0, 1); return r; }
        for (int i = 0; i <= S; i++) { float x = i < 5 ? i * .1f : .4f + (i - 4) * reach / (S - 4); for (int j = 0; j < R; j++) { float a = j * MathF.Tau / R; var d = u * MathF.Cos(a) + w * MathF.Sin(a) * .93f; float r = Rad(x, a); m.P.Add(from + to * (x + 1.7f) + d * r); float slope = (Rad(x + .1f, a) - Rad(Math.Max(0, x - .02f), a)) / .12f; m.N.Add((u * MathF.Cos(a) + w * MathF.Sin(a) - to * Math.Clamp(slope, -.2f, 4)).Normalized()); float k = .84f + .16f * (.5f + .5f * MathF.Sin(a * 22)); if (x < .9f) k *= .82f; m.C.Add(new Color(WoolC.R * k, WoolC.G * k, WoolC.B * k, .02f)); } }
        for (int i = 0; i < S; i++) for (int j = 0; j < R; j++) { int a = b + i * R + j, c = b + i * R + (j + 1) % R, d = a + R, e = c + R; foreach (var (x, y, z) in new[] { (a, c, e), (a, e, d) }) { var fn = (m.P[y] - m.P[x]).Cross(m.P[z] - m.P[x]); if (fn.Dot(m.N[x] + m.N[y] + m.N[z]) < 0) { m.I.Add(x); m.I.Add(z); m.I.Add(y); } else { m.I.Add(x); m.I.Add(y); m.I.Add(z); } } }
    }

    // ---- all of them, and into the file. shapes: what the gun is made of in its own units, moving bits in every place they go
    public static void Run(List<Hold> holds, Func<string, IEnumerable<(Mesh m, Vector3 by)>> shapes, string to, Action<string> say, string only = "")
    {
        var old = only != "" && File.Exists(to) ? Read(File.ReadAllBytes(to)) : new(); var made = new SortedDictionary<string, Made>(StringComparer.Ordinal); foreach (var (k, v) in old) made[k] = v; foreach (var h in holds)
        {
            if (only != "" && Array.IndexOf(only.Split(','), h.Id) < 0) continue; Pose r = null; foreach (var g in new[] { h.R, h.L })
            {
                if (g == null) continue; var s = new Solid(); foreach (var (m, by) in shapes(h.Id)) s.Add(m, h.Cm, by); s.Round(g.At * h.Cm + (g.Left ? Vector3.Zero : new Vector3(1.5f, 0, 0)), 11); if (g.Left && r != null && h.Id is not ("fists" or "wheel")) s.Also.AddRange(r.All()); string name = h.Id + (g.Left ? "L" : "R"); var p = Close(s, g, h.Cm, say, name); if (!g.Left) r = p; var still = s; { int no = 0; foreach (var _ in shapes(h.Id)) no++; if (no > 2) { still = new Solid(); no = 0; foreach (var (m, by) in shapes(h.Id)) if (no++ < 2) still.Add(m, h.Cm, by); still.Round(p.W(new(6, -1, 0)), 12); } }   /* (the shade on the skin is of the gun as it lies, not of its bolt in every place it goes) */ var k = Skin(p, s, g.Left && h.Id != "wheel" ? r : null, still, h.Id == "wheel" ? 78 : 48); made[name] = k;
                // what anybody would call clipping: some of the gun's own surface deeper in the hand than the pad of a finger gives, and how near the arm comes to it
                float deep = 0; var bones = new List<Cone>(p.All()); foreach (var q in s.Skin()) foreach (var c in bones) if (c.Of > 0) deep = Math.Min(deep, D(q, c)); float arm = 1e9f; var fore = (p.Elbow - p.O).Normalized(); foreach (var q in s.Skin()) { var d = q - p.O; float x = d.Dot(fore); if (x < 1.7f || x > 48) continue; arm = Math.Min(arm, (d - fore * x).Length() - (3.3f + x * .052f)); } say($"    gun into a finger by {-deep:0.00} cm at most; sleeve clears the gun by {(arm > 1e8f ? "plenty" : $"{arm:0.0} cm")}; {k.P.Count} corners, {k.I.Count / 3} triangles");
            }
        }
        using var ms = new MemoryStream(); using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) { w.Write(made.Count); foreach (var (k, m) in made) { w.Write(k); w.Write(m.P.Count); w.Write(m.I.Count); foreach (var p in m.P) { w.Write((short)Math.Round(p.X * 400)); w.Write((short)Math.Round(p.Y * 400)); w.Write((short)Math.Round(p.Z * 400)); } foreach (var n in m.N) { w.Write((sbyte)Math.Round(n.X * 127)); w.Write((sbyte)Math.Round(n.Y * 127)); w.Write((sbyte)Math.Round(n.Z * 127)); } foreach (var c in m.C) { var q = c.LinearToSrgb(); w.Write((byte)Math.Clamp(q.R * 255, 0, 255)); w.Write((byte)Math.Clamp(q.G * 255, 0, 255)); w.Write((byte)Math.Clamp(q.B * 255, 0, 255)); w.Write((byte)(c.A * 255)); } foreach (int i in m.I) w.Write((ushort)i); } } using var f = File.Create(to); using (var z = new GZipStream(f, CompressionLevel.SmallestSize)) z.Write(ms.ToArray()); say($"written: {to}, {new FileInfo(to).Length / 1024} KB");
    }
    static Dictionary<string, Made> Read(byte[] b)
    {
        using var z = new GZipStream(new MemoryStream(b), CompressionMode.Decompress); using var m = new MemoryStream(); z.CopyTo(m); m.Position = 0; using var r = new BinaryReader(m); var all = new Dictionary<string, Made>(); int n = r.ReadInt32(); for (int k = 0; k < n; k++) { var q = new Made(); all[r.ReadString()] = q; int np = r.ReadInt32(), ni = r.ReadInt32(); for (int i = 0; i < np; i++) { float x = r.ReadInt16() / 400f, y = r.ReadInt16() / 400f; q.P.Add(new(x, y, r.ReadInt16() / 400f)); } for (int i = 0; i < np; i++) { float x = r.ReadSByte(), y = r.ReadSByte(); q.N.Add(new Vector3(x, y, r.ReadSByte()).Normalized()); } for (int i = 0; i < np; i++) { byte a = r.ReadByte(), g = r.ReadByte(), e = r.ReadByte(); var c = new Color(a / 255f, g / 255f, e / 255f).SrgbToLinear(); q.C.Add(new Color(c.R, c.G, c.B, r.ReadByte() / 255f)); } for (int i = 0; i < ni; i++) q.I.Add(r.ReadUInt16()); } return all;
    }
    /// the shapes back out of the file
    public static Dictionary<string, ArrayMesh> Meshes(byte[] b)
    {
        var o = new Dictionary<string, ArrayMesh>(); foreach (var (k, m) in Read(b)) { var p = new float[m.P.Count * 3]; var n = new float[m.P.Count * 3]; var c = new float[m.P.Count * 4]; for (int i = 0; i < m.P.Count; i++) { (p[i * 3], p[i * 3 + 1], p[i * 3 + 2]) = (m.P[i].X, m.P[i].Y, m.P[i].Z); (n[i * 3], n[i * 3 + 1], n[i * 3 + 2]) = (m.N[i].X, m.N[i].Y, m.N[i].Z); (c[i * 4], c[i * 4 + 1], c[i * 4 + 2], c[i * 4 + 3]) = (m.C[i].R, m.C[i].G, m.C[i].B, m.C[i].A); } o[k] = World.Lump(p, n, 3, null, c, 4, m.I.ToArray()); } return o;
    }
}
