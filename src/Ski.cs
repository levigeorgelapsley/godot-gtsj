using Godot;
using System;
using System.Collections.Generic;

/// The jet ski itself, built in Blender by tools/ski-parts.py and read out of data/ski.gz: 0 the hull and all that's fixed to it, 1 the pole, 2 the handlebars
public static class Ski
{
    static ArrayMesh[] ski, boat, shell; static ShaderMaterial shine; static ShaderMaterial coat; static readonly Dictionary<string, ShaderMaterial> coats = new();
    public static ArrayMesh Part(int i) => (ski ??= Parts("ski", 3))[i];
    /// and the boat, by tools/boat-parts.py: 0 all of it but 1, the wheel
    public static ArrayMesh Boat(int i) => (boat ??= Parts("boat", 2))[i];
    /// and the racing single, by tools/shell-parts.py: 0 the hull and rigger, 1 the seat, 2 a gate, 3 and 4 the sculls, left and right
    public static ArrayMesh Shell(int i) => (shell ??= Parts("shell", 5))[i];
    public static ShaderMaterial Shine(World w) { if (shine != null) return shine; shine = Made(w, "boat"); shine.SetShaderParameter("words", GD.Load<Texture2D>("res://textures/shell_words.png")); shine.SetShaderParameter("racing", true); var c = new Color("#f6c60a").SrgbToLinear(); shine.SetShaderParameter("paint", new Vector3(c.R, c.G, c.B)); return shine; }
    static ArrayMesh[] Parts(string file, int many)
    {
        var parts = new ArrayMesh[many];
        {
            using var z = new System.IO.BinaryReader(new System.IO.Compression.GZipStream(new System.IO.MemoryStream(FileAccess.GetFileAsBytes($"res://data/{file}.gz")), System.IO.Compression.CompressionMode.Decompress)); for (int k = 0; k < many; k++)
            {
                int n = z.ReadInt32(), c = z.ReadInt32(); float[] p = new float[n * 3], d = new float[n * 3], q = new float[n * 3], m = new float[n * 3]; for (int j = 0; j < n * 3; j += 3) { for (int a = 0; a < 3; a++) p[j + a] = z.ReadSingle(); for (int a = 0; a < 3; a++) d[j + a] = z.ReadInt16() / 32767f; for (int a = 0; a < 3; a++) { float v = z.ReadByte() / 255f; q[j + a] = v * v; } m[j] = z.ReadByte() / 102f; m[j + 1] = z.ReadByte() / 255f; m[j + 2] = z.ReadByte() / 63.75f; }
                var t = new int[c]; for (int j = 0; j < c; j++) t[j] = z.ReadInt32(); parts[k] = World.Lump(p, d, 3, null, q, 3, t, m, 3);
            }
        }
        return parts;
    }
    /// white, with the stripes
    public static ShaderMaterial Coat(World w) => coat ??= Made(w, "ski");
    /// a boat's, in whatever colour it is
    public static ShaderMaterial Coat(World w, string colour) { if (coats.TryGetValue(colour, out var m)) return m; m = Made(w, "boat"); var c = new Color(colour).SrgbToLinear(); m.SetShaderParameter("paint", new Vector3(c.R, c.G, c.B)); return coats[colour] = m; }
    static ShaderMaterial Made(World w, string what)
    {
        var m = new ShaderMaterial { Shader = w.Sh(what) }; m.SetShaderParameter("words", GD.Load<Texture2D>($"res://textures/{what}_words.png"));
        m.SetShaderParameter("round_", GD.Load<Texture2D>("res://textures/car_round.png")); m.SetShaderParameter("day", w.Sky.GetShaderParameter("day")); m.SetShaderParameter("night", w.Sky.GetShaderParameter("night")); return m;
    }
}

/// What one of them does to the water: froth round the hull, a trail that spreads and goes out behind it, and what's thrown up. Made the first time it moves
public partial class Wake : Node3D
{
    const int NP = 760, Wide = 20, Across = 7; const float Old = 4.4f, Step = 13;
    struct Bit { public float T, Life, S0, S1, A, Seed; public Vector3 X, V; }
    readonly Bit[] bs = new Bit[NP]; readonly float[] buf = new float[NP * Wide]; readonly MultiMesh drops; readonly MeshInstance3D trail, skirt; readonly ArrayMesh sheet = new(); readonly ShaderMaterial round; readonly bool big, thin; readonly MeshInstance3D pools; readonly ArrayMesh poolSheet = new(); readonly List<(Vector3 at, float t, float seed)> dips = new(); readonly Random rnd = new(29); int nb; float owed;
    readonly List<(Vector3 at, Vector3 side, float t, float k, float along)> path = new(); float now, along;
    float R(float a, float b) => a + (b - a) * rnd.NextSingle();
    /// kind: 0 the jet ski, 1 the boat, 2 the racing single, which leaves next to nothing but where the blades were
    public Wake(World w, int kind)
    {
        big = kind == 1; thin = kind == 2; var all = new Aabb(new Vector3(-1e6f, -1e4f, -1e6f), new Vector3(2e6f, 2e4f, 2e6f)); drops = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = NP, VisibleInstanceCount = 0 };
        MeshInstance3D Flat(Mesh m, bool sk, out ShaderMaterial s) { s = new ShaderMaterial { Shader = w.Sh("wake"), RenderPriority = 1 }; s.SetShaderParameter("skirt", sk); s.SetShaderParameter("lift", .006f); if (big) { s.SetShaderParameter("hull", new Vector4(12.2f, 0, 34, -39)); s.SetShaderParameter("big", 2.3f); s.SetShaderParameter("open", true); } if (thin) { s.SetShaderParameter("hull", new Vector4(2.0f, 12, 62, -62)); s.SetShaderParameter("big", .35f); s.SetShaderParameter("open", true); s.SetShaderParameter("brim", .3f); } var i = new MeshInstance3D { Mesh = m, MaterialOverride = s, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(i); return i; }
        trail = Flat(sheet, false, out _); trail.CustomAabb = all; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); float x0 = thin ? -68 : big ? -52 : -28, x1 = thin ? 66 : big ? 46 : 24, wd = thin ? 8 : big ? 26 : 17; var p = new[] { new Vector3(x0, 0, -wd), new Vector3(x1, 0, -wd), new Vector3(x1, 0, wd), new Vector3(x0, 0, wd) }; a[(int)Mesh.ArrayType.Vertex] = p; a[(int)Mesh.ArrayType.TexUV] = Array.ConvertAll(p, q => new Vector2(q.X, q.Z)); a[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2, 0, 2, 3 }; var f = new ArrayMesh(); f.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); skirt = Flat(f, true, out round); if (thin) AddChild(pools = new MeshInstance3D { Mesh = poolSheet, MaterialOverride = new ShaderMaterial { Shader = w.Sh("puddle"), RenderPriority = 1 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = all });
        AddChild(new MultiMeshInstance3D { Multimesh = drops, MaterialOverride = new ShaderMaterial { Shader = w.Sh("spray"), RenderPriority = 4 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = all });
    }
    void Throw(Vector3 at, Vector3 v, float s0, float s1, float life, float a) => bs[nb = (nb + 1) % NP] = new Bit { X = at, V = v, S0 = s0, S1 = s1, Life = life, A = a, Seed = rnd.NextSingle() };
    /// a blade going in or coming out there. off: the way it was pushing
    public void Dip(Vector3 at, Vector3 off, bool leaves) { if (leaves) dips.Add((at, now, rnd.NextSingle())); for (int i = leaves ? 9 : 14; i > 0; i--) Throw(at + new Vector3(R(-2.5f, 2.5f), .4f, R(-2.5f, 2.5f)), off * R(0, 22) + new Vector3(R(-14, 14), R(14, leaves ? 30 : 38), R(-14, 14)), R(.5f, 1.1f), R(1.2f, 2.8f), R(.25f, .5f), R(.35f, .8f)); }
    const float Lasts = 5; void Pools(float y)
    {
        while (dips.Count > 0 && now - dips[0].t > Lasts) dips.RemoveAt(0); poolSheet.ClearSurfaces(); int n = dips.Count; if (n == 0) return; var P = new Vector3[n * 4]; var A = new Vector2[n * 4]; var B = new Vector2[n * 4]; var I = new int[n * 6]; for (int i = 0; i < n; i++) { float q = (now - dips[i].t) / Lasts, s = 3.6f + 4.6f * MathF.Sqrt(q); for (int j = 0; j < 4; j++) { var u = new Vector2(j is 1 or 2 ? 1 : -1, j > 1 ? 1 : -1); P[i * 4 + j] = new(dips[i].at.X + u.X * s, y + .25f, dips[i].at.Z + u.Y * s); A[i * 4 + j] = u; B[i * 4 + j] = new(q, dips[i].seed); } int o = i * 6, e = i * 4; I[o] = e; I[o + 1] = e + 1; I[o + 2] = e + 2; I[o + 3] = e; I[o + 4] = e + 2; I[o + 5] = e + 3; }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P; a[(int)Mesh.ArrayType.TexUV] = A; a[(int)Mesh.ArrayType.TexUV2] = B; a[(int)Mesh.ArrayType.Index] = I; poolSheet.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
    }
    /// at: the middle of it, where the water is. k: how hard it's going, 0 to 1. eye: where it's looked at from
    public void Tick(float dt, Vector3 at, float face, Vector3 v, float k, float steer, Vector3 eye)
    {
        now += dt; if (thin) Pools(at.Y); var f = new Vector3(MathF.Cos(face), 0, MathF.Sin(face)); var r = new Vector3(-f.Z, 0, f.X); skirt.Transform = new Transform3D(new Basis(f * (big || thin ? 1 : .84f), Vector3.Up, r * (big || thin ? 1 : .84f)), at + Vector3.Up * .22f); round.SetShaderParameter("going", k);
        // the trail
        var stern = at - f * (thin ? 61 : big ? 41 : 14.5f) + Vector3.Up * .3f; if (k > .06f && (path.Count == 0 || path[^1].at.DistanceTo(stern) > Step)) { if (path.Count > 0) along += path[^1].at.DistanceTo(stern); path.Add((stern, r, now, Math.Min(1, k * 1.5f), along)); } int gone = 0; while (gone < path.Count && now - path[gone].t > Old) gone++; if (gone > 0) path.RemoveRange(0, gone); sheet.ClearSurfaces(); int n = path.Count; if (n > 1 && path[^1].at.DistanceTo(stern) < Step * 3)
        { n++; }
        if (n > 1)
        {
            var P = new Vector3[n * Across]; var A = new Vector2[n * Across]; var B = new Vector2[n * Across]; var I = new int[(n - 1) * (Across - 1) * 6]; int o = 0; for (int i = 0; i < n; i++) { var q = i < path.Count ? path[i] : (at: stern, side: r, t: now, k: Math.Min(1, k * 1.5f), along: along + path[^1].at.DistanceTo(stern)); float age = now - q.t, w = (big ? 18.4f : 8) + 33 * age; for (int j = 0; j < Across; j++) { float d = (j / (Across - 1f) * 2 - 1) * w; P[i * Across + j] = q.at + q.side * d; A[i * Across + j] = new(d, q.along); B[i * Across + j] = new(age, i == 0 ? 0 : q.k); if (i > 0 && j > 0) { int e = i * Across + j; I[o++] = e; I[o++] = e - 1; I[o++] = e - Across; I[o++] = e - 1; I[o++] = e - Across - 1; I[o++] = e - Across; } } }
            var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P; a[(int)Mesh.ArrayType.TexUV] = A; a[(int)Mesh.ArrayType.TexUV2] = B; a[(int)Mesh.ArrayType.Index] = I; sheet.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        }
        // off each side where the hull meets the water, more to the outside of a turn; and up behind, off the jet
        if (k > .1f && !thin) { owed += dt * 860 * k; while (owed >= 1) { owed--; float back = rnd.NextSingle() * dt; if (rnd.NextSingle() < .72f) { float s = rnd.NextSingle() < .5f + steer * .3f * k ? -1 : 1, x = big ? R(-14, 20) - 12 * k : R(-7, 6) - 5 * k; Throw(at + f * x + r * s * (big ? 11.6f * MathF.Sqrt(1 - MathF.Pow(Math.Max(x, 0) / 34, 2)) : 4.95f) + Vector3.Up * .4f - v * back, v * R(.35f, .7f) + r * s * R(35, 95) * (.4f + .7f * k) + Vector3.Up * R(14, 52) * (.3f + .8f * k), R(1.6f, 3.4f), R(4.5f, 10), R(.3f, .7f), R(.45f, .95f)); } else Throw(at - f * (big ? 45 : 17) + r * R(-1.4f, 1.4f) + Vector3.Up * .6f - v * back, v * R(.1f, .4f) + r * R(-14, 14) + Vector3.Up * R(28, 82) * (big ? .6f : 1) * (.35f + .75f * k), R(2, 3.6f), R(7, 13), R(.4f, .9f), R(.55f, .95f)); } } else owed = 0;
        n = 0; for (int i = 0; i < NP; i++)
        {
            ref var b = ref bs[i]; if (b.Life <= 0) continue; b.T += dt; float q = b.T / b.Life; if (q >= 1 || b.X.Y < at.Y - 1.5f) { b.Life = 0; continue; } b.V *= Math.Max(0, 1 - 1.5f * dt); b.V.Y -= 150 * dt; b.X += b.V * dt; float s = b.S0 + (b.S1 - b.S0) * MathF.Sqrt(q), sp = b.V.Length(); var l = sp < 1 ? Vector3.Up : b.V / sp; var c = l.Cross(eye - b.X); c = c.LengthSquared() < 1e-3f ? r : c.Normalized(); float lon = 1 + Math.Min(1.1f, sp * .006f); var x = l * s * lon; var y = c * s; var z = l.Cross(c); int j = n++ * Wide;
            buf[j] = x.X; buf[j + 1] = y.X; buf[j + 2] = z.X; buf[j + 3] = b.X.X; buf[j + 4] = x.Y; buf[j + 5] = y.Y; buf[j + 6] = z.Y; buf[j + 7] = b.X.Y; buf[j + 8] = x.Z; buf[j + 9] = y.Z; buf[j + 10] = z.Z; buf[j + 11] = b.X.Z; buf[j + 12] = buf[j + 13] = buf[j + 14] = 1; buf[j + 15] = b.A * Math.Min(1, q * 9) * (1 - q * q); buf[j + 16] = b.Seed; buf[j + 17] = q; buf[j + 18] = lon; buf[j + 19] = 0;
        }
        if (n > 0) drops.Buffer = buf; drops.VisibleInstanceCount = n;
    }
}
