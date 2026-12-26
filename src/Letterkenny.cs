using Godot;
using System;
using System.Collections.Generic;

/// What the map can't say about Letterkenny: the cathedral on its hill, with its spire, and the ring of poles at the roundabout on the way in. In the game's units (x east, y south, 7.5 to a metre).
/// Made before the squares are, as City is, since it adds to what cars and people bump into. The map-maker leaves the ground clear for both
public partial class Letterkenny : Node3D
{
    readonly World world; readonly Feel feel; Vector3 mid; public static readonly Vector2 Front = new(-141378, -8919), Poles = new(-129950.6f, -7436.9f);
    public Letterkenny(World w, Feel f) { world = w; feel = f; mid = new(Front.X, 0, Front.Y); Position = mid; Cathedral(); Ring(); }
    float Land(Vector2 p) => (float)feel.Land(p.X, p.Y); static Vector3 Flat(Vector2 v) => new(v.X, 0, v.Y);
    ShaderMaterial Stone(float r, float g, float b) { for (int i = 0; i < world.Mats.Count; i++) if (Pack.S(world.MatJ[i], "kind") == "stone") { var m = (ShaderMaterial)world.Mats[i].Duplicate(); m.SetShaderParameter("col", new Vector4(r, g, b, 1)); return m; } throw new Exception("no stone in data/mats.gz"); }
    ShaderMaterial Plain(float r, float g, float b, float glow = 0) { var m = new ShaderMaterial { Shader = world.Sh("plain2") }; m.SetShaderParameter("col", new Vector4(r, g, b, 1)); m.SetShaderParameter("vc", true); m.SetShaderParameter("grain", 0f); m.SetShaderParameter("glow", new Vector3(1, .72f, .4f) * glow); return m; }
    void Put(City.Heap h, ShaderMaterial m) { if (h.Any) AddChild(new MeshInstance3D { Mesh = h.Mesh(), MaterialOverride = m }); }

    // ---- the cathedral. u: how far to the side of its middle line, v: how far in from the front door, h: how high over the floor
    void Cathedral()
    {
        var In = new Vector2(-.647f, .761f).Normalized(); var S = new Vector2(In.Y, -In.X); City.Heap wall = new() { Size = 52 }, trim = new(), roof = new(), glass = new(), door = new(); float floor = -1e9f, low = 1e9f;
        Vector2 G(float u, float v) => Front + S * u + In * v; for (float v = -10; v <= 400; v += 20) for (float u = -165; u <= 165; u += 30) if (Math.Abs(u) < 100 || v > 215 && v < 340) { float g = Land(G(u, v)); floor = Math.Max(floor, g); low = Math.Min(low, g); } floor += 6; low -= 30;
        Vector3 P(float u, float v, float h) { var p = G(u, v); return new Vector3(p.X, floor + h, p.Y) - mid; } float F = low - floor; var up = Vector3.Up; Vector3 s3 = Flat(S), i3 = Flat(In);
        // a wall from one corner to another, facing `o`, as high as h, down into the ground
        void Wall(City.Heap k, float u0, float v0, float u1, float v1, float h, Vector3 o, float from = -999, float shade = 1) { if (from < -900) from = F; k.Quad(P(u0, v0, from), P(u1, v1, from), P(u1, v1, h), P(u0, v0, h), o, shade); }
        // a pointed window (or door) lying on a wall: its foot at (u, v), its wall running along a; so wide and so high to the point
        void Lancet(City.Heap k, float u, float v, float h, Vector2 a, Vector3 o, float w, float tall, float off = .6f, bool frame = true)
        {
            var c = P(u, v, h) + o * off; var x = Flat(S * a.X + In * a.Y); float r = w / 2, sp = tall - w * .95f; k.Quad(c - x * r, c + x * r, c + x * r + up * sp, c - x * r + up * sp, o); Vector3 A(float t, int side) { double q = t * 1.23; return c + up * (sp + (float)Math.Sin(q) * w * 1.0f) + x * side * (float)(r - w * (1 - Math.Cos(q)) * .75); }
            for (int i = 0; i < 4; i++) k.Quad(A(i / 4f, -1), A(i / 4f, 1), A((i + 1) / 4f, 1), A((i + 1) / 4f, -1), o); if (!frame) return; float b = Math.Max(1.4f, w * .1f); foreach (int z in new[] { -1, 1 }) { trim.Block(c + x * z * r - x * b / 2, c + x * z * r + x * b / 2, -o, -1.6f, sp, 1.1f); for (int i = 0; i < 4; i++) trim.Quad(A(i / 4f, z), A((i + 1) / 4f, z), A((i + 1) / 4f, z) + x * z * b + up * b * .6f + o * 1.2f, A(i / 4f, z) + x * z * b + up * b * .3f + o * 1.2f, o, 1.1f); } trim.Block(c - x * (r + b), c + x * (r + b), o, 2.4f, 1.6f, 1.15f);
        }
        // a buttress against a wall, standing out by d, in two steps
        void Butt(float u, float v, Vector2 a, Vector3 o, float d, float h) { var x = Flat(S * a.X + In * a.Y) * 4.5f; var c = P(u, v, F); wall.Block(c - x + o * d, c + x + o * d, -o, d, h * .62f - F, 1.06f); wall.Block(c - x + o * d * .55f, c + x + o * d * .55f, -o, d * .55f, h - F, 1.06f); trim.Quad(P(u, v, h * .62f) - x + o * d, P(u, v, h * .62f) + x + o * d, P(u, v, h * .74f) + x + o * d * .5f, P(u, v, h * .74f) - x + o * d * .5f, o + up); trim.Quad(P(u, v, h) - x + o * d * .6f, P(u, v, h) + x + o * d * .6f, P(u, v, h + 9) + x, P(u, v, h + 9) - x, o + up); }
        // a gable's top, and a cross on it
        void Gable(float u0, float v0, float u1, float v1, float h, float ridge, Vector3 o) { wall.Tri(P(u0, v0, h), P(u1, v1, h), P((u0 + u1) / 2, (v0 + v1) / 2, ridge), o); var a = P(u0, v0, h) + o; var b = P(u1, v1, h) + o; var t = P((u0 + u1) / 2, (v0 + v1) / 2, ridge) + o; foreach (var e in new[] { a, b }) { trim.Pole(e - up * 2, t + up * 3, 3, 3, 5, 1.1f); } Cross(t + up * 3, (b - a).Normalized(), 17); }
        void Cross(Vector3 at, Vector3 x, float h) { trim.Pole(at, at + up * h, 1.3f, 1.1f, 6, 1.2f); trim.Pole(at + up * h * .66f - x * h * .3f, at + up * h * .66f + x * h * .3f, 1.1f, 1.1f, 6, 1.2f); }
        const float N = 48, A = 82, H = 112, R = 178, low1 = 52, low2 = 78, T0 = 224, T1 = 342, TW = 166, End = 352; var along = new Vector2(0, 1); var over = new Vector2(1, 0);
        // the nave and what's past the crossing, one long roof
        foreach (int z in new[] { -1, 1 })
        {
            Wall(wall, z * N, 0, z * N, End, H, s3 * z); roof.Quad(P(z * (N + 5), 0, H - 4), P(z * (N + 5), End, H - 4), P(0, End, R), P(0, 0, R), s3 * z + up); trim.Block(P(z * N, 0, H - 4), P(z * N, End, H - 4), s3 * z, 4, 4, 1.1f);
            // the aisles
            Wall(wall, z * A, 0, z * A, T0, low1, s3 * z); roof.Quad(P(z * (A + 4), 0, low1 - 2), P(z * (A + 4), T0, low1 - 2), P(z * N, T0, low2), P(z * N, 0, low2), s3 * z + up); wall.Quad(P(z * A, 0, F), P(z * N, 0, F), P(z * N, 0, low2), P(z * A, 0, low1), -i3);
            for (int i = 0; i < 6; i++) { float v = 24 + i * 36; if (z < 0 && v < 50) continue; Lancet(glass, z * A, v, 14, along, s3 * z, 13, 34); Butt(z * A, v + 18, along, s3 * z, 10, low1 - 6); foreach (int q in new[] { -7, 7 }) Lancet(glass, z * N, v + q, low2 + 3, along, s3 * z, 8, 25); }
            // the arms
            Wall(wall, z * N, T0, z * TW, T0, H, -i3); Wall(wall, z * N, T1, z * TW, T1, H, i3); Wall(wall, z * TW, T0, z * TW, T1, H, s3 * z); Gable(z * TW, T0, z * TW, T1, H, R - 4, s3 * z); float m = (T0 + T1) / 2; foreach (int q in new[] { -1, 1 }) { roof.Quad(P(0, m + q * (T1 - T0 + 10) / 2, H - 4), P(z * TW, m + q * (T1 - T0 + 10) / 2, H - 4), P(z * TW, m, R - 4), P(0, m, R - 4), i3 * q + up); for (int i = 0; i < 2; i++) Lancet(glass, z * (82 + i * 46), q < 0 ? T0 : T1, 30, over, i3 * q, 16, 56); foreach (float u in new[] { 58, 105, 152f }) Butt(z * u, q < 0 ? T0 : T1, over, i3 * q, 9, 84); Butt(z * TW, m + q * 50, along, s3 * z, 11, 92); }
            foreach (int q in new[] { -1, 0, 1 }) Lancet(glass, z * TW, m + q * 25, 36, along, s3 * z, 17, q == 0 ? 88 : 72); Rose(z * TW, m, 136, along, s3 * z, 11); Lancet(door, z * TW, m, 4, along, s3 * z, 16, 27, 1);
        }
        // the round end
        { const int K = 7; var pts = new Vector2[K + 1]; for (int i = 0; i <= K; i++) { double q = Math.PI * i / K; pts[i] = new((float)Math.Cos(q) * N, End + (float)Math.Sin(q) * N); } for (int i = 0; i < K; i++) { var a = pts[i]; var b = pts[i + 1]; var m = (a + b) / 2; var n2 = new Vector2(m.X, m.Y - End).Normalized(); var o = Flat(S * n2.X + In * n2.Y); Wall(wall, a.X, a.Y, b.X, b.Y, H, o); roof.Tri(P(a.X * 1.09f, End + (a.Y - End) * 1.09f, H - 4), P(b.X * 1.09f, End + (b.Y - End) * 1.09f, H - 4), P(0, End, R), o + up); Lancet(glass, m.X, m.Y, 40, (b - a).Normalized(), o, 12, 58); Butt(a.X, a.Y, (b - a).Normalized(), o, 8, 92); } }
        // the front: a tall gable with the door in it, a rose over the door, and a pinnacle on the side the spire isn't
        Wall(wall, -N, 0, N, 0, H, -i3); Gable(-N, 0, N, 0, H, R + 8, -i3); Rose(0, 0, 92, over, -i3, 22); foreach (var (w, h, o) in new[] { (46f, 62f, .8f), (38f, 54f, 1.6f) }) Lancet(trim, 0, 0, 2, over, -i3, w, h, o, false); Lancet(door, 0, 0, 2, over, -i3, 28, 44, 2.4f); foreach (int q in new[] { -1, 1 }) Lancet(glass, q * 34, 0, 26, over, -i3, 9, 40); Lancet(glass, 65, 0, 16, over, -i3, 12, 34); Lancet(glass, 0, 0, 130, over, -i3, 8, 24); foreach (float u in new[] { -N, N, A }) Butt(u, 0, over, -i3, 13, u == A ? 50 : 112);
        for (int i = 0; i < 4; i++) trim.Block(P(-40 - i * 5, -14 - i * 5, F), P(40 + i * 5, -14 - i * 5, F), i3, 14 + i * 5, -F + 2 - i * 3, 1.05f);
        foreach (float u in new[] { N }) { trim.Pole(P(u, 3, H - 10), P(u, 3, H + 34), 9, 8, 8, 1); trim.Pole(P(u, 3, H + 34), P(u, 3, H + 74), 9.5f, .5f, 8, 1.1f); }
        // the tower and its spire, eight-sided, with a little spire at each corner of the foot of it
        {
            const float C = -98, V = 22, W = 34, TH = 292, SP = 575; foreach (var (a, o, u, v) in new[] { (over, -i3, 0f, -1f), (over, i3, 0f, 1f), (along, -s3, -1f, 0f), (along, s3, 1f, 0f) })
            {
                var e = a * W; var c = new Vector2(C + u * W, V + v * W); Wall(wall, c.X - e.X, c.Y - e.Y, c.X + e.X, c.Y + e.Y, TH, o); foreach (float h in new[] { 66f, 150, 206, TH - 3 }) trim.Block(P(c.X - e.X * 1.05f, c.Y - e.Y * 1.05f, h), P(c.X + e.X * 1.05f, c.Y + e.Y * 1.05f, h), o, 3, 4, 1.12f);
                foreach (int q in new[] { -1, 1 }) { Lancet(glass, c.X + a.X * q * 13, c.Y + a.Y * q * 13, 216, a, o, 14, 66); Lancet(glass, c.X + a.X * q * 11, c.Y + a.Y * q * 11, 158, a, o, 7, 36); Butt(c.X + a.X * q * (W - 5), c.Y + a.Y * q * (W - 5), a, o, 10, 196); } if (v < 0) Lancet(door, c.X, c.Y, 2, a, o, 20, 40, 1); Lancet(glass, c.X, c.Y, 80, a, o, 14, 54);
            }
            Vector3 Q(int i, float h, float r) { double q = Math.Tau * (i + .5) / 8; return P(C + (float)Math.Cos(q) * r, V + (float)Math.Sin(q) * r, h); } trim.Quad(P(C - W, V - W, TH), P(C + W, V - W, TH), P(C + W, V + W, TH), P(C - W, V + W, TH), up);
            for (int i = 0; i < 8; i++) { var o = (Q(i, 0, 1) + Q(i + 1, 0, 1)) / 2 - P(C, V, 0); const int K = 9; for (int k = 0; k < K; k++) { float a = k / (float)K, b = (k + 1f) / K; wall.Quad(Q(i, Mathf.Lerp(TH, SP, a), 35 * (1 - a)), Q(i + 1, Mathf.Lerp(TH, SP, a), 35 * (1 - a)), Q(i + 1, Mathf.Lerp(TH, SP, b), 35 * (1 - b)), Q(i, Mathf.Lerp(TH, SP, b), 35 * (1 - b)), o + up * .2f, k % 3 == 2 ? 1.16f : 1.04f); } trim.Pole(Q(i, TH, 35), Q(i, SP, .4f), 1.7f, .8f, 4, 1.12f); }
            foreach (var (a, o, u, v) in new[] { (over, -i3, 0f, -1f), (over, i3, 0f, 1f), (along, -s3, -1f, 0f), (along, s3, 1f, 0f) }) { Lancet(glass, C + u * 30, V + v * 30, TH + 5, a, o, 11, 40, 1); var b = P(C + u * 31, V + v * 31, TH + 48); var x = Flat(S * a.X + In * a.Y); wall.Tri(b - x * 11 - up * 8, b + x * 11 - up * 8, b + up * 16, o); foreach (int q in new[] { -1, 1 }) roof.Quad(b + x * 11 * q - up * 8, b + up * 16, b + up * 16 - o * 22, b + x * 11 * q - up * 8 - o * 14, x * q + up); }
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { trim.Pole(P(C + a * 29, V + b * 29, TH), P(C + a * 29, V + b * 29, TH + 28), 6, 5.5f, 8); trim.Pole(P(C + a * 29, V + b * 29, TH + 28), P(C + a * 29, V + b * 29, TH + 68), 7, .4f, 8, 1.1f); } Cross(P(C, V, SP - 3), s3, 26);
        }
        void Rose(float u, float v, float h, Vector2 a, Vector3 o, float r)
        {
            var c = P(u, v, h) + o * .8f; var x = Flat(S * a.X + In * a.Y); Vector3 E(int i, float q) { double t = Math.Tau * i / 24; return c + (x * (float)Math.Cos(t) + up * (float)Math.Sin(t)) * q; } for (int i = 0; i < 24; i++) { glass.Tri(c, E(i, r), E(i + 1, r), o); trim.Quad(E(i, r) + o, E(i + 1, r) + o, E(i + 1, r * 1.16f) + o, E(i, r * 1.16f) + o, o, 1.1f); if (i % 3 == 0) trim.Pole(E(i, r * .25f), E(i, r), .8f, .8f, 4, 1.1f); } for (int i = 0; i < 24; i++) trim.Quad(E(i, r * .2f) + o * .4f, E(i + 1, r * .2f) + o * .4f, E(i + 1, r * .3f) + o * .4f, E(i, r * .3f) + o * .4f, o, 1.1f);
        }
        Put(wall, Stone(.40f, .375f, .33f)); Put(trim, Plain(.46f, .43f, .37f)); Put(roof, Plain(.075f, .082f, .098f)); Put(glass, Plain(.035f, .045f, .075f, .012f)); Put(door, Plain(.12f, .03f, .02f));
        void Box(float u0, float u1, float v0, float v1) { var c = G((u0 + u1) / 2, (v0 + v1) / 2); feel.Add(new Feel.Box(c.X, c.Y, v1 - v0, u1 - u0, Math.Atan2(In.Y, In.X))); } Box(-A - 4, A + 4, 0, T0); Box(-TW, TW, T0, T1); Box(-N, N, T1, End + 40); Box(-98 - 36, -98 + 36, 22 - 36, 22 + 36);
    }

    // ---- by the roundabout on the way in: a ring of tarred poles leaning on each other, some of them with a ball of light on top
    void Ring()
    {
        var pole = new City.Heap(); var hoop = new City.Heap(); var ball = new City.Heap(); float g = Land(Poles); Vector3 P(double a, double r, double h) => new Vector3(Poles.X + (float)(Math.Cos(a) * r), g + (float)h, Poles.Y + (float)(Math.Sin(a) * r)) - mid; const int N = 40;
        for (int i = 0; i < N; i++) { double a = Math.Tau * i / N, h = 118 + 44 * Math.Sin(a * 2 + .6), q = a + (i % 2 == 0 ? .85 : -.85); pole.Pole(P(a, 58, -20), P(q, 66, h), 2.7f, 1.9f, 7, .85f + .3f * (float)((i * .618) % 1)); if (i % 4 == 0) ball.Pole(P(q, 66, h), P(q, 66, h + 5), 3, 2, 8); }
        foreach (double h in new[] { 34.0, 86 }) for (int i = 0; i < 48; i++) hoop.Pole(P(Math.Tau * i / 48, h < 50 ? 51 : 52, h), P(Math.Tau * (i + 1) / 48, h < 50 ? 51 : 52, h), 1.4f, 1.4f, 5); pole.Pole(P(0, 0, -20), P(0, 0, 215), 5, 3, 9, 1.1f); for (int i = 0; i < 8; i++) hoop.Pole(P(0, 0, 200), P(Math.Tau * i / 8, 52, 86), .7f, .7f, 4);
        Put(pole, Plain(.15f, .105f, .07f)); Put(hoop, Plain(.30f, .31f, .33f)); Put(ball, Plain(.8f, .7f, .5f, .5f)); for (int i = 0; i < 4; i++) feel.Add(new Feel.Box(Poles.X, Poles.Y, 122, 50, Math.PI * i / 4));
    }
}

public partial class Main
{
    /// at the end of all that's drawn, past the last field: he goes back to the nearest road, the same as out of the river (Wet in Main.cs)
    bool OffTheMap(double x, double y) { const double m = 1200; if (x > Feel.X0 + m && y > Feel.Y0 + m && x < Feel.X0 + valley.NX * Valley.Sq - m && y < Feel.Y0 + valley.NY * Valley.Sq - m) return false; Say("Nothing past there but sheep. Back ye go"); return true; }
}
