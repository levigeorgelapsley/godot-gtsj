using Godot;
using System;
using System.Collections.Generic;

/// The shape of Veil: nobody off the street is as far gone, so he's cut out of one of the men (Cast.cs) and worked on. A belly, a vest that gave up half way down it, hair he hasn't washed, and the eye.
/// Everything's as he was made: in metres, stood up, looking along x, his right hand towards z
public partial class People
{
    public partial class Body { internal int Row => row; }
    int veilKind = -1; /// (made the first time he's wanted: nobody else needs him)
    public int Veil() { if (veilKind < 0) { var k = VeilShape(); kinds.Add(k); veilKind = kinds.Count - 1; } return veilKind; }
    /// where his eyes are, as he was made: [0] his right, that's the bad one, [1] the good one
    public readonly Vector3[] VeilEye = new Vector3[2]; public Vector3 VeilMouth;
    const float VeilBig = 1.22f;
    Kind VeilShape()
    {
        int From(string n, int no) { for (int i = 1; i < kinds.Count; i++) if (kinds[i].Name == n && no-- == 0) return i; return 1; } int man = From("man", 0), man2 = From("man", 1); var b = kinds[man2];
        var q = new Look_ { Name = "veil", Head = man2, Top = man, Legs = man2, TopC = Hex("#b9b3a0"), LegC = Hex("#5c6066"), Hair = Hex("#2a1c10"), Fat = 1.25f, Do = Hair_.Close, Tone = new Vector3(.52f, .33f, .25f) };
        var r = Read(Sewn(q, Read(kinds[man2].Lod[0]), Read(kinds[man].Lod[0]), Read(kinds[man2].Lod[0]), null, 0)); var s = new Sew(); s.V.AddRange(r.V); s.N.AddRange(r.N); s.U.AddRange(r.U); s.W.AddRange(r.W); s.I.AddRange(r.I); s.Col.AddRange(r.Col); s.Mt.AddRange(r.Mt); s.Bi.AddRange(r.Bi); s.Det.AddRange(r.Det);
        var wasOf = new List<Bit>(r.Of); float Arm(int i) { var w = s.W[i]; float a = 0; for (int k = 0; k < 4; k++) if (s.Bi[i * 4 + k] is >= 3 and <= 6 or >= 18 and <= 25) a += w[k]; return a / Math.Max(.01f, w.R + w.G + w.B + w.A); }
        int KindAt(int i) => s.Mt[i * 4 + 1]; Vector3 Lin(int i) { float A(int k) { float c = s.Col[i * 4 + k] / 255f; return c * c * 2; } return new(A(0), A(1), A(2)); } void Paint(int i, Vector3 c) { for (int k = 0; k < 3; k++) s.Col[i * 4 + k] = (byte)Math.Clamp(MathF.Sqrt(Math.Max(0, c[k]) / 2) * 255, 0, 255); }
        // ---- the vest: cut clean along a line, whatever way the triangles run, and what's past it is skin
        float Bare(int i) { var v = s.V[i]; float z = Math.Abs(v.Z), arm = Arm(i); float hole = v.Y > 1.12f ? Math.Max(arm * .5f - .2f, z - (.148f + Math.Max(0, 1.36f - v.Y) * .55f + Math.Max(0, v.Y - 1.40f) * -.3f)) : arm * .5f - .2f; float neck = v.X > -.02f ? v.Y - (1.345f + z * z * 11) : v.Y - (1.425f + z * .25f); float hem = 1.035f + .028f * MathF.Cos(v.Z * 11 + .8f) - (v.X > 0 ? 0 : .05f) - v.Y; return Math.Max(hole, Math.Max(neck, hem)); }
        bool Cloth(int i) => wasOf[i] == Bit.Top && KindAt(i) is 0 or 3 && s.Mt[i * 4 + 1] != 4; int skinLay = -1; var hand = Vector3.Zero; int hands = 0; for (int i = 0; i < r.V.Length; i++) if (KindAt(i) == 1) { skinLay = s.Mt[i * 4]; hand += Lin(i); hands++; } hand = hands > 0 ? hand / hands : new Vector3(.5f, .32f, .24f);
        {
            var f = new List<float>(); for (int i = 0; i < s.V.Count; i++) f.Add(0); var cut = new Dictionary<(int, int), int>(); var tri = new List<int>(); var skinOf = new Dictionary<int, int>(); int Twin(int i, int j, float u) { int o = s.V.Count; s.V.Add(s.V[i].Lerp(s.V[j], u)); s.N.Add(s.N[i].Lerp(s.N[j], u).Normalized()); s.U.Add(s.U[i].Lerp(s.U[j], u)); Weigh(i, j, u); for (int k = 0; k < 4; k++) { s.Mt.Add(s.Mt[i * 4 + k]); s.Col.Add((byte)Mathf.Lerp(s.Col[i * 4 + k], s.Col[j * 4 + k], u)); } for (int k = 0; k < 2; k++) s.Det.Add(Mathf.Lerp(s.Det[i * 2 + k], s.Det[j * 2 + k], u)); wasOf.Add(wasOf[i]); f.Add(0); return o; }
            void Weigh(int i, int j, float u) { var on = new Dictionary<byte, float>(); foreach (var (q_, by) in new[] { (i, 1 - u), (j, u) }) for (int k = 0; k < 4; k++) { float g = s.W[q_][k] * by; if (g > 0) on[s.Bi[q_ * 4 + k]] = on.GetValueOrDefault(s.Bi[q_ * 4 + k]) + g; } var l = new List<KeyValuePair<byte, float>>(on); l.Sort((a, b_) => b_.Value.CompareTo(a.Value)); var c = new Color(0, 0, 0, 0); for (int k = 0; k < 4; k++) { s.Bi.Add(k < l.Count ? l[k].Key : (byte)0); if (k < l.Count) c[k] = l[k].Value; } s.W.Add(c); }
            int Mid(int i, int j) { var key = (Math.Min(i, j), Math.Max(i, j)); if (!cut.TryGetValue(key, out int o)) cut[key] = o = Twin(key.Item1, key.Item2, f[key.Item1] / (f[key.Item1] - f[key.Item2])); return o; }
            int Skin(int i) { if (!skinOf.TryGetValue(i, out int o)) { o = Twin(i, i, 0); s.Mt[o * 4] = (byte)skinLay; s.Mt[o * 4 + 1] = 1; s.Mt[o * 4 + 2] = 150; s.Mt[o * 4 + 3] = 0; var v = s.V[o]; float nav = v.X > .05f ? new Vector2((v.Y - 1.020f) / .013f, v.Z / .011f).Length() : 9; Paint(o, hand * ((.94f + .06f * MathF.Sin(v.Y * 23 + v.Z * 17)) * (1 - .82f * MathF.Exp(-nav * nav)))); s.V[o] -= s.N[o] * .0012f; skinOf[i] = o; } return o; }
            void Put(bool bare, int a, int b_, int c) { if (bare) { a = Skin(a); b_ = Skin(b_); c = Skin(c); } tri.Add(a); tri.Add(b_); tri.Add(c); }
            // (finer first, or the edge of it's all teeth)
            for (int go = 0; go < 2; go++) { var half = new Dictionary<(int, int), int>(); int Half(int i, int j) { var key = (Math.Min(i, j), Math.Max(i, j)); if (!half.TryGetValue(key, out int o)) half[key] = o = Twin(key.Item1, key.Item2, .5f); return o; } var fine = new List<int>(); for (int t = 0; t + 2 < s.I.Count; t += 3) { int a = s.I[t], b_ = s.I[t + 1], c = s.I[t + 2]; if (!Cloth(a)) { fine.Add(a); fine.Add(b_); fine.Add(c); continue; } int p = Half(a, b_), q1 = Half(b_, c), q2 = Half(c, a); fine.AddRange(new[] { a, p, q2, p, b_, q1, q2, q1, c, p, q1, q2 }); } s.I.Clear(); s.I.AddRange(fine); }
            f.Clear(); int n = s.V.Count; for (int i = 0; i < n; i++) f.Add(Cloth(i) ? s.Mt[i * 4] == 11 && s.V[i].Y > 1.38f ? 1 : Bare(i) : -1); 
            for (int t = 0; t + 2 < s.I.Count; t += 3) { int[] v = { s.I[t], s.I[t + 1], s.I[t + 2] }; if (!Cloth(v[0])) { tri.AddRange(v); continue; } int up = 0; foreach (int i in v) if (f[i] > 0) up++; if (up is 0 or 3) { Put(up == 3, v[0], v[1], v[2]); continue; } int lone = 0; while (f[v[lone]] > 0 != (up == 1)) lone++; int p = v[lone], q1 = v[(lone + 1) % 3], q2 = v[(lone + 2) % 3], m1 = Mid(p, q1), m2 = Mid(p, q2); Put(up == 1, p, m1, m2); Put(up != 1, m1, q1, q2); Put(up != 1, m1, q2, m2); }
            s.I.Clear(); s.I.AddRange(tri);
        }
        // what he's spilt down it, and what he's sweated into it
        foreach (var (x, y, z, w, c) in new[] { (1f, 1.27f, .05f, .05f, "#7a5a2c"), (1, 1.20f, -.06f, .035f, "#6a3a1c"), (1, 1.14f, .02f, .06f, "#8a7038"), (1, 1.33f, -.02f, .025f, "#8a2a14"), (1, 1.10f, -.11f, .05f, "#7a6434"), (1, 1.16f, .12f, .03f, "#8a2a14"), (0, 1.27f, .17f, .07f, "#a08a48"), (0, 1.27f, -.17f, .07f, "#a08a48") }) for (int i = 0; i < s.V.Count; i++) if (wasOf[i] == Bit.Top && KindAt(i) is 0 or 3) { var v = s.V[i]; if (x > 0 && v.X < 0) continue; float d = new Vector2(v.Y - y, v.Z - z).Length() / w * (1 + .28f * MathF.Sin(MathF.Atan2(v.Y - y, v.Z - z) * 3 + w * 90)), k = 1 - Mathf.SmoothStep(.55f, 1.1f, d); k *= .55f + .35f * Mathf.SmoothStep(.4f, .9f, d); if (k > 0) Paint(i, Lin(i).Lerp(Hex(c) * 1.25f, k * .8f)); }
        // ---- and him: what's under it, all of it out front
        int all = s.V.Count; for (int i = 0; i < all; i++)
        {
            var v = s.V[i]; float body = 1 - Arm(i), y = v.Y; if (wasOf[i] == Bit.Head && KindAt(i) != 1) continue; if (y > 1.5f) continue;
            if (body > .01f) { float front = Math.Clamp((v.X + .05f) / .16f, 0, 1), dome = MathF.Exp(-MathF.Pow(y > 1.15f ? (y - 1.15f) / .165f : (1.15f - y) / .17f, 2.4f)) * MathF.Exp(-MathF.Pow(Math.Abs(v.Z) / .215f, 2.6f)), hole = new Vector2((y - 1.020f) / .016f, v.Z / .013f).Length(); v.X += body * front * front * (3 - 2 * front) * (.165f * dome - (wasOf[i] == Bit.Legs ? 0 : .016f * MathF.Exp(-hole * hole))); v.Z *= 1 + body * (.20f * Bell(y, 1.06f, .17f) + .14f * Bell(y, .9f, .12f)); foreach (int k in new[] { -1, 1 }) { float d = new Vector2(y - 1.30f, v.Z - k * .085f).Length() / .075f; v.X += body * front * .024f * MathF.Exp(-d * d); } /* (the trousers stop under the belly, and don't come up over it) */ if (wasOf[i] == Bit.Legs && v.X > 0) v.X -= .05f * Bell(y, 1.02f, .06f); }
            else { } s.V[i] = v;
        }
        // the sleeves he hasn't got were a jumper's: in to where his arms would be
        for (int i = 0; i < all; i++) if (KindAt(i) == 1 && wasOf[i] == Bit.Top && Arm(i) > .5f) { var v = s.V[i]; float k = Math.Clamp((1.40f - v.Y) / .1f, 0, 1); var mid = new Vector3(0, v.Y, MathF.Sign(v.Z) * Mathf.Lerp(.185f, .197f, Math.Clamp((1.408f - v.Y) / .5f, 0, 1))); var o = v - mid; o.Y = 0; float l = o.Length(), to = Mathf.Lerp(.058f, .034f, Math.Clamp((1.36f - v.Y) / .46f, 0, 1)); if (l > .001f) s.V[i] = v - o / l * ((l - to) * .7f * k); }
        // ---- the eyes: both of them big, and one of them looking at something else
        for (int e = 0; e < 2; e++) { var c = Vector3.Zero; int n = 0; for (int i = 0; i < all; i++) if (KindAt(i) == 5 && s.V[i].Z > 0 == (e == 0)) { c += s.V[i]; n++; } VeilEye[e] = n > 0 ? c / n : new Vector3(.08f, 1.66f, e == 0 ? .032f : -.032f); }
        for (int i = 0; i < all; i++) { if (wasOf[i] != Bit.Head || s.V[i].Y < 1.5f) continue; foreach (var c in VeilEye) { var o = s.V[i] - c; float d = o.Length() / .030f; if (d >= 1.9f || s.V[i].X < .02f) continue; float k = KindAt(i) == 5 ? 1 : 1 - Mathf.SmoothStep(.55f, 1.9f, d); s.V[i] += new Vector3(o.X * .3f, o.Y * 1.15f, o.Z * .9f) * ((VeilBig - 1) * k) + Vector3.Right * (.0015f * k); } }
        for (int i = 0; i < all; i++) if (KindAt(i) is 4 or 1 && wasOf[i] == Bit.Head && s.V[i].Y > 1.46f)
        {
            var v = s.V[i]; var c = Lin(i); float jaw = Math.Clamp((1.606f - v.Y) * 40, 0, 1) * Math.Clamp((v.X + .01f) * 30, 0, 1) * Math.Clamp((v.Y - 1.475f) * 30, 0, 1); float lip = MathF.Exp(-MathF.Pow((v.Y - 1.578f) / .008f, 2) - MathF.Pow(v.Z / .026f, 2)) * (v.X > .07f ? 1 : 0); jaw *= 1 - lip; c *= Vector3.One.Lerp(new Vector3(.40f, .44f, .52f), jaw);
            foreach (var e in VeilEye) { float d = new Vector2((v.Y - e.Y + .028f) / .011f, (v.Z - e.Z) / .022f).Length(); if (v.X > .03f) c *= Vector3.One.Lerp(new Vector3(.62f, .42f, .50f), MathF.Exp(-d * d)); } Paint(i, c);
        }
        VeilEyes(s, all);
        Smooth(s, all); VeilHair(s); return new Kind { Name = "veil", Stand = b.Stand, Walk = b.Walk, Run = b.Run, Sit = b.Sit, Lod = VeilLods(Shape(s.V.ToArray(), s.N.ToArray(), s.U.ToArray(), s.W.ToArray(), s.I.ToArray(), s.Col.ToArray(), s.Det.ToArray(), s.Mt.ToArray(), s.Bi.ToArray())) };
    }
    /// where the good eye's looking (over that much, and up a bit at whoever's there). The other goes its own way, and always did. Stubble as well: it's kept in the same place
    internal void VeilLook(Body b, float over, bool dead) { int o = b.Row * TW * 4; if (o < 0) return; void P(int px, float x, float y, float z, float w) { int i = o + px * 4; hand[i] = x; hand[i + 1] = y; hand[i + 2] = z; hand[i + 3] = w; } P(102, .035f, .022f, .014f, 1.25f); hand[o + 104 * 4 + 1] = 1.5f; P(103, .24f, .10f, .08f, .5f); P(106, over, dead ? .5f : -.04f, 0, 0); P(107, .10f, .20f, .24f, 1); changed = true; }
    static Mesh[] VeilLods(Mesh m) => new[] { m, m, m };
    // which way everything faces, now that it's been pulled about. Points in the same spot that were lit as one still are
    static void Smooth(Sew s, int all)
    {
        var at = new Dictionary<(int, int, int), List<(Vector3 was, Vector3 now)>>(); (int, int, int) Key(Vector3 v) => ((int)MathF.Round(v.X * 20000), (int)MathF.Round(v.Y * 20000), (int)MathF.Round(v.Z * 20000)); var sum = new Vector3[all]; for (int t = 0; t + 2 < s.I.Count; t += 3) { int a = s.I[t], b = s.I[t + 1], c = s.I[t + 2]; if (a >= all || b >= all || c >= all) continue; var n = (s.V[b] - s.V[a]).Cross(s.V[c] - s.V[a]); if (n.Dot(s.N[a] + s.N[b] + s.N[c]) < 0) n = -n; sum[a] += n; sum[b] += n; sum[c] += n; }
        for (int i = 0; i < all; i++) { var k = Key(s.V[i]); if (!at.TryGetValue(k, out var l)) at[k] = l = new(); l.Add((s.N[i], sum[i])); } var o = new Vector3[all]; for (int i = 0; i < all; i++) { var n = Vector3.Zero; foreach (var (was, now) in at[Key(s.V[i])]) if (was.Dot(s.N[i]) > .6f) n += now; o[i] = n.LengthSquared() > 1e-16f ? n.Normalized() : s.N[i]; if (s.V[i].Y > 1.5f && s.Mt[i * 4 + 1] is 4 or 5) o[i] = (o[i] + s.N[i]).Normalized(); } for (int i = 0; i < all; i++) s.N[i] = o[i];
    }
    // his eyes: two big wet ones, stood out of his head a bit, with lids that go round them. The right one's (nearest whoever comes in) lid won't stay up, and what's under it is looking out past his ear
    void VeilEyes(Sew s, int all)
    {
        var skin = Vector3.Zero; int n = 0; byte lay = 1; for (int i = 0; i < all; i++) if (s.Mt[i * 4 + 1] == 4 && s.V[i].DistanceTo(VeilEye[1]) < .05f) { for (int j = 0; j < 3; j++) { float c = s.Col[i * 4 + j] / 255f; skin[j] += c * c * 2; } n++; lay = s.Mt[i * 4]; } skin /= Math.Max(1, n); const float Ball = .022f;
        for (int e = 0; e < 2; e++)
        {
            bool bad = e == 0; float k = bad ? 1 : -1, R = bad ? Ball * 1.1f : Ball; var mid = new Vector3(.0545f, VeilEye[e].Y, VeilEye[e].Z + k * .001f); Vector3 On(float up, float over, float r) => mid + new Vector3(MathF.Cos(up) * MathF.Cos(over), MathF.Sin(up) * MathF.Cos(over), MathF.Sin(over) * k) * r;
            void Patch(int A, int B, Func<float, float, (Vector3 p, Vector3 c, int kind, float rough)> at) { int b0 = s.V.Count; for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++) { var (p, c, kind, rough) = at(i * 2f / A - 1, j / (float)B); int v = s.Pt(p, p - mid, c, kind == 5 ? 1 : .92f, kind, kind == 5 ? 0 : lay, rough, (2, 1)); if (kind == 5) { var o = (p - mid) / R; s.Det[v * 2] = (o.Z - (bad ? .66f : 0)) / 1.3f; s.Det[v * 2 + 1] = o.Y - (bad ? -.42f : 0); } } for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int p = b0 + j * (A + 1) + i; s.Tri(p, p + 1, p + A + 2); s.Tri(p, p + A + 2, p + A + 1); } }
            Patch(18, 18, (u, v) => (On((v * 2 - 1) * 1.4f, u * 1.45f, R), Vector3.One * .5f, 5, .10f)); float top(float u) => bad ? .10f - .16f * u - .05f * u * u : .62f - .22f * u * u; float low(float u) => (bad ? -.80f : -.62f) + .18f * u * u;
            Patch(18, 9, (u, v) => { float up = Mathf.Lerp(top(u), 1.75f, v); return (On(up, u * 1.5f, R * (1.085f - .02f * MathF.Exp(-MathF.Pow((v - .62f) / .12f, 2)))), skin * (v < .01f ? .22f : v < .12f ? .75f : Math.Abs(v - .62f) < .09f ? .6f : bad ? .88f : .95f), 1, .55f); });
            Patch(18, 6, (u, v) => (On(Mathf.Lerp(low(u), -1.7f, v), u * 1.5f, R * (1.06f + .05f * MathF.Sin(v * 3))), (skin * (v < .01f ? .7f : .86f)) * new Vector3(1, .80f, .84f), 1, .5f));
        }
    }
    // ---- the hair: locks of it, each let go from his scalp and left to fall the way it would with him on his back (towards -x), till it meets the pillow and lies out over it
    void VeilHair(Sew s)
    {
        var d = new Random(36); float R(float a, float b) => a + (b - a) * d.NextSingle(); var mid = new Vector3(-.012f, 1.665f, 0); var big = new Vector3(.112f, .118f, .091f); var dark = Hex("#3a2c19");
        Vector3 Out(Vector3 p, float off) { var q = (p - mid) / big; float l = q.Length(); return l < 1 + off ? mid + q / Math.Max(l, .01f) * (1 + off) * big : p; }
        void Lock(Vector3 root, Vector3 way, float len, float wide, float fall, float curl, Vector3 c)
        {
            if (wide > .008f) { for (int q = 0; q < 4; q++) Lock(root + new Vector3(R(-.6f, .6f), R(-1, 1), R(-1, 1)) * wide, way + new Vector3(R(-.08f, .08f), R(-.10f, .10f), R(-.06f, .06f)), len * R(.8f, 1.05f), wide * R(.26f, .42f), fall, curl * .8f, c * R(.75f, 1.3f)); return; }
            const int N = 15; var p = root; var dir = way.Normalized(); float step = len / N, ph = R(0, 6.28f); var line = new Vector3[N + 1]; line[0] = p; for (int i = 1; i <= N; i++) { bool flat = p.X < -.118f; var pull = flat ? new Vector3(-.1f, (p.Y - 1.62f) * .6f, 0) : new Vector3(-fall, -.02f, 0); var side = dir.Cross(Vector3.Right); dir = (dir + pull * .55f + side * (MathF.Sin(ph + i * .7f) * curl)).Normalized(); p += dir * step; p = Out(p, wide < .0037f && len < .14f ? .03f : .035f + R(0, .03f)); if (p.X < -.124f) { p.X = -.124f + R(0, .004f); dir.X = 0; } line[i] = p; }
            int b0 = s.V.Count; for (int i = 0; i <= N; i++) { var t = (line[Math.Min(N, i + 1)] - line[Math.Max(0, i - 1)]).Normalized(); var o = ((line[i] - mid) / big).Normalized(); if (line[i].X < -.117f) o = (o * .3f + Vector3.Right).Normalized(); var z = t.Cross(o).Normalized(); o = z.Cross(t).Normalized(); float k = i / (float)N, w = wide * (k < .15f ? .6f + k * 2.7f : 1 - MathF.Pow(k, 2.6f) * .72f); for (int j = 0; j < 6; j++) { float a = j * MathF.Tau / 6; var n = z * MathF.Cos(a) + o * (MathF.Sin(a) * 1.4f); int v = s.Pt(line[i] + z * (MathF.Cos(a) * w) + o * (MathF.Sin(a) * w * .38f), n, c * (1.05f - .35f * k), .8f, 7, 0, .34f, (2, 1)); } }
            for (int i = 0; i < N; i++) for (int j = 0; j < 6; j++) { int p0 = b0 + i * 6 + j, q0 = b0 + i * 6 + (j + 1) % 6; s.Tri(p0, q0, q0 + 6); s.Tri(p0, q0 + 6, p0 + 6); }
        }
        // from the parting, down over each side of his head; then from further round, so there's no scalp to be seen from above him
        for (int row = 0; row < 4; row++) for (int i = 0; i < 17; i++) foreach (int k in new[] { -1, 1 }) { float u = i / 16f, a = Mathf.Lerp(.72f, 2.5f, u), up = Mathf.Lerp(.04f, .95f, row / 3f) + R(0, .2f); var on = new Vector3(MathF.Cos(a) * MathF.Cos(up), MathF.Sin(a) * MathF.Cos(up), k * MathF.Sin(up)); var root = mid + on * big * 1.01f; var tan = (new Vector3(-.15f - .3f * u, -.25f + u * .5f, k) - on * on.Dot(new Vector3(-.15f, -.25f + u * .5f, k))).Normalized(); Lock(root, tan, R(.24f, .36f) - row * .02f, R(.011f, .019f), .8f, R(.04f, .13f), dark * R(.7f, 1.35f)); }
        // what's stuck to his forehead
        foreach (var (z, to, l) in new[] { (.012f, .016f, .050f), (-.018f, -.050f, .10f), (.040f, .074f, .10f), (-.006f, -.008f, .042f), (-.040f, -.078f, .13f), (.022f, .050f, .06f), (.046f, .080f, .12f) }) { var root = mid + new Vector3(.68f, .74f, z / .091f).Normalized() * big; Lock(root, new Vector3(.25f, -1, (to - z) * 12), l, R(.0018f, .0036f), .24f, .06f, dark); }
    }
}
