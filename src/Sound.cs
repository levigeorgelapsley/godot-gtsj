using Godot;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

/// Everything heard. The browser game's sound/sound.js, with the sums its browser did for it done here: recordings (data/sound.gz) and made-up noises mixed on a thread of their own, a few hundredths of a second ahead, so a slow frame can't be heard.
/// The game says what it wants (Play, Synth, the fields of Engine and Bed) and never waits for it. What the numbers should be is in Noise.cs
public class Sound
{
    public class Clip { public float[] D; public float Rate; }
    /// a steady loop for each of a few engine speeds, faded across and nudged to the pitch in between
    public class Engine { public (float f, Clip c)[] Steps; public double[] At; public float[] G; public volatile float F = 30, In = 1, Tone = 1200, Vol, Pan; public volatile bool Gone; internal float f, input = 1, tone = 1200, vol, pan; internal Two lp; public bool Quiet => vol < 1e-4f; }
    public class Bed { public Clip C; public volatile float Vol, Rate = 1; public float Slow = .08f; internal float vol, rate = 1; internal double at; }
    class Shot { public Clip C; public double At, Step; public int Wait; public float L, R, K = 1, y1, y2; public int Kind, N, Of; public float F0, F1, G, Phase; public Two Fl; }
    /// a filter with two poles
    internal struct Two
    {
        float b0, b1, b2, a1, a2, x1, x2, y1, y2;
        public void Low(float f, float q, float sr) { f = Math.Clamp(f, 20, sr * .45f); float w = Mathf.Tau * f / sr, c = MathF.Cos(w), al = MathF.Sin(w) / (2 * q), a0 = 1 + al; b1 = (1 - c) / a0; b0 = b2 = b1 / 2; a1 = -2 * c / a0; a2 = (1 - al) / a0; }
        public void Band(float f, float q, float sr) { f = Math.Clamp(f, 20, sr * .45f); float w = Mathf.Tau * f / sr, c = MathF.Cos(w), al = MathF.Sin(w) / (2 * q), a0 = 1 + al; b0 = al / a0; b1 = 0; b2 = -b0; a1 = -2 * c / a0; a2 = (1 - al) / a0; }
        public float Go(float x) { float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2; if (!(MathF.Abs(y) < 1e4f)) y = 0; x2 = x1; x1 = x; y2 = y1; y1 = MathF.Abs(y) < 1e-15f ? 0 : y; return y; }
    }
    const int B = 64; public readonly float SR; readonly Dictionary<string, Clip> clips = new(); readonly Dictionary<string, List<string>> kinds = new(); readonly Dictionary<string, double> last = new(); readonly Dictionary<string, string> lastOf = new(); readonly Random rnd = new(5), hiss = new(9); readonly ConcurrentQueue<Shot> add = new(); readonly List<Shot> shots = new(); volatile Engine[] engines = Array.Empty<Engine>(); public readonly Dictionary<string, Bed> Beds = new(); volatile Bed[] beds = Array.Empty<Bed>();
    public volatile bool Ready, Begun; public volatile float Volume = .62f, Cars = 1; public string Trouble = ""; float volume, cars; float env; readonly float[] l = new float[B], r = new float[B], one = new float[B]; static readonly float[] Bend = Curve(); static float[] Curve() { var c = new float[1026]; for (int i = 0; i < 1026; i++) { float x = i / 512f - 1; c[i] = MathF.Tanh(2.2f * x + .18f) - MathF.Tanh(.18f); } return c; }
    AudioStreamPlayer player; AudioStreamGenerator gen; AudioStreamGeneratorPlayback back; Thread thread; volatile bool stop; public long Mixed; public double MixMs; public float Peak; public int Held;

    public Sound(Node on, bool alone)
    {
        SR = AudioServer.GetMixRate(); var p = Pack.Open("sound.gz"); extra = Godot.FileAccess.GetFileAsBytes("res://data/hits.gz"); if (extra.Length == 0) extra = null; var th = new Thread(() => { try { Load(p); } catch (Exception e) { Trouble = e.ToString(); } }) { IsBackground = true, Name = "sound" };
        if (!alone) { th.Start(); th.Join(); return; }
        gen = new AudioStreamGenerator { MixRateMode = AudioStreamGenerator.AudioStreamGeneratorMixRate.Custom, MixRate = SR, BufferLength = .09f }; player = new AudioStreamPlayer { Stream = gen }; on.AddChild(player); player.Play(); back = (AudioStreamGeneratorPlayback)player.GetStreamPlayback(); th.Start(); thread = new Thread(Run) { IsBackground = true, Name = "mixing", Priority = ThreadPriority.AboveNormal }; thread.Start();
    }
    byte[] extra; void Load(Pack p)
    {
        var files = new Dictionary<string, (float[] d, float off)>(); float mark = Pack.F(p.J, "mark");
        foreach (var f in p.J.GetProperty("files").EnumerateObject())
        {
            using var mp3 = new AudioStreamMP3 { Data = p.Bytes(f.Value) }; using var play = mp3.InstantiatePlayback(); int n = (int)(mp3.GetLength() * SR); var d = new float[n + 4]; play.Start(); int at = 0; while (at < n) { var q = play.MixAudio(1, Math.Min(16384, n - at)); if (q.Length == 0) break; foreach (var v in q) d[at++] = (v.X + v.Y) / 2; } play.Stop(); GC.KeepAlive(mp3); GC.KeepAlive(play);
            int top = 0; for (int i = 0; i < SR * .35f && i < n; i++) if (MathF.Abs(d[i]) > MathF.Abs(d[top])) top = i; files[f.Name] = (d, top / SR - mark);   // (each file starts with a click, which says how far the reading has shifted it)
        }
        foreach (var c in p.J.GetProperty("clips").EnumerateObject()) { var (d, off) = files[c.Value[0].GetString()]; int a = Math.Max(0, (int)((c.Value[1].GetSingle() + off) * SR)), n = (int)(c.Value[2].GetSingle() * SR); var q = new float[n]; Array.Copy(d, a, q, 0, Math.Min(n, d.Length - a)); if (c.Name.StartsWith("e_") || c.Name.StartsWith("L_")) Join(d, a, q); clips[c.Name] = new Clip { D = q }; string k = c.Name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); if (!k.StartsWith("e_")) { if (!kinds.TryGetValue(k, out var l)) kinds[k] = l = new(); l.Add(c.Name); } }
        if (extra != null) foreach (var (name, d) in SoundPack.Open(extra, SR)) { clips[name] = new Clip { D = d, Rate = SR }; string k = name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); if (!kinds.TryGetValue(k, out var l)) kinds[k] = l = new(); l.Add(name); } extra = null;
        foreach (var (name, d) in Squelch.Make(SR)) { clips[name] = new Clip { D = d, Rate = SR }; string k = name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); if (!kinds.TryGetValue(k, out var l)) kinds[k] = l = new(); l.Add(name); }
        
        var b = new List<Bed>(); foreach (string s in new[] { "skid", "road", "grass", "air", "roar", "sea", "wind" }) { var q = new Bed { C = clips["L_" + s] }; Beds[s] = q; b.Add(q); } beds = b.ToArray(); p.Drop(); Ready = true;
    }
    // the end of a loop is run into what came just before its start, so there is no click where it goes round
    void Join(float[] d, int a, float[] q) { int m = Math.Min(a, (int)(SR * .012f)); double x = 0, y = 0; for (int i = 0; i < m; i++) { x += Math.Abs(d[a - m + i]); y += Math.Abs(q[i]); } if (x < y * .5) return; for (int i = 0; i < m; i++) { float k = (i + 1f) / m; int j = q.Length - m + i; q[j] += (d[a - m + i] - q[j]) * k; } }
    public IEnumerable<(string name, float[] d)> Clips() { foreach (var c in clips) yield return (c.Key, c.Value.D); }

    // ---------------------------------------------------------------- asked for by the game
    // how loud each one-off is, and how much its pitch may wander so no two are the same
    static readonly Dictionary<string, (float g, float w)> Loud = new() { ["crash"] = (.95f, .12f), ["bump"] = (.6f, .14f), ["scrape"] = (.42f, .12f), ["pothole"] = (.8f, .1f), ["thud"] = (.8f, .12f), ["scream"] = (.62f, .04f), ["straw"] = (.7f, .1f), ["splash"] = (.95f, .06f), ["paper"] = (.5f, 0), ["valve"] = (.4f, .05f), ["tick"] = (.22f, 0), ["ok"] = (.3f, 0), ["sheep"] = (.5f, .1f), ["cow"] = (.85f, .08f), ["gull"] = (.4f, .05f), ["bird"] = (.3f, .04f), ["horn_polo"] = (.55f, 0), ["horn_van"] = (.5f, 0), ["horn_big"] = (.6f, 0),
        ["squelch"] = (.8f, .16f), ["splat"] = (.6f, .2f), ["rip"] = (.9f, .1f), ["gurgle"] = (.5f, .1f), ["spurt"] = (.45f, .12f), ["squish"] = (.3f, .18f), ["glass"] = (.6f, .1f), ["tinkle"] = (.4f, .12f), ["flop"] = (.8f, .12f), ["bone"] = (.55f, .15f), ["punch"] = (.8f, .12f), ["slap"] = (.55f, .15f), ["latch"] = (.4f, .06f), ["door"] = (.7f, .06f), ["clang"] = (.5f, .12f), ["pistol"] = (.8f, .05f), ["shotgun"] = (1, .05f), ["rattle"] = (.7f, .06f), ["rifle"] = (.85f, .05f), ["blast"] = (1, .08f),
        ["oofa"] = (.6f, .03f), ["oofb"] = (.6f, .03f), ["oofc"] = (.6f, .03f), ["oofd"] = (.6f, .03f), ["oofw"] = (.5f, .03f), ["aaha"] = (.7f, .03f), ["aahb"] = (.7f, .03f), ["aahc"] = (.7f, .03f), ["aahd"] = (.7f, .03f), ["aahw"] = (.55f, .03f) };
    /// the kinds that are asked for and aren't there (for the tests)
    public List<string> Missing() { var l = new List<string>(); foreach (var k in Loud.Keys) if (!kinds.ContainsKey(k)) l.Add(k); return l; }
    public readonly Dictionary<string, int> Played = new(); void Tell(string k) { Played.TryGetValue(k, out int n); Played[k] = n + 1; }
    /// a recording, once: a random one of its kind, never the same twice running. gap: not if there was one that short a while ago (by `now`); far: 0 to 1, dulls it
    public void Play(string kind, double now, float g = 1, float rate = 1, float pan = 0, float far = 0, double wait = 0, double gap = 0)
    {
        if (!Ready || g < .01f || !kinds.TryGetValue(kind, out var all) || add.Count > 60) return; if (gap > 0 && last.TryGetValue(kind, out double was) && now - was < gap && now >= was) return; string n = all[rnd.Next(all.Count)]; if (all.Count > 1 && lastOf.GetValueOrDefault(kind) == n) n = all[(all.IndexOf(n) + 1) % all.Count]; last[kind] = now; lastOf[kind] = n; Tell(kind);
        var (loud, w) = Loud.GetValueOrDefault(kind, (.5f, 0)); g *= loud; var (L, R) = Sides(pan); add.Enqueue(new Shot { C = clips[n], Step = rate * (1 + (rnd.NextDouble() * 2 - 1) * w), L = L * g, R = R * g, Wait = (int)(wait * SR), K = far > .05f ? 1 - MathF.Exp(-Mathf.Tau * 16000 * MathF.Pow(.08f, Math.Min(1, far)) / SR) : 1 });
    }
    static (float, float) Sides(float pan) { if (pan == 0) return (1, 1); float a = (Math.Clamp(pan, -1, 1) + 1) * Mathf.Pi / 4; return (MathF.Cos(a), MathF.Sin(a)); }
    public enum Wave { Sine, Saw, Square, Hiss, Band }
    /// a made-up noise sliding from one pitch to another as it dies away. Hiss and Band are noise through a filter there
    public void Synth(Wave k, float f0, float f1, float s, float g, float pan = 0, double wait = 0) { if (g < .002f || add.Count > 60) return; Tell("synth"); var (L, R) = Sides(pan); add.Enqueue(new Shot { Kind = 1 + (int)k, F0 = f0, F1 = f1, Of = Math.Max(1, (int)(s * SR)), G = g, L = L, R = R, Wait = (int)(wait * SR) }); }
    public Engine Start(string bank) { var l = new List<(float, Clip)>(); foreach (var (n, c) in clips) if (n.StartsWith("e_" + bank + "_")) l.Add((float.Parse(n[(n.LastIndexOf('_') + 1)..]), c)); l.Sort((a, b) => a.Item1.CompareTo(b.Item1)); var e = new Engine { Steps = l.ToArray(), At = new double[l.Count], G = new float[l.Count] }; for (int i = 0; i < l.Count; i++) e.At[i] = rnd.NextDouble() * l[i].Item2.D.Length * .6; var q = new List<Engine>(engines); q.RemoveAll(o => o.Gone && o.Quiet); q.Add(e); engines = q.ToArray(); return e; }

    /// one loop of our own, that goes round at the speed F (1: as it was made)
    public Engine Start(float[] loop) { var c = new Clip { D = loop }; var e = new Engine { Steps = new[] { (1f, c), (1e6f, c) }, At = new double[2], G = new float[2], F = 1 }; var q = new List<Engine>(engines); q.RemoveAll(o => o.Gone && o.Quiet); q.Add(e); engines = q.ToArray(); return e; }

    // ---------------------------------------------------------------- the mixing
    static float To(float v, float want, float s, float dt) => v + (want - v) * (1 - MathF.Exp(-dt / s));
    static float Read(float[] d, double at) { int i = (int)at; float u = (float)(at - i), a = d[i]; return a + (d[i + 1 < d.Length ? i + 1 : 0] - a) * u; }
    void Block()
    {
        Array.Clear(l); Array.Clear(r); float dt = B / SR; float c0 = cars; cars = To(cars, Cars, .08f, dt); while (add.TryDequeue(out var s)) { if (shots.Count > 48) shots.RemoveAt(0); shots.Add(s); }
        foreach (var e in engines)
        {
            float want = e.Gone ? 0 : e.Vol; if (want < 1e-4f && e.vol < 1e-4f) { e.vol = 0; e.f = e.F; continue; } if (e.f <= 0) e.f = e.F; float v0 = e.vol, p0 = e.pan, in0 = e.input; e.f = To(e.f, e.F, .025f, dt); e.input = To(e.input, e.In, .04f, dt); e.tone = To(e.tone, e.Tone, .05f, dt); e.vol = To(e.vol, want, .04f, dt); e.pan = To(e.pan, e.Pan, .06f, dt); e.lp.Low(e.tone, 1.047f, SR); Array.Clear(one);
            var S = e.Steps; int k = 0; while (k < S.Length - 2 && e.f > S[k + 1].f) k++; float u = Math.Clamp(MathF.Log(e.f / S[k].f) / MathF.Log(S[k + 1].f / S[k].f), 0, 1);
            for (int i = 0; i < S.Length; i++) { float w = i == k ? MathF.Cos(u * Mathf.Pi / 2) : i == k + 1 ? MathF.Sin(u * Mathf.Pi / 2) : 0, g = e.G[i]; if (w == 0 && g < 1e-3f) { e.G[i] = 0; continue; } float g1 = To(g, w, .025f, dt), dg = (g1 - g) / B; var d = S[i].c.D; double at = e.At[i], st = e.f / S[i].f; for (int n = 0; n < B; n++) { one[n] += Read(d, at) * g; g += dg; if ((at += st) >= d.Length) at -= d.Length; } e.At[i] = at; e.G[i] = g1; }
            var (L0, R0) = Pan(p0); var (L1, R1) = Pan(e.pan); L0 *= v0 * c0; R0 *= v0 * c0; L1 *= e.vol * cars; R1 *= e.vol * cars; for (int n = 0; n < B; n++) { float q = n / (float)B, x = Math.Clamp((one[n] * (in0 + (e.input - in0) * q) + 1) * 512, 0, 1024); int j = (int)x; x = e.lp.Go(Bend[j] + (Bend[j + 1] - Bend[j]) * (x - j)); l[n] += x * (L0 + (L1 - L0) * q); r[n] += x * (R0 + (R1 - R0) * q); }
        }
        foreach (var b in beds) { float v = b.vol, w = b.Vol; if (v < 1e-4f && w < 1e-4f) { b.vol = 0; continue; } b.vol = To(v, w, b.Slow, dt); b.rate = To(b.rate, b.Rate, .08f, dt); float dv = (b.vol * cars - v * c0) / B; v *= c0; var d = b.C.D; for (int n = 0; n < B; n++) { float x = Read(d, b.at) * v; v += dv; l[n] += x; r[n] += x; if ((b.at += b.rate) >= d.Length) b.at -= d.Length; } }
        for (int k = shots.Count - 1; k >= 0; k--) { var s = shots[k]; if (s.Wait >= B) { s.Wait -= B; continue; } int n0 = s.Wait; s.Wait = 0; if (s.Kind == 0 ? !One(s, n0) : !Made(s, n0)) shots.RemoveAt(k); }
        // a gentle limiter over the lot, so a pile-up doesn't crackle; it gives back a little of what it takes
        float vol0 = volume; volume = To(volume, Volume, .05f, dt); float up = 1 - MathF.Exp(-1 / (.003f * SR)), dn = 1 - MathF.Exp(-1 / (.18f * SR)); for (int n = 0; n < B; n++) { float a = Math.Max(MathF.Abs(l[n]), MathF.Abs(r[n])); env += (a - env) * (a > env ? up : dn); float g = 1.32f; if (env > .355f) { float x = 20 * MathF.Log10(env) + 9, y = x < 9 ? x - .4375f * x * x / 9 : 5.0625f + (x - 9) / 8; g *= MathF.Pow(10, (y - x) / 20); } g *= vol0 + (volume - vol0) * n / B; l[n] = Soft(l[n] * g); r[n] = Soft(r[n] * g); Peak = Math.Max(Peak, Math.Max(MathF.Abs(l[n]), MathF.Abs(r[n]))); }
        static (float, float) Pan(float p) { float a = (Math.Clamp(p, -1, 1) + 1) * Mathf.Pi / 4; return (MathF.Cos(a), MathF.Sin(a)); }
        float Soft(float x) { float a = MathF.Abs(x); if (a <= .8f) return x; Held++; return MathF.Sign(x) * (.8f + .19f * MathF.Tanh((a - .8f) / .19f)); }
    }
    bool One(Shot s, int n0) { var d = s.C.D; for (int n = n0; n < B; n++) { if (s.At >= d.Length - 1) return false; float x = Read(d, s.At); s.At += s.Step; if (s.K < 1) { s.y1 += (x - s.y1) * s.K; s.y2 += (s.y1 - s.y2) * s.K; x = s.y2; } l[n] += x * s.L; r[n] += x * s.R; } return true; }
    bool Made(Shot s, int n0)
    {
        var k = (Wave)(s.Kind - 1); float f = s.F0 * MathF.Pow(s.F1 / s.F0, Math.Min(1, s.N / (float)s.Of)), rise = Math.Min(.01f * SR, s.Of / 4f), fall = MathF.Pow(1e-4f / s.G, 1 / Math.Max(1, s.Of - rise)), g = s.N < rise ? s.G * s.N / rise : s.G * MathF.Pow(fall, s.N - rise); if (k == Wave.Hiss) s.Fl.Low(f, 1.12f, SR); else if (k == Wave.Band) s.Fl.Band(f, 1, SR);
        for (int n = n0; n < B; n++) { if (s.N >= s.Of) return false; float x; if (k >= Wave.Hiss) x = s.Fl.Go(hiss.NextSingle() * 2 - 1); else { s.Phase = (s.Phase + f / SR) % 1; x = k == Wave.Sine ? MathF.Sin(s.Phase * Mathf.Tau) : k == Wave.Saw ? s.Phase * 2 - 1 : s.Phase < .5f ? 1 : -1; } l[n] += x * g * s.L; r[n] += x * g * s.R; if (++s.N < rise) g += s.G / rise; else g *= fall; } return true;
    }
    /// so many more, straight away and not on the thread (for the tests)
    public void Mix(List<Vector2> to, int blocks) { for (int i = 0; i < blocks; i++) { Block(); for (int n = 0; n < B; n++) to.Add(new(l[n], r[n])); } }

    void Run()
    {
        try
        {
            const int K = 4; var buf = new Vector2[B * K]; int room = 0; while (!stop && !(Ready && Begun) && Trouble == "") Thread.Sleep(5); if (Trouble != "") return; room = back.GetFramesAvailable(); for (int i = 0; i < B; i++) l[i] = r[i] = 0; int ahead = (int)Math.Min(room - buf.Length, SR * .055f); var w = new System.Diagnostics.Stopwatch();
            while (!stop) { if (room - back.GetFramesAvailable() >= ahead) { Thread.Sleep(3); continue; } w.Restart(); for (int k = 0; k < K; k++) { Block(); for (int n = 0; n < B; n++) buf[k * B + n] = new(l[n], r[n]); } MixMs += w.Elapsed.TotalMilliseconds; Mixed += buf.Length; int left = room - back.GetFramesAvailable(); if (Mixed > SR / 5) Low = Math.Min(Low, left); else before = back.GetSkips(); back.PushBuffer(buf); }
        }
        catch (Exception e) { Trouble = e.ToString(); }
    }
    /// how often the card wanted more than there was
    public int Skips => (back?.GetSkips() ?? 0) - before; int before; public int Low = 1 << 20;
    public void Stop() { stop = true; thread?.Join(500); thread = null; if (player != null && GodotObject.IsInstanceValid(player)) player.Stop(); }
}
