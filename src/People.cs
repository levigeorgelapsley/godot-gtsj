using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

/// The people, out of data/people.gz. The bones of every step are in one picture, so a person is three shapes (near, middling, far) and a couple of numbers
public class People
{
    internal record struct Clip(int Row, int N, float Secs, float V); internal class Kind { public string Name; public Mesh[] Lod = new Mesh[3]; public Clip Stand, Walk, Run; } readonly List<Kind> kinds = new(); ShaderMaterial mat; public int Kinds => kinds.Count;
    static Mesh Shape(Pack p, JsonElement g)
    {
        float[] P = p.Floats(g.GetProperty("p")), Q = p.Floats(g.GetProperty("nor")), T = p.Floats(g.GetProperty("uv")), W = p.Floats(g.GetProperty("bw")); int n = P.Length / 3; var V = new Vector3[n]; var N = new Vector3[n]; var U = new Vector2[n]; var C = new Color[n]; for (int i = 0; i < n; i++) { V[i] = new(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); N[i] = new Vector3(Q[i * 4], Q[i * 4 + 1], Q[i * 4 + 2]).Normalized(); U[i] = new(T[i * 2], T[i * 2 + 1]); C[i] = new(W[i * 4] / 255, W[i * 4 + 1] / 255, W[i * 4 + 2] / 255, W[i * 4 + 3] / 255); }
        var I = p.Ints(g.GetProperty("i")); for (int i = 0; i + 2 < I.Length; i += 3) (I[i + 1], I[i + 2]) = (I[i + 2], I[i + 1]); var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = V; a[(int)Mesh.ArrayType.Normal] = N; a[(int)Mesh.ArrayType.TexUV] = U; a[(int)Mesh.ArrayType.Color] = C; a[(int)Mesh.ArrayType.Index] = I;
        a[(int)Mesh.ArrayType.Custom0] = p.Bytes(g.GetProperty("col")); a[(int)Mesh.ArrayType.Custom1] = p.Floats(g.GetProperty("det")); a[(int)Mesh.ArrayType.Custom2] = p.Bytes(g.GetProperty("mt")); a[(int)Mesh.ArrayType.Custom3] = p.Bytes(g.GetProperty("bi"));
        long f = (long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom0Shift | (long)Mesh.ArrayCustomFormat.RgFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift | (long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom2Shift | (long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom3Shift;
        var m = new ArrayMesh { CustomAabb = new Aabb(new Vector3(-22, -2, -22), new Vector3(44, 48, 44)) }; m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)f); return m;
    }
    public People(World w)
    {
        var p = Pack.Open("people.gz"); int tw = Pack.I(p.J, "TW"), row = 0; var all = new List<byte>();
        foreach (var o in p.J.GetProperty("who").EnumerateArray())
        {
            var k = new Kind { Name = Pack.S(o, "kind") }; int l = 0; foreach (var g in o.GetProperty("lod").EnumerateArray()) k.Lod[l++] = Shape(p, g); var cl = o.GetProperty("clips");
            Clip One(string s) { var c = cl.GetProperty(s); int n = Pack.I(c, "n"); all.AddRange(p.Bytes(c.GetProperty("d"), 2)); var q = new Clip(row, n, Pack.F(c, "secs"), Pack.F(c, "v")); row += n; return q; } k.Stand = One("stand"); k.Walk = One("walk"); k.Run = One("run"); kinds.Add(k);
        }
        mat = new ShaderMaterial { Shader = w.Sh("person") }; mat.SetShaderParameter("bones", ImageTexture.CreateFromImage(Image.CreateFromData(tw, row, false, Image.Format.Rgbah, all.ToArray()))); mat.SetShaderParameter("map", p.Tex(Pack.I(p.J, "map"))); mat.SetShaderParameter("cloth", p.Tex(Pack.I(p.J, "cloth"))); mat.SetShaderParameter("face", p.Tex(Pack.I(p.J, "face")));
    }
    public class Body
    {
        static readonly StringName clipA = "clip_a", clipB = "clip_b";   // (made once: a new one each time is something to tidy up, thousands a second)
        public Node3D Root = new(); internal Kind K; internal MeshInstance3D[] M = new MeshInstance3D[3]; double stand, step;
        /// how fast he's going says what his legs do
        public void Show(double x, double y, double z, double face, double speed, double dt, bool back = false)
        {
            Root.Transform = new Transform3D(new Basis(Vector3.Up, (float)-face), new Vector3((float)x, (float)z, (float)y)); stand = (stand + dt / K.Stand.Secs) % 1; double lw = K.Walk.V * K.Walk.Secs, lr = K.Run.V * K.Run.Secs, t = Math.Clamp((speed - K.Walk.V) / (K.Run.V - K.Walk.V), 0, 1); step = (step + (back ? -1 : 1) * dt * speed / (lw + (lr - lw) * t)) % 1; if (step < 0) step++; bool slow = speed < K.Walk.V;
            var A = slow ? K.Stand : K.Walk; var B = slow ? K.Walk : K.Run; var a = new Vector4(A.Row, A.N, (float)(slow ? stand : step), 0); var b = new Vector4(B.Row, B.N, (float)step, (float)(slow ? Math.Clamp(speed / 24, 0, 1) : t)); foreach (var m in M) if (m != null) { m.SetInstanceShaderParameter(clipA, a); m.SetInstanceShaderParameter(clipB, b); }
        }
        /// how far through a step he is, how high his eyes are, and the head off him so he can see past it (his shadow keeps it)
        public double Step => step; public double Eye = 24.2; public void Cut(bool on) { foreach (var m in M) m?.SetInstanceShaderParameter("headless", on ? 1f : 0f); }
        internal void Start(double q) { stand = q; step = q * 7 % 1; }
    }
    public Body Make(Node3D to, int kind, double start)
    {
        var b = new Body { K = kinds[kind] }; b.Start(start); to.AddChild(b.Root); float[] at = { 0, 26, 80, 0 }; bool one = kind == 0;
        for (int i = 0; i < (one ? 1 : 3); i++) { var m = new MeshInstance3D { Mesh = b.K.Lod[i], MaterialOverride = mat }; if (!one) { m.VisibilityRangeBegin = at[i]; m.VisibilityRangeEnd = at[i + 1]; } b.M[i] = m; b.Root.AddChild(m); } return b;
    }
}
