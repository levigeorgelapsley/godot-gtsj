using Godot;
using System;
using System.Collections.Generic;

/// A stream of something thick, thrown from one spot: ropes of it that thin as they stretch and then snap, or hang on by a string; lumps in it, bits of what he ate, drops off the edges and a mist about it. Boke.cs is what it's for.
/// Every strand is a run of points, each let go a moment after the last and falling by itself. What's drawn is a skin round the ones still joined, made again every frame while there's any of it in the air
public partial class Gush : MeshInstance3D
{
    class Bit { public Vector3 P, V; public float R, Rest, Snap, Age, Along; public bool Joined, String; public Color C; public float Chunk; public Color ChunkC; public Vector3 Off; public Bit Next; }
    class Strand { public Bit Last; public float R, Ang, Out, Phase, Along; public Vector3 LastV; }
    /* how big all of it is */ const float Big = .5f; const float Fall = 640, Rate = 150; const int Round = 7, Most = 900; readonly List<Bit> bits = new(); readonly List<Strand> strands = new(); readonly Blood mess; readonly Feel feel; readonly Random rnd = new(29); readonly ArrayMesh skin = new(); readonly GpuMist mist; double ox, oy, oh; float owed, clock; public int Flying => bits.Count; public int Snapped, Strings;
    static readonly Color[] Food = { new(.62f, .20f, .03f), new(.62f, .20f, .03f), new(.66f, .56f, .34f), new(.17f, .25f, .05f), new(.27f, .11f, .05f) };
    float R(double a, double b) => (float)(a + (b - a) * rnd.NextDouble()); Vector3 Any(float k) => new(R(-k, k), R(-k, k), R(-k, k));
    public Gush(World w, Feel f, Blood m) { feel = f; mess = m; Mesh = skin; MaterialOverride = new ShaderMaterial { Shader = w.Sh("gush") }; CastShadow = ShadowCastingSetting.On; CustomAabb = new Aabb(new Vector3(-90, -90, -90), new Vector3(180, 180, 180)); Visible = false; mist = new GpuMist(); AddChild(mist); }
    /// a fresh go of it: one thick rope and the thin ones round it
    public void Start() { strands.Clear(); owed = 0; for (int i = 0; i < 6; i++) strands.Add(new Strand { R = Big * (i == 0 ? .95f : i < 3 ? R(.42, .6) : R(.16, .3)), Ang = i * 1.9f + R(0, 1), Out = i == 0 ? 0 : Big * R(.35, .8), Phase = R(0, 9) }); }
    /// more of it, for that long, from there and that way
    public void Pour(double x, double h, double y, Vector3 way, float speed, float dt)
    {
        if (bits.Count == 0) { ox = x; oy = y; oh = h; } var at = new Vector3((float)(x - ox), (float)(h - oh), (float)(y - oy)); way = way.Normalized(); var side = way.Cross(Vector3.Up).Normalized(); var up = side.Cross(way); owed += dt * Rate; int n = (int)owed; owed -= n;
        for (int k = 0; k < n && bits.Count < Most; k++)
        {
            float ago = (n - 1 - k + owed) / Rate, q = clock - ago; float gulp = 1 + .16f * MathF.Sin(q * 31) + .1f * MathF.Sin(q * 53 + 1);
            foreach (var s in strands)
            {
                // (it comes in gulps, and no two bits at just the same speed: that's what pulls it apart further down)
                float lump = .72f + .5f * MathF.Abs(MathF.Sin(q * 23 + s.Phase) * MathF.Sin(q * 41 + s.Phase * 2)) + R(-.08, .08); s.LastV = s.LastV * .82f + Any((s.Out == 0 ? 3.2f : 5.5f) * .85f); float a = s.Ang + q * 5; var off = (side * MathF.Cos(a) + up * MathF.Sin(a)) * s.Out; var v = way * speed * gulp + s.LastV + off * 9;
                var b = new Bit { P = at + off + v * ago + Vector3.Down * (Fall * ago * ago / 2), V = v + Vector3.Down * Fall * ago, R = s.R * lump, Rest = Math.Max(.2f, speed / Rate), Snap = R(1.25, 2.9), Along = s.Along += speed / Rate, C = new Color(R(.40, .48), R(.255, .30), R(.045, .07), 1) }; if (rnd.NextDouble() < (s.Out == 0 ? .5 : .15)) { b.Chunk = Big * R(.35, .75) * Math.Min(1.1f, .6f + s.R / Big); b.ChunkC = Food[rnd.Next(Food.Length)]; b.Off = Any(1).Normalized() * b.R * .8f; }
                if (s.Last is { } l) { l.Next = b; l.Joined = true; } s.Last = b; bits.Add(b);
            }
            if (rnd.NextDouble() < .13) mess.Meat(x, h, y, way.X * speed * gulp + R(-9, 9), way.Y * speed + R(-9, 9), way.Z * speed * gulp + R(-9, 9), Big * R(.5, 1.05));
        }
        for (int i = 0; i < 3; i++) mess.Fling(x, h, y, way.X * speed * R(.7, 1.25) + R(-15, 15), way.Y * speed + R(-14, 16), way.Z * speed * R(.7, 1.25) + R(-15, 15), Big * R(.25, .6), .25f);
    }
    /// no more of it: what's out goes on falling, and nothing's joined to his mouth
    public void Stop() { foreach (var s in strands) s.Last = null; }
    public void Tick(float dt)
    {
        clock += dt; if (bits.Count == 0) { if (Visible) { Visible = false; mist.Clear(); } return; }
        foreach (var b in bits) { b.Age += dt; b.V.Y -= Fall * dt; b.V *= 1 - .35f * dt; b.P += b.V * dt; }
        foreach (var b in bits)
        {
            if (!b.Joined) continue; var o = b.Next; var d = o.P - b.P; float l = d.Length(), s = l / b.Rest; if (!b.String && s > b.Snap) { if (rnd.NextDouble() < .4) { b.String = true; Strings++; } else { b.Joined = false; Snapped++; } for (int i = 0; i < 2; i++) { var p = b.P.Lerp(o.P, R(.2, .8)); mess.Fling(ox + p.X, oh + p.Y, oy + p.Z, b.V.X + R(-14, 14), b.V.Y + R(-8, 16), b.V.Z + R(-14, 14), Big * R(.2, .5), .2f); } } else if (b.String && s > 11) { b.Joined = false; Snapped++; }
            // (it holds together a bit: what's stretched pulls both ends in)
            else if (l > b.Rest) { var pull = d / l * Math.Min(l - b.Rest, 2) * (b.String ? 14 : 48) * dt; b.V += pull; o.V -= pull; }
        }
        // landed: some of it marks the ground
        for (int i = bits.Count - 1; i >= 0; i--) { var b = bits[i]; if (b.Age < 3 && oh + b.P.Y > feel.Ground(ox + b.P.X, oy + b.P.Z)) continue; b.Joined = false; b.Age = 99; if (rnd.NextDouble() < .2) mess.Ground(b.R > .5f * Big ? Blood.Splat + rnd.Next(4) : Blood.Dots, ox + b.P.X, oy + b.P.Z, b.R * R(2.2, 4.4), R(0, 6.28), R(.7, 1), 200); bits[i] = bits[^1]; bits.RemoveAt(bits.Count - 1); }
        foreach (var b in bits) if (b.Joined && b.Next.Age >= 99) b.Joined = false; Position = new Vector3((float)ox, (float)oh, (float)oy); Visible = bits.Count > 0; if (Visible) { Skin(); mist.Show(bits); }
    }

    // ---- what it looks like
    readonly List<Vector3> P = new(), N = new(); readonly List<Color> C = new(); readonly List<Vector2> T = new(); readonly List<int> I = new(); readonly HashSet<Bit> led = new();
    void Skin()
    {
        P.Clear(); N.Clear(); C.Clear(); T.Clear(); I.Clear(); led.Clear(); foreach (var b in bits) if (b.Joined) led.Add(b.Next); foreach (var b in bits) { if (!led.Contains(b)) Rope(b); if (b.Chunk > 0) Lump(b.P + b.Off, b.Chunk, b.ChunkC, b.Along); }
        skin.ClearSurfaces(); if (P.Count == 0) return; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P.ToArray(); a[(int)Mesh.ArrayType.Normal] = N.ToArray(); a[(int)Mesh.ArrayType.Color] = C.ToArray(); a[(int)Mesh.ArrayType.TexUV] = T.ToArray(); a[(int)Mesh.ArrayType.Index] = I.ToArray(); skin.Give(Mesh.PrimitiveType.Triangles, a);
    }
    static readonly Color Slime = new(.50f, .44f, .22f, .15f);
    static float Thick(Bit b) { if (!b.Joined) return b.R; float s = Math.Max(1, b.P.DistanceTo(b.Next.P) / b.Rest); return b.R / MathF.Sqrt(s); }
    void Ring(Vector3 at, Vector3 u, Vector3 v, float r, Color c, float along) { for (int k = 0; k <= Round; k++) { float a = Mathf.Tau * k / Round; var n = u * MathF.Cos(a) + v * MathF.Sin(a); P.Add(at + n * r); N.Add(n); C.Add(c); T.Add(new Vector2(k * 16f / Round, along)); } int m = P.Count - 2 * (Round + 1); if (joinRing) for (int k = 0; k < Round; k++) { int i = m + k, j = i + Round + 1; I.Add(i); I.Add(j); I.Add(i + 1); I.Add(i + 1); I.Add(j); I.Add(j + 1); } joinRing = true; } bool joinRing;
    // round one run of it, from its lowest end up. A string has a thin middle, and the lumps at its ends keep their shape
    void Rope(Bit b)
    {
        if (!b.Joined) { Lump(b.P, b.R * .85f, b.C, b.Along); return; } joinRing = false; int all = 0, i = 0; for (var c = b; c != null; c = c.Joined ? c.Next : null) all++; float End(int k) => Math.Min(1, .3f + .7f * MathF.Sqrt(Math.Min(k, all - 1 - k) / 4f)); var dir = (b.Next.P - b.P).Normalized(); var u = dir.Cross(Math.Abs(dir.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized(); float r = Thick(b) * End(0); Ring(b.P - dir * r * .9f, u, dir.Cross(u), .02f, b.C, b.Along - r); Ring(b.P - dir * r * .45f, u, dir.Cross(u), r * .75f, b.C, b.Along - r * .5f);
        for (var c = b; c != null; c = c.Joined ? c.Next : null)
        {
            if (c.Joined) dir = (dir * .4f + (c.Next.P - c.P).Normalized()).Normalized(); u = (u - dir * u.Dot(dir)).Normalized(); var v = dir.Cross(u); r = (c.String ? c.R * .55f : Thick(c)) * End(i++); Ring(c.P, u, v, r, c.C, c.Along);
            if (c.String) { var d = c.Next.P - c.P; float s = Big * Math.Clamp(.2f / MathF.Sqrt(Math.Max(1, d.Length() / c.Rest / 4)), .08f, .2f); Ring(c.P + d * .22f, u, v, s * 1.5f, Slime, c.Along + .3f); Ring(c.P + d * .5f + Vector3.Down * .12f, u, v, s, Slime, c.Along + .5f); Ring(c.P + d * .78f, u, v, s * 1.5f, Slime, c.Along + .8f); }
            if (!c.Joined) { Ring(c.P + dir * r * .45f, u, v, r * .75f, c.C, c.Along + r * .5f); Ring(c.P + dir * r * .9f, u, v, .02f, c.C, c.Along + r); }
        }
    }
    // one lump, not very round
    void Lump(Vector3 at, float r, Color c, float seed)
    {
        const int A = 6, B = 4; int m = P.Count; for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++) { float a = Mathf.Tau * (i % A) / A, b = Mathf.Pi * j / B; var n = new Vector3(MathF.Sin(b) * MathF.Cos(a), MathF.Cos(b), MathF.Sin(b) * MathF.Sin(a)); float k = r * (.78f + .3f * MathF.Sin(n.X * 3 + seed * 7) * MathF.Cos(n.Z * 4 + n.Y * 2 + seed * 3)); P.Add(at + n * k * new Vector3(1.25f, .85f, 1)); N.Add(n); C.Add(new Color(c.R, c.G, c.B, .7f)); T.Add(new Vector2(i * 1.6f + seed, j * 1.3f + seed)); }
        for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int a = m + j * (A + 1) + i, b = a + A + 1; I.Add(a); I.Add(b); I.Add(a + 1); I.Add(a + 1); I.Add(b); I.Add(b + 1); }
    }

    /// the mist about it: soft specks that hang back behind the stream
    partial class GpuMist : MultiMeshInstance3D
    {
        const int Many = 160; readonly float[] buf = new float[Many * 16]; readonly Random rnd = new(31);
        public GpuMist() { var g = new Gradient { Offsets = new[] { 0f, .35f, 1f }, Colors = new[] { new Color(1, 1, 1, .8f), new Color(1, 1, 1, .28f), new Color(1, 1, 1, 0) } }; var tex = new GradientTexture2D { Gradient = g, Width = 32, Height = 32, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(.5f, .5f), FillTo = new(1, .5f) }; Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new QuadMesh { Size = Vector2.One * 2 }, InstanceCount = Many, VisibleInstanceCount = 0 }; MaterialOverride = new StandardMaterial3D { AlbedoTexture = tex, VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, Roughness = 1, CullMode = BaseMaterial3D.CullModeEnum.Disabled }; CastShadow = ShadowCastingSetting.Off; CustomAabb = new Aabb(new Vector3(-90, -90, -90), new Vector3(180, 180, 180)); }
        public void Clear() => Multimesh.VisibleInstanceCount = 0;
        public void Show(List<Bit> l)
        {
            int n = Math.Min(Many, l.Count / 2); for (int i = 0; i < n; i++) { var b = l[i * 2]; int h = b.GetHashCode(); float S(int k) => ((h * (k * 2 + 7919) >> 5) & 1023) / 511.5f - 1; float w = Big * (.5f + b.Age * 9); var p = b.P - b.V * .012f + new Vector3(S(1), S(2) + .3f, S(3)) * w; float s = Big * (i % 4 == 0 ? .5f + b.Age * 3 : .07f + .05f * (S(4) + 1)), a = i % 4 == 0 ? .10f : .75f; int o = i * 16; Array.Clear(buf, o, 16); buf[o] = buf[o + 5] = buf[o + 10] = s; buf[o + 3] = p.X; buf[o + 7] = p.Y; buf[o + 11] = p.Z; buf[o + 12] = .72f; buf[o + 13] = .60f; buf[o + 14] = .32f; buf[o + 15] = a * Math.Clamp(1 - b.Age * 1.5f, .1f, 1); }
            Multimesh.Buffer = buf; Multimesh.VisibleInstanceCount = n;
        }
    }
}
