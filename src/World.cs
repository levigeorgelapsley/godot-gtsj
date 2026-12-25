using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

/// The street, out of data/scene.gz and data/grass.gz. All of it is in the browser game's units, under a node that's scaled to metres
public class World
{
    public const float U = 7.5f; public int Tris, Draws; public readonly List<Vector3> Lamps = new(); public readonly List<Node3D> Shut = new(); public JsonElement Light; public ShaderMaterial Sky; readonly Dictionary<string, Shader> shaders = new();
    public Shader Sh(string n) => shaders.TryGetValue(n, out var s) ? s : shaders[n] = GD.Load<Shader>("res://shaders/" + n + ".gdshader");
    // a layer of the ground: the top one is drawn first and marks where it went, and the ones under it leave those dots alone (as the browser game does)
    Shader Laid(string n) { string k = n + " laid"; return shaders.TryGetValue(k, out var s) ? s : shaders[k] = new Shader { Code = FileAccess.GetFileAsString("res://shaders/" + n + ".gdshader").Replace("shader_type spatial;", "shader_type spatial;\nstencil_mode read, write, compare_not_equal, 1;").Replace("\"light.gd", "\"res://shaders/light.gd").Replace("render_mode ", "render_mode depth_draw_always, ").Replace("void fragment() {", "void fragment() {\n\tALPHA = 1.0;") }; }
    public Shader Glass() => shaders.TryGetValue("car glass", out var s) ? s : shaders["car glass"] = new Shader { Code = FileAccess.GetFileAsString("res://shaders/car.gdshader").Replace("shader_type spatial;", "shader_type spatial;\n#define GLASS").Replace("\"light.gd", "\"res://shaders/light.gd") };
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
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)f); return m;
    }
    static ArrayMesh Lump(Pack p, JsonElement g) => Lump(p.Floats(g.GetProperty("p")), p.Floats(g.GetProperty("n")), 4, Pack.Has(g, "uv") ? p.Floats(g.GetProperty("uv")) : null, Pack.Has(g, "c") ? p.Floats(g.GetProperty("c")) : null, 4, p.Ints(g.GetProperty("i")));

    ShaderMaterial Mat(Pack p, JsonElement m, List<float> order)
    {
        string kind = Pack.S(m, "kind"); float see = Pack.F(m, "see", 1), ro = Pack.F(m, "ro"); if (kind == "far") kind = "treefar"; if (Pack.S(m, "name") == "real-open") kind = "window"; bool lone = Pack.S(m, "sort") == "Basic"; if (kind == "") kind = Pack.B(m, "blend") || see < 1 ? "see" : Pack.I(m, "side") == 0 ? "plain" : "plain2"; bool laid = Pack.B(m, "once") && kind != "fields"; var s = new ShaderMaterial { Shader = laid ? Laid(kind) : Sh(kind) }; if (laid) s.RenderPriority = order.IndexOf(ro) - 100; if (kind == "see") { s.RenderPriority = 1; s.SetShaderParameter("va", ro == -8); }
        var c = V3(m.GetProperty("col")); s.SetShaderParameter("col", new Vector4(c.X, c.Y, c.Z, see)); s.SetShaderParameter("vc", Pack.B(m, "vc")); s.SetShaderParameter("lone", lone);
        if (m.TryGetProperty("map", out var t) && t.GetInt32() >= 0) { s.SetShaderParameter("map", p.Tex(t.GetInt32())); s.SetShaderParameter("has_map", true); } s.SetShaderParameter("clip", Pack.F(m, "clip")); if (kind.StartsWith("plain")) { if (Pack.Has(m, "glow")) s.SetShaderParameter("glow", V3(m.GetProperty("glow"))); }
        // what lies on what: each layer of the ground is a hair nearer the eye than the one under it
        float lift = laid ? 0.0006f : ro < 0 && ro > -40 ? 0.0022f : ro <= -49 ? -0.0006f : 0; s.SetShaderParameter("lift", lift);
        if (m.TryGetProperty("noise", out t)) s.SetShaderParameter("dz", p.Tex(t.GetInt32()));
        if (kind == "ground") { s.SetShaderParameter("photo", p.Tex(m.GetProperty("photo").GetInt32())); s.SetShaderParameter("lo", p.Tex(m.GetProperty("lo").GetInt32())); s.SetShaderParameter("tint", V3(m.GetProperty("tint"))); s.SetShaderParameter("tile", Pack.F(m, "tile")); s.SetShaderParameter("vary", Pack.F(m, "vary")); }
        if (Pack.Has(m, "f")) foreach (var u in m.GetProperty("f").EnumerateObject()) { if (u.Value.ValueKind == JsonValueKind.Number) s.SetShaderParameter(u.Name, p.Tex(u.Value.GetInt32(), u.Name is not ("uFLab" or "uFNear" or "uFBook" or "uMask"))); else { var f = Pack.Fs(u.Value); s.SetShaderParameter(u.Name, f.Length == 2 ? new Vector2(f[0], f[1]) : new Vector4(f[0], f[1], f[2], f[3])); } }
        return s;
    }
    void Add(Node3D to, Mesh m, Material mat, bool cast, int tris, Action<GeometryInstance3D> more = null) { var i = new MeshInstance3D { Mesh = m, MaterialOverride = mat, CastShadow = cast ? GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off }; more?.Invoke(i); to.AddChild(i); Tris += tris; Draws++; }
    static Transform3D X(float[] m, int o) => new(new Vector3(m[o], m[o + 1], m[o + 2]), new Vector3(m[o + 4], m[o + 5], m[o + 6]), new Vector3(m[o + 8], m[o + 9], m[o + 10]), new Vector3(m[o + 12], m[o + 13], m[o + 14]));
    MultiMeshInstance3D Many(Mesh m, int n, bool custom) { var q = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = custom, Mesh = m, InstanceCount = n }; return new MultiMeshInstance3D { Multimesh = q }; }

    public void Build(Node3D to)
    {
        var p = Pack.Open("scene.gz"); var J = p.J; Light = J.GetProperty("light"); var order = new List<float>(); foreach (var m in J.GetProperty("mats").EnumerateArray()) if (Pack.B(m, "once") && !order.Contains(Pack.F(m, "ro"))) order.Add(Pack.F(m, "ro")); order.Sort();
        var jm = J.GetProperty("mats"); var mats = new List<ShaderMaterial>(); foreach (var m in jm.EnumerateArray()) mats.Add(Mat(p, m, order)); bool Cast(int i) => Pack.B(jm[i], "cast");
        bool Fuss(int i, string of) => of.StartsWith("door-") && (Pack.F(jm[i], "see", 1) < 1 || Pack.F(jm[i], "ro") >= 2 || Pack.S(jm[i], "sort") == "Basic" && Pack.I(jm[i], "map", -1) < 0) || Pack.F(jm[i], "ro") == 3;   // (the marks that say "in here", which the game puts up itself)
        int doorMat = -1; foreach (var g in J.GetProperty("meshes").EnumerateArray()) if (doorMat < 0 && Pack.S(g, "of").StartsWith("door-") && Pack.I(jm[Pack.I(g, "mat")], "map", -1) >= 0) doorMat = Pack.I(g, "mat");
        foreach (var g in J.GetProperty("meshes").EnumerateArray()) { int mi = g.GetProperty("mat").GetInt32(); if (Fuss(mi, Pack.S(g, "of"))) continue; string kind = Pack.S(jm[mi], "kind"); Add(to, Lump(p, g), mats[mi], Cast(mi), g.GetProperty("i").GetProperty("n").GetInt32() / 3, i => { if (kind == "detail") i.VisibilityRangeEnd = (760 + 1200) / U; if (Pack.S(g, "of").StartsWith("door-") && Pack.I(jm[mi], "map", -1) >= 0 && Pack.S(jm[mi], "sort") == "Lambert" && mi != doorMat) Shut.Add(i); }); }
        foreach (var q in J.GetProperty("many").EnumerateArray())
        {
            if (Pack.S(q, "kind") == "farhouse") { FarHouses(to, p, q, J); continue; } int mi = q.GetProperty("mat").GetInt32(), n = q.GetProperty("n").GetInt32(); var g = q.GetProperty("g"); var x = p.Floats(q.GetProperty("m"));
            if (Pack.Has(q, "col")) { var c = p.Floats(q.GetProperty("col")); for (int i = 0; i < n; i++) { var mm = (ShaderMaterial)mats[mi].Duplicate(); var c0 = (Vector4)mm.GetShaderParameter("col"); mm.SetShaderParameter("col", new Vector4(c0.X * c[i * 3], c0.Y * c[i * 3 + 1], c0.Z * c[i * 3 + 2], c0.W)); var one = new MeshInstance3D { Mesh = Lump(p, g), MaterialOverride = mm, Transform = X(x, i * 16) }; to.AddChild(one); Draws++; } continue; }
            var o = Many(Lump(p, g), n, false); for (int i = 0; i < n; i++) o.Multimesh.SetInstanceTransform(i, X(x, i * 16));
            o.MaterialOverride = mats[mi]; o.CastShadow = Cast(mi) ? GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off; to.AddChild(o); Tris += n * g.GetProperty("i").GetProperty("n").GetInt32() / 3; Draws++;
        }
        Trees(to, p, J.GetProperty("trees"), mats); Grass(to);
        foreach (var l in J.GetProperty("lamps").EnumerateArray()) Lamps.Add(new Vector3(Pack.F(l, "x"), Pack.F(l, "y") - 3, Pack.F(l, "z")));
        var halo = Many(new QuadMesh { Size = Vector2.One * 2 }, Lamps.Count, false); for (int i = 0; i < Lamps.Count; i++) halo.Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, Lamps[i])); halo.MaterialOverride = new ShaderMaterial { Shader = Sh("halo") }; halo.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; to.AddChild(halo); Draws++;
        foreach (var m in jm.EnumerateArray()) if (Pack.Has(m, "noise")) { foreach (var q in mats) if (q.Shader == Sh("window")) q.SetShaderParameter("dz", p.Tex(Pack.I(m, "noise"))); break; }
        var sky = J.GetProperty("sky"); Sky = new ShaderMaterial { Shader = Sh("sky") }; foreach (var (k, n) in new[] { ("13", "day"), ("23", "night") }) { var s = sky.GetProperty(k); int N = s.GetProperty("N").GetInt32(); var b = p.Bytes(s, 2); var l = new Godot.Collections.Array<Image>(); int one = N * N * 8; for (int f = 0; f < 6; f++) l.Add(Image.CreateFromData(N, N, false, Image.Format.Rgbah, b.AsSpan(f * one, one).ToArray())); var c = new Cubemap(); c.CreateFromImages(l); Sky.SetShaderParameter(n, c); foreach (var m in mats) if (m.Shader == Sh("window")) m.SetShaderParameter("sky_" + n, c); }
    }
    void Trees(Node3D to, Pack p, JsonElement t, List<ShaderMaterial> mats)
    {
        int n = t.GetProperty("n").GetInt32(); var d = p.Floats(t.GetProperty("t")); var box = t.GetProperty("box"); var by = new List<int>[6]; for (int k = 0; k < 6; k++) by[k] = new(); for (int i = 0; i < n; i++) by[(int)d[i * 10 + 5]].Add(i); int s = 0;
        foreach (var q in t.GetProperty("sorts").EnumerateArray()) { var l = by[s++]; if (l.Count == 0) continue; var o = Many(Lump(p, q.GetProperty("g")), l.Count, true); for (int j = 0; j < l.Count; j++) { int i = l[j] * 10; o.Multimesh.SetInstanceTransform(j, new Transform3D(new Basis(Vector3.Up, d[i + 6]) * Basis.FromScale(new Vector3(d[i + 3], d[i + 3] * d[i + 4], d[i + 3])), new Vector3(d[i], d[i + 1], d[i + 2]))); o.Multimesh.SetInstanceCustomData(j, new Color(d[i + 7], d[i + 8], d[i + 9], 0)); } o.MaterialOverride = mats[q.GetProperty("mat").GetInt32()]; to.AddChild(o); Draws++; Tris += l.Count * q.GetProperty("g").GetProperty("i").GetProperty("n").GetInt32() / 3; }
        var fr = t.GetProperty("far"); var f = Many(Lump(p, fr.GetProperty("g")), n, true); for (int j = 0; j < n; j++) { int i = j * 10; var b = box[(int)d[i + 5]]; float w = b[0].GetSingle() * d[i + 3]; f.Multimesh.SetInstanceTransform(j, new Transform3D(Basis.FromScale(new Vector3(w, b[1].GetSingle() * d[i + 3] * d[i + 4], w)), new Vector3(d[i], d[i + 1], d[i + 2]))); f.Multimesh.SetInstanceCustomData(j, new Color(d[i + 7], d[i + 8], d[i + 9], d[i + 5])); }
        var m = mats[fr.GetProperty("mat").GetInt32()]; m.SetShaderParameter("cell", 0.125f); f.MaterialOverride = m; f.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; to.AddChild(f); Draws++;
    }
    void Grass(Node3D to)
    {
        var p = Pack.Open("grass.gz"); var P = new List<float>(); var N = new List<float>(); var T = new List<float>(); var I = new List<int>(); foreach (int z in new[] { 0, 1 }) { int b = P.Count / 3; foreach (var (x, y) in new[] { (-0.5f, 0f), (0.5f, 0f), (0.5f, 1f), (-0.5f, 1f) }) { P.AddRange(new[] { x, y, z }); N.AddRange(new[] { 0f, 1, 0 }); T.AddRange(new[] { x + 0.5f, y }); } I.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
        var m = Lump(P.ToArray(), N.ToArray(), 3, T.ToArray(), null, 0, I.ToArray()); var mat = new ShaderMaterial { Shader = Sh("grass") }; mat.SetShaderParameter("map", p.Tex(p.J.GetProperty("map").GetInt32())); mat.SetShaderParameter("reach", Pack.F(p.J, "reach"));
        foreach (var t in p.J.GetProperty("tiles").EnumerateArray()) { int n = t.GetProperty("n").GetInt32(); var d = p.Floats(t.GetProperty("d")); var b = new float[n * 16]; for (int i = 0; i < n; i++) { int o = i * 8, q = i * 16; b[q] = b[q + 5] = b[q + 10] = d[o + 3]; b[q + 3] = d[o]; b[q + 7] = d[o + 1]; b[q + 11] = d[o + 2]; for (int k = 0; k < 4; k++) b[q + 12 + k] = d[o + 4 + k]; } var g = Many(m, n, true); g.Multimesh.Buffer = b; g.MaterialOverride = mat; g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; g.VisibilityRangeEnd = (Pack.F(p.J, "reach") + 640) / U; to.AddChild(g); Draws++; }
    }
    // the houses far off (game/farhouses.js), each worked out here once into one lump. Ones that are built properly near by are left out
    void FarHouses(Node3D to, Pack p, JsonElement q, JsonElement J)
    {
        float[] pos = p.Floats(q.GetProperty("pos")), part = p.Floats(q.GetProperty("part")), nor = p.Floats(q.GetProperty("nor")), M = p.Floats(q.GetProperty("m")), W = p.Floats(q.GetProperty("aWall")), R = p.Floats(q.GetProperty("aRoof")), A = p.Floats(q.GetProperty("aMore")); int n = q.GetProperty("n").GetInt32(), vs = part.Length; Image mask = null; float[] box = null, at0 = Pack.Fs(J.GetProperty("at"));
        foreach (var m in J.GetProperty("mats").EnumerateArray()) if (Pack.S(m, "kind") == "fieldsFar") { var f = m.GetProperty("f"); mask = ((ImageTexture)p.Tex(f.GetProperty("uMask").GetInt32(), false)).GetImage(); box = Pack.Fs(f.GetProperty("uBox")); }
        var P = new List<float>(); var N = new List<float>(); var C = new List<float>(); var F = new List<float>();
        for (int i = 0; i < n; i++)
        {
            int w = i * 4; float bx = A[w + 1], by = A[w + 3]; int u = Math.Clamp((int)((bx - box[0]) * box[2] * mask.GetWidth()), 0, mask.GetWidth() - 1), v = Math.Clamp((int)((by - box[1]) * box[3] * mask.GetHeight()), 0, mask.GetHeight() - 1); if (mask.GetPixel(u, v).R > 0.02f && new Vector2(bx - at0[0], by - at0[1]).Length() < 4540) continue; var X = World.X(M, i * 16); var sz = new Vector3(X.Basis.X.Length(), X.Basis.Y.Length(), X.Basis.Z.Length()); float ri = W[w + 3], hip = R[w + 3];
            for (int k = 0; k + 2 < vs; k += 3)
            {
                var t = new Vector3[3]; var c = new float[12]; var fx = new float[12]; for (int j = 0; j < 3; j++)
                {
                    int o = (k + j) * 3; var a = new Vector3(pos[o], pos[o + 1], pos[o + 2]); float pt = part[k + j]; var col = new Vector3(W[w], W[w + 1], W[w + 2]); var r = a;
                    if (pt > 1.7f) { col *= 0.85f; float hc = sz.Y + ri; r = A[w] > 9e4f ? Vector3.Zero : new Vector3((A[w] + a.X * 6) / sz.X, (hc - 14 + a.Y * 31) / sz.Y, a.Z * 5 / sz.Z); }
                    else { r.Y = Math.Min(a.Y, 1) + Math.Max(a.Y - 1, 0) * ri / sz.Y; if (a.Y > 1.5f) r.X *= 1 - 2 * hip / sz.X; if (pt > 0.7f) { if (pt < 1.2f || hip > 0) col = new Vector3(R[w], R[w + 1], R[w + 2]); if (pt < 1.2f && a.Y < 1.5f) { r.X *= 1 + 4 / sz.X; r.Z *= 1 + 6.4f / sz.Z; } } else { fx[j * 4] = (a.X + 0.5f) * sz.X; fx[j * 4 + 1] = a.Y * sz.Y - 8; fx[j * 4 + 2] = sz.X; fx[j * 4 + 3] = Math.Abs(nor[o]) > 0.5f ? 0 : A[w + 2]; } }
                    t[j] = X * r; c[j * 4] = col.X; c[j * 4 + 1] = col.Y; c[j * 4 + 2] = col.Z;
                }
                var nn = (t[1] - t[0]).Cross(t[2] - t[0]); if (nn.LengthSquared() < 1e-6f) continue; nn = nn.Normalized(); foreach (var a in t) { P.AddRange(new[] { a.X, a.Y, a.Z }); N.AddRange(new[] { nn.X, nn.Y, nn.Z }); } C.AddRange(c); F.AddRange(fx);
            }
        }
        if (P.Count > 0) Add(to, Lump(P.ToArray(), N.ToArray(), 3, null, C.ToArray(), 4, null, F.ToArray(), 4), new ShaderMaterial { Shader = Sh("farhouse") }, false, P.Count / 9);
    }
}
