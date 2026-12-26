using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;

/// Reads what the browser game's tools/export saved: gzip of [length of the JSON][JSON][numbers]. A run of numbers is { at, n, t } in the JSON.
public class Pack
{
    public JsonElement J; byte[] all; int b0; readonly Dictionary<int, Texture> made = new();
    public static Pack Open(string name)
    {
        using var f = new GZipStream(new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://data/" + name)), CompressionMode.Decompress); using var m = new MemoryStream(1 << 24); f.CopyTo(m);
        var p = new Pack { all = m.ToArray() }; int n = BitConverter.ToInt32(p.all, 0); p.J = JsonDocument.Parse(p.all.AsSpan(4, n).ToArray()).RootElement; p.b0 = 4 + n; return p;
    }
    /// lets the numbers and pictures go, once they have all been used. What J says can still be read
    public void Drop() => all = null;
    public static bool Has(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind != JsonValueKind.Null;
    public static float F(JsonElement e, string k, float d = 0) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : d;
    public static int I(JsonElement e, string k, int d = 0) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? (int)v.GetSingle() : d;
    public static bool B(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
    public static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
    public static float[] Fs(JsonElement e) { var r = new float[e.GetArrayLength()]; int i = 0; foreach (var v in e.EnumerateArray()) r[i++] = v.GetSingle(); return r; }
    public byte[] Bytes(JsonElement e) => all.AsSpan(At(e), I(e, "n")).ToArray();
    int At(JsonElement e) => b0 + e.GetProperty("at").GetInt32();
    public float[] Floats(JsonElement e)
    {
        int n = e.GetProperty("n").GetInt32(), o = At(e); var r = new float[n];
        switch (e.GetProperty("t").GetString())
        {
            case "f32": Buffer.BlockCopy(all, o, r, 0, n * 4); break;
            case "f16": for (int i = 0; i < n; i++) r[i] = (float)BitConverter.ToHalf(all, o + i * 2); break;
            case "u8": for (int i = 0; i < n; i++) r[i] = all[o + i]; break;
            case "i16": for (int i = 0; i < n; i++) r[i] = BitConverter.ToInt16(all, o + i * 2); break;
            case "u16": for (int i = 0; i < n; i++) r[i] = BitConverter.ToUInt16(all, o + i * 2); break;
            case "i8": for (int i = 0; i < n; i++) r[i] = (sbyte)all[o + i]; break;
        }
        return r;
    }
    public int[] Ints(JsonElement e) { int n = e.GetProperty("n").GetInt32(); var r = new int[n]; if (S(e, "t") == "u16") { int o = At(e); for (int i = 0; i < n; i++) r[i] = BitConverter.ToUInt16(all, o + i * 2); return r; } Buffer.BlockCopy(all, At(e), r, 0, n * 4); return r; }
    public byte[] Bytes(JsonElement e, int size = 1) { var r = new byte[e.GetProperty("n").GetInt32() * size]; Buffer.BlockCopy(all, At(e), r, 0, r.Length); return r; }

    /// Picture number i. mips: false for ones that are read dot by dot
    public Texture Tex(int i, bool mips = true) { if (i < 0) return null; if (made.TryGetValue(i, out var t)) return t; var e = J.GetProperty("tex")[i]; return made[i] = Make(e, Bytes(e, S(e, "t") == "f32" ? 4 : 1), mips); }
    public static Texture Make(JsonElement e, byte[] b, bool mips)
    {
        int w = I(e, "w"), h = I(e, "h"), d = I(e, "d", 1);
        if (S(e, "t") == "webp") { var im = new Image(); im.LoadWebpFromBuffer(b); if (mips) im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im); }
        int ch = I(e, "ch", 4); var fmt = S(e, "t") == "f32" ? ch == 4 ? Image.Format.Rgbaf : ch == 2 ? Image.Format.Rgf : Image.Format.Rf : ch == 4 ? Image.Format.Rgba8 : ch == 2 ? Image.Format.Rg8 : ch == 3 ? Image.Format.Rgb8 : Image.Format.R8;
        if (d == 1) { var im = Image.CreateFromData(w, h, false, fmt, b); if (mips) im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im); }
        var l = new Godot.Collections.Array<Image>(); int one = b.Length / d; for (int k = 0; k < d; k++) { var im = Image.CreateFromData(w, h, false, fmt, b.AsSpan(k * one, one).ToArray()); if (mips) im.GenerateMipmaps(); l.Add(im); }
        var a = new Texture2DArray(); a.CreateFromImages(l); System.GC.KeepAlive(l); return a;
    }
}
