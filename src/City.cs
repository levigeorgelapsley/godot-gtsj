using Godot;
using System;
using System.Collections.Generic;

/// What the map can't say about the middle of Derry, built from the outlines in data/city.json: the city walls and their seven gates, the Peace Bridge, the Guildhall's clock.
/// In the game's units (x east, y south, 7.5 to a metre). Made before the squares are, since it adds to what cars and people bump into
public partial class City : Node3D
{
    const float M = 7.5f, WallH = 54, Step = 25; readonly World world; readonly Feel feel; readonly Vector3 mid; readonly System.Text.Json.JsonElement J;

    /// a heap of flat pieces that share a material
    public sealed class Heap
    {
        readonly List<float> p = new(), n = new(), t = new(), c = new(); public bool Any => p.Count > 0;
        void Pt(Vector3 a, Vector3 q, float u, float v, float k) { p.Add(a.X); p.Add(a.Y); p.Add(a.Z); n.Add(q.X); n.Add(q.Y); n.Add(q.Z); t.Add(u); t.Add(v); c.Add(k); c.Add(k); c.Add(k); }
        public float Size = 96;   // (how much wall one picture of stone covers)
        (float, float) Lay(Vector3 a, Vector3 q) => Math.Abs(q.Y) > .7f ? (a.X / Size, a.Z / Size) : ((a.X * q.Z - a.Z * q.X) / new Vector2(q.X, q.Z).Length() / Size, a.Y / Size);
        /// out: roughly which way it faces
        public void Tri(Vector3 a, Vector3 b, Vector3 d, Vector3 outw, float k = 1) { var q = (b - a).Cross(d - a); if (q.LengthSquared() < 1e-6f) return; if (q.Dot(outw) < 0) { (b, d) = (d, b); q = -q; } q = q.Normalized(); foreach (var v in new[] { a, b, d }) { var (x, y) = Lay(v, q); Pt(v, q, x, y, k); } }
        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 outw, float k = 1) { Tri(a, b, d, outw, k); Tri(a, d, e, outw, k); }
        /// a block standing on the line a-b (its foot), so deep towards `inw`, so high
        public void Block(Vector3 a, Vector3 b, Vector3 inw, float deep, float high, float k = 1)
        {
            Vector3 u = Vector3.Up * high, d = inw * deep, l = (b - a).Normalized(); Quad(a, b, b + u, a + u, -inw, k); Quad(a + d, b + d, b + d + u, a + d + u, inw, k); Quad(a + u, b + u, b + d + u, a + d + u, Vector3.Up, k); Quad(a, a + d, a + d + u, a + u, -l, k); Quad(b, b + d, b + d + u, b + u, l, k);
        }
        /// a round pole from a to b
        public void Pole(Vector3 a, Vector3 b, float ra, float rb, int sides, float k = 1)
        {
            var l = (b - a).Normalized(); var x = l.Cross(Math.Abs(l.Y) > .9f ? Vector3.Right : Vector3.Up).Normalized(); var z = l.Cross(x);
            for (int i = 0; i < sides; i++) { double q = Math.Tau * i / sides, w = Math.Tau * (i + 1) / sides; var e = x * (float)Math.Cos(q) + z * (float)Math.Sin(q); var f = x * (float)Math.Cos(w) + z * (float)Math.Sin(w); Quad(a + e * ra, a + f * ra, b + f * rb, b + e * rb, e + f, k); }
        }
        public ArrayMesh Mesh() => World.Lump(p.ToArray(), n.ToArray(), 3, t.ToArray(), c.ToArray(), 3, null);
    }

    public City(World w, Feel f)
    {
        world = w; feel = f; J = System.Text.Json.JsonDocument.Parse(FileAccess.GetFileAsString("res://data/city.json")).RootElement; mid = new(59000, 0, -45900); Position = mid;
        Walls(); PeaceBridge(); Craigavon(); Clock();
    }
    readonly List<(Vector2 c, Vector2 n, float back, float front, string name)> through = new(); Vector2[] walk; float[] walkY; public Vector2[] Walk => walk;
    /// can he get about: through every gate, along every street by the walls, and over the bridge (--check)
    public string Check()
    {
        var bad = new List<string>(); foreach (var (c, n, back, front, name) in through) for (float q = -back - 60; q <= front + 60; q += 4) { var p = c + n * q; if (feel.Inside(p.X, p.Y, 10)) { bad.Add($"{name} blocked {q:0} out from its middle"); break; } }
        var had = new HashSet<(Vector2, Vector2)>(); int streets = 0; foreach (var p in Dense(Line("outer"), true)) foreach (var r in feel.RoadsBy(p.X, p.Y)) if (r.code <= 3 && had.Add((r.a, r.b))) { streets++; int m = Math.Max(1, (int)(r.a.DistanceTo(r.b) / 8)); for (int i = 0; i <= m; i++) { var q = r.a.Lerp(r.b, i / (float)m); if (feel.Inside(q.X, q.Y, 14)) { bad.Add($"street blocked at {q.X:0},{q.Y:0}"); break; } } }
        float step = 0; for (int i = 0; i < walk.Length; i++) { var p = walk[i]; float g = (float)feel.Ground(p.X, p.Y); if (feel.Inside(p.X, p.Y, 7)) bad.Add($"Peace Bridge blocked at {i} of {walk.Length}"); if (Math.Abs(g - walkY[i]) > 6) bad.Add($"Peace Bridge {walkY[i] - g:0} out at {i}"); if (i > 0) step = Math.Max(step, Math.Abs(g - (float)feel.Ground(walk[i - 1].X, walk[i - 1].Y)) / p.DistanceTo(walk[i - 1])); }
        foreach (int e in new[] { 0, walk.Length - 1 }) { var d = (walk[e] - walk[e == 0 ? 1 : e - 1]).Normalized(); for (int q = 4; q <= 80; q += 4) { var p = walk[e] + d * q; if (feel.Inside(p.X, p.Y, 7) || feel.Wet(p.X, p.Y, 0)) { bad.Add($"Peace Bridge, end {e}: shut {q} past it, step off {walkY[e] - feel.Land(p.X, p.Y):0}"); break; } } }
        return $"Derry: {through.Count} gates, {streets} bits of street by the walls, Peace Bridge steepest {step * 100:0}%: " + (bad.Count == 0 ? "all clear" : string.Join("; ", bad));
    }
    Vector2[] Line(string k) { var l = new List<Vector2>(); foreach (var v in J.GetProperty(k).EnumerateArray()) l.Add(new(v.GetSingle(), 0)); var r = new Vector2[l.Count / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(l[i * 2].X, l[i * 2 + 1].X) * M; return r; }
    float Land(Vector2 p) => (float)feel.Land(p.X, p.Y); Vector3 At(Vector2 p, float h) => new Vector3(p.X, h, p.Y) - mid; static Vector3 Flat(Vector2 v) => new(v.X, 0, v.Y);
    ShaderMaterial Stone(float r, float g, float b) { for (int i = 0; i < world.Mats.Count; i++) if (Pack.S(world.MatJ[i], "kind") == "stone") { var m = (ShaderMaterial)world.Mats[i].Duplicate(); m.SetShaderParameter("col", new Vector4(r, g, b, 1)); return m; } throw new Exception("no stone in data/mats.gz"); }
    // the tar the map's own roads are in
    ShaderMaterial Tar() { for (int i = 0; i < world.Mats.Count; i++) if (Pack.S(world.MatJ[i], "kind") == "ground" && Pack.F(world.MatJ[i], "ro") == 28.2f) { var m = (ShaderMaterial)world.Mats[i].Duplicate(); m.Shader = world.Sh("ground"); m.RenderPriority = 0; m.SetShaderParameter("lift", 0f); return m; }   // (theirs is painted on the ground before anything else is drawn, and the river would go over it)
        return Plain(.11f, .11f, .115f); }
    ShaderMaterial Plain(float r, float g, float b, float glow = 0) { var m = new ShaderMaterial { Shader = world.Sh("plain") }; m.SetShaderParameter("col", new Vector4(r, g, b, 1)); m.SetShaderParameter("vc", true); m.SetShaderParameter("grain", 0f); m.SetShaderParameter("glow", Vector3.One * glow); return m; }
    void Put(Heap h, ShaderMaterial m) { if (h.Any) AddChild(new MeshInstance3D { Mesh = h.Mesh(), MaterialOverride = m }); }
    static List<Vector2> Dense(IList<Vector2> P, bool ring) { var o = new List<Vector2>(); for (int i = 0; i + (ring ? 0 : 1) < P.Count; i++) { var a = P[i]; var b = P[(i + 1) % P.Count]; int n = Math.Max(1, (int)Math.Ceiling(a.DistanceTo(b) / Step)); for (int k = 0; k < n; k++) o.Add(a.Lerp(b, k / (float)n)); } if (!ring) o.Add(P[^1]); return o; }
    static (float d, Vector2 at) Near(Vector2 p, IList<Vector2> ring) { float best = 1e9f; var at = p; for (int i = 0; i < ring.Count; i++) { var q = Geometry2D.GetClosestPointToSegment(p, ring[i], ring[(i + 1) % ring.Count]); float d = q.DistanceTo(p); if (d < best) { best = d; at = q; } } return (best, at); }

    // ---- the walls: the ground between the outer face and the inner one, less the streets that go through it or (being wider here than the real ones) into it
    void Walls()
    {
        var outer = Line("outer"); var inner = Line("inner"); var h = new Heap(); var ring = Dense(outer, true); int N = ring.Count;
        // how high the top is: level enough to walk along, and always well over the ground on both sides
        var b = new float[N]; for (int i = 0; i < N; i++) b[i] = Math.Max(Land(ring[i]), Land(Near(ring[i], inner).at)); var hi = (float[])b.Clone(); for (int k = 0; k < 60; k++) { var o = (float[])hi.Clone(); for (int i = 0; i < N; i++) hi[i] = Math.Max(b[i] - 14, (o[(i + N - 1) % N] + 2 * o[i] + o[(i + 1) % N]) / 4); }
        float Top(Vector2 p) { int at = 0; float d = 1e9f; for (int i = 0; i < N; i++) { float q = ring[i].DistanceSquaredTo(p); if (q < d) { d = q; at = i; } } var (l, r) = ((at + N - 1) % N, (at + 1) % N); int o = ring[l].DistanceSquaredTo(p) < ring[r].DistanceSquaredTo(p) ? l : r; var c = Geometry2D.GetClosestPointToSegment(p, ring[at], ring[o]); float t = c.DistanceTo(ring[at]) / Math.Max(.01f, ring[at].DistanceTo(ring[o])); return Mathf.Lerp(hi[at], hi[o], t) + WallH; }
        // the gates: where, which way through, how wide
        var gates = new List<(Vector2 c, Vector2 n, float w, float back, float front, bool road)>(); var cuts = new List<Vector2[]>();
        foreach (var g in J.GetProperty("gates").EnumerateArray())
        {
            var a = new Vector2(g[1].GetSingle(), g[2].GetSingle()) * M; var e = new Vector2(g[3].GetSingle(), g[4].GetSingle()) * M; var c = (a + e) / 2; var (_, o) = Near(c, outer); var n = (o - c).Normalized(); float w = 26; bool road = false;
            foreach (var r in feel.RoadsBy(c.X, c.Y)) { var x = Geometry2D.GetClosestPointToSegment(c, r.a, r.b); if (r.code <= 3 && x.DistanceTo(c) < 60 && Math.Abs((r.b - r.a).Normalized().Dot(n)) > .7f && r.hw + 6 > w) { w = r.hw + 6; road = true; var s = new Vector2(-n.Y, n.X); c += s * (x - c).Dot(s); } }
            // a footpath's gate moves along the wall to where no house stands in its way (the houses have moved too)
            if (!road) { var s = new Vector2(-n.Y, n.X); var c0 = c; for (int k = 0; k < 40; k++) { c = c0 + s * ((k + 1) / 2 * 8 * (k % 2 == 0 ? 1 : -1)); bool clear = true; for (int q = -100; clear && q <= 100; q += 5) foreach (int v in new[] { -9, 9 }) { var p = c + n * q + s * v; if (feel.Inside(p.X, p.Y, 6)) clear = false; } if (clear) break; if (k == 39) c = c0; } o = Near(c, outer).at; }
            float front = o.DistanceTo(c) + 5, back = Near(c, inner).d + 5; gates.Add((c, n, w, back, front, road)); through.Add((c, n, back, front, g[0].GetString())); var t = new Vector2(-n.Y, n.X) * w; cuts.Add(new[] { c - n * (back + 60) - t, c - n * (back + 60) + t, c + n * (front + 60) + t, c + n * (front + 60) - t });
        }
        // one gate opens the ring, so what's left is plain shapes with no hole in them
        var hole = Geometry2D.MergePolygons(inner, cuts[0]); var body = new List<Vector2[]>(); Vector2[] big = null; foreach (var q in hole) if (big == null || q.Length > big.Length) big = q; Add(Geometry2D.ClipPolygons(outer, big));
        void Add(Godot.Collections.Array<Vector2[]> l) { foreach (var q in l) if (!Geometry2D.IsPolygonClockwise(q) && q.Length > 2) body.Add(q); GC.KeepAlive(l); }
        void Cut(Vector2[] by) { var was = body; body = new(); foreach (var q in was) Add(Geometry2D.ClipPolygons(q, by)); }
        for (int i = 1; i < cuts.Count; i++) Cut(cuts[i]); var had = new HashSet<(Vector2, Vector2)>();
        foreach (var p in ring) foreach (var r in feel.RoadsBy(p.X, p.Y)) if (r.code <= 3 && had.Add((r.a, r.b)) && r.a != r.b) { var l = Geometry2D.OffsetPolyline(new[] { r.a, r.b }, r.hw + 5, Geometry2D.PolyJoinType.Round, Geometry2D.PolyEndType.Round); foreach (var q in l) Cut(q); }
        int pieces = 0; float length = 0;
        foreach (var P0 in body)
        {
            float area = 0; for (int i = 0; i < P0.Length; i++) area += P0[i].Cross(P0[(i + 1) % P0.Length]); if (Math.Abs(area) / 2 < 900) continue; pieces++; var P = Dense(P0, true).ToArray(); var tops = Array.ConvertAll(P, Top); var ix = Geometry2D.TriangulatePolygon(P);
            for (int i = 0; i + 2 < ix.Length; i += 3) h.Tri(At(P[ix[i]], tops[ix[i]]), At(P[ix[i + 1]], tops[ix[i + 1]]), At(P[ix[i + 2]], tops[ix[i + 2]]), Vector3.Up, 1.15f);
            for (int i = 0; i < P.Length; i++)
            {
                int j = (i + 1) % P.Length; var a = P[i]; var e = P[j]; float L = a.DistanceTo(e); if (L < .5f) continue; var s = (e - a) / L; var m = (a + e) / 2; var outw = new Vector2(s.Y, -s.X); if (Geometry2D.IsPointInPolygon(m + outw * 1.5f, P)) outw = -outw;
                h.Quad(At(a, Land(a) - 30), At(e, Land(e) - 30), At(e, tops[j]), At(a, tops[i]), Flat(outw)); bool front = Near(m, outer).d < 2; if (front) length += L;
                // breast high towards the town outside, with gaps to look (and once, to fire) out of; knee high behind
                float high = front ? i % 4 == 3 ? 9 : 19 : 8; h.Block(At(a, tops[i]), At(e, tops[j]), Flat(-outw), front ? 9 : 5, high, .95f); if (front) h.Block(At(a + outw * 2, tops[i] - 5), At(e + outw * 2, tops[j] - 5), Flat(-outw), 3, 4, 1.1f);
                var c = m - outw * 9; feel.Add(new Feel.Box(c.X, c.Y, L + 4, 18, Math.Atan2(s.Y, s.X)));
            }
        }
        foreach (var (c, n, w, back, front, road) in gates) Gate(h, c, n, w, back, front, road, Top(c));
        Put(h, Stone(1.02f, .98f, .92f)); GD.Print($"city walls: {length / M:0} m round the outside, {pieces} lengths, {gates.Count} gates");
    }
    // an arch between two piers, across the gap that was left for it
    void Gate(Heap h, Vector2 c, Vector2 n, float w, float back, float front, bool road, float wall)
    {
        var s = new Vector2(-n.Y, n.X); float g = Land(c); foreach (float q in new[] { -back, front }) foreach (float v in new[] { -w, w }) g = Math.Max(g, Land(c + n * q + s * v)); float spring = g + (road ? 44 : 30), crown = g + (road ? 78 : 52), top = Math.Max(wall + 12, crown + 16), pier = 18; const int K = 14;
        Vector3 P(float along, float across, float y) => At(c + n * along + s * across, y); float Arch(float v) => spring + (crown - spring) * (float)Math.Sqrt(Math.Max(0, 1 - v * v / (w * w)));
        foreach (float q in new[] { -back, front })
        {
            var o = Flat(q < 0 ? -n : n); foreach (int z in new[] { -1, 1 }) h.Quad(P(q, z * w, g - 50), P(q, z * (w + pier), g - 50), P(q, z * (w + pier), top), P(q, z * w, top), o);
            for (int i = 0; i < K; i++) { float a = w * (2f * i / K - 1), b = w * (2f * (i + 1) / K - 1); h.Quad(P(q, a, Arch(a)), P(q, b, Arch(b)), P(q, b, top), P(q, a, top), o); // and a ring of cut stones round the arch, standing out a little
                float k = i % 2 == 0 ? 1.45f : 1.2f, d = q + (q < 0 ? -2 : 2); Vector3 R(float v, float up) { float y = Arch(v); var at = new Vector2(v, (y - spring) * w / (crown - spring)).Normalized(); return P(d, v + at.X * up, y + at.Y * up); } h.Quad(R(a, 0), R(b, 0), R(b, 9), R(a, 9), o, k); h.Quad(R(a, 9), R(b, 9), R(b, 9) - o * 2, R(a, 9) - o * 2, Vector3.Up, k); }
            h.Block(P(q + (q < 0 ? -2 : 2), -w - pier - 2, top - 7), P(q + (q < 0 ? -2 : 2), w + pier + 2, top - 7), -o, 4, 5, 1.3f); h.Block(P(q, -w - pier, top), P(q, w + pier, top), -o, 9, 15);
        }
        for (int i = 0; i < K; i++) { float a = w * (2f * i / K - 1), b = w * (2f * (i + 1) / K - 1); h.Quad(P(-back, a, Arch(a)), P(-back, b, Arch(b)), P(front, b, Arch(b)), P(front, a, Arch(a)), Vector3.Down, .8f); }
        foreach (int z in new[] { -1, 1 }) { h.Quad(P(-back, z * w, g - 50), P(front, z * w, g - 50), P(front, z * w, spring), P(-back, z * w, spring), Flat(s * -z), .9f); h.Quad(P(-back, z * (w + pier), g - 50), P(front, z * (w + pier), g - 50), P(front, z * (w + pier), top), P(-back, z * (w + pier), top), Flat(s * z)); var b = c + n * ((front - back) / 2) + s * (z * (w + pier / 2)); feel.Add(new Feel.Box(b.X, b.Y, back + front, pier, Math.Atan2(n.Y, n.X))); }
        h.Quad(P(-back, -w - pier, top), P(front, -w - pier, top), P(front, w + pier, top), P(-back, w + pier, top), Vector3.Up, 1.1f);
    }

    // ---- the Peace Bridge: a deck in a long S, hung from two masts that lean away from each other. For walking over; a car just about fits
    void PeaceBridge()
    {
        var P = Dense(Line("peace"), false); int N = P.Count; float half = 24; var s = new float[N]; for (int i = 1; i < N; i++) s[i] = s[i - 1] + P[i].DistanceTo(P[i - 1]); float L = s[^1], z0 = Land(P[0]), z1 = Land(P[^1]); var y = new float[N];
        for (int i = 0; i < N; i++) { float t = s[i] / L; y[i] = Math.Max(Mathf.Lerp(z0, z1, t) + 130 * t * (1 - t), Land(P[i]) + .5f); } walk = P.ToArray(); walkY = y;
        var deck = new Heap(); var white = new Heap(); Vector2 Side(int i) { var d = (P[Math.Min(N - 1, i + 1)] - P[Math.Max(0, i - 1)]).Normalized(); return new(-d.Y, d.X); }
        for (int i = 0; i + 1 < N; i++)
        {
            Vector2 a = Side(i) * half, b = Side(i + 1) * half; Vector3 al = At(P[i] - a, y[i]), ar = At(P[i] + a, y[i]), bl = At(P[i + 1] - b, y[i + 1]), br = At(P[i + 1] + b, y[i + 1]), dn = Vector3.Down * 9; deck.Quad(al, ar, br, bl, Vector3.Up);
            var keelA = At(P[i], y[i] - 17); var keelB = At(P[i + 1], y[i + 1] - 17); white.Quad(al, bl, bl + dn * .5f, al + dn * .5f, Flat(-a)); white.Quad(ar, br, br + dn * .5f, ar + dn * .5f, Flat(a)); white.Quad(al + dn * .5f, bl + dn * .5f, keelB, keelA, Vector3.Down, .8f); white.Quad(ar + dn * .5f, br + dn * .5f, keelB, keelA, Vector3.Down, .8f);
            foreach (var (u, v, o) in new[] { (al, bl, -a), (ar, br, a) }) { var up = Vector3.Up; white.Pole(u + up * 15, v + up * 15, .9f, .9f, 5); white.Pole(u + up * 8, v + up * 8, .4f, .4f, 4); white.Pole(u + up * 4, v + up * 4, .4f, .4f, 4); white.Pole(u, u + up * 15, .6f, .6f, 4); var m = (P[i] + P[i + 1]) / 2 + o; var d = P[i + 1] - P[i]; feel.Add(new Feel.Box(m.X, m.Y, d.Length() + 2, 4, Math.Atan2(d.Y, d.X)) { Low = true }); }
            feel.Add(P[i].X, P[i].Y, P[i + 1].X, P[i + 1].Y, half, y[i], y[i + 1]);
        }
        // each mast stands in the river on the hollow side of its bend, and its cables come down along that side of the deck
        foreach (var (t, lean) in new[] { (.3f, -1f), (.7f, 1f) })
        {
            int at = 0; for (int i = 0; i < N; i++) if (s[i] <= t * L) at = i; int far = 5; var bend = P[Math.Max(0, at - far)] + P[Math.Min(N - 1, at + far)] - 2 * P[at]; var o = Side(at); if (o.Dot(bend) < 0) o = -o; var along = (P[at + 1] - P[at]).Normalized() * lean; var foot = P[at] + o * (half + 16); feel.Water(foot.X, foot.Y, out double wz);
            var f = At(foot, (float)wz - 30); var tip = At(foot + along * 70 + o * 26, y[at] + 270); white.Pole(f, f.Lerp(tip, .45f), 9, 10, 10); white.Pole(f.Lerp(tip, .45f), tip, 10, 3.5f, 10); white.Pole(At(foot, (float)wz - 30), At(foot, (float)wz + 10), 22, 20, 12, .75f); feel.Add(new Feel.Box(foot.X, foot.Y, 26, 26, 0));
            for (int i = Math.Max(1, at - 22); i <= Math.Min(N - 2, at + 22); i += 2) { var q = Side(i) * half; if (q.Dot(o) < 0) q = -q; white.Pole(At(P[i] + q, y[i]), f.Lerp(tip, .98f - .012f * Math.Abs(i - at) / 2), .7f, .7f, 4, .9f); }
        }
        Put(deck, Plain(.34f, .33f, .32f)); Put(white, Plain(.86f, .88f, .9f));
    }

    // ---- the Guildhall's clock tower, in red sandstone
    void Clock()
    {
        var e = J.GetProperty("clock"); var c = new Vector2(e[0].GetSingle(), e[1].GetSingle()) * M; float a = e[2].GetSingle(), r = 30, g = Land(c), H = g + 235; var u = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)); var v = new Vector2(-u.Y, u.X); var red = new Heap(); var pale = new Heap(); var face = new Heap(); var hand = new Heap(); var roof = new Heap();
        foreach (var (d, s) in new[] { (u, v), (-u, -v), (v, -u), (-v, u) })
        {
            Vector3 P(float x, float y, float o) => At(c + d * (r + o) + s * x, y); var f = Flat(d); red.Quad(P(-r, g - 40, 0), P(r, g - 40, 0), P(r, H, 0), P(-r, H, 0), f);
            foreach (int z in new[] { -1, 1 }) { red.Block(P(z * r - 5, g - 40, 3), P(z * r + 5, g - 40, 3), -f, 10, H - g + 48, 1.1f); red.Pole(P(z * (r - 1), H + 8, -1), P(z * (r - 1), H + 40, -1), 5, .4f, 6, 1.2f); }
            foreach (float y in new[] { 70f, 130f, 176f, 232f }) pale.Block(P(-r - 5, g + y, 5), P(r + 5, g + y, 5), -f, 8, 5); foreach (float x in new[] { -12f, 12f }) hand.Quad(P(x - 5, g + 88, .6f), P(x + 5, g + 88, .6f), P(x + 5, g + 120, .6f), P(x - 5, g + 120, .6f), f, 1.2f);
            float cy = g + 206; Vector3 Q(double q, float R, float o) => P((float)Math.Sin(q) * R, cy + (float)Math.Cos(q) * R, o); for (int i = 0; i < 24; i++) { double q = Math.Tau * i / 24, w = Math.Tau * (i + 1) / 24; face.Tri(P(0, cy, 1.5f), Q(q, 19, 1.5f), Q(w, 19, 1.5f), f); pale.Quad(Q(q, 19, 2.5f), Q(w, 19, 2.5f), Q(w, 22.5f, 2.5f), Q(q, 22.5f, 2.5f), f, .9f); }
            void Mark(double q, float r0, float r1, float wide) { var x = (float)Math.Cos(q) * wide; var z = -(float)Math.Sin(q) * wide; Vector3 B(float R, int k) { float px = (float)Math.Sin(q) * R + x * k, py = cy + (float)Math.Cos(q) * R + z * k; return P(px, py, 2.2f); } hand.Quad(B(r0, -1), B(r0, 1), B(r1, 1), B(r1, -1), f); }
            for (int i = 0; i < 12; i++) Mark(Math.Tau * i / 12, 14.5f, 18, i % 3 == 0 ? 1.1f : .6f); double min = 50 / 60.0 * Math.Tau, hour = (1 + 50 / 60.0) / 12 * Math.Tau; Mark(min, -3, 16, .7f); Mark(hour, -3, 10.5f, 1.1f);   // (ten to two, day and night: it's stopped)
            roof.Tri(P(-r, H + 8, 0), P(r, H + 8, 0), At(c, H + 88), f + Vector3.Up);
        }
        red.Quad(At(c - u * r - v * r, H + 8), At(c + u * r - v * r, H + 8), At(c + u * r + v * r, H + 8), At(c - u * r + v * r, H + 8), Vector3.Up); pale.Pole(At(c, H + 84), At(c, H + 112), 1.4f, .5f, 6);
        feel.Add(new Feel.Box(c.X, c.Y, r * 2 + 6, r * 2 + 6, a)); Put(red, Stone(1.25f, .72f, .56f)); Put(pale, Stone(1.7f, 1.5f, 1.25f)); Put(face, Plain(.93f, .9f, .8f, .25f)); Put(hand, Plain(.05f, .05f, .06f)); Put(roof, Plain(.2f, .27f, .25f));
    }
}
