using Godot;
using System;
using System.Collections.Generic;

/// The rest of the cast: Letterkenny's African neighbours (and the few in the other towns). Everyday clothes, the most of them, as anybody else has; some in a kaftan, an agbada, or a wrapper and headtie.
/// Skin, hair, eyes and brows of their own, on the same bones. Who is about where is Mix.cs. They come after the first lot in Cast.cs, from dice of their own, so nobody else is changed
public partial class People
{
    /// what's done with the hair: as it was made; cut close; a short afro; plaits to the shoulder; plaits tied up; a headtie over it
    internal enum Hair_ { Own, Close, Afro, Plaits, Up, Tie }
    internal enum Robe { None, Kaftan, Agbada, Wrapper }
    public bool African(int k) => kinds[k].African; public bool Robed(int k) => kinds[k].Robed; internal int DarkRows;

    /// the same steps over again for somebody whose brows, eyes, lips and stubble are dark: those are kept in the steps' picture, at the end of each row
    Kind Darker(Kind b, List<byte> all, ref int row, int tw, bool devil = false)
    {
        int Rows(int from, int n, ref int at) { int to = at; for (int i = 0; i < n; i++) { var h = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Half>(all.GetRange((from + i) * tw * 8, tw * 8).ToArray()).ToArray(); void Set(int t, float x, float y, float z) { h[t * 4] = (Half)x; h[t * 4 + 1] = (Half)y; h[t * 4 + 2] = (Half)z; } if (devil) { Set(102, .006f, .005f, .005f); Set(103, .16f, .085f, .085f); Set(105, .10f, .095f, .095f); Set(107, .34f, .012f, .004f); h[104 * 4] = (Half).55f; h[104 * 4 + 1] = (Half)0; h[104 * 4 + 2] = (Half).12f; h[104 * 4 + 3] = (Half).7f; } else { Set(102, .016f, .012f, .010f); Set(103, .135f, .045f, .036f); Set(105, .010f, .008f, .007f); Set(107, .085f, .040f, .016f); } all.AddRange(System.Runtime.InteropServices.MemoryMarshal.AsBytes<Half>(h).ToArray()); at++; } DarkRows += n; return to; }
        return new Kind { Name = b.Name, Stand = b.Stand with { Row = Rows(b.Stand.Row, b.Stand.N, ref row) }, Walk = b.Walk with { Row = Rows(b.Walk.Row, b.Walk.N, ref row) }, Run = b.Run with { Row = Rows(b.Run.Row, b.Run.N, ref row) }, Sit = Rows(b.Sit, SitRows, ref row) };
    }
    static List<Look_> More(int man, int man2, int woman, int woman2, int granny, int farmer, int lad, int priest)
    {
        Vector3[] tone = { new(.300f, .150f, .088f), new(.235f, .112f, .064f), new(.180f, .082f, .046f), new(.140f, .062f, .036f), new(.105f, .046f, .028f), new(.075f, .034f, .022f) }; Vector3 black = new(.012f, .010f, .009f), brown = new(.030f, .016f, .010f), grey = new(.20f, .195f, .19f); var l = new List<Look_>();
        Look_ P(string name, int head, int top, int legs, int t, Hair_ h, string topC, string legC, float fat, float tall) { var q = new Look_ { Name = name, Head = head, Top = top, Legs = legs, Tone = tone[t], Do = h, Hair = black, TopC = topC == null ? null : Hex(topC), LegC = Hex(legC), Fat = fat, Tall = tall, Dark = true, Hands = name == "man" && (top == man || top == man2) || name == "woman" && (top == woman || top == woman2) || name == "granny" && top == granny, NoCollar = top == priest }; l.Add(q); return q; }
        Look_ q;
        // women: work, the school run, the shops
        P("woman", woman, woman2, woman, 1, Hair_.Plaits, "#2f5a3a", "#22262e", 0, .97f);
        q = P("woman", woman2, woman, woman2, 3, Hair_.Afro, "#c9b27a", "#2f3f5a", .2f, .99f); q.Scarf = true; q.Extra = Hex("#a8482a");
        q = P("woman", woman, man2, woman, 4, Hair_.Up, "#e4e0d6", "#1b1d22", -.2f, 1.0f);
        q = P("woman", woman2, woman2, woman, 2, Hair_.Close, "#7a1f24", "#38424a", .55f, .95f);
        q = P("woman", woman, man, woman2, 5, Hair_.Plaits, "#1f6fb0", "#22262e", .1f, .98f); q.Pack = true; q.Extra = Hex("#26282c"); q.Extra2 = Hex("#c08a9a"); q.Hair = brown;
        q = P("woman", woman2, woman2, woman2, 1, Hair_.Up, "#4a2f5a", "#22262e", .4f, .96f); q.Skirt = true; q.Extra2 = Hex("#2a2c30");
        q = P("woman", woman, woman2, woman, 3, Hair_.Tie, "#c67a18", "#1b1d22", .35f, .97f); q.Gown = Robe.Wrapper; q.C1 = Hex("#c67a18"); q.C2 = Hex("#174a7a"); q.C3 = Hex("#efe2b8");
        q = P("woman", woman2, woman2, woman, 5, Hair_.Tie, "#0f6a4c", "#1b1d22", .1f, 1.0f); q.Gown = Robe.Wrapper; q.C1 = Hex("#0f6a4c"); q.C2 = Hex("#e0b030"); q.C3 = Hex("#7a1838");
        // men
        q = P("man", man, man, man, 2, Hair_.Close, "#2a2c30", "#22262e", 0, 1.02f);
        q = P("man", man2, man2, man2, 4, Hair_.Close, "#36606a", "#4a4640", .5f, 1.04f); q.Beard = true;
        q = P("man", man, farmer, man2, 5, Hair_.Close, "#3a4a8a", "#2f3f5a", .1f, 1.0f); q.Vis = true;
        q = P("man", man2, man2, lad, 1, Hair_.Afro, "#a8482a", "#38424a", -.3f, 1.03f); q.Pack = true; q.Extra = Hex("#3a4a2a"); q.Extra2 = Hex("#2a2c30");
        q = P("man", man, man, man2, 3, Hair_.Close, "#c9b27a", "#22262e", .75f, .98f); q.Tash = true;
        q = P("man", man2, priest, priest, 4, Hair_.Close, "#e8e4d8", "#e8e4d8", .1f, 1.05f); q.Gown = Robe.Kaftan; q.C1 = Hex("#e8e2d0"); q.C2 = Hex("#b89a4a"); q.C3 = Hex("#b89a4a"); q.Kufi = true;
        q = P("man", man, priest, priest, 5, Hair_.Close, "#1c3f7a", "#1c3f7a", .6f, 1.03f); q.Gown = Robe.Agbada; q.C1 = Hex("#1f4a90"); q.C2 = Hex("#e6d9a0"); q.C3 = Hex("#e6d9a0"); q.Kufi = true; q.Beard = true;
        // young ones
        q = P("lad", lad, lad, lad, 2, Hair_.Afro, null, "#22262e", -.2f, .99f); q.Hoops = true;
        q = P("lad", man2, man2, lad, 4, Hair_.Close, "#26282c", "#3f4f6d", -.35f, 1.03f); q.Phones = true; q.Extra = Hex("#e8e4d8");
        q = P("lad", lad, man, man2, 5, Hair_.Close, "#c8302a", "#1b1d22", -.1f, 1.01f); q.Cap = true; q.Extra = Hex("#26282c"); q.Extra2 = Hex("#c8302a");
        q = P("lad", man, man2, lad, 1, Hair_.Afro, "#5a6b35", "#22262e", -.3f, 1.0f); q.Pack = true; q.Extra = Hex("#1f3a5f"); q.Extra2 = Hex("#e0a020");
        // older ones
        q = P("granny", woman, granny, granny, 3, Hair_.Close, "#6a3a5a", "#38424a", .6f, .93f); q.Hair = grey;
        q = P("granny", woman, woman2, granny, 4, Hair_.Tie, "#6a1f4a", "#1b1d22", .8f, .94f); q.Gown = Robe.Wrapper; q.C1 = Hex("#7a2458"); q.C2 = Hex("#d8a838"); q.C3 = Hex("#2a6a8a"); q.Hair = grey;
        q = P("granny", woman2, granny, granny, 2, Hair_.Tie, "#2f5a6a", "#22262e", .3f, .95f); q.C1 = Hex("#2f5a6a"); q.C2 = Hex("#d8d2c0"); q.C3 = Hex("#a8482a"); q.Hair = grey;
        q = P("farmer", man, man2, man, 5, Hair_.Close, "#4a4640", "#22262e", .5f, .99f); q.Hair = grey; q.Beard = true;
        q = P("farmer", man2, priest, priest, 3, Hair_.Close, "#7a4a2a", "#5d5136", .7f, 1.0f); q.Gown = Robe.Kaftan; q.C1 = Hex("#8a3f24"); q.C2 = Hex("#1f2a3a"); q.C3 = Hex("#d8b050"); q.Hair = grey; q.Beard = true; q.Kufi = true; l.AddRange(HouseLooks(man, man2, woman2, priest)); l.AddRange(ChavLooks(man, man2, woman2, lad)); l.AddRange(LoneLooks(man, priest)); return l;
    }

    /// how far a spot on the head is in over the edge of the hair (metres): lower at the back than over the brow
    static float InHair(Vector3 v) => v.Y - (v.X > .03f ? 1.688f + (v.X - .03f) * .30f : v.X > -.03f ? 1.640f + (v.X + .03f) * .80f : 1.578f + Math.Max(0, v.X + .10f) * .886f);
    /// hair that grows on the bare head, out of the head's own shape; and a headtie, a cap or a robe
    static void Grown(Look_ q, Sew s, Raw head, int lod)
    {
        if (q.Do != Hair_.Own) Hairs_(q, s, head, lod); Robes(q, s, lod);
    }
    static void Hairs_(Look_ q, Sew s, Raw head, int lod)
    {
        bool under = q.Cap || q.Beanie || q.Bucket || q.Kufi || q.Do == Hair_.Tie; var hair = q.Hair ?? Vector3.Zero; float deep = q.Do switch { Hair_.Afro => .036f, Hair_.Close => .006f, _ => .010f }; if (under) deep = Math.Min(deep, .004f);
        var id = new Dictionary<int, int>(); for (int t = 0; t + 2 < head.I.Length; t += 3)
        {
            int x = head.I[t], y = head.I[t + 1], z = head.I[t + 2]; if (head.Mt[x * 4 + 1] != 4) continue; float e = Math.Max(InHair(head.V[x]), Math.Max(InHair(head.V[y]), InHair(head.V[z]))); if (e < 0) continue;
            foreach (int i in new[] { x, y, z }) { if (!id.TryGetValue(i, out int o)) { var v = head.V[i]; float edge = InHair(v), k = Math.Clamp(edge / (q.Do == Hair_.Afro ? .05f : .014f), 0, 1); k = MathF.Sqrt(k * (2 - k)); float lump = q.Do == Hair_.Afro ? 1 + .10f * MathF.Sin(v.X * 160 + v.Y * 90) * MathF.Sin(v.Z * 170) : 1; var n = (head.N[i] * .4f + (v - new Vector3(-.012f, 1.66f, 0)).Normalized() * .6f).Normalized(); o = s.Pt(v + n * (edge > 0 ? deep * k * lump : Math.Max(-.02f, edge * .6f)), n, hair, .85f, 7, 9, .95f, (2, 1)); id[i] = o; } s.I.Add(o); }
        }
        const float All = 6.2832f; float cx = -.012f; (int, float)[] Skull(float y, float z) => new[] { (2, 1f) };
        if (q.Do is Hair_.Plaits && !under && lod < 2) for (int i = 0; i < 15; i++) { float a = 1.25f + (All - 2.5f) * i / 14; Vector3 At(float y, float r) => new(cx + MathF.Cos(a) * r, y, MathF.Sin(a) * r * .86f); float jig = .012f * MathF.Sin(i * 2.4f); s.Tube(At(1.70f, .092f), At(1.62f, .118f), .012f, hair, 9, 2); s.Tube(At(1.62f, .118f), At(1.53f, .122f), .012f, hair, 9, 2); s.Tube(At(1.53f, .122f), At(1.455f + jig, .128f), .010f, hair, 9, 2); }
        if (q.Do is Hair_.Up && !under) { s.Rings(hair, 9, .95f, Skull, 0, All, (1.745f, .030f, .030f, .030f, -.055f), (1.765f, .050f, .050f, .050f, -.060f), (1.790f, .055f, .055f, .055f, -.062f), (1.815f, .042f, .042f, .042f, -.062f), (1.828f, .001f, .001f, .001f, -.062f)); }
        if (q.Kufi) { s.Drape(40, 7, .85f, Skull, (y, a) => y < 1.70f && MathF.Sin(a * 16) > 0 ? q.C2 : q.C1, (1.672f, .108f, .110f, .089f, cx), (1.70f, .110f, .112f, .090f, cx), (1.745f, .104f, .106f, .086f, cx), (1.758f, .094f, .096f, .078f, cx), (1.762f, .001f, .001f, .001f, cx)); }
        if (q.Do == Hair_.Tie) { Vector3 Fold(float y, float a) => (y < 1.668f ? q.C2 : q.C1) * (.86f + .14f * MathF.Sin(a * 2 + y * 110)); Vector3 Knot(float y, float a) => q.C1 * (.80f + .12f * MathF.Sin(a * 4)); s.Drape(40, 7, .8f, Skull, Fold, (1.655f, .100f, .118f, .092f, cx), (1.680f, .114f, .124f, .100f, cx - .003f), (1.715f, .118f, .130f, .106f, cx - .008f), (1.750f, .108f, .128f, .102f, cx - .014f), (1.782f, .080f, .106f, .084f, cx - .020f), (1.802f, .040f, .062f, .048f, cx - .024f), (1.808f, .001f, .001f, .001f, cx - .026f)); s.Drape(16, 7, .8f, Skull, Knot, (1.742f, .001f, .001f, .001f, .062f), (1.750f, .030f, .030f, .048f, .066f), (1.768f, .036f, .034f, .062f, .064f), (1.788f, .026f, .026f, .044f, .058f), (1.798f, .001f, .001f, .001f, .054f)); }
    }
    static void Robes(Look_ q, Sew s, int lod)
    {
        if (q.Gown == Robe.None) return; int cut = lod == 0 ? 40 : 20; float f = Math.Max(0, q.Fat) * .05f, wide = q.Gown == Robe.Agbada ? 1.16f : 1;
        // which bones a bit of cloth goes with: the chest up there, the hips, then whichever leg's nearer, and the shins at the hem
        (int, float)[] Hang(float y, float z)
        {
            float side = Math.Clamp(z / .12f * .5f + .5f, 0, 1); if (y > 1.02f) { float u = Math.Clamp((y - 1.02f) / .2f, 0, 1); return new[] { (0, 1 - u), (1, u) }; } float k = Math.Clamp((.95f - y) * 1.7f, 0, .80f), low = Math.Clamp((.56f - y) * 2.6f, 0, .75f); (int, float) L(int b, float w) => (b, w);
            float l = k * (1 - side), r = k * side; return low <= 0 ? new[] { L(0, 1 - k), L(7, l), L(8, r) } : side < .5f ? new[] { L(0, 1 - k), L(8, r), L(7, l * (1 - low)), L(9, l * low) } : new[] { L(0, 1 - k), L(7, l), L(8, r * (1 - low)), L(10, r * low) };
        }
        if (q.Gown == Robe.Wrapper)
        {
            // a length of printed cotton round her from the waist to the ankle, and the end of it folded over in front
            Vector3 Print(float y, float a) { float u = MathF.Abs(MathF.Sin(a * 4)), w = MathF.Abs(MathF.Sin(y * 17)), d = u + w; return y < .205f ? q.C2 : d < .42f ? q.C3 : d < .74f ? q.C2 : d > 1.86f ? q.C3 : q.C1; }
            s.Drape(cut * 2, 3, .85f, Hang, Print, Down(lod == 0 ? 44 : 12, 1.07f, .17f, (1.07f, .128f + f, .128f + f, .160f + f), (.95f, .150f + f, .160f + f, .190f + f), (.80f, .160f + f, .176f + f, .200f + f), (.50f, .165f + f, .178f + f, .196f + f), (.17f, .172f, .182f, .192f))); return;
        }
        float hem = q.Gown == Robe.Agbada ? .16f : .34f; Vector3 Sewing(float y, float a) { float z = MathF.Sin(a), x = MathF.Cos(a); bool front = x > 0; if (front && y > 1.10f && Math.Abs(z) < .26f && Math.Abs(z) > .13f) return q.C2; if (front && y > 1.08f && y < 1.12f && Math.Abs(z) < .26f) return q.C2; if (y < hem + .03f) return q.C3; return q.C1; }
        s.Drape(cut * 2, 7, .85f, Hang, Sewing, Down(lod == 0 ? 24 : 9, 1.475f, hem, (1.475f, .080f, .086f, .100f), (1.435f, .118f, .122f, .160f), (1.36f, .146f + f * .4f, .140f, .196f), (1.20f, .158f + f, .146f + f * .5f, .194f * wide), (1.02f, .170f + f * 1.6f, .160f + f, .206f * wide + f), (.80f, .180f + f, .186f + f, .222f * wide + f), (.50f, .190f + f, .200f + f, .234f * wide), (hem, .198f + f, .210f + f, .242f * wide)));
        // the sleeves, wide at the end: on the arm above the elbow and the forearm below it
        foreach (int side in new[] { -1, 1 })
        {
            int up = side < 0 ? 3 : 4, fore = side < 0 ? 5 : 6; float zc = side * .200f, open = q.Gown == Robe.Agbada ? .105f : .070f, end = q.Gown == Robe.Agbada ? .93f : .90f; (int, float)[] Arm(float y, float z) { float u = Math.Clamp((1.17f - y) / .10f, 0, 1); return new[] { (up, 1 - u), (fore, u) }; } Vector3 Cuff(float y, float a) => y < end + .03f ? q.C3 : q.C1;
            s.Drape(lod == 0 ? 20 : 12, 7, .85f, Arm, Cuff, zc, (1.425f, .036f, .040f, .030f, 0), (1.40f, .058f, .062f, .050f, 0), (1.30f, .066f, .070f, .060f, 0), (1.17f, .066f + open * .1f, .070f + open * .1f, .062f, 0), (1.05f, open * .9f + .010f, open * .9f + .010f, open * .75f + .012f, .006f), (end, open + .012f, open + .012f, open * .8f + .016f, .012f));
        }
    }
    /// so many rings down a shape that's given by a few of them
    static (float y, float f, float b, float s, float x)[] Down(int n, float top, float end, params (float y, float f, float b, float s)[] r)
    {
        var o = new (float, float, float, float, float)[n]; for (int i = 0; i < n; i++) { float y = top + (end - top) * i / (n - 1); int k = 0; while (k + 2 < r.Length && r[k + 1].y > y) k++; float u = Math.Clamp((r[k].y - y) / Math.Max(1e-4f, r[k].y - r[k + 1].y), 0, 1); u = u * u * (3 - 2 * u) * .4f + u * .6f; o[i] = (y, r[k].f + (r[k + 1].f - r[k].f) * u, r[k].b + (r[k + 1].b - r[k].b) * u, r[k].s + (r[k + 1].s - r[k].s) * u, 0); } return o;
    }
    sealed partial class Sew
    {
        public void Drape(int m, int lay, float rough, Func<float, float, (int, float)[]> on, Func<float, float, Vector3> dye, params (float y, float f, float b, float s, float x)[] r) => Drape(m, lay, rough, on, dye, 0, r);
        /// rings, as Rings does them, but as fine as is wanted, with a colour for every spot, and round something that isn't the middle of him
        public void Drape(int m, int lay, float rough, Func<float, float, (int, float)[]> on, Func<float, float, Vector3> dye, float zc, params (float y, float f, float b, float s, float x)[] r)
        {
            int b0 = V.Count; for (int j = 0; j < r.Length; j++) { var (y, f, b, s, x) = r[j]; for (int i = 0; i < m; i++) { float a = MathF.Tau * i / m, ca = MathF.Cos(a), sa = MathF.Sin(a), fold = r.Length > 8 ? 1 + .022f * MathF.Sin(a * 9 + 1) * Math.Clamp((1.1f - y) * 2, 0, 1) : 1; var p = new Vector3(x + ca * (ca > 0 ? f : b) * fold, y, zc + sa * s * fold); Pt(p, new(ca, 0, sa), dye(y, a), 1, 7, lay, rough, on(y, p.Z)); } }
            for (int j = 0; j + 1 < r.Length; j++) for (int i = 0; i < m; i++) { int p = b0 + j * m + i, q = b0 + j * m + (i + 1) % m; foreach (var (a, b, d) in new[] { (p, q, q + m), (p, q + m, p + m) }) { var n = (V[b] - V[a]).Cross(V[d] - V[a]); if (n.LengthSquared() < 1e-14f) continue; n = n.Normalized(); if (n.Dot(N[a]) < 0) n = -n; foreach (int k in new[] { a, b, d }) N[k] = (N[k] * .7f + n * .5f).Normalized(); Tri(a, b, d); } }
        }
    }
}
