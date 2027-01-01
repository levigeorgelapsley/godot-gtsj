using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

/// Makes data/ out of what the browser game's tools/export/valley.js saved: godot --headless -- --pack=FOLDER. Squares go in data/valley/<column>.bin, one brotli lump each, with where they are in data/valley/index.bin;
/// what more than one square uses (materials, textures) goes in data/mats.gz. Points are kept as the difference from the one before, bytes of a kind together, which halves the size
public static partial class Packer
{
    /// the lumps of a square, each sort of number in its own heap
    public static readonly string[] Heaps = { "pl", "ph", "n", "ul", "uh", "c", "il", "ih", "f", "b" };
    sealed class Raw { public JsonElement J; public byte[] All; public int B0; public ReadOnlySpan<byte> At(JsonElement e, int size) => All.AsSpan(B0 + e.GetProperty("at").GetInt32(), e.GetProperty("n").GetInt32() * size); }
    static Raw Open(string f) { using var z = new GZipStream(File.OpenRead(f), CompressionMode.Decompress); using var m = new MemoryStream(1 << 26); z.CopyTo(m); var a = m.ToArray(); int n = BitConverter.ToInt32(a, 0); return new Raw { All = a, J = JsonDocument.Parse(new ReadOnlyMemory<byte>(a, 4, n)).RootElement, B0 = 4 + n }; }
    static int Size(string t) => t is "f32" or "u32" ? 4 : t is "f16" or "u16" or "i16" ? 2 : 1;
    static ushort Zig(int d) { short s = (short)d; return (ushort)((s << 1) ^ (s >> 15)); }

    sealed class Shared { public readonly Dictionary<string, int> Tex = new(), Mat = new(); public readonly List<(JsonObject o, byte[] d)> TexL = new(); public readonly List<JsonObject> MatL = new(); }
    // a material with its textures' names in place of their numbers, so the same one is known wherever it comes from
    static (string key, JsonObject o, Dictionary<string, (JsonObject o, byte[] d)> tex) Known(Raw r, JsonElement m, Dictionary<int, string> names)
    {
        var o = JsonNode.Parse(m.GetRawText()).AsObject(); var used = new Dictionary<string, (JsonObject, byte[])>(); var T = r.J.GetProperty("tex");
        JsonNode Name(int i) { if (i < 0) return "-"; var e = T[i]; var d = r.At(e, Size(e.GetProperty("t").GetString())); if (!names.TryGetValue(i, out var h)) names[i] = h = Convert.ToHexString(SHA1.HashData(d)); if (!used.ContainsKey(h)) used[h] = (JsonNode.Parse(e.GetRawText()).AsObject(), d.ToArray()); return h; }
        foreach (var k in new[] { "map", "glowMap", "noise", "photo", "lo" }) if (o[k] is JsonNode v) o[k] = Name((int)v); if (o["f"] is JsonObject f) foreach (var k in new List<string>(Keys(f))) if (f[k] is JsonValue v && v.TryGetValue<double>(out var q)) f[k] = Name((int)q);
        return (o.ToJsonString(), o, used); static IEnumerable<string> Keys(JsonObject o) { foreach (var p in o) yield return p.Key; }
    }

    /// old: the valley as it was packed before (its valley folder, mats.gz and base.gz), if what's in `from` is the west map, to be joined to it (src/PackWest.cs)
    public static void Run(string from, string to, Action<string> say, string old = null, bool north = false, bool derry = false, bool south = false)
    {
        string pre = old == null || derry ? "" : north ? "n-" : "w-"; if ((north || derry || south) && Path.GetFullPath(old) == Path.GetFullPath(to)) throw new Exception("it has to be packed into another folder than the old data: --to=FOLDER"); var clock = System.Diagnostics.Stopwatch.StartNew(); Directory.CreateDirectory(to + "/valley"); foreach (var f in Directory.GetFiles(to + "/valley")) File.Delete(f); var files = Directory.GetFiles(from, pre + "sq-*.gz"); var S = new Shared(); if (old != null) Had(S, old); var many = new Dictionary<string, int>(); var gate = new object();
        foreach (var k in S.Mat.Keys) many[k] = 9;
        var baseR = Open(from + "/" + pre + "base.gz"); int NY = baseR.J.GetProperty("box")[3].GetInt32(), NX = baseR.J.GetProperty("box")[2].GetInt32(); var extra = new Dictionary<int, JsonElement>(); foreach (var q in baseR.J.GetProperty("squares").EnumerateArray()) extra[q.GetProperty("k").GetInt32()] = q;
        if (north) Even(old, baseR, say); var two = new ParallelOptions { MaxDegreeOfParallelism = derry ? 4 : 3 };
        // first: which materials turn up in more than one square
        Parallel.ForEach(files, two, f => { var r = Open(f); var names = new Dictionary<int, string>(); var ks = new List<string>(); foreach (var m in r.J.GetProperty("mats").EnumerateArray()) ks.Add(Known(r, m, names).key); lock (gate) foreach (var q in r.J.GetProperty("squares").EnumerateArray()) { var had = new HashSet<string>(); foreach (var what in new[] { "meshes", "many" }) foreach (var g in q.GetProperty(what).EnumerateArray()) had.Add(ks[g.GetProperty("mat").GetInt32()]); foreach (var k in had) many[k] = many.GetValueOrDefault(k) + 1; } });
        var baseNames = new Dictionary<int, string>(); var baseMats = new List<(string key, JsonObject o, Dictionary<string, (JsonObject o, byte[] d)> tex)>(); foreach (var m in baseR.J.GetProperty("mats").EnumerateArray()) { var q = Known(baseR, m, baseNames); baseMats.Add(q); many[q.key] = 9; }
        int Mat((string key, JsonObject o, Dictionary<string, (JsonObject o, byte[] d)> tex) m) { lock (gate) { if (S.Mat.TryGetValue(m.key, out int i)) return i; foreach (var (h, t) in m.tex) if (!S.Tex.ContainsKey(h)) { S.Tex[h] = S.TexL.Count; S.TexL.Add(t); } S.Mat[m.key] = i = S.MatL.Count; S.MatL.Add(m.o); return i; } }
        foreach (var m in baseMats) Mat(m);
        var done = new Dictionary<int, byte[]>(); var sizes = new long[Heaps.Length];
        byte[] Square(int k, List<(Raw r, JsonElement q, Func<int, (string key, JsonObject o, Dictionary<string, (JsonObject o, byte[] d)> tex)> mat)> from)
        {
            var H = new MemoryStream[Heaps.Length]; for (int i = 0; i < H.Length; i++) H[i] = new MemoryStream(); var J = new JsonObject { ["k"] = k }; var meshes = new JsonArray(); var copies = new JsonArray(); var own = new JsonArray(); var ownAt = new Dictionary<string, int>(); var lines = new JsonArray();
            int M((string key, JsonObject o, Dictionary<string, (JsonObject o, byte[] d)> tex) m) { if (many[m.key] > 1) return Mat(m); if (ownAt.TryGetValue(m.key, out int i)) return i; var o = JsonNode.Parse(m.key).AsObject(); if (m.tex.Count > 0) { var tl = new JsonObject(); foreach (var (h, t) in m.tex) { var e = JsonNode.Parse(t.o.ToJsonString()).AsObject(); e["at"] = H[9].Length; e["n"] = t.d.Length; H[9].Write(t.d); tl[h] = e; } o["tex"] = tl; } own.Add(o); return ownAt[m.key] = -own.Count; }
            JsonObject Shape(Raw r, JsonElement g, bool soft, bool lies = false)
            {
                int n = g.GetProperty("p").GetProperty("n").GetInt32() / 3; var p = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, short>(r.At(g.GetProperty("p"), 2)); float k0 = g.GetProperty("k").GetSingle(), k1 = Math.Max(k0, soft ? 1 / 16f : 1 / 32f); var o = new JsonObject { ["n"] = n, ["o"] = JsonNode.Parse(g.GetProperty("o").GetRawText()), ["k"] = k1 };
                var at0 = g.GetProperty("o"); float ox = at0[0].GetSingle(), oz = at0[2].GetSingle(); bool lifts = lies && lift != null;
                for (int a = 0; a < 3; a++) { int w = 0; for (int i = 0; i < n; i++) { int v = (int)MathF.Round((p[i * 3 + a] * k0 + (lifts && a == 1 ? Lift(ox + p[i * 3] * k0, oz + p[i * 3 + 2] * k0) : 0)) / k1); ushort z = Zig(v - w); w = v; H[0].WriteByte((byte)z); H[1].WriteByte((byte)(z >> 8)); } }
                var nn = r.At(g.GetProperty("n"), 1); for (int a = 0; a < 3; a++) { sbyte w = 0; for (int i = 0; i < n; i++) { sbyte v = (sbyte)nn[i * 3 + a]; if (soft) v = (sbyte)(v / 8 * 8); H[2].WriteByte((byte)(v - w)); w = v; } }
                if (g.TryGetProperty("uv", out var ue)) { var u = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, ushort>(r.At(ue, 2)); o["uk"] = JsonNode.Parse(g.GetProperty("uk").GetRawText()); int drop = soft ? 8 : 2; o["ud"] = drop; for (int a = 0; a < 2; a++) { int w = 0; for (int i = 0; i < n; i++) { int v = Math.Min(65535 / drop, (u[i * 2 + a] + drop / 2) / drop); ushort z = Zig(v - w); w = v; H[3].WriteByte((byte)z); H[4].WriteByte((byte)(z >> 8)); } } }
                if (g.TryGetProperty("c", out var ce)) { int cs = g.GetProperty("cs").GetInt32(); o["cs"] = cs; o["cm"] = g.GetProperty("cm").GetSingle(); var c = r.At(ce, 1); for (int a = 0; a < cs; a++) { byte w = 0; for (int i = 0; i < n; i++) { byte v = c[i * cs + a]; if (soft) v = (byte)Math.Min(255, (v + 2) / 4 * 4); H[5].WriteByte((byte)(v - w)); w = v; } } }
                var ie = g.GetProperty("i"); int m = ie.GetProperty("n").GetInt32(); o["i"] = m; bool wide = ie.GetProperty("t").GetString() == "u32"; if (wide) o["w"] = 1; var ib = r.At(ie, wide ? 4 : 2); int top = 0; for (int i = 0; i < m; i++) { int v = wide ? BitConverter.ToInt32(ib.Slice(i * 4, 4)) : BitConverter.ToUInt16(ib.Slice(i * 2, 2)); int d = top - v; if (v >= top) top = v + 1; d++; /* 1: the next new point */ H[6].WriteByte((byte)d); H[7].WriteByte((byte)(d >> 8)); if (wide) H[7].WriteByte((byte)(d >> 16)); }
                return o;
            }
            foreach (var (r, q, mat) in from)
                foreach (var g in q.GetProperty("meshes").EnumerateArray()) { var m = mat(g.GetProperty("mat").GetInt32()); string kind = (string)m.o["kind"] ?? ""; bool det = g.TryGetProperty("det", out var de) && de.GetInt32() == 1; var o = Shape(r, g, det || kind is "hedge" or "detail", true); o["m"] = M(m); if (g.TryGetProperty("door", out var dd) && dd.GetInt32() == 1) o["door"] = 1; meshes.Add(o); }
            foreach (var (r, q, mat) in from)
                foreach (var g in q.GetProperty("many").EnumerateArray()) { var m = mat(g.GetProperty("mat").GetInt32()); var o = Shape(r, g.GetProperty("g"), false); o["m"] = M(m); o["count"] = g.GetProperty("n").GetInt32(); H[8].Write(Lifted(r.At(g.GetProperty("m"), 4), 12, 3, 7, 11)); if (g.TryGetProperty("col", out var ce) && ce.ValueKind == JsonValueKind.Object) { o["col"] = 1; H[8].Write(r.At(ce, 4)); } copies.Add(o); }
            foreach (var (r, q, mat) in from)
                foreach (var l in q.GetProperty("lines").EnumerateArray()) { lines.Add(l.GetProperty("n").GetInt32()); H[8].Write(Lifted(r.At(l, 4), 3, 0, 1, 2)); }
            foreach (var (r, q, mat) in from)
            {
                if (q.TryGetProperty("map", out var mp)) foreach (var (nm, e) in new[] { ("map", mp), ("top", q.GetProperty("top")) }) { var has = new JsonArray(); foreach (var c in e.EnumerateArray()) { bool y = c.ValueKind == JsonValueKind.Object; has.Add(y ? 1 : 0); if (y) H[9].Write(r.At(c, 1)); } J[nm] = has; }
                if (q.TryGetProperty("lamps", out var la)) J["lamps"] = JsonNode.Parse(la.GetRawText());
            }
            // (pictures are read from the end of their heap: signs first, light last)
            J["mats"] = own; J["meshes"] = meshes; J["many"] = copies; J["lines"] = lines; var hl = new JsonArray(); lock (gate) for (int i = 0; i < H.Length; i++) { sizes[i] += H[i].Length; } foreach (var h in H) hl.Add(h.Length); J["heaps"] = hl; var js = Encoding.UTF8.GetBytes(J.ToJsonString());
            using var all = new MemoryStream(); all.Write(BitConverter.GetBytes(js.Length)); all.Write(js); foreach (var h in H) h.WriteTo(all); int len = (int)all.Length; var outB = new byte[BrotliEncoder.GetMaxCompressedLength(len) + 4]; BitConverter.TryWriteBytes(outB, len); if (!BrotliEncoder.TryCompress(all.GetBuffer().AsSpan(0, len), outB.AsSpan(4), out int w0, 9, 22)) throw new Exception("brotli"); return outB.AsSpan(0, w0 + 4).ToArray();
        }
        Parallel.ForEach(files, two, f => { var r = Open(f); var names = new Dictionary<int, string>(); var ms = new List<(string, JsonObject, Dictionary<string, (JsonObject, byte[])>)>(); foreach (var m in r.J.GetProperty("mats").EnumerateArray()) ms.Add(Known(r, m, names)); foreach (var q in r.J.GetProperty("squares").EnumerateArray()) { int k = q.GetProperty("k").GetInt32(); var l = new List<(Raw, JsonElement, Func<int, (string, JsonObject, Dictionary<string, (JsonObject, byte[])>)>)> { (r, q, i => ms[i]) }; if (extra.TryGetValue(k, out var e)) l.Add((baseR, e, i => baseMats[i])); var b = Square(k, l); lock (gate) done[k] = b; } });
        if (north) { Save(to + "/mats.gz", new JsonObject { ["mats"] = Arr(S.MatL) }, S.TexL, S.Tex); JoinNorth(old, to, done, baseR, i => S.Mat[baseMats[i].key], say); long sum = 0; foreach (var b in done.Values) sum += b.Length; say($"{done.Count} squares in the north, {sum / 1048576.0:0.0} MB; {S.MatL.Count} materials, {S.TexL.Count} textures; {clock.Elapsed.TotalSeconds:0} s"); return; }
        if (south) { JoinSouth(from, old, to, done, baseR, i => S.Mat[baseMats[i].key], say); Prune(S, to + "/base.gz", say); Save(to + "/mats.gz", new JsonObject { ["mats"] = Arr(S.MatL) }, S.TexL, S.Tex); say($"{S.MatL.Count} materials, {S.TexL.Count} textures; {clock.Elapsed.TotalSeconds:0} s"); return; }
        if (derry) { Save(to + "/mats.gz", new JsonObject { ["mats"] = Arr(S.MatL) }, S.TexL, S.Tex); JoinDerry(old, to, done, baseR, i => S.Mat[baseMats[i].key], say); say($"{S.MatL.Count} materials, {S.TexL.Count} textures; {clock.Elapsed.TotalSeconds:0} s"); return; }
        if (old != null) { Save(to + "/mats.gz", new JsonObject { ["mats"] = Arr(S.MatL) }, S.TexL, S.Tex); JoinWest(old, to, done, baseR, i => S.Mat[baseMats[i].key], say); long all = 0; foreach (var b in done.Values) all += b.Length; say($"{done.Count} squares in the west, {all / 1048576.0:0.0} MB; {S.MatL.Count} materials, {S.TexL.Count} textures; {clock.Elapsed.TotalSeconds:0} s"); return; }
        // the index: for each square, where in its column's file, and how long
        using (var ix = new BinaryWriter(File.Create(to + "/valley/index.bin"))) { ix.Write(NX); ix.Write(NY); for (int i = 0; i < NX; i++) { using var c = File.Create($"{to}/valley/{i:00}.bin"); for (int j = 0; j < NY; j++) { if (!done.TryGetValue(i * 256 + j, out var b)) { ix.Write(0); ix.Write(0); continue; } ix.Write((int)c.Position); ix.Write(b.Length); c.Write(b); } } }
        // the rest: the materials, and base.gz less the squares that have been put with the others
        Save(to + "/mats.gz", new JsonObject { ["mats"] = Arr(S.MatL) }, S.TexL, S.Tex);
        var bj = JsonNode.Parse(baseR.J.GetRawText()).AsObject(); bj.Remove("squares"); bj.Remove("mats"); bj.Remove("tex"); foreach (var k in new[] { "fields", "fieldsFar" }) bj[k] = S.Mat[baseMats[(int)bj[k]].key]; if ((int)bj["grass"] is int gt && gt >= 0) { var e = baseR.J.GetProperty("tex")[gt]; bj["grass"] = JsonNode.Parse(e.GetRawText()); } foreach (var b in bj["big"].AsArray()) b["mat"] = S.Mat[baseMats[(int)b["mat"]].key]; foreach (var t in bj["trees"]["sorts"].AsArray()) t["mat"] = S.Mat[baseMats[(int)t["mat"]].key]; bj["trees"]["far"]["mat"] = S.Mat[baseMats[(int)bj["trees"]["far"]["mat"]].key];
        Gather(to + "/base.gz", bj, baseR); long tot = 0; foreach (var b in done.Values) tot += b.Length; var sb = new StringBuilder(); for (int i = 0; i < Heaps.Length; i++) sb.Append($" {Heaps[i]} {sizes[i] / 1048576}"); say($"{done.Count} squares, {tot / 1048576.0:0.0} MB (before squeezing, MB:{sb}); {S.MatL.Count} materials, {S.TexL.Count} textures; {clock.Elapsed.TotalSeconds:0} s");
        static JsonArray Arr(List<JsonObject> l) { var a = new JsonArray(); foreach (var o in l) a.Add(o.DeepClone()); return a; }
    }
    static void Write(string f, JsonObject j, MemoryStream d) { var js = Encoding.UTF8.GetBytes(j.ToJsonString()); int pad = (4 - js.Length % 4) % 4; using var z = new GZipStream(File.Create(f), CompressionLevel.SmallestSize); z.Write(BitConverter.GetBytes(js.Length + pad)); z.Write(js); for (int i = 0; i < pad; i++) z.WriteByte(32); d.WriteTo(z); }
    static void Save(string f, JsonObject j, List<(JsonObject o, byte[] d)> tex, Dictionary<string, int> no) { var d = new MemoryStream(); var t = new JsonArray(); foreach (var (o, b) in tex) { var e = o.DeepClone().AsObject(); while (d.Length % 4 != 0) d.WriteByte(0); e["at"] = d.Length; d.Write(b); t.Add(e); } j["tex"] = t; var n = new JsonObject(); foreach (var (k, v) in no) n[k] = v; j["texNo"] = n; Write(f, j, d); }
    // a file again with only the numbers its JSON still speaks of
    static void Gather(string f, JsonObject j, Raw r) { var d = new MemoryStream(); void Go(JsonNode n) { if (n is JsonArray a) { if (a.Count > 0 && a[0] is JsonValue) return; foreach (var q in a) if (q != null) Go(q); } else if (n is JsonObject o) { if (o["at"] is JsonValue at && o["n"] is JsonValue c && o["t"] is JsonValue t && t.TryGetValue<string>(out var ty)) { while (d.Length % 4 != 0) d.WriteByte(0); long p = d.Length; d.Write(r.All, r.B0 + (int)at, (int)c * Size(ty)); o["at"] = p; return; } foreach (var q in o) if (q.Value != null) Go(q.Value); } } Go(j); Write(f, j, d); }
}
