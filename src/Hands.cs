using Godot;
using System;

/// His hands and sleeves as he sees them at the wheel: sculpted in Blender by tools/hands.py, read out of data/hands.gz
public static class Hands
{
    static ArrayMesh[] made;
    /// 0 the left hand, 1 the right (the left, seen in a mirror), 2 a sleeve
    public static ArrayMesh Of(int i) => (made ??= Load())[i];
    static ArrayMesh[] Load()
    {
        using var z = new System.IO.BinaryReader(new System.IO.Compression.GZipStream(new System.IO.MemoryStream(FileAccess.GetFileAsBytes("res://data/hands.gz")), System.IO.Compression.CompressionMode.Decompress)); var hand = Read(z, out var other); var sleeve = Read(z, out _); return new[] { hand, other, sleeve };
    }
    static ArrayMesh Read(System.IO.BinaryReader z, out ArrayMesh mirrored)
    {
        int n = z.ReadInt32(), c = z.ReadInt32(); var p = new Vector3[n]; var q = new Vector3[n]; var k = new float[n * 4]; for (int i = 0; i < n; i++) { p[i] = new Vector3(z.ReadInt16(), z.ReadInt16(), z.ReadInt16()) / 8000; q[i] = new Vector3(z.ReadSByte(), z.ReadSByte(), z.ReadSByte()).Normalized(); for (int a = 0; a < 3; a++) { float v = z.ReadByte() / 255f; k[i * 4 + a] = v * v; } k[i * 4 + 3] = 1; }
        var t = new int[c]; for (int i = 0; i < c; i++) t[i] = z.ReadUInt16(); var one = Mesh(p, q, k, t); for (int i = 0; i < n; i++) { p[i].Z = -p[i].Z; q[i].Z = -q[i].Z; } for (int i = 0; i < c; i += 3) (t[i], t[i + 1]) = (t[i + 1], t[i]); mirrored = Mesh(p, q, k, t); return one;
    }
    static ArrayMesh Mesh(Vector3[] p, Vector3[] n, float[] k, int[] t)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = p; a[(int)Godot.Mesh.ArrayType.Normal] = n; a[(int)Godot.Mesh.ArrayType.Custom0] = k; a[(int)Godot.Mesh.ArrayType.Index] = t; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a, flags: (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift)); return m;
    }
}
