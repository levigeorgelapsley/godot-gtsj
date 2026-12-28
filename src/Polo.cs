using Godot;
using System;

/// The Polo's own wheels and insides, built in Blender by tools/polo-parts.py and read out of data/polo.gz. Its sheet is tools/polo-sheet.py's
public static class Polo
{
    static (float[] p, float[] n, float[] c, float[] m, int[] t)[] all; static ArrayMesh[] inside;
    static (float[] p, float[] n, float[] c, float[] m, int[] t)[] All { get
    {
        if (all != null) return all; using var z = new System.IO.BinaryReader(new System.IO.Compression.GZipStream(new System.IO.MemoryStream(FileAccess.GetFileAsBytes("res://data/polo.gz")), System.IO.Compression.CompressionMode.Decompress)); var r = new (float[], float[], float[], float[], int[])[3];
        for (int k = 0; k < 3; k++)
        {
            int n = z.ReadInt32(), c = z.ReadInt32(); float[] p = new float[n * 3], d = new float[n * 3], q = new float[n * 3], m = new float[n * 3]; for (int i = 0; i < n; i++) { for (int a = 0; a < 3; a++) p[i * 3 + a] = z.ReadSingle(); for (int a = 0; a < 3; a++) d[i * 3 + a] = z.ReadSByte() / 127f; for (int a = 0; a < 3; a++) { float v = z.ReadByte() / 255f; q[i * 3 + a] = v * v; } m[i * 3] = z.ReadByte() / 102f; m[i * 3 + 1] = z.ReadByte() / 255f; m[i * 3 + 2] = z.ReadByte() / 63.75f; }
            var t = new int[c]; for (int i = 0; i < c; i++) t[i] = z.ReadInt32(); r[k] = (p, d, q, m, t);
        }
        return all = r;
    } }
    /// a wheel for car.gdshader, turned about for the left side. (kind .45: part of a wheel; and it's coloured by its points, so it looks at a white bit of the sheet)
    public static ArrayMesh Wheel(bool left)
    {
        var (p0, n0, c, m0, t0) = All[0]; var p = (float[])p0.Clone(); var n = (float[])n0.Clone(); var m = (float[])m0.Clone(); var t = (int[])t0.Clone(); var uv = new float[p.Length / 3 * 2]; for (int i = 0; i < uv.Length; i += 2) { uv[i] = .92f; uv[i + 1] = .475f; } for (int i = 2; i < m.Length; i += 3) m[i] = .45f;
        if (left) { for (int i = 2; i < p.Length; i += 3) { p[i] = -p[i]; n[i] = -n[i]; } for (int i = 0; i < t.Length; i += 3) (t[i], t[i + 1]) = (t[i + 1], t[i]); } return World.Lump(p, n, 3, uv, c, 3, t, m, 3);
    }
    /// 0 the dash, the doors and the mirror, from his eyes; 1 the steering wheel
    public static ArrayMesh Inside(int i) { if (inside == null) { inside = new ArrayMesh[2]; for (int k = 0; k < 2; k++) { var (p, n, c, m, t) = All[k + 1]; inside[k] = World.Lump(p, n, 3, null, c, 3, t, m, 3); } } return inside[i]; }
    static ShaderMaterial trim; public static ShaderMaterial Trim(World w) { if (trim != null) return trim; trim = new ShaderMaterial { Shader = w.Sh("cabin") }; Round(w, trim); return trim; }
    /// what shiny things show of what's round them
    public static void Round(World w, ShaderMaterial m) { m.SetShaderParameter("round_", GD.Load<Texture2D>("res://textures/car_round.png")); m.SetShaderParameter("day", w.Sky.GetShaderParameter("day")); m.SetShaderParameter("night", w.Sky.GetShaderParameter("night")); }
    public static void Sheet(ShaderMaterial m) { m.SetShaderParameter("own", 1f); m.SetShaderParameter("own_colour", GD.Load<Texture2D>("res://textures/polo_colour.png")); m.SetShaderParameter("own_shape", GD.Load<Texture2D>("res://textures/polo_shape.png")); }
}
