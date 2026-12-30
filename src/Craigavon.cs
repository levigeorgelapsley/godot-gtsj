using Godot;
using System;
using System.Collections.Generic;

/// The Craigavon Bridge, after photographs of the real one (opened 1933): two decks, with cars on both of them (Levels.cs has how); five spans of blue riveted trusses between them, each on a pair of round stone piers, and plain girders on posts in to the bank at either end;
/// cream lattice railings, footpaths held out on brackets, lanterns over the piers and tall lamps between. What the map had there (stone arches) isn't put up: Spare() says which bits.
/// h below is always up from the road, o is out from the middle of it, s is along it from the Waterside
public partial class City
{
    const float CW = 97, Out_ = 134, Low_ = -53, Wide = 106, Truss = 86;   // (half the road and its kerbs; to the outside railing; the bottom deck; half its width; how far out the trusses are)
    static Vector2[] cvP; static float[] cvS; static float cvL; static Feel cvF; public readonly List<Vector3> Lit = new(); public int CvSpans;
    static (Vector2 p, Vector2 d) CvOn(float s) { int i = 1; while (i < cvP.Length - 1 && cvS[i] < s) i++; var d = (cvP[i] - cvP[i - 1]).Normalized(); return (cvP[i - 1] + d * (s - cvS[i - 1]), d); }
    /// how far along it and how far out from the middle of it a spot is
    static (float s, float o) CvBy(Vector2 q) { float best = 1e9f, s = 0; for (int i = 1; i < cvP.Length; i++) { var d = (cvP[i] - cvP[i - 1]).Normalized(); float l = cvS[i] - cvS[i - 1], u = (q - cvP[i - 1]).Dot(d), k = Math.Clamp(u, i == 1 ? -99 : 0, i == cvP.Length - 1 ? l + 99 : l), o = q.DistanceTo(cvP[i - 1] + d * k); if (o < best) { best = o; s = cvS[i - 1] + k; } } return (s, best); }
    static void CvFind(Feel f)
    {
        cvP = null; cvF = f; foreach (var b in f.Base.J.GetProperty("bridges").EnumerateArray()) { var p = b[6]; int n = p.GetArrayLength(); if (n < 4 || Math.Abs(p[0].GetSingle() - 61873) > 60 || Math.Abs(p[1].GetSingle() + 41068) > 60 || b[1].GetSingle() < 2000) continue; var P = new Vector2[n / 2]; var S = new float[n / 2]; for (int i = 0; i < P.Length; i++) { P[i] = new(p[i * 2].GetSingle(), p[i * 2 + 1].GetSingle()); if (i > 0) S[i] = S[i - 1] + P[i].DistanceTo(P[i - 1]); } cvS = S; cvL = S[^1]; cvP = P; break; }
    }
    /// is this three-cornered bit of a square's shapes part of the stone bridge that was here? (All of it but the top of the deck, which the road's laid on)
    public static bool Spare(Vector3 a, Vector3 b, Vector3 c)
    {
        if (cvP == null) return false; if (Shed(a) && Shed(b) && Shed(c) && Math.Max(a.Y, Math.Max(b.Y, c.Y)) > cvF.Land(a.X, a.Z) + 2) return true; if (InRamp(a) || InRamp(b) || InRamp(c) || Slope(a, b, c)) return true; bool any = false; foreach (var v in new[] { a, b, c }) { var (s, o) = CvBy(new(v.X, v.Z)); if (o > CW + 13 || s < -3 || s > cvL + 3) return false; float h = v.Y - (float)cvF.Deck(CvOn(Math.Clamp(s, 1, cvL - 1)).p.X, CvOn(Math.Clamp(s, 1, cvL - 1)).p.Y); any |= h < -3 || h > 3; } return any;
    }
    public static bool SpareBy(Vector3 o, float r) => cvP != null && o.X + r > 59800 && o.X - r < 62000 && o.Z + r > -42900 && o.Z - r < -40900;

    /// how high the underneath of the bottom deck is, over the water there; 1e9 if he's not under it, nor near it
    public static double Lid(double x, double y, float near = 0) { if (cvP == null || x < 59900 || x > 62000 || y < -42900 || y > -40900) return 1e9; using var lev = Feel.From(double.NaN); var (s, o) = CvBy(new((float)x, (float)y)); if (o > Wide + near || s < 0 || s > cvL) return 1e9; var p = CvOn(Math.Clamp(s, 1, cvL - 1)).p; return cvF.Deck(p.X, p.Y) + Low_ - 10; }
    // the hut that stood where the ramp is
    static bool Shed(Vector3 v) => Math.Abs(v.X - 59896) < 42 && Math.Abs(v.Z + 42514) < 42;
    // ---- the ramps: down from Foyle Road (the road in from Carrigans) on the river side of the bridge, and up off the other end to Duke Street. Where the ground is higher than this, it's the ground
    const float RampW = 58; static readonly Vector3[][] Ramps = { new Vector3[] { new(59690, 56, -42530), new(59790, 66, -42560), new(59900, 62, -42545), new(60010, 52, -42522), new(60120, 40.5f, -42482), new(60230, 39.5f, -42458), new(60330, 40, -42430) }, new Vector3[] { new(61600, 53, -41349), new(61690, 57, -41322), new(61765, 65, -41302), new(61840, 69, -41300) } };
    // the map's roads beside the bridge were drawn up on to it, wherever they went in under it
    static bool Slope(Vector3 a, Vector3 b, Vector3 c)
    {
        float top = Math.Max(a.Y, Math.Max(b.Y, c.Y)), foot = Math.Min(a.Y, Math.Min(b.Y, c.Y)); if (top - foot < 7) return false; bool on = false, off = false; foreach (var v in new[] { a, b, c }) { var (s, o) = CvBy(new(v.X, v.Z)); if (s < 0 || s > cvL || o > 260) return false; var p = CvOn(Math.Clamp(s, 1, cvL - 1)).p; float up = v.Y - (float)cvF.Land(v.X, v.Z); on |= o < CW + 14 && Math.Abs(v.Y - (float)cvF.Deck(p.X, p.Y)) < 6 && up > 9; off |= o > CW - 14 && up < 3; } return on && off;
    }
    // a wall or a hedge that was where a ramp is now
    static bool InRamp(Vector3 v) { Vector2 q = new(v.X, v.Z); if (ByRamp(q) > RampW + 4) return false; float up = v.Y - (float)cvF.Land(v.X, v.Z); return up > 2.5f && up < 34 && CvBy(q).o > CW + 14; }
    // how far from the middle of a ramp
    static float ByRamp(Vector2 q) { float b = 1e9f; foreach (var r in Ramps) for (int i = 1; i < r.Length; i++) { Vector2 p = new(r[i - 1].X, r[i - 1].Z), d = new Vector2(r[i].X, r[i].Z) - p; b = Math.Min(b, q.DistanceTo(p + d * Math.Clamp((q - p).Dot(d) / d.LengthSquared(), 0, 1))); } return b; }
    // or of the slip off Victoria Road, which comes in at the side: there's no railing across either
    static readonly Vector2[] SlipIn = { new(61686, -41165), new(61697, -41192), new(61671, -41239), new(61646, -41286), new(61604, -41343) };
    static float ByWay(Vector2 q) { float b = ByRamp(q); for (int i = 1; i < SlipIn.Length; i++) { Vector2 p = SlipIn[i - 1], d = SlipIn[i] - p; b = Math.Min(b, 12 + q.DistanceTo(p + d * Math.Clamp((q - p).Dot(d) / d.LengthSquared(), 0, 1))); } return b; }
    float cvL0, cvL1; public float CvLowA => cvL0; public float CvLowB => cvL1;
    /// the traffic's road on the bottom deck, tied on at both ends to what the map has: Foyle Road, the slip from the quays, Duke Street and the slip from Victoria Road
    public string Lower(Traffic t)
    {
        if (cvP == null) return ""; int gone = t.Shut((60088, -42641), (60160, -42537), (60062, -42593), (60004, -42635), (59935, -42691)) + t.Shut((60004, -42635), (59953, -42650), (59893, -42655)) + t.Shut((59984, -42738), (60061, -42668)) + t.Shut((61646, -41286), (61783, -41252));
        int At(float s) { var p = CvOn(s).p; return t.More(p.X, p.Y, 60); } float a = 385, b = cvL - 529; int n = (int)((b - a) / 90); var deck = new int[n + 1]; for (int i = 0; i <= n; i++) { deck[i] = At(a + (b - a) * i / n); if (i > 0) t.Tie(deck[i], deck[i - 1]); }
        int Ramp(Vector3[] r, int first, int last, int from) { for (int i = first; i != last; i += Math.Sign(last - first)) { int k = t.More(r[i].X, r[i].Z, 60); t.Tie(k, from); from = k; } return from; }
        bool ok = t.Tie(Ramp(Ramps[0], Ramps[0].Length - 2, 0, deck[n]), t.At(59683, -42530, 60)); ok &= t.Tie(Ramp(Ramps[1], 1, Ramps[1].Length - 1, deck[0]), t.At(61840, -41300, 30)); ok &= t.Tie(deck[0], t.At(61646, -41286, 12)); int slip = At(cvL - 400); ok &= t.Tie(slip, deck[n]) & t.Tie(slip, t.At(60088, -42641, 12)); t.Levels();
        return $"Craigavon Bridge: {n + 1} points on the bottom deck, {gone} dead ends taken out, {(ok ? "joined at both ends" : "NOT JOINED")}";
    }
    /// for the test: down the middle of each long span, and along both footpaths
    public static (Vector2 p, Vector2 d) CvAt(float s) => CvOn(s); public static float CvLong => cvL; public float CvM0, CvMain; Dictionary<int, (float a, float b)> cvGap; public (float a, float b) CvEnds(int z) => cvGap[z]; public static float CvPath => (CW + Out_) / 2 + 1;
    void Craigavon()
    {
        CvFind(feel); if (cvP == null) return; float L = cvL; feel.Levels(Array.ConvertAll(cvP, p => (double)p.X), Array.ConvertAll(cvP, p => (double)p.Y)); feel.Clear(59895.7, -42514.5, 4); foreach (var r in Ramps) feel.LowsCut(Math.Min(r[0].X, r[^1].X) - 100, Math.Min(r[0].Z, r[^1].Z) - 100, Math.Max(r[0].X, r[^1].X) + 100, Math.Max(r[0].Z, r[^1].Z) + 100, (x, y) => ByRamp(new((float)x, (float)y)) < RampW + 7);
        Vector3 Q(float s, float o, float h) { var (p, d) = CvOn(s); var c = CvOn(Math.Clamp(s, 1, L - 1)).p; return At(p + new Vector2(-d.Y, d.X) * o, (float)feel.Deck(c.X, c.Y) + h); }
        var blue = new Heap(); var navy = new Heap(); var cream = new Heap(); var green = new Heap(); var stone = new Heap { Size = 60 }; var tar = new Heap { Size = 320 }; var line = new Heap(); var pave = new Heap(); var bars = new Heap(); var lamp = new Heap(); var red = new Heap();
        // where the river is under it
        float wz = 0, w0 = -1, w1 = 0; for (float s = 0; s < L; s += 10) { var p = CvOn(s).p; if (feel.Water(p.X, p.Y, out double z) < 0) { if (w0 < 0) { w0 = s; wz = (float)z; } w1 = s; } }
        // the piers: five long spans in the middle of the river, and short ones from there to the banks
        float main = Math.Min(335, (w1 - w0) / 5.7f), m0 = (w0 + w1) / 2 - main * 2.5f, m1 = m0 + main * 5; var piers = new List<(float s, bool big)>(); for (int i = 0; i <= 5; i++) piers.Add((m0 + main * i, true)); int na = Math.Max(2, (int)Math.Round(m0 / 118)), nb = Math.Max(2, (int)Math.Round((L - m1) / 118)); for (int i = 1; i < na; i++) piers.Add((m0 * i / na, false)); for (int i = 1; i < nb; i++) piers.Add((m1 + (L - m1) * i / nb, false)); piers.Sort(); CvSpans = 5; CvM0 = m0; CvMain = main;
        float LandAt(float s, float o) { var (p, d) = CvOn(s); return Land(p + new Vector2(-d.Y, d.X) * o); } float Road(float s) => Q(s, 0, 0).Y;
        // the bottom deck goes in as far as the ground lets it
        float l0 = 0, l1 = L; bool Buried(float s) => Math.Min(LandAt(s, Wide), Math.Min(LandAt(s, -Wide), LandAt(s, 0))) > Road(s) + Low_ - 8; while (l0 < m0 && Buried(l0)) l0 += 6; while (l1 > m1 && Buried(l1)) l1 -= 6; cvL0 = l0; cvL1 = l1; feel.Ends(l0, l1); feel.Dig(Wide + 55, 5);
        void Slab(Heap h, float a, float b, float o0, float o1, float top, float deep, float k = 1) { var U = Vector3.Up; var sd = Q(a, 1, 0) - Q(a, 0, 0); h.Quad(Q(a, o0, top), Q(b, o0, top), Q(b, o1, top), Q(a, o1, top), U, k); h.Quad(Q(a, o0, top - deep), Q(b, o0, top - deep), Q(b, o1, top - deep), Q(a, o1, top - deep), -U, k); h.Quad(Q(a, o0, top - deep), Q(b, o0, top - deep), Q(b, o0, top), Q(a, o0, top), o0 < o1 ? -sd : sd, k); h.Quad(Q(a, o1, top - deep), Q(b, o1, top - deep), Q(b, o1, top), Q(a, o1, top), o0 < o1 ? sd : -sd, k); }
        // a flat bar from one spot to another, so wide and so thick out from the bridge
        void Bar(Heap h, float s0, float h0, float s1, float h1, float o, float wide, float thick, float k = 1)
        {
            Vector3 a = Q(s0, o, h0), b = Q(s1, o, h1), sd = (Q(s0, o + 1, h0) - a).Normalized(), l = (b - a).Normalized(), u = l.Cross(sd).Normalized() * (wide / 2), t = sd * (thick / 2); foreach (int z in new[] { -1, 1 }) h.Quad(a - u + t * z, b - u + t * z, b + u + t * z, a + u + t * z, sd * z, k); if (thick > .8f) foreach (int z in new[] { -1, 1 }) h.Quad(a + u * z - t, b + u * z - t, b + u * z + t, a + u * z + t, u * z, k);
        }
        void Post(Heap h, float s, float o, float h0, float h1, float r, float k = 1) => Bar(h, s, h0, s, h1, o, r * 2, r * 2, k);
        void Ball(Heap h, Vector3 c, float r) { h.Pole(c - Vector3.Up * r, c - Vector3.Up * r * .2f, r * .35f, r, 6); h.Pole(c - Vector3.Up * r * .2f, c + Vector3.Up * r, r, r * .15f, 6); }

        var gap = new Dictionary<int, (float a, float b)>(); cvGap = gap; void Shorten(Vector2 q, Vector2 d, float s)
        {
            foreach (var b in feel.BoxesBy(q.X, q.Y).ToArray()) { if (!b.Low || Math.Abs(Math.Cos(b.A) * d.X + Math.Sin(b.A) * d.Y) < .9) continue; var bd = new Vector2((float)Math.Cos(b.A), (float)Math.Sin(b.A)); float u = (q - new Vector2((float)b.X, (float)b.Y)).Dot(bd), v = (q - new Vector2((float)b.X, (float)b.Y)).Dot(new Vector2(-bd.Y, bd.X)); if (Math.Abs(v) > b.H / 2 + 2 || Math.Abs(u) > b.W / 2 + 3) continue; feel.Drop(b.X, b.Y, .5); foreach (var (f, t) in new[] { (-(float)b.W / 2, u - 4), (u + 4, (float)b.W / 2) }) if (t - f > 5) { var c = new Vector2((float)b.X, (float)b.Y) + bd * (f + t) / 2; feel.Add(b with { X = c.X, Y = c.Y, W = t - f }); } }
        }
        // ---- the top deck. Its road is the map's; under that, a bed for it and the footpaths either side of it, held out over the river
        int N = (int)Math.Round(L / 26); float dl = L / N; bool Clear(float s, int z) { var (p, d) = CvOn(s); var q = p + new Vector2(-d.Y, d.X) * z * 116; foreach (var r in feel.RoadsBy(q.X, q.Y)) { if (r.hw < 28 || r.code > 5) continue; var a = r.a; var ab = r.b - r.a; float t = Math.Clamp((q - a).Dot(ab) / Math.Max(1, ab.LengthSquared()), 0, 1), far = q.DistanceTo(a + ab * t); var (ms, mo) = CvBy((r.a + r.b) / 2); if (mo < 12 && ms > -40 && ms < L + 40 && Math.Abs(ab.Normalized().Dot(d)) > .95f) continue; if (far < r.hw + 24) return false; } return true; }
        // where you step on to the footpaths: the map's own wall between them and the road is taken out for a bit, and the outer end railed off
        foreach (int z in new[] { -1, 1 })
        {
            int f0 = 0, f1 = N - 1; while (f0 < N && !Clear((f0 + .5f) * dl, z)) f0++; while (f1 > f0 && !Clear((f1 + .5f) * dl, z)) f1--; gap[z] = (f0 * dl, (f1 + 1) * dl); foreach (var (s, way) in new[] { (f0 * dl, 1), ((f1 + 1) * dl, -1) })
            {
                for (float u = 0; u < 64; u += 6) { var (p, d) = CvOn(s + u * way); var q = p + new Vector2(-d.Y, d.X) * (CW + 3.5f) * z; Shorten(q, d, s + u * way); }
                Vector3 A = Q(s, (CW + 4) * z, 0), B = Q(s, Out_ * z, 0), wayV = (Q(s + 1, 0, 0) - Q(s, 0, 0)).Normalized(); foreach (var (y, w) in new[] { (4f, 1.6f), (12.5f, 1.2f), (19f, 2.4f) }) blue.Block(A + Vector3.Up * y - wayV, B + Vector3.Up * y - wayV, wayV, 2, w); Post(blue, s, (CW + 4) * z, 0, 25, 2.5f); var c = CvOn(s); var mm = c.p + new Vector2(-c.d.Y, c.d.X) * z * (CW + Out_) / 2; feel.Add(new Feel.Box(mm.X, mm.Y, 4, Out_ - CW, Math.Atan2(c.d.Y, c.d.X)) { Low = true, On = 2 });
            }
        }
        for (int i = 0; i < N; i++)
        {
            float a = i * dl, b = a + dl, m = (a + b) / 2; Slab(tar, a, b, -CW - 7, CW + 7, -1.6f, 6, .9f);
            foreach (int z in new[] { -1, 1 })
            {
                float inn = (CW + 3.5f) * z, o = Out_ * z; bool wide = Clear(m, z), wall; { var (p, d) = CvOn(m); var q = p + new Vector2(-d.Y, d.X) * inn; wall = feel.Inside(q.X, q.Y, 0) && !(wide && (m < gap[z].a + 58 || m > gap[z].b - 58)); } if (!wide && !wall) continue; if (!wide) o = inn;   // (where another road comes in beside it there's no room for a footpath: the lattice is at the edge of the road, if there was a wall there)
                Slab(pave, a, b, (CW - 1) * z, o, 1.6f, 3); Slab(blue, a, b, o - 2 * z, o + 2 * z, 2.2f, 11);
                // the lattice, between blue posts, with a blue rail along the top of it
                Slab(blue, a, b, o - 1.5f, o + 1.5f, 21, 2.4f); Slab(blue, a, b, o - 1, o + 1, 5, 1.6f); Post(blue, a, o, 1.6f, 22, 1.5f, .9f); if (i == N - 1 || Clear(m + dl, z) != wide) Post(blue, b, o, -9, 25, 3.5f); if (i == 0 || Clear(m - dl, z) != wide) Post(blue, a, o, -9, 25, 3.5f); const int X = 5; float y0 = 5, y1 = 18.6f, c = dl / X; for (int j = 0; j < X; j++) foreach (int up in new[] { 0, 1 }) foreach (float hf in new[] { 0, .5f }) { float s0 = a + c * j, s1 = s0 + c, ha = Mathf.Lerp(y0, y1, hf), hb = Mathf.Lerp(y0, y1, hf + .5f); Bar(cream, s0, up == 0 ? ha : hb, s1, up == 0 ? hb : ha, o, 1.5f, .3f); }
                if (!wide) continue;
                // blue posts with a ball on them, and a rail, between the footpath and the road
                if (wall) { Post(blue, m, inn, 0, 15, 1.1f, 1.05f); Ball(blue, Q(m, inn, 16.4f), 2); Slab(blue, a, b, inn - .6f, inn + .6f, 12.6f, 1.2f, 1.05f); Slab(blue, a, b, inn - .5f, inn + .5f, 7.4f, 1, 1.05f); }
                // what holds the footpath out: a bracket with a curve to it
                if (i % 2 == 0) { var v0 = Q(a, (Truss + 2) * z, -19); Vector3 Cv(float t) => Q(a, (Mathf.Lerp(Truss + 2, Out_ - 3, t)) * z, -19 + 12 * MathF.Sin(t * MathF.PI / 2)); for (int j = 0; j < 4; j++) { Vector3 p = Cv(j / 4f), q = Cv((j + 1) / 4f); blue.Pole(p, q, 1.3f, 1.3f, 4, .85f); } }
                var pm = CvOn(m); var sd = new Vector2(-pm.d.Y, pm.d.X); var A = CvOn(a).p + sd * z * 115; var B = CvOn(b).p + sd * z * 115; feel.Add(A.X, A.Y, B.X, B.Y, 20, Road(a) + 1.6f, Road(b) + 1.6f); var e = pm.p + sd * o; feel.Add(new Feel.Box(e.X, e.Y, dl + 1, 4, Math.Atan2(pm.d.Y, pm.d.X)) { Low = true, On = 2 });
            }
            // pale green girders across under the road
            if (i % 2 == 0) { for (int z = 0; z < 1; z++) { Vector3 p = Q(a, -Truss, -14.5f), q = Q(a, Truss, -14.5f), inw = Q(a + 1, 0, 0) - Q(a, 0, 0); green.Block(p, q, inw.Normalized(), 3, 7); } }
        }
        foreach (int z in new[] { -1, 1 })
        {
            for (int i = 0; i < N; i++) Slab(blue, i * dl, (i + 1) * dl, (Truss - 3) * z, (Truss + 3) * z, -7, 9, .8f);   // (the long girders the trusses hang from: the plain spans have only these)
            // ---- the trusses: posts, and between them bars leaning in towards the middle of the span, crossed in the middle two
            const int B = 8; for (int k = 0; k < 5; k++)
            {
                float a = m0 + main * k + 5, w = (main - 10) / B, top = -18, bot = Low_ - 1, o = Truss * z; for (int i = 0; i <= B; i++) { Post(navy, a + w * i, o, bot, top + 2, i is 0 or B ? 3 : 2, .95f); if (i < B) { bool left = i < B / 2; if (left || i == B / 2) Bar(navy, a + w * i, top, a + w * (i + 1), bot, o + .4f, 3.4f, 2.2f); if (!left || i == B / 2 - 1) Bar(navy, a + w * i, bot, a + w * (i + 1), top, o - .4f, 3.4f, 2.2f); } }
                Bar(navy, a, bot, a + w * B, bot, o, 4, 5); foreach (int i in new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }) foreach (float h in new[] { top, bot }) Bar(navy, a + w * i - 4.5f, h, a + w * i + 4.5f, h, o, 7, 3.4f, 1.1f);   // (the plates where they meet)
            }
        }
        // ---- the bottom deck, with upright bars either side, but for where the ramps come on to it
        int M2 = Math.Max(1, (int)Math.Round((l1 - l0) / 24)); float d2 = (l1 - l0) / M2; for (int i = 0; i < M2; i++)
        {
            float a = l0 + i * d2, b = a + d2; { var A = CvOn(a); var B = CvOn(b); feel.AddLow(A.p.X, A.p.Y, B.p.X, B.p.Y, Wide, Road(a) + Low_, Road(b) + Low_); feel.AddRoad(A.p.X, A.p.Y, B.p.X, B.p.Y, 72); foreach (int z in new[] { -1, 1 }) { var c = (A.p + B.p) / 2 + new Vector2(-A.d.Y, A.d.X) * z * 84; if (ByWay(c) > RampW + 12) feel.Add(new Feel.Box(c.X, c.Y, d2 + 1, 4, Math.Atan2(A.d.Y, A.d.X)) { Low = true, On = 1 }); } } Slab(tar, a, b, -Wide, Wide, Low_, 4, .8f); if (i % 3 == 0) Slab(line, a, b, -1.1f, 1.1f, Low_ + .5f, .3f); foreach (int z in new[] { -1, 1 }) { var c = CvOn((a + b) / 2); if (ByWay(c.p + new Vector2(-c.d.Y, c.d.X) * z * 74) > RampW) Slab(line, a, b, 73 * z - 1, 73 * z + 1, Low_ + .5f, .3f); } Slab(blue, a, b, -Truss - 3, -Truss + 3, Low_ - 4, 6, .8f); Slab(blue, a, b, Truss - 3, Truss + 3, Low_ - 4, 6, .8f);
            foreach (int z in new[] { -1, 1 }) { float o = Wide * z; { var m = CvOn((a + b) / 2); if (ByWay(m.p + new Vector2(-m.d.Y, m.d.X) * o) < RampW + 3) continue; } Slab(blue, a, b, o - 2, o + 2, Low_ + .8f, 7); Slab(blue, a, b, o - 1, o + 1, Low_ + 12.5f, 1.4f); Post(blue, a, o, Low_, Low_ + 13.5f, 1.3f); for (int j = 1; j < 9; j++) Post(bars, a + d2 * j / 9, o, Low_ + 1, Low_ + 12, .55f); }
        }
        // ---- the ramps: tar as wide as the road, lying on the ground wherever that's higher; stone down the sides of it; and a railing where there's a drop
        foreach (var R in Ramps)
        {
            var P = new List<Vector3>(); for (int i = 1; i < R.Length; i++) { feel.AddLow(R[i - 1].X, R[i - 1].Z, R[i].X, R[i].Z, RampW, R[i - 1].Y, R[i].Y); int n = (int)Math.Ceiling(R[i - 1].DistanceTo(R[i]) / 14); for (int k = i == 1 ? 0 : 1; k <= n; k++) P.Add(R[i - 1].Lerp(R[i], k / (float)n)); }
            Vector2 F(Vector3 v) => new(v.X, v.Z); Vector2 Out(int i) { var d = (F(P[Math.Min(i + 1, P.Count - 1)]) - F(P[Math.Max(i - 1, 0)])).Normalized(); return new(-d.Y, d.X); } Vector3 On(int i, float o) { var q = F(P[i]) + Out(i) * o; if (i == (R == Ramps[0] ? 0 : P.Count - 1)) return At(q, Land(q) + .4f); return At(q, Math.Max(P[i].Y + .3f, Land(q) + 1.6f)); } const int C = 8;
            for (int i = 1; i < P.Count; i++)
            {
                for (int k = 0; k < C; k++) { float o0 = RampW * (2f * k / C - 1), o1 = RampW * (2f * (k + 1) / C - 1); Vector3 a = On(i - 1, o0), b = On(i, o0), c = On(i, o1), d = On(i - 1, o1); bool There(Vector3 v, int j) => R == Ramps[0] && feel.OnTar(v.X, v.Z, 0) && Land(F(v)) > P[j].Y - 1.5f; if (There(a, i - 1) && There(b, i) && There(c, i) && There(d, i - 1)) continue; /* (the map has road there already) */ var nn = (b - a).Cross(d - a).Normalized(); if (nn.Y < 0) nn = -nn; tar.Quad(a, b, c, d, nn, .9f); if (k == C / 2 && i % 4 < 2) line.Quad(On(i - 1, -1.1f) + Vector3.Up * .5f, On(i, -1.1f) + Vector3.Up * .5f, On(i, 1.1f) + Vector3.Up * .5f, On(i - 1, 1.1f) + Vector3.Up * .5f, nn); }
                foreach (int z in new[] { -1, 1 })
                {
                    float o = RampW * z; Vector3 a = On(i - 1, o), b = On(i, o); var q = F(P[i]) + Out(i) * (o + 3 * z); float drop = P[i].Y - Land(q); if (drop < 3) continue; var (s, so) = CvBy(q); if (s > l0 && s < l1 && so < Wide) continue; var sd = new Vector3(Out(i).X, 0, Out(i).Y) * z; stone.Quad(a, b, b - Vector3.Up * (drop + 14), a - Vector3.Up * (drop + 14), sd, .9f); if (drop < 7) continue;
                    foreach (float y in new[] { 5f, 11f, 17f }) blue.Block(a + Vector3.Up * y, b + Vector3.Up * y, sd, 1.6f, y > 12 ? 2.2f : 1.3f); if (i % 2 == 0) blue.Pole(b - Vector3.Up, b + Vector3.Up * 18.5f, 1.4f, 1.4f, 5); var m = (F(P[i - 1]) + F(P[i])) / 2 + (Out(i - 1) + Out(i)) / 2 * o; var l = F(P[i]) - F(P[i - 1]); feel.Add(new Feel.Box(m.X, m.Y, l.Length() + 3, 4, Math.Atan2(l.Y, l.X)) { Low = true, On = (byte)(feel.Level(m.X, m.Y, -1000) < 2 ? 1 : 0) });
                }
            }
        }
        // where the bank comes up through the end of the bottom deck, tar over that too
        foreach (float e in new[] { l0, l1 - 150 }) for (float s = e; s < e + 150; s += 10) for (float o = -Wide; o < Wide; o += 13.25f) { Vector3 G(float a, float b) => Q(a, b, Math.Max(Low_, LandAt(a, b) + 1 - Road(a))); Vector3 a = G(s, o), b = G(s + 10, o), c = G(s + 10, o + 13.25f), d = G(s, o + 13.25f); if (Math.Max(LandAt(s, o) - Road(s), Math.Max(LandAt(s + 10, o) - Road(s), Math.Max(LandAt(s, o + 13.25f) - Road(s), LandAt(s + 10, o + 13.25f) - Road(s)))) > Low_ - 1) tar.Quad(a + Vector3.Up * .2f, b + Vector3.Up * .2f, c + Vector3.Up * .2f, d + Vector3.Up * .2f, Vector3.Up, .9f); }
        foreach (var R in Ramps) for (int i = 1; i < R.Length; i++) feel.AddRoad(R[i - 1].X, R[i - 1].Z, R[i].X, R[i].Z, RampW);
        // lamps under the top deck, so the bottom one isn't pitch black at night
        for (float s = l0 + 60; s < l1; s += 150) foreach (int z in new[] { -1, 1 }) { var a = Q(s, 70 * z, -19); Slab(lamp, s, s + 8, 68 * z, 72 * z, -19, 1.5f); Lit.Add(a + mid); }
        // ---- the piers
        foreach (var (s, big) in piers)
        {
            var (p, d) = CvOn(s); var side = new Vector2(-d.Y, d.X); float under = Road(s) + Low_ - 10, r = big ? 25 : 13; foreach (int z in new[] { -1, 1 })
            {
                var c = p + side * z * (big ? 62 : 70); float g = Math.Min(Land(c), under - 1), foot = g - 12; bool wet = feel.Water(c.X, c.Y, out _) < 0; if (wet) foot = Math.Min(foot, wz - 40);
                if (under - g > 3) { void Ring(float a, float b, float ra, float rb, float k) { a = Math.Max(a, foot); if (b > a) stone.Pole(At(c, a), At(c, b), ra, rb, 14, k); } float cap = under - 5; Ring(foot, wz + 7, r * 1.08f, r * 1.08f, .62f); Ring(wz + 7, wz + 9, r * 1.08f, r, .8f); Ring(wz + 9, cap - 7, r, r * .96f, 1); Ring(cap - 7, cap - 5, r * .96f, r * 1.13f, 1.15f); Ring(cap - 5, cap, r * 1.13f, r * 1.13f, 1.2f); Ring(cap, under, r * .9f, r * .9f, .95f); for (int i = 0; i < 14; i++) { double q = Math.Tau * i / 14, w = Math.Tau * (i + 1) / 14; Vector2 e = new((float)Math.Cos(q), (float)Math.Sin(q)), f = new((float)Math.Cos(w), (float)Math.Sin(w)); stone.Tri(At(c, cap), At(c + e * r * 1.13f, cap), At(c + f * r * 1.13f, cap), Vector3.Up, 1.1f); } feel.Add(new Feel.Box(c.X, c.Y, r * 1.8, r * 1.8, Math.Atan2(d.Y, d.X)) { On = 3 }); }
                else if (Road(s) - 19 > Land(c)) foreach (byte on in new byte[] { 1, 3 }) if (ByWay(c) > RampW + 8) feel.Add(new Feel.Box(c.X, c.Y, 8, 8, Math.Atan2(d.Y, d.X)) { On = on });
                // the posts that carry the top deck: down to the bottom one, or into the bank
                float o = Truss * z; if (ByWay(p + side * o) > RampW + 6) Post(blue, s, o, s > l0 && s < l1 ? Low_ : Math.Min(-19, LandAt(s, o) - 10 - Road(s)), -7, big ? 4.5f : 3.2f, .9f);
            }
            { Vector3 a = At(p - side * 62, under - 4), b = At(p + side * 62, under - 4); blue.Pole(a, b, 2.2f, 2.2f, 5, .8f); }
        }
        // ---- on the top deck: over each big pier a blue pillar with a white panel (the city's arms) and a lantern on it, and tall lamps with two heads halfway between
        void Lantern(Vector3 c) { blue.Pole(c - Vector3.Up * 4.5f, c - Vector3.Up * 3.5f, 1.2f, 3, 6); lamp.Pole(c - Vector3.Up * 3.5f, c + Vector3.Up * 3, 2.2f, 3.3f, 6); blue.Pole(c + Vector3.Up * 3, c + Vector3.Up * 6, 4, .6f, 6); Lit.Add(c + mid); }
        foreach (int z in new[] { -1, 1 })
        {
            var at = new List<(float s, bool tall)>(); foreach (var (s, big) in piers) if (big) at.Add((s, false)); for (int k = 0; k < 5; k++) at.Add((m0 + main * (k + .5f), true)); at.Add((m0 / 2, true)); at.Add((m1 + (L - m1) / 2, true)); at.Add((7, false)); at.Add((L - 7, false));
            foreach (var (s, tall) in at)
            {
                if (!Clear(s, z)) continue; float o = Out_ * z; Vector3 along = (Q(s + 1, o, 0) - Q(s, o, 0)).Normalized(), sd = (Q(s, o + z, 0) - Q(s, o, 0)).Normalized(), U = Vector3.Up, f = Q(s, o, 0);
                if (!tall)
                {
                    Post(blue, s, o, -12, 27, 5.5f); Post(blue, s, o, 27, 29, 6.8f, 1.1f); foreach (int y in new[] { -1, 1 }) { var c = f + sd * y * 5.7f + U * 15; cream.Quad(c - along * 3.6f - U * 6, c + along * 3.6f - U * 6, c + along * 3.6f + U * 6, c - along * 3.6f + U * 6, sd * y, 1.15f); var e = c + sd * y * .3f; red.Quad(e - along * 2 + U * 3.4f, e + along * 2 + U * 3.4f, e + along * 2 + U * .6f, e - along * 2 + U * .6f, sd * y); navy.Quad(e - along * 2 + U * .6f, e + along * 2 + U * .6f, e + along * .5f - U * 3.6f, e - along * .5f - U * 3.6f, sd * y, 1.5f); }
                    blue.Pole(f + U * 29, f + U * 58, 1.7f, 1.1f, 7); blue.Pole(f + U * 29, f + U * 33, 3, 1.8f, 7); blue.Pole(f + U * 48 - along * 9, f + U * 48 + along * 9, .7f, .7f, 5); foreach (int y in new[] { -1, 1 }) { blue.Pole(f + U * 41, f + U * 48 + along * y * 7, .5f, .5f, 4); Lantern(f + U * 53 + along * y * 9); } Lantern(f + U * 63);
                }
                else
                {
                    Post(blue, s, o, 1, 23, 2.6f); blue.Pole(f + U * 23, f + U * 88, 1.7f, 1, 7); foreach (int y in new[] { -1, 1 }) { Vector3 Cv(float t) => f + U * (88 + 7 * MathF.Sin(t * MathF.PI)) + along * y * 7 * (1 - MathF.Cos(t * MathF.PI)) * .9f; for (int j = 0; j < 6; j++) blue.Pole(Cv(j / 6f), Cv((j + 1) / 6f), .7f, .7f, 5); var e = Cv(1); blue.Pole(e - U * 3, e, 3.4f, .8f, 8); lamp.Pole(e - U * 5, e - U * 3, 1.8f, 3, 8); Lit.Add(e - U * 4 + mid); }
                }
            }
        }
        Put(blue, Plain(.032f, .062f, .150f)); Put(navy, Plain(.024f, .046f, .115f)); Put(cream, Plain(.80f, .77f, .66f)); Put(green, Plain(.42f, .52f, .42f)); Put(stone, Stone(1.05f, .95f, .88f)); Put(tar, Tar()); Put(line, Plain(.62f, .62f, .60f)); Put(pave, Plain(.36f, .35f, .34f)); Put(bars, Plain(.55f, .57f, .58f)); Put(lamp, Plain(.95f, .9f, .75f, .35f)); Put(red, Plain(.6f, .06f, .05f));
    }
}
