using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

/// Letterkenny and the way out to it, joined to the valley: godot --headless -- --pack=FOLDER --old=FOLDER. The first folder has what the map-maker wrote of the west map (w-*.gz), the other the valley as it was packed on its own
/// (its valley folder, base.gz and mats.gz: data/ as it was at commit ad594c4). West of the seam everything is the west map's, east of it the valley's and as it was to the last dot: its squares are the same bytes in files with other
/// numbers, its list of points for the traffic, its roads and its boxes come first and in the same order. The joining is 1330 units past where the valley's roads stop, so that no field, hedge or house lies half on one map
public static partial class Packer
{
    public const double Seam = -53120, Stop = -54450; const int West = 46;
    static void Had(Shared S, string old)
    {
        var r = Open(old + "/mats.gz"); foreach (var m in r.J.GetProperty("mats").EnumerateArray()) { var o = JsonNode.Parse(m.GetRawText()).AsObject(); S.Mat[o.ToJsonString()] = S.MatL.Count; S.MatL.Add(o); } var no = new SortedDictionary<int, string>(); foreach (var p in r.J.GetProperty("texNo").EnumerateObject()) no[p.Value.GetInt32()] = p.Name;
        foreach (var (i, h) in no) { var e = r.J.GetProperty("tex")[i]; S.Tex[h] = S.TexL.Count; S.TexL.Add((JsonNode.Parse(e.GetRawText()).AsObject(), r.At(e, Size(e.GetProperty("t").GetString())).ToArray())); }
    }
    static double[] Nums(JsonNode a) { var l = a.AsArray(); var r = new double[l.Count]; for (int i = 0; i < r.Length; i++) r[i] = l[i].GetValue<JsonElement>().GetDouble(); return r; }
    static JsonArray Of(IEnumerable<double> v) { var a = new JsonArray(); foreach (double d in v) a.Add(d); return a; }
    /// the part of a shape on one side of a line (x less than it, or more)
    static double[] Side(double[] p, double x0, bool less)
    {
        var o = new List<double>(); int n = p.Length / 2; for (int i = 0; i < n; i++) { int j = (i + n - 1) % n; double ax = p[j * 2], ay = p[j * 2 + 1], bx = p[i * 2], by = p[i * 2 + 1]; bool a = less ? ax <= x0 : ax >= x0, b = less ? bx <= x0 : bx >= x0; if (a != b) { o.Add(x0); o.Add(ay + (by - ay) * (x0 - ax) / (bx - ax)); } if (b) { o.Add(bx); o.Add(by); } } return o.Count < 6 ? null : o.ToArray();
    }
    static (double a, double b) Ends(double[] p, int step = 2) { double a = 1e9, b = -1e9; for (int i = 0; i < p.Length; i += step) { a = Math.Min(a, p[i]); b = Math.Max(b, p[i]); } return (a, b); }
    /// the runs of a line whose middles lie on one side
    static IEnumerable<double[]> Runs(double[] p, int step, Func<double, bool> on) { var l = new List<double>(); for (int i = step; i + step <= p.Length; i += step) { bool y = on((p[i] + p[i - step]) / 2); if (y) { if (l.Count == 0) l.AddRange(p[(i - step)..i]); l.AddRange(p[i..(i + step)]); } else if (l.Count > 0) { yield return l.ToArray(); l.Clear(); } } if (l.Count > 0) yield return l.ToArray(); }

    static void JoinWest(string old, string to, Dictionary<int, byte[]> done, Raw w, Func<int, int> mat, Action<string> say)
    {
        // the squares
        int NX, NY; using (var r = new BinaryReader(File.OpenRead(old + "/valley/index.bin"))) { int nx = r.ReadInt32(); NY = r.ReadInt32(); var ix = new (int at, int n)[nx * NY]; for (int i = 0; i < ix.Length; i++) ix[i] = (r.ReadInt32(), r.ReadInt32()); NX = nx + 44; using var o = new BinaryWriter(File.Create(to + "/valley/index.bin")); o.Write(NX); o.Write(NY);
            for (int i = 0; i < NX; i++) { if (i >= West) { File.Copy($"{old}/valley/{i - 44:00}.bin", $"{to}/valley/{i:00}.bin", true); for (int j = 0; j < NY; j++) { var q = ix[(i - 44) * NY + j]; o.Write(q.at); o.Write(q.n); } continue; } using var c = File.Create($"{to}/valley/{i:00}.bin"); for (int j = 0; j < NY; j++) { if (!done.TryGetValue(i * 256 + j, out var b)) { o.Write(0); o.Write(0); continue; } o.Write((int)c.Position); o.Write(b.Length); c.Write(b); } } }
        // the rest. New numbers go in d; what's still in one of the two files is copied over to it
        var v = Open(old + "/base.gz"); var J = JsonNode.Parse(v.J.GetRawText()).AsObject(); var W = JsonNode.Parse(w.J.GetRawText()).AsObject(); var d = new MemoryStream();
        void Pad() { while (d.Length % 4 != 0) d.WriteByte(0); } JsonObject Put(float[] a) { Pad(); var o = new JsonObject { ["at"] = d.Length, ["n"] = a.Length, ["t"] = "f32" }; d.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan())); return o; } float[] Get(Raw r, JsonNode e) => System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(r.All.AsSpan(r.B0 + (int)e["at"], (int)e["n"] * 4)).ToArray();
        void Take(JsonNode n, Raw r) { if (n is JsonArray a) { if (a.Count > 0 && a[0] is JsonValue) return; foreach (var q in a) if (q != null) Take(q, r); } else if (n is JsonObject o) { if (o["at"] is JsonValue at && o["n"] is JsonValue c && o["t"] is JsonValue t && t.TryGetValue<string>(out var ty)) { Pad(); long p = d.Length; d.Write(r.All, r.B0 + (int)at, (int)c * Size(ty)); o["at"] = p; return; } foreach (var q in o) if (q.Value != null) Take(q.Value, r); } }
        JsonArray A(string k) => J[k].AsArray(); JsonArray B(string k) => W[k].AsArray(); void Add(string k, JsonNode n) => A(k).Add(n);
        // how high the ground is
        { float[] a = Get(v, J["ground"]["h"]), b = Get(w, W["ground"]["h"]); int an = (int)J["ground"]["nx"], bn = (int)W["ground"]["nx"], ny = (int)J["ground"]["ny"], nx = an + 44 * 32, s = West * 32; var h = new float[nx * ny]; double most = 0; for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) { h[j * nx + i] = i < s ? b[j * bn + i] : a[j * an + i - 44 * 32]; if (i == s) most = Math.Max(most, Math.Abs(b[j * bn + i] - a[j * an + i - 44 * 32])); } J["ground"]["nx"] = nx; J["ground"]["h"] = Put(h); say($"the ground at the seam differs by {most:0.000} units at most"); }
        J["box"] = new JsonArray(-170880, (double)J["box"][1], NX, NY); J.Remove("dem");
        // roads and paths and what's by them
        int towns = A("towns").Count; foreach (var t in B("towns")) if ((double)t[1] < Seam) Add("towns", t.DeepClone());
        int sides = 0; foreach (var r in B("side")) { var p = Nums(r[5]); foreach (var run in Runs(p, 2, x => true)) { var keep = new List<double>(); void End() { if (keep.Count > 2) { var q = r.DeepClone().AsArray(); int vil = (int)q[4]; q[4] = vil >= 2 ? vil - 2 + towns : -1; q[5] = Of(keep); Add("side", q); sides++; } keep.Clear(); } for (int i = 2; i < run.Length; i += 2) { if (Math.Min(run[i], run[i - 2]) < Stop) { if (keep.Count == 0) { keep.Add(run[i - 2]); keep.Add(run[i - 1]); } keep.Add(run[i]); keep.Add(run[i + 1]); } else End(); } End(); } }
        foreach (var b in B("bridges")) if (Ends(Nums(b[6])).a < Stop) Add("bridges", b.DeepClone());
        foreach (var (k, step) in new[] { ("burns", 4), ("paths", 2) }) { var l = new JsonArray(); foreach (var (src, on) in new (JsonArray, Func<double, bool>)[] { (A(k), x => x >= Seam / 7.5), (B(k), x => x < Seam / 7.5) }) foreach (var q in src) foreach (var run in Runs(Nums(step == 4 ? q : q[1]), step, on)) l.Add(step == 4 ? Of(run) : new JsonArray(q[0].DeepClone(), Of(run))); J[k] = l; }
        // land and water
        { var l = new JsonArray(); foreach (var (src, less) in new[] { (A("land"), false), (B("land"), true) }) foreach (var q in src) { var p = Nums(q[1]); var (a, b) = Ends(p); if (less ? a >= Seam : b <= Seam) continue; if (a < Seam && b > Seam) p = Side(p, Seam, less); if (p != null) l.Add(new JsonArray(q[0].DeepClone(), Of(p))); } J["land"] = l; }
        int wet = 0; foreach (var q in B("water")) if (Ends(Nums(q["p"])).a < Seam) { Add("water", q.DeepClone()); wet++; } say($"{wet} more waters");
        // walls and houses. (The ones between the end of the valley's roads and the seam are in both)
        var had = new Dictionary<(int, int), List<double[]>>(); foreach (var b in A("boxes")) { var p = Nums(b); if (p[0] > Seam + 50) continue; var k = ((int)Math.Floor(p[0] / 50), (int)Math.Floor(p[1] / 50)); if (!had.TryGetValue(k, out var l)) had[k] = l = new(); l.Add(p); } int same = 0, more = 0, was = A("boxes").Count;
        foreach (var b in B("boxes")) { var p = Nums(b); if (p[0] >= Seam) continue; bool twin = false; for (int i = -1; i < 2; i++) for (int j = -1; j < 2; j++) if (had.TryGetValue(((int)Math.Floor(p[0] / 50) + i, (int)Math.Floor(p[1] / 50) + j), out var l)) twin |= l.Exists(q => Math.Abs(q[0] - p[0]) < 3 && Math.Abs(q[1] - p[1]) < 3 && Math.Abs(q[2] - p[2]) + Math.Abs(q[3] - p[3]) < 4); if (twin) { same++; continue; } more++; Add("boxes", b.DeepClone()); }
        say($"{was} boxes, {more} more, {same} the same in both"); 
        // the traffic's points: the valley's end ones are led on to the west's
        { var N = A("nodes"); int n0 = N.Count; var X = new List<double[]>(); foreach (var n in N) X.Add(new[] { (double)n[0], (double)n[1] }); var M = B("nodes"); var no = new int[M.Count]; int c = n0; for (int i = 0; i < no.Length; i++) no[i] = (double)M[i][0] < Stop - 1 ? c++ : -1; var ends = new HashSet<int>(); for (int i = 0; i < n0; i++) if (X[i][0] < Stop + 1) ends.Add(i); var led = new HashSet<int>(); double far = 0;
            for (int i = 0; i < no.Length; i++)
            {
                if (no[i] < 0) continue; var q = M[i].DeepClone().AsArray(); double x = (double)q[0], y = (double)q[1]; var l = new List<int>(); foreach (var t in q[4].AsArray()) { int j = (int)t; if (no[j] >= 0) { l.Add(no[j]); continue; } double bx = (double)M[j][0], by = (double)M[j][1], at = y + (by - y) * Math.Clamp((Stop - x) / Math.Max(1e-6, bx - x), 0, 1), best = 150; int e = -1; foreach (int k in ends) { double g = Math.Abs(X[k][1] - at); if (g < best) { best = g; e = k; } } if (e < 0) { say($"  the west's road to {bx:0}, {by:0} has nothing to meet in the valley"); continue; } far = Math.Max(far, best); led.Add(e); l.Add(e); var back = N[e][4].AsArray(); bool has = false; foreach (var b in back) has |= (int)b == no[i]; if (!has) back.Add(no[i]); }
                var a = new JsonArray(); foreach (int j in l) a.Add(j); q[4] = a; Add("nodes", q);
            }
            foreach (int e in ends) if (!led.Contains(e)) say($"  the valley's road at {X[e][0]:0}, {X[e][1]:0} still stops there"); say($"{n0} points for the traffic, {c - n0} more; {led.Count} roads led over, none by more than {far:0.0} units"); }
        // trees, and what's seen far off
        { float[] a = Get(v, J["trees"]["t"]), b = Get(w, W["trees"]["t"]); var t = new List<float>(); int no = 0; void From(float[] f, bool less) { for (int i = 0; i < f.Length; i += 10) if (f[i] < Seam == less) { t.AddRange(f[i..(i + 10)]); no++; } } From(a, false); int n0 = no; From(b, true); J["trees"]["t"] = Put(t.ToArray()); J["trees"]["n"] = no; say($"{n0} trees, {no - n0} more"); }
        { foreach (var b in A("big")) Take(b, v); foreach (var b in B("big")) if ((double)b["o"][0] < Seam) { var o = b.DeepClone(); o["mat"] = mat((int)b["mat"]); Take(o, w); Add("big", o); }
            var l = new JsonArray(); foreach (var (src, r, less) in new[] { (A("many"), v, false), (B("many"), w, true) }) foreach (var g in src) { var m = Get(r, g["m"]); var on = new List<int>(); int n = (int)g["n"]; for (int i = 0; i < n; i++) if (m[i * 12 + 3] < Seam == less) on.Add(i); if (on.Count == 0) continue; var o = g.DeepClone().AsObject(); foreach (var k in new[] { "part", "pos", "nor" }) Take(o[k], r); foreach (var (k, s) in new[] { ("m", 12), ("aWall", 4), ("aRoof", 4), ("aMore", 4) }) { var a = Get(r, g[k]); var c = new float[on.Count * s]; for (int i = 0; i < on.Count; i++) Array.Copy(a, on[i] * s, c, i * s, s); o[k] = Put(c); } o["n"] = on.Count; if (o["idx"] is JsonObject ie) Take(ie, r); l.Add(o); } J["many"] = l; }
        foreach (var k in new[] { "grass", "kept", "sky", "light" }) Take(J[k], v); foreach (var p in J["trees"].AsObject()) if (p.Key != "t" && p.Value != null) Take(p.Value, v);
        J["fields2"] = mat((int)W["fields"]); J["fieldsFar2"] = mat((int)W["fieldsFar"]); J["seam"] = Seam; J["limit2"] = W["limit"].DeepClone(); Write(to + "/base.gz", J, d);
    }
}
