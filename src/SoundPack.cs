using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

/// Recordings from elsewhere, made ready for the game: data/hits.gz. --hits=LIST.txt reads a list (name, file, and if wanted from, to, loudness), trims off the silence, brings each to the same loudness, and writes them all down as one file. What isn't in the list isn't in the game; where each is from is in SOUND-CREDITS.md
/// --hits=look:FOLDER only measures what's there: how long, how loud, how high, how sharp it starts
public static class SoundPack
{
    public const int Rate = 32000;
    static (float[] d, int sr) Read(string file)
    {
        var b = File.ReadAllBytes(file); AudioStream s = Path.GetExtension(file).ToLower() switch { ".ogg" => AudioStreamOggVorbis.LoadFromBuffer(b), ".mp3" => new AudioStreamMP3 { Data = b }, _ => AudioStreamWav.LoadFromBuffer(b, new Godot.Collections.Dictionary()) }; int sr = (int)AudioServer.GetMixRate(), n = (int)(s.GetLength() * sr), at = 0; var d = new float[n]; var p = s.InstantiatePlayback(); p.Start();
        while (at < n) { var q = p.MixAudio(1, Math.Min(8192, n - at)); if (q.Length == 0) break; foreach (var v in q) d[at++] = (v.X + v.Y) / 2; } p.Stop(); GC.KeepAlive(s); GC.KeepAlive(p); return (d, sr);
    }
    static float[] Cut(float[] d, int sr, double from, double to, float loud)
    {
        int a = Math.Clamp((int)(from * sr), 0, d.Length), b = to > 0 ? Math.Min(d.Length, (int)(to * sr)) : d.Length; float top = 0; for (int i = a; i < b; i++) top = Math.Max(top, Math.Abs(d[i])); while (a < b && Math.Abs(d[a]) < top * .03f) a++; while (b > a && Math.Abs(d[b - 1]) < top * .012f) b--; a = Math.Max(0, a - sr / 500);
        int m = (int)((long)(b - a) * Rate / sr); var o = new float[Math.Max(1, m)]; double st = (double)sr / Rate; float lp = 0, k = sr > Rate ? .75f : 1; int j = a; for (int i = 0; i < m; i++) { double at = a + i * st; while (j <= at && j < d.Length) lp += (d[j++] - lp) * k; o[i] = lp; }
        // as loud as it is at its loudest tenth of a second, not at its one sharpest point
        int w = Rate / 10; double best = 0, sum = 0; for (int i = 0; i < m; i++) { sum += o[i] * o[i]; if (i >= w) sum -= o[i - w] * o[i - w]; best = Math.Max(best, sum); } float rms = (float)Math.Sqrt(best / Math.Min(w, Math.Max(1, m))), g = rms > 1e-5f ? loud / rms : 0, pk = 0; for (int i = 0; i < m; i++) pk = Math.Max(pk, Math.Abs(o[i])); if (pk * g > .98f) g = .98f / pk;
        int fin = Math.Min(m / 4, Rate / 40); for (int i = 0; i < m; i++) o[i] *= g * Math.Min(1, (m - i) / (float)Math.Max(1, fin)); return o;
    }
    // several in one recording (a name ending in *): wherever it's quiet for a fifth of a second, that's the end of one
    static List<(double, double)> Split(float[] d, int sr)
    {
        var l = new List<(double, double)>(); int w = sr / 50, from = -1, hush = 0; float top = 0; foreach (float v in d) top = Math.Max(top, Math.Abs(v)); for (int i = 0; i + w < d.Length; i += w) { float m = 0; for (int j = 0; j < w; j++) m = Math.Max(m, Math.Abs(d[i + j])); if (m > top * .05f) { if (from < 0) from = i; hush = 0; } else if (from >= 0 && ++hush > 10) { if (i - from > sr * .4) l.Add((from / (double)sr, i / (double)sr)); from = -1; } } if (from >= 0) l.Add((from / (double)sr, 0)); return l;
    }
    static (double len, double peak, double rise, double high, double pitch, double bursts) Look(float[] d, int sr)
    {
        float top = 0; int pk = 0; for (int i = 0; i < d.Length; i++) if (Math.Abs(d[i]) > top) { top = Math.Abs(d[i]); pk = i; } int a = 0; while (a < d.Length && Math.Abs(d[a]) < top * .05) a++; int b = d.Length - 1; while (b > a && Math.Abs(d[b]) < top * .03) b--; double e = 0, x = 0; for (int i = a + 1; i <= b; i++) { e += d[i] * d[i]; double q = d[i] - d[i - 1]; x += q * q; }
        double high = e > 0 ? Math.Sqrt(x / e) * sr / Math.Tau : 0, pitch = 0, got = .4; int n = Math.Min(sr / 10, (b - a) / 3), c = Math.Clamp(pk - n / 2, 0, Math.Max(0, d.Length - 3 * n)); if (n > sr / 50) { double p0 = 0; for (int i = 0; i < n; i++) p0 += d[c + i] * d[c + i]; for (int lag = sr / 1000; lag < Math.Min(sr / 70, n); lag++) { double s = 0, p1 = 0; for (int i = 0; i < n; i++) { s += d[c + i] * d[c + i + lag]; p1 += d[c + i + lag] * d[c + i + lag]; } s /= Math.Sqrt(p0 * p1) + 1e-9; if (s > got + .03) { got = s; pitch = (double)sr / lag; } } }
        int w = sr / 25, bursts = 0; bool on = false; for (int i = a; i + w < b; i += w) { float m = 0; for (int j = 0; j < w; j++) m = Math.Max(m, Math.Abs(d[i + j])); if (!on && m > top * .3) { on = true; bursts++; } else if (m < top * .06) on = false; } return ((b - a) / (double)sr, top, (pk - a) / (double)sr, high, pitch, bursts);
    }
    public static void Run(string what)
    {
        if (what.StartsWith("look:")) { var all = new List<string>(Directory.GetFiles(what[5..], "*.*", SearchOption.AllDirectories)); all.Sort(StringComparer.OrdinalIgnoreCase); GD.Print("file, seconds, peak, seconds to the peak, how high (Hz), pitch (Hz), bursts"); foreach (var f in all) if (Path.GetExtension(f).ToLower() is ".wav" or ".ogg" or ".mp3" && !Path.GetFileName(f).StartsWith("._")) try { var (d, sr) = Read(f); var q = Look(d, sr); GD.Print($"look {Path.GetFileName(f)}, {q.len:0.00}, {q.peak:0.00}, {q.rise:0.00}, {q.high:0}, {q.pitch:0}, {q.bursts}"); } catch (Exception e) { GD.Print($"look {f}: {e.Message}"); } return; }
        // LIST.txt,FOLDER: where the files in the list are
        string from = what.Split(',')[1], to = ProjectSettings.GlobalizePath("res://data/hits.gz"); int n = 0; double secs = 0; using var ms = new MemoryStream(); using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) foreach (var line in File.ReadAllLines(what.Split(',')[0])) { if (line.Trim() == "" || line[0] == '#') continue; var s = line.Split('|'); double N(int i, double d) => s.Length > i && s[i].Trim() != "" ? double.Parse(s[i], System.Globalization.CultureInfo.InvariantCulture) : d; string f0 = Path.Combine(from, s[1].Trim()); if (!File.Exists(f0)) { var all = Directory.GetFiles(Path.Combine(from, s[1].Trim().Split('/')[0]), Path.GetFileName(f0), SearchOption.AllDirectories); if (all.Length != 1) { GD.PrintErr($"hits: {all.Length} files called {s[1].Trim()}"); continue; } f0 = all[0]; } var (d, sr) = Read(f0); var parts = new List<(double a, double b)> { (N(2, 0), N(3, 0)) }; string name = s[0].Trim(); if (name.EndsWith('*')) { name = name[..^1]; parts = Split(d, sr); }
            for (int k = 0; k < parts.Count; k++) { var o = Cut(d, sr, parts[k].a, parts[k].b, (float)N(4, .3)); w.Write(parts.Count > 1 ? name + (50 + k) : name); w.Write(o.Length); foreach (float v in o) w.Write((short)Math.Clamp(v * 32767, -32767, 32767)); n++; secs += o.Length / (double)Rate; } }
        using (var f = File.Create(to)) using (var z = new GZipStream(f, CompressionLevel.SmallestSize)) { ms.Position = 0; ms.CopyTo(z); } GD.Print($"hits: {n} recordings, {secs:0.0} s, {new FileInfo(to).Length / 1e6:0.0} MB");
    }
    /// for the mixer, at the speed it wants them
    public static IEnumerable<(string name, float[] d)> Open(byte[] raw, float sr)
    {
        using var r = new BinaryReader(new GZipStream(new MemoryStream(raw), CompressionMode.Decompress)); while (true) { string name; try { name = r.ReadString(); } catch (EndOfStreamException) { yield break; } int n = r.ReadInt32(); var b = r.ReadBytes(n * 2); int m = (int)(n * (double)sr / Rate); var d = new float[m + 1]; for (int i = 0; i < m; i++) { double at = i * (double)Rate / sr; int j = (int)at; float u = (float)(at - j), x = BitConverter.ToInt16(b, j * 2), y = j + 1 < n ? BitConverter.ToInt16(b, j * 2 + 2) : 0; d[i] = (x + (y - x) * u) / 32767; } yield return (name, d); }
    }
}
