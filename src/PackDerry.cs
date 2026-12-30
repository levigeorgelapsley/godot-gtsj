using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

/// Derry made again and put in place of the Derry there was: godot --headless -- --pack=FOLDER --old=DATA --derry --to=OUT. FOLDER has what the map-maker wrote of the valley (base.gz, and sq-10 to sq-17), DATA is data/ as it is, west, north and all.
/// It swaps one block of squares and touches nothing outside it: outside, the map-maker gives the same roads, houses and ground as before. OUT gets only the files that change (base.gz, mats.gz, valley/index.bin and the block's columns): copy them over data/, then make walls.gz and lows.gz again (--oldwalls --walls=make, --walls=lows), for those go by the boxes' numbers.
/// Roads that go over the edge are whole in both maps and the same outside, so they're taken whole from the new one
public static partial class Packer
{
    public const double Dx0 = 23680, Dy1 = -28160; public static bool InDerry(double x, double y) => x >= Dx0 && y < Dy1;
    static void JoinDerry(string old, string to, Dictionary<int, byte[]> done, Raw w, Func<int, int> mat, Action<string> say)
    {
        var v = Open(old + "/base.gz"); var J = JsonNode.Parse(v.J.GetRawText()).AsObject(); var W = JsonNode.Parse(w.J.GetRawText()).AsObject(); var d = new MemoryStream(); double X0 = (double)J["box"][0], Y0 = (double)J["box"][1], wx = (double)W["box"][0]; int di = (int)Math.Round((wx - X0) / 2560); if ((double)W["box"][1] != Y0 || X0 + di * 2560 != wx) throw new Exception("the squares don't lie on the old ones");
        // the squares: each column's file again, with the block's own rows new and the rest of it the same bytes
        {
            using var r = new BinaryReader(File.OpenRead(old + "/valley/index.bin")); int NX = r.ReadInt32(), NY = r.ReadInt32(), no = 0, lost = 0; var ix = new (int at, int n)[NX * NY]; for (int i = 0; i < ix.Length; i++) ix[i] = (r.ReadInt32(), r.ReadInt32());
            for (int c = 0; c < NX; c++) { if (!InDerry(X0 + (c + .5) * 2560, Y0 + 1)) continue; var was = File.ReadAllBytes($"{old}/valley/{c:00}.bin"); using var f = File.Create($"{to}/valley/{c:00}.bin"); for (int j = 0; j < NY; j++) { var (at, n) = ix[c * NY + j]; if (at < 0) throw new Exception("a square of the north in the block"); byte[] b = null; if (InDerry(X0 + (c + .5) * 2560, Y0 + (j + .5) * 2560)) { if (done.TryGetValue((c - di) * 256 + j, out b)) no++; else if (n > 0) lost++; } else if (n > 0) b = was.AsSpan(at, n).ToArray(); if (b == null) { ix[c * NY + j] = (0, 0); continue; } ix[c * NY + j] = ((int)f.Position, b.Length); f.Write(b); } }
            using var o = new BinaryWriter(File.Create(to + "/valley/index.bin")); o.Write(NX); o.Write(NY); foreach (var q in ix) { o.Write(q.at); o.Write(q.n); } say($"{no} squares of Derry"); if (lost > 0) throw new Exception($"{lost} squares of the block are missing from the folder");
        }
        void Pad() { while (d.Length % 4 != 0) d.WriteByte(0); } JsonObject Put(float[] a) { Pad(); var o = new JsonObject { ["at"] = d.Length, ["n"] = a.Length, ["t"] = "f32" }; d.Write(MemoryMarshal.AsBytes(a.AsSpan())); return o; } float[] Get(Raw r, JsonNode e) => MemoryMarshal.Cast<byte, float>(r.All.AsSpan(r.B0 + (int)e["at"], (int)e["n"] * 4)).ToArray();
        void Take(JsonNode n, Raw r) { if (n is JsonArray a) { if (a.Count > 0 && a[0] is JsonValue) return; foreach (var q in a) if (q != null) Take(q, r); } else if (n is JsonObject o) { if (o["at"] is JsonValue at && o["n"] is JsonValue c && o["t"] is JsonValue t && t.TryGetValue<string>(out var ty)) { Pad(); long p = d.Length; d.Write(r.All, r.B0 + (int)at, (int)c * Size(ty)); o["at"] = p; return; } foreach (var q in o) if (q.Value != null) Take(q.Value, r); } }
        // how high the ground is. (Along the edge itself both maps should say the same)
        {
            float[] a = Get(v, J["ground"]["h"]), b = Get(w, W["ground"]["h"]); int an = (int)J["ground"]["nx"], bn = (int)W["ground"]["nx"], i0 = (int)((Dx0 - X0) / 80), j1 = (int)((Dy1 - Y0) / 80), n = 0, moved = 0; double most = 0, mx = 0, my = 0, all = 0, inner = 0; var far = new List<(double e, double x, double y)>();
            for (int j = 0; j <= j1; j++) for (int i = i0; i < an; i++) { float q = b[j * bn + i - di * 32], e = Math.Abs(q - a[j * an + i]); if (i == i0 || j == j1) { n++; all += e; if (e > most) { most = e; mx = X0 + i * 80; my = Y0 + j * 80; } continue; } if (e > 1) moved++; if (e > 40) far.Add((e, X0 + i * 80, Y0 + j * 80)); inner = Math.Max(inner, e); a[j * an + i] = q; }
            J["ground"]["h"] = Put(a); say($"the ground at the edge differs by {most:0.00} units at most (at {mx:0}, {my:0}), {all / n:0.000} on the whole; inside, {moved} points moved, by {inner:0.0} at most"); far.Sort((p, q) => q.e.CompareTo(p.e)); say($"  over 40 in {far.Count}: " + string.Join("; ", far.GetRange(0, Math.Min(14, far.Count)).ConvertAll(q => $"{q.e:0} at {q.x:0},{q.y:0}")));
        }
        // a list with the block's part of it taken out and the new map's put at the end; the rest keeps its order
        void Swap(string k, Func<JsonNode, bool> mine) { var l = new JsonArray(); int gone = 0, no = 0; foreach (var q in J[k].AsArray()) if (mine(q)) gone++; else l.Add(q.DeepClone()); foreach (var q in W[k].AsArray()) if (mine(q)) { l.Add(q.DeepClone()); no++; } J[k] = l; say($"{k}: {gone} taken out, {no} put in"); }
        static bool Any(double[] p) { for (int i = 0; i + 1 < p.Length; i += 2) if (InDerry(p[i], p[i + 1])) return true; return false; }
        Swap("side", q => Any(Nums(q[5]))); Swap("bridges", q => { var p = Nums(q[6]); int m = p.Length / 4 * 2; return InDerry(p[m], p[m + 1]); }); Swap("boxes", q => InDerry((double)q[0], (double)q[1]));
        // footpaths, burns, land and water don't go by the roads' widths: only make sure of it
        foreach (var k in new[] { "paths", "land", "water", "burns" }) { int Mine(JsonNode l) { int n = 0; foreach (var q in l.AsArray()) { var p = k == "water" ? Nums(q["p"]) : k == "burns" ? Nums(q) : Nums(q[1]); double s = k is "paths" or "burns" ? 7.5 : 1; if (InDerry(p[0] * s, p[1] * s)) n++; } return n; } int a = Mine(J[k]), b = Mine(W[k]); say($"{k}: {a} in the block, {b} in the new one{(a == b ? "" : " (the old ones are kept)")}"); }
        // the traffic's points. Outside the block they're the same in both, and that's how the two are tied together; but on a road over the edge they're set out afresh from its last junction, so there it's back to the first that both maps have
        {
            var N = J["nodes"].AsArray(); var M = W["nodes"].AsArray(); (long, long) K(JsonNode q) => ((long)Math.Round((double)q[0] * 20), (long)Math.Round((double)q[1] * 20)); bool In(JsonNode q) => InDerry((double)q[0], (double)q[1]);
            Dictionary<(long, long), int> By(JsonArray a) { var o = new Dictionary<(long, long), int>(); for (int i = 0; i < a.Count; i++) o[K(a[i])] = i; return o; } int Twin(Dictionary<(long, long), int> o, JsonNode q) { var (x, y) = K(q); for (int a = -1; a < 2; a++) for (int b = -1; b < 2; b++) if (o.TryGetValue((x + a, y + b), out int e)) return e; return -1; }
            var nBy = By(N); var mBy = By(M); bool[] Mine(JsonArray a, Dictionary<(long, long), int> other) { var on = new bool[a.Count]; var q = new Queue<int>(); for (int i = 0; i < on.Length; i++) if (In(a[i])) { on[i] = true; q.Enqueue(i); } while (q.Count > 0) foreach (var t in a[q.Dequeue()][4].AsArray()) { int j = (int)t; if (!on[j] && Twin(other, a[j]) < 0) { on[j] = true; q.Enqueue(j); } } return on; }
            var nm = Mine(N, mBy); var mm = Mine(M, nBy); int over = 0; double off = 0; for (int i = 0; i < nm.Length; i++) if (nm[i] && !In(N[i])) { over++; off = Math.Max(off, Math.Max(Dx0 - (double)N[i][0], (double)N[i][1] - Dy1)); }
            var no = new int[N.Count]; var l = new JsonArray(); for (int i = 0; i < no.Length; i++) if (nm[i]) no[i] = -1; else { no[i] = l.Count; l.Add(N[i].DeepClone()); } int kept = l.Count;
            for (int i = 0; i < no.Length; i++) if (no[i] >= 0) { var a = new JsonArray(); foreach (var t in N[i][4].AsArray()) if (no[(int)t] >= 0) a.Add(no[(int)t]); l[no[i]][4] = a; }
            var mo = new int[M.Count]; for (int i = 0; i < mo.Length; i++) if (mm[i]) { mo[i] = l.Count; l.Add(M[i].DeepClone()); } else { int e = Twin(nBy, M[i]); mo[i] = e < 0 ? -1 : no[e]; }
            int ties = 0; for (int i = 0; i < mo.Length; i++) if (mm[i]) { var a = new JsonArray(); foreach (var t in M[i][4].AsArray()) { if (mo[(int)t] < 0) throw new Exception($"a road out of Derry has nothing to meet at {M[(int)t][0]}, {M[(int)t][1]}"); a.Add(mo[(int)t]); } l[mo[i]][4] = a; } else if (mo[i] >= 0) foreach (var t in M[i][4].AsArray()) if (mm[(int)t]) { l[mo[i]][4].AsArray().Add(mo[(int)t]); ties++; }
            J["nodes"] = l; say($"traffic's points: {N.Count - kept} taken out ({over} of them outside the block, by {off:0} at most), {l.Count - kept} put in, {ties} ties over the edge");
        }
        { float[] a = Get(v, J["trees"]["t"]), b = Get(w, W["trees"]["t"]); var t = new List<float>(); void From(float[] f, bool mine) { for (int i = 0; i < f.Length; i += 10) if (InDerry(f[i], f[i + 2]) == mine) t.AddRange(f[i..(i + 10)]); } From(a, false); int n0 = t.Count; From(b, true); J["trees"]["t"] = Put(t.ToArray()); J["trees"]["n"] = t.Count / 10; say($"trees: {(a.Length - n0) / 10} taken out, {(t.Count - n0) / 10} put in"); }
        {
            var bigs = new JsonArray(); int gone = 0, no = 0; foreach (var b in J["big"].AsArray()) { if (InDerry((double)b["o"][0], (double)b["o"][2])) { gone++; continue; } var o = b.DeepClone(); Take(o, v); bigs.Add(o); } foreach (var b in W["big"].AsArray()) if (InDerry((double)b["o"][0], (double)b["o"][2])) { var o = b.DeepClone(); o["mat"] = mat((int)b["mat"]); Take(o, w); bigs.Add(o); no++; } J["big"] = bigs; say($"big shapes: {gone} taken out, {no} put in");
            var l = new JsonArray(); foreach (var (src, r, mine) in new[] { (J["many"].AsArray(), v, false), (W["many"].AsArray(), w, true) }) foreach (var g in src) { var m = Get(r, g["m"]); var on = new List<int>(); int n = (int)g["n"]; for (int i = 0; i < n; i++) if (InDerry(m[i * 12 + 3], m[i * 12 + 11]) == mine) on.Add(i); if (on.Count == 0) continue; var o = g.DeepClone().AsObject(); foreach (var k in new[] { "part", "pos", "nor" }) Take(o[k], r); foreach (var (k, s) in new[] { ("m", 12), ("aWall", 4), ("aRoof", 4), ("aMore", 4) }) { var a = Get(r, g[k]); var c = new float[on.Count * s]; for (int i = 0; i < on.Count; i++) Array.Copy(a, on[i] * s, c, i * s, s); o[k] = Put(c); } o["n"] = on.Count; if (o["idx"] is JsonObject ie) Take(ie, r); l.Add(o); } J["many"] = l;
        }
        foreach (var k in new[] { "grass", "kept", "sky", "light" }) Take(J[k], v); foreach (var p in J["trees"].AsObject()) if (p.Key != "t" && p.Value != null) Take(p.Value, v);
        int f0 = (int)J["fields"], f1 = (int)J["fieldsFar"]; J["fields"] = mat((int)W["fields"]); J["fieldsFar"] = mat((int)W["fieldsFar"]); say($"the fields' look: {f0} and {f1}, now {J["fields"]} and {J["fieldsFar"]}"); Write(to + "/base.gz", J, d);
    }
}
