using Godot;
using System;
using System.Collections.Generic;

/// What comes out of them: game/gore-blood.js of the browser game. Drops in the air, splashes and pools and footprints, runs down a wall, lumps. All of it pooled: the oldest makes way
public partial class Blood : Node3D
{
    public const int Splat = 0, Spray = 4, Pool = 6, Sole = 8, Drip = 10, Smear = 11, Dots = 12, Mist = 15; const int Big = 190, All = 560, ND = 420, NG = 60;
    class Stain { public int Cell; public double X, H, Y; public Vector3 N, Dx, Dz; public float Size, To, Rate, Cut = .16f, Str, Len, Life, Full, Age; } class Drop { public bool On; public double X, H, Y; public float Vx, Vh, Vy, Size, Mark, T; } class Lump { public float Life, Size, Vx, Vh, Vy, W, Long; public double X, H, Y; public Quaternion Q; public Vector3 Axis; public bool Rest; /* 0 muscle, 1 fat, 2 a bit of bone, 3 clotted */ public int Of; }
    readonly Stain[] st = new Stain[All]; readonly Drop[] ds = new Drop[ND]; readonly Lump[] gs = new Lump[NG]; int nb, ns = Big, nd, ng; readonly MultiMeshInstance3D land, drops, lumps; readonly Feel feel; readonly Random rnd = new(3); float tick; public int Live, Flying;
    float R(double a, double b) => (float)(a + (b - a) * rnd.NextDouble());
    /// sick: the same again, but what he drank and not what he bleeds
    public Blood(World w, Feel f, bool sick = false)
    {
        feel = f; for (int i = 0; i < All; i++) st[i] = new(); for (int i = 0; i < ND; i++) ds[i] = new(); for (int i = 0; i < NG; i++) gs[i] = new(); var m = new ShaderMaterial { Shader = w.Sh("stain"), RenderPriority = 3 }; m.SetShaderParameter("sheet", Sheet()); m.SetShaderParameter("sick", sick ? 1f : 0f);
        MultiMeshInstance3D Many(Mesh mesh, Material mat, int n, bool custom) { var a = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = custom, Mesh = mesh, InstanceCount = n, VisibleInstanceCount = 0 }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-1e6f, -1e4f, -1e6f), new Vector3(2e6f, 2e4f, 2e6f)) }; AddChild(a); return a; }
        land = Many(new PlaneMesh { Size = new Vector2(2, 2) }, m, All, true); for (int i = 0; i < All; i++) land.Multimesh.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Zero, Vector3.Zero, Vector3.Zero), Vector3.Zero)); var meat = new ShaderMaterial { Shader = w.Sh("meat") }; drops = Many(Ball(7, 5, 0, sick), meat, ND, false); var bits = new ShaderMaterial { Shader = w.Sh("meat") }; bits.SetShaderParameter("lot", sick ? 0f : 1f); lumps = Many(Ball(12, 9, 1, sick), bits, NG, true);
    }
    /// a ball, or a lump of meat
    static ArrayMesh Ball(int n, int m, float rough, bool sick = false)
    {
        var P = new List<float>(); var N = new List<float>(); var C = new List<Color>(); var I = new List<int>(); for (int j = 0; j <= m; j++) for (int i = 0; i <= n; i++) { double a = i % n * Math.Tau / n, b = j * Math.PI / m; float x = (float)(Math.Sin(b) * Math.Cos(a)), y = (float)Math.Cos(b), z = (float)(Math.Sin(b) * Math.Sin(a)), k = 1 - rough * .75f * (float)Math.Abs(Math.Sin(x * 4.1 + y * 2.3) * Math.Cos(z * 3.7 + y * 1.9)), fat = (float)Math.Abs(Math.Sin(x * 9 + z * 13 + y * 5)); P.AddRange(new[] { x * k, y * k, z * k }); N.AddRange(new[] { x, y, z }); C.Add(sick && rough > 0 ? fat > .86f ? new Color(.70f, .24f, .04f) : new Color(.50f + fat * .1f, .35f + fat * .08f, .11f) : rough == 0 && sick ? new Color(.62f, .44f, .14f) : rough == 0 ? new Color(.055f, .0004f, .0004f) : fat > .9f ? new Color(.3f, .13f, .07f) : new Color(.045f + fat * .06f, .002f, .002f)); }
        for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { int a = j * (n + 1) + i, b = a + n + 1; I.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 }); } return Make(P, N, C, I);
    }
    static ArrayMesh Make(List<float> P, List<float> N, List<Color> C, List<int> I) { int n = P.Count / 3; var p = new Vector3[n]; var q = new Vector3[n]; for (int i = 0; i < n; i++) { p[i] = new(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); q[i] = new Vector3(N[i * 3], N[i * 3 + 1], N[i * 3 + 2]).Normalized(); } var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = p; a[(int)Mesh.ArrayType.Normal] = q; a[(int)Mesh.ArrayType.Color] = C.ToArray(); a[(int)Mesh.ArrayType.Index] = I.ToArray(); var m = new ArrayMesh(); m.Give(Mesh.PrimitiveType.Triangles, a); return m; }
    /// where something's come off: raw meat torn round the edge, and the end of the bone. One across, looking up
    public static ArrayMesh Stump()
    {
        var P = new List<float>(); var N = new List<float>(); var C = new List<Color>(); var I = new List<int>(); var rnd = new Random(5); (float r, float y)[] rows = { (.98f, -.5f), (1.08f, -.1f), (1.02f, .12f), (.78f, .27f), (.5f, .2f), (.33f, .15f), (.3f, .15f), (.3f, .6f), (.2f, .62f), (.16f, .45f), (.01f, .42f) }; const int m = 14; var jag = new float[m * 12]; for (int i = 0; i < jag.Length; i++) jag[i] = (float)rnd.NextDouble();
        for (int j = 0; j < rows.Length; j++) for (int i = 0; i <= m; i++) { int k = i % m; double a = k * Math.Tau / m; float u = jag[j * m + k], q = rows[j].r * (j < 5 ? 1 + (u - .5f) * .22f : 1), y = rows[j].y + (j < 5 ? (u - .5f) * .28f : j is 7 or 8 ? (jag[k] - .5f) * .2f : 0); P.AddRange(new[] { (float)Math.Cos(a) * q, y, (float)Math.Sin(a) * q }); N.AddRange(new[] { (float)Math.Cos(a) * (j < 3 || j is 6 or 7 ? 1 : .2f), j < 3 ? .3f : 1, (float)Math.Sin(a) * (j < 3 || j is 6 or 7 ? 1 : .2f) }); C.Add(j is 6 or 7 or 8 ? new Color(.6f, .46f, .33f) : j == 3 && u > .55f ? new Color(.42f, .22f, .1f) : new Color(.1f + .12f * u, .004f, .005f)); }
        for (int j = 0; j + 1 < rows.Length; j++) for (int i = 0; i < m; i++) { int a = j * (m + 1) + i, b = a + m + 1; I.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); } return Make(P, N, C, I);
    }
    // sixteen pictures of how thick the blood lies
    static Texture2D Sheet()
    {
        const int n = 128; var d = new float[n * 4 * n * 4]; var rnd = new Random(5); double h() => rnd.NextDouble(); int cx = 0, cy = 0;
        void Blob(double X, double Y, double r, double a = 1, double sx = 1, double turn = 0) { X /= 2; Y /= 2; r /= 2; double c = Math.Cos(turn), s = Math.Sin(turn), m = r * Math.Max(1, sx); for (int y = (int)Math.Max(-n / 2 + 1, Y - m); y < Math.Min(n / 2 - 1, Y + m + 1); y++) for (int x = (int)Math.Max(-n / 2 + 1, X - m); x < Math.Min(n / 2 - 1, X + m + 1); x++) { double dx = x - X, dy = y - Y, q = Math.Sqrt(Math.Pow((dx * c + dy * s) / sx, 2) + Math.Pow(-dx * s + dy * c, 2)) / r; if (q < 1) d[(cy * n + n / 2 + y) * n * 4 + cx * n + n / 2 + x] += (float)(a * (q < .55 ? 1 - .38 * q / .55 : .62 * (1 - q) / .45)); } }
        void Cell(int k, Action f) { cx = k % 4; cy = k / 4; f(); }
        for (int k = 0; k < 4; k++) Cell(k, () => { for (int i = 0; i < 10; i++) { double a = h() * 6.3, e = h() * 26; Blob(Math.Cos(a) * e, Math.Sin(a) * e, 16 + h() * 24, .7); } for (int i = 0; i < 26; i++) { double a = h() * 6.3, e = 40 + h() * 74, r = 3.5 + h() * h() * 13, l = 1 + h() * 1.8; Blob(Math.Cos(a) * e, Math.Sin(a) * e, r, .95, l, a); if (h() < .3) for (int j = 1; j < 6; j++) Blob(Math.Cos(a) * e * j / 6, Math.Sin(a) * e * j / 6, r * .55, .5, 2, a); } });
        for (int k = 4; k < 6; k++) Cell(k, () => { for (int i = 0; i < 5; i++) Blob(-104 + h() * 26, (h() - .5) * 20, 9 + h() * 12, .7); for (int i = 0; i < 120; i++) { double u = Math.Pow(h(), 1.3), a = (h() - .5) * .95 * (1 - .3 * u), e = 14 + u * 218, r = (3 + h() * h() * 9) * (1.25 - u * .8); Blob(-116 + Math.Cos(a) * e, Math.Sin(a) * e * (.5 + .25 * h()), r, .95, 1.4 + h() * 2.4, a * .6); } });
        for (int k = 6; k < 8; k++) Cell(k, () => { Blob(0, 0, 122, .6); for (int i = 0; i < 30; i++) { double a = h() * 6.3, e = 20 + h() * 74; Blob(Math.Cos(a) * e, Math.Sin(a) * e, 14 + h() * 24, .24); } });
        Cell(8, () => { for (int i = 0; i < 6; i++) Blob(4 + i * 16, 0, 34, .3); Blob(-78, 2, 32, .8); for (int i = -5; i < 6; i++) if (i != -3) for (int y = -20; y < 20; y++) for (int x = 0; x < 3; x++) d[(cy * n + n / 2 + y) * n * 4 + cx * n + n / 2 + i * 9 + x] = 0; });
        for (int k = 9; k < 11; k++) Cell(k, () => { for (int i = 0; i < 7; i++) { double y = -78 + i * 26 + h() * 10, l = 60 + h() * 150; for (double x = 0; x < l; x += 4) Blob(-114 + x, y, 6, .5); Blob(-116 + l, y, 9, .95); Blob(-112, y, 13, .8, 1.4); } });
        Cell(11, () => { for (int i = 0; i < 40; i++) { double y = (h() - .5) * 120, l = 70 + h() * 150, x0 = -118 + h() * 60, a = .1 + h() * .2; for (double x = 0; x < l; x += 5) Blob(x0 + x, y, 7, a); } }); foreach (int k in new[] { 12, 13, 14 }) Cell(k, () => { for (int i = 0; i < 9; i++) { double a = h() * 6.3, e = h() * 84; Blob(Math.Cos(a) * e, Math.Sin(a) * e, 7 + h() * h() * 22); } Blob(0, 0, 22); }); Cell(15, () => { for (int i = 0; i < 330; i++) { double a = h() * 6.3, u = h(), e = u * 114; Blob(Math.Cos(a) * e, Math.Sin(a) * e, (2.4 + h() * h() * h() * 8) * (1.2 - u * .5), .95); } });
        var b = new byte[d.Length]; for (int i = 0; i < b.Length; i++) b[i] = (byte)(Math.Min(1, d[i]) * 255); var im = Image.CreateFromData(n * 4, n * 4, false, Image.Format.L8, b); im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im);
    }

    /// on any face. n: which way it looks; along: which way the stain runs. to: what it spreads to, in so many seconds
    public void Put(int cell, double x, double h, double y, Vector3 n, Vector3 along, float size, float len = 1, float life = 260, float to = 0, float secs = 8, float cut = .16f, float str = .95f, bool big = false)
    {
        int k; if (big) k = nb = (nb + 1) % Big; else { if (++ns >= All) ns = Big; k = ns; } var s = st[k]; s.Cell = cell; s.X = x; s.H = h; s.Y = y; s.Size = size; s.To = to; s.Rate = to > 0 ? (to - size) / secs : 0; s.Cut = cut; s.Str = str; s.Len = len; s.Life = s.Full = life; s.Age = 0; s.N = n.Normalized(); along -= s.N * along.Dot(s.N); if (along.LengthSquared() < 1e-6f) along = Math.Abs(s.N.Y) < .9f ? s.N.Cross(Vector3.Up) : s.N.Cross(Vector3.Back); s.Dx = along.Normalized(); s.Dz = s.Dx.Cross(s.N); Lay(k);
    }
    void Lay(int k) { var s = st[k]; float w = s.Size * s.Len; land.Multimesh.SetInstanceTransform(k, new Transform3D(s.Dx * s.Size, s.N, s.Dz * w, new Vector3((float)s.X, (float)s.H, (float)s.Y) + s.N * (1.35f + k % 23 * .012f))); land.Multimesh.SetInstanceCustomData(k, new Color(s.Cell, s.Str * Math.Clamp(s.Life / Math.Min(40, s.Full * .3f), 0, 1), s.Cut, Math.Clamp((s.Age - 25) / 130, 0, .85f))); land.Multimesh.VisibleInstanceCount = All; }
    Vector3 Up(double x, double y) { const double e = 4; return new Vector3((float)(feel.Ground(x - e, y) - feel.Ground(x + e, y)), (float)(2 * e), (float)(feel.Ground(x, y - e) - feel.Ground(x, y + e))).Normalized(); }
    public void Ground(int cell, double x, double y, float size, double ang, float len = 1, float life = 260, float to = 0, float secs = 8, float cut = .16f, bool big = false) { if (!feel.Wet(x, y, -2)) Put(cell, x, feel.Ground(x, y), y, Up(x, y), new Vector3((float)Math.Cos(ang), 0, (float)Math.Sin(ang)), size, len, life, to, secs, cut, .95f, big); }
    public void Fling(double x, double h, double y, float vx, float vh, float vy, float size, float mark = 1) { var d = ds[nd = (nd + 1) % ND]; d.On = true; d.X = x; d.H = h; d.Y = y; d.Vx = vx; d.Vh = vh; d.Vy = vy; d.Size = size; d.Mark = mark; d.T = 0; }
    /// a burst of it from one spot, most of it going the way it was hit
    public void Burst(double x, double h, double y, Vector3 way, int n, float speed, float wide, float size = 1) { for (int i = 0; i < n; i++) { float v = speed * R(.25, 1); Fling(x, h, y, way.X * v + R(-wide, wide), way.Y * v + R(-wide * .4, wide), way.Z * v + R(-wide, wide), size * R(.4, 1.3), .8f); } }
    public void Meat(double x, double h, double y, float vx, float vh, float vy, float size) { var g = gs[ng = (ng + 1) % NG]; g.Life = 70; g.X = x; g.H = h; g.Y = y; g.Vx = vx; g.Vh = vh; g.Vy = vy; g.Size = size; g.W = R(6, 22); g.Axis = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1) + .01f).Normalized(); g.Q = Quaternion.Identity; g.Rest = false; g.Long = R(.8, 1.6); double of = rnd.NextDouble(); g.Of = of < .55 ? 0 : of < .74 ? 1 : of < .9 ? 2 : 3; if (g.Of == 2) { g.Long = R(1.1, 1.8); g.Size *= .7f; } }
    /// a lump has come down: where, and how hard
    public Action<double, double, float, bool> Landed;
    /// is there a wet pool under this spot?
    public bool Wet(double x, double y) { for (int k = 0; k < Big; k++) { var s = st[k]; if (s.Life > 0 && s.Cell is >= Pool and < Sole && s.Age < 60 && (s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y) < s.Size * s.Size * .5) return true; } return false; }
    public void Tick(float dt)
    {
        bool slow = (tick -= dt) <= 0; if (slow) tick = .5f; if (Live > 0 || slow) { Live = 0; for (int k = 0; k < All; k++) { var s = st[k]; if (s.Life <= 0) continue; Live++; s.Age += dt; s.Life -= dt; bool grows = s.Rate > 0 && s.Size < s.To; if (grows) s.Size = Math.Min(s.To, s.Size + s.Rate * dt * (1.5f - s.Size / s.To)); if (s.Life <= 0) land.Multimesh.SetInstanceTransform(k, new Transform3D(new Basis(Vector3.Zero, Vector3.Zero, Vector3.Zero), Vector3.Zero)); else if (grows || slow && (s.Age < 190 || s.Life < 45)) Lay(k); } }
        int n = 0; foreach (var d in ds)
        {
            if (!d.On) continue; d.T += dt; d.Vh -= 640 * dt; double ox = d.X, oy = d.Y; d.X += d.Vx * dt; d.Y += d.Vy * dt; d.H += d.Vh * dt; double g = feel.Ground(d.X, d.Y); if (d.H <= g || d.T > 3) { d.On = false; if (rnd.NextDouble() < d.Mark) { float v = (float)Math.Sqrt(d.Vx * d.Vx + d.Vy * d.Vy); Ground(v > 90 ? Splat + (nd & 3) : Dots, d.X, d.Y, d.Size * R(1.8, 4.2), Math.Atan2(d.Vy, d.Vx), Math.Clamp(1 - v / 700, .4f, 1), 150); } continue; }
            if (d.H < g + 60 && feel.Inside(d.X, d.Y, .3)) { d.On = false; foreach (var b in feel.BoxesBy(d.X, d.Y)) { if (b.Low && d.H > g + 11) continue; double wx = d.X, wy = d.Y; if (!Feel.PushOut(ref wx, ref wy, b.X, b.Y, b.W / 2, b.H / 2, b.A, .1)) continue; var nn = new Vector3((float)(wx - d.X), 0, (float)(wy - d.Y)); if (nn.LengthSquared() < 1e-8f) break; Put(rnd.NextDouble() < .3 ? Drip : Splat + (nd & 3), wx, d.H, wy, nn, Vector3.Down, d.Size * R(1.5, 3.4), 1, 200); break; } continue; }
            var u = new Vector3(d.Vx, d.Vh, d.Vy); float sp = Math.Max(1, u.Length()), l = Math.Clamp(sp / 62, 1, 5.5f), t = d.Size * (l > 2 ? .2f : .28f); u /= sp; var side = (Math.Abs(u.Y) < .9f ? u.Cross(Vector3.Up) : u.Cross(Vector3.Right)).Normalized(); drops.Multimesh.SetInstanceTransform(n++, new Transform3D(side * t, u * t * l, side.Cross(u) * t, new Vector3((float)d.X, (float)d.H, (float)d.Y)));
        }
        drops.Multimesh.VisibleInstanceCount = Flying = n; n = 0; foreach (var g in gs)
        {
            if (g.Life <= 0) continue; g.Life -= dt; if (!g.Rest) { g.Vh -= 640 * dt; g.X += g.Vx * dt; g.Y += g.Vy * dt; g.H += g.Vh * dt; g.Q = (new Quaternion(g.Axis, g.W * dt) * g.Q).Normalized(); double f = feel.Ground(g.X, g.Y) + g.Size * .55; if (g.H < f) { g.H = f; if (g.Vh < -90) { Landed?.Invoke(g.X, g.Y, -g.Vh, g.Of == 2); Ground(Splat + (ng & 3), g.X, g.Y, g.Size * 2.6f, R(0, 6)); g.Vh *= -.24f; g.Vx *= .45f; g.Vy *= .45f; g.W *= .4f; } else g.Rest = true; } if (feel.Inside(g.X, g.Y, 0)) { g.X -= g.Vx * dt; g.Y -= g.Vy * dt; g.Vx *= -.2f; g.Vy *= -.2f; } }
            float s = g.Size * Math.Min(1, g.Life / 4); lumps.Multimesh.SetInstanceCustomData(n, new Color(g.Of, g.Long, 0, 0)); lumps.Multimesh.SetInstanceTransform(n++, new Transform3D(new Basis(g.Q.Normalized()).Scaled(Vector3.One * s) * Basis.FromScale(g.Of == 2 ? new Vector3(g.Long, .34f, .42f) : new Vector3(g.Long, .8f, 1)), new Vector3((float)g.X, (float)g.H, (float)g.Y)));
        }
        lumps.Multimesh.VisibleInstanceCount = n;
    }
    public void Clear() { foreach (var s in st) s.Life = 0; land.Multimesh.VisibleInstanceCount = 0; foreach (var d in ds) d.On = false; foreach (var g in gs) g.Life = 0; }
}
