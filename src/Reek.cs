using Godot;
using System;

/// What hangs in the air and what's left behind after a gun, a petrol bomb or a car going up: smoke and dust, sparks and streaks, flames, bullet holes and scorching, bits that fly. All of it made once, as five heaps, the oldest making way. Nothing in a heap costs anything until there's some of it
public partial class Reek : Node3D
{
    const int NP = 230, NG = 260, NF = 190, NM = 300, NC = 110, Wide = 20;
    struct Puff { public float T, Life, S0, S1, Drag, Grav, Rot, Spin, Long; public Vector3 X, V; public Color C; public int Kind; }
    struct Mark { public float T, Life; public Transform3D At; public Car On; public int Kind; public float Seed; }
    struct Bit { public float T, Life; public Vector3 X, V, Size, Axis; public Quaternion Q; public float W; public Color C; public bool Rest; }
    readonly Puff[] ps = new Puff[NP], gs = new Puff[NG]; readonly Mark[] ms = new Mark[NM]; readonly Bit[] bs = new Bit[NC]; int np, ng, nm, nb, nf, flames; bool laid; readonly MultiMesh smoke, glow, flame, marks, bits; readonly float[] bp = new float[NP * Wide], bg = new float[(NG + 16) * Wide], bf = new float[NF * Wide], bm = new float[NM * Wide], bb = new float[NC * Wide];
    readonly Feel feel; readonly Random rnd = new(17); public Action<double, double, float> Clink; Vector3 eye, side, up; float R(float a, float b) => a + (b - a) * rnd.NextSingle();

    public Reek(World w, Feel f)
    {
        feel = f; MultiMesh Many(Mesh m, string sh, int n, int order, bool shade = false) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = m, InstanceCount = n, VisibleInstanceCount = 0 }; AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = new ShaderMaterial { Shader = w.Sh(sh), RenderPriority = order }, CastShadow = shade ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-1e5f, -1e4f, -1e5f), new Vector3(2e5f, 2e4f, 2e5f)) }); return mm; }
        var q = new QuadMesh { Size = Vector2.One }; marks = Many(q, "mark", NM, 2); smoke = Many(q, "smoke", NP, 4); AddChild(new MultiMeshInstance3D { Multimesh = smoke, MaterialOverride = new ShaderMaterial { Shader = w.Sh("smokehaze"), RenderPriority = 4 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-1e5f, -1e4f, -1e5f), new Vector3(2e5f, 2e4f, 2e5f)) }); flame = Many(q, "flame", NF, 5); glow = Many(q, "spark", NG + 16, 6); bits = Many(new BoxMesh { Size = Vector3.One }, "chunk", NC, 0);
    }

    // ---- put there. Everything's in the map's own units, up being the middle one
    public void Smoke(Vector3 at, Vector3 v, float s0, float s1, float life, Color c, float grav = -14, float drag = 2.2f) => ps[np = (np + 1) % NP] = new Puff { X = at, V = v, S0 = s0, S1 = s1, Life = life, C = c, Grav = grav, Drag = drag, Rot = R(0, 6.28f), Spin = R(-.7f, .7f), Kind = 0 };
    /// a glow. (long: a spark, that is drawn out behind itself by so many seconds)
    public void Glow(Vector3 at, Vector3 v, float size, float life, Color c, float lon = 0, float grav = 0, float drag = 0, float grow = 1) => gs[ng = (ng + 1) % NG] = new Puff { X = at, V = v, S0 = size, S1 = size * grow, Life = life, C = c, Grav = grav, Drag = drag, Long = lon, Kind = lon > 0 ? 1 : 0, Rot = R(0, 6.28f) };
    /// a star of flame, across the end of a barrel
    public void Star(Vector3 at, float size, Color c) => gs[ng = (ng + 1) % NG] = new Puff { X = at, S0 = size, S1 = size * .7f, Life = .045f, C = c, Kind = 2, Rot = R(0, 6.28f) };
    /// the streak a round leaves, there and gone
    public void Streak(Vector3 a, Vector3 b, float wide, Color c, float life = .07f) => gs[ng = (ng + 1) % NG] = new Puff { X = (a + b) / 2, V = b - a, S0 = wide, S1 = wide * .5f, Life = life, C = c, Kind = 3 };
    public void Chunk(Vector3 at, Vector3 v, Vector3 size, Color c, float life) => bs[nb = (nb + 1) % NC] = new Bit { X = at, V = v, Size = size, C = c, Life = life, Axis = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1) + .01f).Normalized(), W = R(6, 26), Q = Quaternion.Identity };
    /// sparks off whatever was hit, flying back the way it faces
    public void Sparks(Vector3 at, Vector3 n, int many, float v, Color c, float life = .3f) { for (int i = 0; i < many; i++) Glow(at, n * R(.15f, 1) * v + new Vector3(R(-.5f, .5f), R(-.2f, .7f), R(-.5f, .5f)) * v, R(.35f, .8f), R(.4f, 1) * life, c, .035f, 420); }
    public const int Hole = 0, Dirt = 1, Tin = 2, Scorch = 3;
    /// a hole in a wall or in the ground, a scorched patch; or a hole in a car, that goes where the car goes
    public void Dent(int kind, Vector3 at, Vector3 n, float size, float life, Car on = null)
    {
        n = n.Normalized(); var u = (Math.Abs(n.Y) < .9f ? n.Cross(Vector3.Up) : n.Cross(Vector3.Right)).Normalized(); float a = R(0, 6.28f); var x = u * MathF.Cos(a) + n.Cross(u) * MathF.Sin(a); var T = new Transform3D(new Basis(x * size, n.Cross(x) * size, n), at + n * (kind == Scorch ? 1.5f : kind == Tin ? .12f : .5f) * R(.9f, 1.1f)); if (on != null) T = (on.Root.Transform * on.Body.Transform).AffineInverse() * T; ms[nm = (nm + 1) % NM] = new Mark { At = T, Life = life, On = on, Kind = kind, Seed = R(0, 1) }; laid = false;
    }
    /// a car made good as new
    public void Clean(Car c) { for (int i = 0; i < NM; i++) if (ms[i].On == c) ms[i].Life = 0; laid = false; }
    /// a tongue of flame there for this one frame: how wide, how high, how strong, and which one it is
    public void Flame(Vector3 at, float wide, float high, float k, float which)
    {
        if (nf >= NF || k <= .02f) return; var s = (at - eye).Cross(Vector3.Up); s = s.LengthSquared() < 1e-3f ? side : s.Normalized(); Put(bf, nf++, s * wide, Vector3.Up * high, s.Cross(Vector3.Up), at + Vector3.Up * high * .44f, new Color(1, 1, 1, k), which % 1, k, wide / high, 0);
    }

    /// a soft glow, there for this one frame
    public void Shine(Vector3 at, float size, Color c) { if (ns < steady.Length) steady[ns++] = (at, size, c); } readonly (Vector3 x, float s, Color c)[] steady = new (Vector3, float, Color)[16]; int ns;
    static void Put(float[] b, int i, Vector3 x, Vector3 y, Vector3 z, Vector3 o, Color c, float c0, float c1, float c2, float c3)
    {
        i *= Wide; b[i] = x.X; b[i + 1] = y.X; b[i + 2] = z.X; b[i + 3] = o.X; b[i + 4] = x.Y; b[i + 5] = y.Y; b[i + 6] = z.Y; b[i + 7] = o.Y; b[i + 8] = x.Z; b[i + 9] = y.Z; b[i + 10] = z.Z; b[i + 11] = o.Z; b[i + 12] = c.R; b[i + 13] = c.G; b[i + 14] = c.B; b[i + 15] = c.A; b[i + 16] = c0; b[i + 17] = c1; b[i + 18] = c2; b[i + 19] = c3;
    }
    static void Send(MultiMesh m, float[] b, int n) { if (n == 0 && m.VisibleInstanceCount == 0) return; if (n > 0) m.Buffer = b; m.VisibleInstanceCount = n; }
    /// is there anything of it at all?
    public int Live { get; private set; }

    /// once a frame: where it's all looked at from
    public void From(Transform3D cam, float u) { eye = cam.Origin * u; side = cam.Basis.X.Normalized(); up = cam.Basis.Y.Normalized(); }
    public void Tick(float dt)
    {
        int n = 0; var back = side.Cross(up); for (int i = 0; i < NP; i++)
        {
            ref var p = ref ps[i]; if (p.Life <= 0) continue; p.T += dt; float k = p.T / p.Life; if (k >= 1) { p.Life = 0; continue; } p.V *= Math.Max(0, 1 - p.Drag * dt); p.V.Y -= p.Grav * dt; p.X += p.V * dt; p.Rot += p.Spin * dt; float s = p.S0 + (p.S1 - p.S0) * (1 - (1 - k) * (1 - k)), c = MathF.Cos(p.Rot) * s, d = MathF.Sin(p.Rot) * s; var o = p.C; o.A *= Math.Min(1, k * 12) * (1 - k * k) * (1 - k * .35f); Put(bp, n++, side * c + up * d, up * c - side * d, back, p.X, o, (i * .618f) % 1, k, 0, 0);
        }
        Send(smoke, bp, n); Live = n; n = 0; for (int i = 0; i < NG; i++)
        {
            ref var p = ref gs[i]; if (p.Life <= 0) continue; float k = p.T / p.Life; p.T += dt; if (k >= 1) { p.Life = 0; continue; } float s = p.S0 + (p.S1 - p.S0) * k; var o = p.C; o.A *= 1 - k * k;
            if (p.Kind == 3) { var l = p.V; float len = Math.Max(1, l.Length()); var w = l.Cross(eye - p.X); w = w.LengthSquared() < 1e-3f ? side : w.Normalized(); Put(bg, n++, l, w * s, l.Cross(w) / len, p.X, o, 3, len, 0, 0); continue; }
            p.V *= Math.Max(0, 1 - p.Drag * dt); p.V.Y -= p.Grav * dt; p.X += p.V * dt; if (p.Kind == 1) { float v = p.V.Length(); var l = v < 1 ? up : p.V / v; var w = l.Cross(eye - p.X); w = w.LengthSquared() < 1e-3f ? side : w.Normalized(); Put(bg, n++, l * Math.Max(s * 1.5f, v * p.Long), w * s, l.Cross(w), p.X, o, 1, 0, 0, 0); if ((i & 3) == 0 && p.V.Y < 0 && p.X.Y < feel.Ground(p.X.X, p.X.Z)) p.V = new Vector3(p.V.X * .5f, p.V.Y * -.4f, p.V.Z * .5f); continue; }
            float cs = MathF.Cos(p.Rot) * s, sn = MathF.Sin(p.Rot) * s; Put(bg, n++, side * cs + up * sn, up * cs - side * sn, back, p.X, o, p.Kind, 0, 0, 0);
        }
        for (int i = 0; i < ns; i++) Put(bg, n++, side * steady[i].s, up * steady[i].s, back, steady[i].x, steady[i].c, 0, 0, 0, 0); ns = 0; Send(glow, bg, n); Live += n; Send(flame, bf, nf); Live += flames = nf; nf = 0; n = 0;
        bool moves = false; for (int i = 0; i < NM; i++) { ref var m = ref ms[i]; if (m.Life <= 0) continue; m.T += dt; if (m.T > m.Life) { m.Life = 0; laid = false; } else if (m.On != null) moves = true; }
        if (!laid || moves) { laid = true; for (int i = 0; i < NM; i++) { ref var m = ref ms[i]; if (m.Life <= 0) continue; var t = m.On != null ? m.On.Root.Transform * m.On.Body.Transform * m.At : m.At; if (m.On != null && !m.On.Root.Visible) continue; Put(bm, n++, t.Basis.Column0, t.Basis.Column1, t.Basis.Column2, t.Origin, Colors.White, m.Kind, m.Seed, m.Life - m.T < 15 ? 0 : 1, 0); } Send(marks, bm, n); }
        n = 0; for (int i = 0; i < NC; i++)
        {
            ref var b = ref bs[i]; if (b.Life <= 0) continue; b.T += dt; if (b.T > b.Life) { b.Life = 0; continue; } if (!b.Rest)
            {
                b.V.Y -= 520 * dt; var was = b.X; b.X += b.V * dt; b.Q = (new Quaternion(b.Axis, b.W * dt) * b.Q).Normalized(); float g = (float)feel.Ground(b.X.X, b.X.Z) + Math.Min(b.Size.Y, b.Size.Z) * .5f + .15f; if (b.X.Y < g) { b.X.Y = g; float v = -b.V.Y; if (v > 60) { Clink?.Invoke(b.X.X, b.X.Z, b.Size.X); b.V = new Vector3(b.V.X * .55f, v * .32f, b.V.Z * .55f); b.W *= .5f; } else { b.Rest = true; var f = b.Q * Vector3.Right; b.Q = new Quaternion(Vector3.Up, MathF.Atan2(-f.Z, f.X)); } } else if (b.X.Y < g + 50 && feel.Inside(b.X.X, b.X.Z, 0)) { b.X = was; b.V = new Vector3(b.V.X * -.35f, b.V.Y, b.V.Z * -.35f); }
            }
            float e = Math.Min(1, (b.Life - b.T) / 2); var B = new Basis(b.Q); Put(bb, n++, B.Column0 * b.Size.X * e, B.Column1 * b.Size.Y * e, B.Column2 * b.Size.Z * e, b.X, b.C, 0, 0, 0, 0);
        }
        Send(bits, bb, n);
    }
}
