using Godot;
using System;

/// The Polo's own wheels and insides, built in Blender by tools/polo-parts.py and read out of data/polo.gz. Its sheet is tools/polo-sheet.py's
public static class Polo
{
    static (float[] p, float[] n, float[] c, float[] m, int[] t)[] all; static ArrayMesh[] inside;
    static (float[] p, float[] n, float[] c, float[] m, int[] t)[] All { get
    {
        if (all != null) return all; using var z = new System.IO.BinaryReader(new System.IO.Compression.GZipStream(new System.IO.MemoryStream(FileAccess.GetFileAsBytes("res://data/polo.gz")), System.IO.Compression.CompressionMode.Decompress)); var r = new (float[], float[], float[], float[], int[])[4];
        for (int k = 0; k < 4; k++)
        {
            int n = z.ReadInt32(), c = z.ReadInt32(); float[] p = new float[n * 3], d = new float[n * 3], q = new float[n * 3], m = new float[n * 3]; for (int i = 0; i < n; i++) { for (int a = 0; a < 3; a++) p[i * 3 + a] = z.ReadSingle(); for (int a = 0; a < 3; a++) d[i * 3 + a] = z.ReadSByte() / 127f; for (int a = 0; a < 3; a++) { float v = z.ReadByte() / 255f; q[i * 3 + a] = v * v; } m[i * 3] = z.ReadByte() / 102f; m[i * 3 + 1] = z.ReadByte() / 255f; m[i * 3 + 2] = z.ReadByte() / 63.75f; }
            var t = new int[c]; for (int i = 0; i < c; i++) t[i] = z.ReadInt32(); r[k] = (p, d, q, m, t);
        }
        return all = r;
    } }
    /// a wheel for car.gdshader, turned about for the left side. (kind .45: part of a wheel; and it's coloured by its points, so it looks at a white bit of the sheet)
    public static ArrayMesh Wheel(bool left) => One(0, left, .92f, .475f, .45f);
    /// a mirror on a door. (it looks at a bit of the sheet that's plain paint, so it goes the colour the car is sprayed)
    public static ArrayMesh Side(bool left) => One(3, left, .9258f, .4648f, 0);
    /// the ones that were moulded on the old body: is this corner one of theirs?
    public static bool Old(float x, float y, float z, float u, float v) => x > 8.6f && x < 11.4f && y > 16 && y < 19.8f && Math.Abs(z) > 12.3f && Math.Abs(z) < 17.1f && u > .908f && u < .928f && v > .459f && v < .488f;
    /// the old body has rings of points all but on top of each other, each facing its own way by a few degrees, and what's shown in the paint broke along them: so the ones that are nearly the same point face the same way (its paint only; not across a real edge)
    public static void Smooth(float[] P, float[] N, float[] M)
    {
        const float near = .08f; var at = new System.Collections.Generic.Dictionary<(int, int, int), System.Collections.Generic.List<(Vector3 p, Vector3 n)>>(); static (int x, int y, int z) Cell(Vector3 p) => ((int)MathF.Floor(p.X / near), (int)MathF.Floor(p.Y / near), (int)MathF.Floor(p.Z / near)); bool Paint(int i) => M[i * 3] > .88f && M[i * 3] < 1.16f && M[i * 3 + 2] < .05f; Vector3 V(float[] a, int i) => new(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);
        for (int i = 0; i < P.Length / 3; i++) if (Paint(i)) { var p = V(P, i); var n = V(N, i).Normalized(); var c = Cell(p); if (!at.TryGetValue(c, out var l)) at[c] = l = new(); if (!l.Exists(o => o.p.DistanceSquaredTo(p) < 1e-8f && o.n.Dot(n) > .99999f)) l.Add((p, n)); }
        for (int i = 0; i < P.Length / 3; i++) if (Paint(i))
        {
            var p = V(P, i); var n = V(N, i).Normalized(); var c = Cell(p); var s = Vector3.Zero; for (int x = -1; x < 2; x++) for (int y = -1; y < 2; y++) for (int z = -1; z < 2; z++) if (at.TryGetValue((c.x + x, c.y + y, c.z + z), out var l)) foreach (var o in l) if (o.p.DistanceSquaredTo(p) < near * near && o.n.Dot(n) > .85f) s += o.n;
            s = s.Normalized(); (N[i * 3], N[i * 3 + 1], N[i * 3 + 2]) = (s.X, s.Y, s.Z);
        }
    }
    static ArrayMesh One(int which, bool left, float u, float v, float kind)
    {
        var (p0, n0, c, m0, t0) = All[which]; var p = (float[])p0.Clone(); var n = (float[])n0.Clone(); var m = (float[])m0.Clone(); var t = (int[])t0.Clone(); var uv = new float[p.Length / 3 * 2]; for (int i = 0; i < uv.Length; i += 2) { uv[i] = u; uv[i + 1] = v; } for (int i = 2; i < m.Length; i += 3) { if (which == 3 && Math.Abs(m[i] - 2) < .1f) (m[i - 2], m[i - 1]) = (1.5f, 1); m[i] = kind; }   // (1.5: what car.gdshader knows the glass of a mirror by)
        if (left) { for (int i = 2; i < p.Length; i += 3) { p[i] = -p[i]; n[i] = -n[i]; } for (int i = 0; i < t.Length; i += 3) (t[i], t[i + 1]) = (t[i + 1], t[i]); } return World.Lump(p, n, 3, uv, c, 3, t, m, 3);
    }
    /// 0 the dash, the doors and the mirror, from his eyes; 1 the steering wheel
    public static ArrayMesh Inside(int i) { if (inside == null) { inside = new ArrayMesh[2]; for (int k = 0; k < 2; k++) { var (p, n, c, m, t) = All[k + 1]; inside[k] = World.Lump(p, n, 3, null, c, 3, t, m, 3); } } return inside[i]; }
    static ShaderMaterial trim; public static ShaderMaterial Trim(World w) { if (trim != null) return trim; trim = new ShaderMaterial { Shader = w.Sh("cabin") }; Round(w, trim); return trim; }
    /// what shiny things show of what's round them
    public static void Round(World w, ShaderMaterial m) { m.SetShaderParameter("round_", GD.Load<Texture2D>("res://textures/car_round.png")); m.SetShaderParameter("day", w.Sky.GetShaderParameter("day")); m.SetShaderParameter("night", w.Sky.GetShaderParameter("night")); }
    public static void Sheet(ShaderMaterial m) { m.SetShaderParameter("own", 1f); m.SetShaderParameter("own_colour", GD.Load<Texture2D>("res://textures/polo_colour.png")); m.SetShaderParameter("own_shape", GD.Load<Texture2D>("res://textures/polo_shape.png")); }
}
