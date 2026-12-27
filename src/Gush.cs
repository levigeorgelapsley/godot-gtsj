using Godot;
using System;
using System.Collections.Generic;

/// A stream of something thick, thrown from one spot. The liquid itself was run in Blender (tools/boke.py) and is played back here, a skin for every 60th of a second (data/boke.gz); Boke.cs is what it's for.
/// With it go bits thrown the same way, each falling by itself: what he ate, the drops, the mist, and what marks the ground where it lands
public partial class Gush : MeshInstance3D
{
    class Bit { public Vector3 P, V, Off; public float R, Age, Along, Chunk; public Color ChunkC; }
    /* how big the bits are */ const float Big = .5f; const float Fall = 640, Rate = 110, Fps = 60; const int Most = 400; readonly List<Bit> bits = new(); readonly Blood mess; readonly Feel feel; readonly Random rnd = new(29); readonly ArrayMesh skin = new(); readonly GpuMist mist; readonly MeshInstance3D stream; double ox, oy, oh; float owed, clock, along, playT = -1; int shown = -1, turn;
    public int Flying => bits.Count; /// how much of the liquid's to be seen this frame
    public int Corners => stream.Visible && stream.Mesh is ArrayMesh m && m.GetSurfaceCount() > 0 ? m.SurfaceGetArrayIndexLen(0) : 0;
    static readonly Color[] Food = { new(.62f, .20f, .03f), new(.62f, .20f, .03f), new(.66f, .56f, .34f), new(.17f, .25f, .05f), new(.27f, .11f, .05f) };
    float R(double a, double b) => (float)(a + (b - a) * rnd.NextDouble()); Vector3 Any(float k) => new(R(-k, k), R(-k, k), R(-k, k));
    public Gush(World w, Feel f, Blood m)
    {
        feel = f; mess = m; var stuff = new ShaderMaterial { Shader = w.Sh("gush") }; Mesh = skin; MaterialOverride = stuff; CastShadow = ShadowCastingSetting.On; var box = new Aabb(new Vector3(-90, -90, -90), new Vector3(180, 180, 180)); CustomAabb = box; Visible = false; mist = new GpuMist(); AddChild(mist);
        stream = new MeshInstance3D { MaterialOverride = stuff, CustomAabb = box, Visible = false }; AddChild(stream);
    }

    // ---- the liquid. Two of it, the second the other way round, so he's not sick the same way twice running
    static System.Threading.Tasks.Task<Skins[]> read; class Skins { public Vector3[] P, N; public Vector2[] T; public Color[] C; public int[] I; } readonly ArrayMesh[] made = new ArrayMesh[64];
    /// read it off the disk, on another thread: asked for once he's had a few, so it's there by the time it's wanted
    public static void Ready() { if (read != null) return; var raw = Godot.FileAccess.GetFileAsBytes("res://data/boke.gz"); read = System.Threading.Tasks.Task.Run(() => Unpack(raw)); }
    static Skins[] Unpack(byte[] raw)
    {
        using var r = new System.IO.BinaryReader(new System.IO.BufferedStream(new System.IO.Compression.GZipStream(new System.IO.MemoryStream(raw), System.IO.Compression.CompressionMode.Decompress), 1 << 16)); var all = new Skins[r.ReadInt32()];
        for (int k = 0; k < all.Length; k++)
        {
            var p = new Vector3[r.ReadInt32()]; var n = new Vector3[p.Length]; var f = new int[r.ReadInt32()]; for (int i = 0; i < p.Length; i++) { p[i] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 500f; n[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) / 127f; }
            for (int i = 0; i < f.Length; i++) f[i] = r.ReadUInt16(); for (int i = 0; i < f.Length; i += 3) (f[i + 1], f[i + 2]) = (f[i + 2], f[i + 1]);   // (Blender goes round a face the other way from Godot)
            // where on it each point is: how long ago that bit left his mouth, so that what's on it goes down along with it
            const float Vx = 71.3f, Vy = -20; var t = new Vector2[p.Length]; var c = new Color[p.Length]; for (int i = 0; i < p.Length; i++) { float ago = Math.Max(0, p[i].X / Vx), up = p[i].Y - Vy * ago + Fall * ago * ago / 2; t[i] = new Vector2((p[i].Z + up * .8f) * 2.2f / (1 + ago * 5), (k / Fps - ago) * 74); c[i] = new Color(.33f, .225f, .055f, 1); }
            all[k] = new Skins { P = p, N = n, T = t, C = c, I = f };
        }
        return all;
    }
    ArrayMesh Frame(int k)
    {
        if (made[k] is { } had) return had; var s = read.Result[k]; var m = made[k] = new ArrayMesh(); if (s.I.Length == 0) return m;
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = s.P; a[(int)Mesh.ArrayType.Normal] = s.N; a[(int)Mesh.ArrayType.Color] = s.C; a[(int)Mesh.ArrayType.TexUV] = s.T; a[(int)Mesh.ArrayType.Index] = s.I; m.Give(Mesh.PrimitiveType.Triangles, a); return m;
    }

    /// a fresh go of it
    public void Start() { Ready(); owed = 0; playT = 0; shown = -1; turn ^= 1; }
    /// more of it, for that long, from there and that way
    public void Pour(double x, double h, double y, Vector3 way, float speed, float dt)
    {
        if (bits.Count == 0) { ox = x; oy = y; oh = h; } var at = new Vector3((float)(x - ox), (float)(h - oh), (float)(y - oy)); way = way.Normalized(); stream.Position = at; stream.Rotation = new Vector3(0, -MathF.Atan2(way.Z, way.X), 0); stream.Scale = new Vector3(1, 1, turn == 1 ? -1 : 1); owed += dt * Rate; int n = (int)owed; owed -= n;
        for (int k = 0; k < n && bits.Count < Most; k++)
        {
            float ago = (n - 1 - k + owed) / Rate, q = clock - ago; float gulp = 1 + .16f * MathF.Sin(q * 31) + .1f * MathF.Sin(q * 53 + 1); var v = way * speed * gulp + Any(3.5f); var b = new Bit { P = at + way + Any(.25f) + v * ago + Vector3.Down * (Fall * ago * ago / 2), V = v + Vector3.Down * Fall * ago, R = Big * R(.3, .95), Along = along += speed / Rate };
            if (rnd.NextDouble() < .3) { b.Chunk = Big * R(.35, .8); b.ChunkC = Food[rnd.Next(Food.Length)]; b.Off = Any(1).Normalized() * .4f; } bits.Add(b); if (rnd.NextDouble() < .16) mess.Meat(x, h, y, way.X * speed * gulp + R(-9, 9), way.Y * speed + R(-9, 9), way.Z * speed * gulp + R(-9, 9), Big * R(.5, 1.05));
        }
        for (int i = 0; i < 3; i++) mess.Fling(x, h, y, way.X * speed * R(.7, 1.25) + R(-15, 15), way.Y * speed + R(-14, 16), way.Z * speed * R(.7, 1.25) + R(-15, 15), Big * R(.25, .6), .25f);
    }
    /// knocked off it: no more comes, and what's out goes with it. (Left to itself it runs dry in its own time)
    public void Cut() { playT = -1; stream.Visible = false; }
    public void Tick(float dt)
    {
        clock += dt; if (playT >= 0) { int k = (int)(playT * Fps + .01f); playT += dt; if (k >= read.Result.Length) Cut(); else if (k != shown) { shown = k; stream.Mesh = Frame(k); stream.Visible = true; } }
        if (bits.Count == 0 && playT < 0) { if (Visible) { Visible = false; mist.Clear(); } return; }
        foreach (var b in bits) { b.Age += dt; b.V.Y -= Fall * dt; b.P += b.V * dt; }
        // landed: some of it marks the ground, and some jumps up again
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i]; double x = ox + b.P.X, y = oy + b.P.Z, g = feel.Ground(x, y); if (b.Age < 3 && oh + b.P.Y > g) continue; if (rnd.NextDouble() < .6) mess.Ground(b.R > .5f * Big ? Blood.Splat + rnd.Next(4) : Blood.Dots, x, y, b.R * R(2.2, 4.4), R(0, 6.28), R(.7, 1), 200);
            for (int j = 0; j < 2; j++) mess.Fling(x, g + .3, y, b.V.X * R(-.1, .45) + R(-22, 22), R(18, 62), b.V.Z * R(-.1, .45) + R(-22, 22), Big * R(.2, .5), .15f); bits[i] = bits[^1]; bits.RemoveAt(bits.Count - 1);
        }
        Position = new Vector3((float)ox, (float)oh, (float)oy); Visible = true; Skin(); mist.Show(bits);
    }

    // ---- what he ate
    readonly List<Vector3> P = new(), N = new(); readonly List<Color> C = new(); readonly List<Vector2> T = new(); readonly List<int> I = new();
    void Skin()
    {
        P.Clear(); N.Clear(); C.Clear(); T.Clear(); I.Clear(); foreach (var b in bits) if (b.Chunk > 0) Lump(b.P + b.Off, b.Chunk, b.ChunkC, b.Along);
        skin.ClearSurfaces(); if (P.Count == 0) return; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P.ToArray(); a[(int)Mesh.ArrayType.Normal] = N.ToArray(); a[(int)Mesh.ArrayType.Color] = C.ToArray(); a[(int)Mesh.ArrayType.TexUV] = T.ToArray(); a[(int)Mesh.ArrayType.Index] = I.ToArray(); skin.Give(Mesh.PrimitiveType.Triangles, a);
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
