using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

/// Materials, shaders and shapes, out of data/mats.gz. All of it is in the browser game's units, under a node that's scaled to metres
public class World
{
    public const float U = 7.5f; public JsonElement Light; public ShaderMaterial Sky; readonly System.Collections.Concurrent.ConcurrentDictionary<string, Shader> shaders = new();
    public Shader Sh(string n) => shaders.TryGetValue(n, out var s) ? s : shaders[n] = GD.Load<Shader>("res://shaders/" + n + ".gdshader");
    // a layer of the ground: the top one is drawn first and marks where it went, and the ones under it leave those dots alone (as the browser game does)
    Shader Laid(string n) { string k = n + " laid"; return shaders.TryGetValue(k, out var s) ? s : shaders[k] = new Shader { Code = FileAccess.GetFileAsString("res://shaders/" + n + ".gdshader").Replace("shader_type spatial;", "shader_type spatial;\nstencil_mode read, write, compare_not_equal, 1;").Replace("\"light.gd", "\"res://shaders/light.gd").Replace("render_mode ", "render_mode depth_draw_always, ").Replace("void fragment() {", "void fragment() {\n\tALPHA = 1.0;") }; }
    public Shader Glass() => shaders.TryGetValue("car glass", out var s) ? s : shaders["car glass"] = new Shader { Code = FileAccess.GetFileAsString("res://shaders/car.gdshader").Replace("shader_type spatial;", "shader_type spatial;\n#define GLASS").Replace("\"light.gd", "\"res://shaders/light.gd").Replace("\"round.gd", "\"res://shaders/round.gd") };
    static Vector3 V3(JsonElement e) { var f = Pack.Fs(e); return new(f[0], f[1], f[2]); }

    /// Points and corners into a mesh. Colours go in CUSTOM0 (they're light, and eight bits isn't enough); the corners are turned round, as Godot's fronts go the other way
    public static ArrayMesh Lump(float[] p, float[] n, int ns, float[] uv, float[] c, int cs, int[] ix, float[] c1 = null, int c1s = 0)
    {
        int N = p.Length / 3; var P = new Vector3[N]; var Q = new Vector3[N]; for (int i = 0; i < N; i++) { P[i] = new(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]); Q[i] = new Vector3(n[i * ns], n[i * ns + 1], n[i * ns + 2]).Normalized(); }
        if (ix == null) { ix = new int[N]; for (int i = 0; i < N; i++) ix[i] = i; } var I = new int[ix.Length]; for (int i = 0; i + 2 < I.Length; i += 3) { I[i] = ix[i]; I[i + 1] = ix[i + 2]; I[i + 2] = ix[i + 1]; }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P; a[(int)Mesh.ArrayType.Normal] = Q; a[(int)Mesh.ArrayType.Index] = I; long f = 0;
        if (uv != null) { var T = new Vector2[N]; for (int i = 0; i < N; i++) T[i] = new(uv[i * 2], uv[i * 2 + 1]); a[(int)Mesh.ArrayType.TexUV] = T; }
        var b = new byte[N * 8]; for (int i = 0; i < N; i++) for (int k = 0; k < 4; k++) BitConverter.TryWriteBytes(b.AsSpan(i * 8 + k * 2), (Half)(c == null ? k < 3 ? 1f : 0f : k < cs ? c[i * cs + k] : 0f)); a[(int)Mesh.ArrayType.Custom0] = b; f |= (long)Mesh.ArrayCustomFormat.RgbaHalf << (int)Mesh.ArrayFormat.FormatCustom0Shift;
        if (c1 != null) { var d = new float[N * 4]; for (int i = 0; i < N; i++) for (int k = 0; k < c1s; k++) d[i * 4 + k] = c1[i * c1s + k]; a[(int)Mesh.ArrayType.Custom1] = d; f |= (long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift; }
        var m = new ArrayMesh(); m.Give(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)f); return m;
    }

    public ShaderMaterial Mat(JsonElement m, Func<string, bool, Texture> T)
    {
        string kind = Pack.S(m, "kind"); float see = Pack.F(m, "see", 1), ro = Pack.F(m, "ro"); if (kind == "far") kind = "treefar"; if (Pack.B(m, "once") && (Pack.F(m, "ro") == 24 || Pack.F(m, "ro") == 22.6f) && Pack.S(m, "map").Length < 2) kind = "water"; bool lone = Pack.S(m, "sort") == "Basic"; if (kind == "") kind = Pack.B(m, "blend") || see < 1 ? "see" : Pack.I(m, "side") == 0 ? "plain" : "plain2"; bool laid = Pack.B(m, "once") && kind != "fields"; var s = new ShaderMaterial { Shader = laid ? Laid(kind) : Sh(kind) }; if (laid) s.RenderPriority = order.IndexOf(ro) - 100; if (kind == "see") { s.RenderPriority = 1; s.SetShaderParameter("va", ro == -8); }
        var c = V3(m.GetProperty("col")); s.SetShaderParameter("col", new Vector4(c.X, c.Y, c.Z, see)); s.SetShaderParameter("vc", Pack.B(m, "vc")); s.SetShaderParameter("lone", lone);
        if (Pack.S(m, "map").Length > 1) { s.SetShaderParameter("map", T(Pack.S(m, "map"), true)); s.SetShaderParameter("has_map", true); } s.SetShaderParameter("clip", Pack.F(m, "clip")); if (kind.StartsWith("plain")) { if (Pack.Has(m, "glow")) s.SetShaderParameter("glow", V3(m.GetProperty("glow"))); }
        // what lies on what: each layer of the ground is a hair nearer the eye than the one under it
        float lift = laid ? 0.0006f : ro < 0 && ro > -40 ? 0.0022f : ro <= -49 ? -0.0006f : 0; s.SetShaderParameter("lift", lift);
        if (Pack.S(m, "noise").Length > 1) s.SetShaderParameter("dz", T(Pack.S(m, "noise"), true)); if (kind == "window") { s.SetShaderParameter("dz", T(noise, true)); s.SetShaderParameter("sky_day", skies[0]); s.SetShaderParameter("sky_night", skies[1]); }
        if (kind == "water") { if (ro < 24) s.SetShaderParameter("burn", 9f); s.SetShaderParameter("wave", Waves()); s.SetShaderParameter("sky_day", skies[0]); s.SetShaderParameter("sky_night", skies[1]); }
        if (kind == "ground") { s.SetShaderParameter("photo", T(Pack.S(m, "photo"), true)); s.SetShaderParameter("lo", T(Pack.S(m, "lo"), true)); s.SetShaderParameter("tint", V3(m.GetProperty("tint"))); s.SetShaderParameter("tile", Pack.F(m, "tile")); s.SetShaderParameter("vary", Pack.F(m, "vary")); }
        if (Pack.Has(m, "f")) foreach (var u in m.GetProperty("f").EnumerateObject()) { if (u.Value.ValueKind == JsonValueKind.String) s.SetShaderParameter(u.Name, T(u.Value.GetString(), u.Name is not ("uFLab" or "uFNear" or "uFBook" or "uMask"))); else { var f = Pack.Fs(u.Value); s.SetShaderParameter(u.Name, f.Length == 2 ? new Vector2(f[0], f[1]) : new Vector4(f[0], f[1], f[2], f[3])); } }
        return s;
    }
    readonly List<float> order = new(); readonly Cubemap[] skies = new Cubemap[2]; string noise = ""; public readonly List<ShaderMaterial> Mats = new(); public JsonElement MatJ; Pack mp; JsonElement texNo; public Pack Shared => mp;
    /// a texture that more than one square uses, by its name
    public Texture Tex(string h, bool mips) { if (h.Length < 2) return null; lock (texs) { if (texs.TryGetValue(h, out var t)) return t; return texs[h] = mp.Tex(texNo.GetProperty(h).GetInt32(), mips); } } readonly Dictionary<string, Texture> texs = new(); public byte[] TexBytes(string h) => mp.Bytes(mp.J.GetProperty("tex")[texNo.GetProperty(h).GetInt32()]);
    /// makes whatever pictures have not been needed yet, and lets the file go
    public void Done() { foreach (var h in texNo.EnumerateObject()) Tex(h.Name, true); mp.Drop(); }
    /// data/mats.gz, and the sky out of data/base.gz
    public void Load(Pack b)
    {
        mp = Pack.Open("mats.gz"); MatJ = mp.J.GetProperty("mats"); texNo = mp.J.GetProperty("texNo"); Light = b.J.GetProperty("light"); foreach (var m in MatJ.EnumerateArray()) { if (Pack.B(m, "once") && !order.Contains(Pack.F(m, "ro"))) order.Add(Pack.F(m, "ro")); if (noise == "" && Pack.S(m, "noise").Length > 1) noise = Pack.S(m, "noise"); } order.Sort();
        var sky = b.J.GetProperty("sky"); Sky = new ShaderMaterial { Shader = Sh("sky") }; int q = 0; foreach (var (k, n) in new[] { ("13", "day"), ("23", "night") }) { var s = sky.GetProperty(k); int N = s.GetProperty("N").GetInt32(); var d = b.Bytes(s, 2); var l = new Godot.Collections.Array<Image>(); int one = N * N * 8; for (int f = 0; f < 6; f++) l.Add(Image.CreateFromData(N, N, false, Image.Format.Rgbah, d.AsSpan(f * one, one).ToArray())); var c = new Cubemap(); c.CreateFromImages(l); GC.KeepAlive(l); Sky.SetShaderParameter(n, c); skies[q++] = c; }
        foreach (var m in MatJ.EnumerateArray()) Mats.Add(Mat(m, Tex));
    }
    // a tile of open water: slope x, slope z and height, a sum of waves that each fit the tile a whole number of times
    static ImageTexture waves; static ImageTexture Waves()
    {
        if (waves != null) return waves; const int N = 256; var r = new Random(5); var h = new float[N * N * 3]; for (int w = 0; w < 28; w++) { int kx = r.Next(-9, 10), kz = r.Next(1, 12); double l = Math.Sqrt(kx * kx + kz * kz), a = 1 / Math.Pow(l, 1.15), p = r.NextDouble() * 6.283; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { double t = (kx * i + kz * j) * 6.28318 / N + p, c = Math.Cos(t) * a * l * 0.25; int o = (j * N + i) * 3; h[o] += (float)(c * kx / l); h[o + 1] += (float)(c * kz / l); h[o + 2] += (float)(Math.Sin(t) * a); } }
        var most = new float[3]; for (int i = 0; i < h.Length; i++) most[i % 3] = Math.Max(most[i % 3], Math.Abs(h[i])); most[0] = most[1] = Math.Max(most[0], most[1]); var b = new byte[h.Length]; for (int i = 0; i < b.Length; i++) b[i] = (byte)(127.5f + 127 * h[i] / most[i % 3]); var im = Image.CreateFromData(N, N, false, Image.Format.Rgb8, b); im.GenerateMipmaps(); return waves = ImageTexture.CreateFromImage(im);
    }
}

/// Lists handed to the engine, held till it has read them. In a release build .NET may throw a list away once our own code has said its last word about it,
/// though the engine is still reading: the .exe fell over one start in six that way, and the game run from Godot never did
public static class Hold
{
    public static void Give(this ArrayMesh m, Mesh.PrimitiveType kind, Godot.Collections.Array a, Godot.Collections.Array<Godot.Collections.Array> none = null, Godot.Collections.Dictionary lods = null, Mesh.ArrayFormat f = 0)
    {
        none ??= new(); lods ??= new(); m.AddSurfaceFromArrays(kind, a, none, lods, f); GC.KeepAlive(a); GC.KeepAlive(none); GC.KeepAlive(lods); GC.KeepAlive(m);
    }
    public static Rid Texture(RenderingDevice rd, RDTextureFormat f, byte[] d) { var v = new RDTextureView(); var l = new Godot.Collections.Array<byte[]> { d }; var t = rd.TextureCreate(f, v, l); GC.KeepAlive(f); GC.KeepAlive(v); GC.KeepAlive(l); return t; }
    public static Rid Set(Rid shader, params RDUniform[] u) { var l = new Godot.Collections.Array<RDUniform>(u); var s = UniformSetCacheRD.GetCache(shader, 0, l); GC.KeepAlive(l); GC.KeepAlive(u); return s; }
}
