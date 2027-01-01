using Godot;
using System;
using System.Collections.Generic;

/// What's inside them: the ends of what's been taken off, and what comes out of a belly. Blood.cs is the drops and the stains; person.gdshader has the holes
public partial class Blood
{
    // rings of it, one after another round an axis: at what radius and height, and what colour. f: ring and how far round (0 to 1), and a number that wanders with both
    static void Rings(List<float> P, List<float> N, List<Color> C, List<int> I, int rows, int m, Func<int, float, (float r, float y, Color c)> f, Func<float, float, Vector3> place = null)
    {
        int at = P.Count / 3; var p = new Vector3[(m + 1) * rows]; for (int j = 0; j < rows; j++) for (int i = 0; i <= m; i++) { float a = (i % m) / (float)m; var (r, y, c) = f(j, a); float s = a * Mathf.Tau; p[j * (m + 1) + i] = place != null ? place(r, y) + Vector3.Zero : new Vector3(Mathf.Cos(s) * r, y, Mathf.Sin(s) * r); C.Add(c); }
        for (int j = 0; j < rows; j++) for (int i = 0; i <= m; i++) { int q = i % m; Vector3 A(int jj, int ii) => p[Math.Clamp(jj, 0, rows - 1) * (m + 1) + (ii % m + m) % m]; var n = (A(j, q + 1) - A(j, q - 1)).Cross(A(j + 1, q) - A(j - 1, q)); n = n.LengthSquared() < 1e-12f ? Vector3.Up : -n.Normalized(); var v = p[j * (m + 1) + i]; P.AddRange(new[] { v.X, v.Y, v.Z }); N.AddRange(new[] { n.X, n.Y, n.Z }); }
        for (int j = 0; j + 1 < rows; j++) for (int i = 0; i < m; i++) { int a = at + j * (m + 1) + i, b = a + m + 1; I.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
    }
    // a length of it, bent any way: so thick at each of the points
    static void Tube(List<float> P, List<float> N, List<Color> C, List<int> I, Vector3[] way, Func<float, float> thick, Func<float, float, Color> col, int m = 7)
    {
        int at = P.Count / 3, n = way.Length; var side = Vector3.Right; for (int j = 0; j < n; j++) { float u = j / (n - 1f); var d = (way[Math.Min(n - 1, j + 1)] - way[Math.Max(0, j - 1)]).Normalized(); side = (side - d * side.Dot(d)).Normalized(); if (side.LengthSquared() < .5f) side = (Math.Abs(d.Y) < .9f ? d.Cross(Vector3.Up) : d.Cross(Vector3.Right)).Normalized(); var o = d.Cross(side); for (int i = 0; i <= m; i++) { float a = (i % m) * Mathf.Tau / m; var q = side * Mathf.Cos(a) + o * Mathf.Sin(a); var v = way[j] + q * thick(u); P.AddRange(new[] { v.X, v.Y, v.Z }); N.AddRange(new[] { q.X, q.Y, q.Z }); C.Add(col(u, (i % m) / (float)m)); } }
        for (int j = 0; j + 1 < n; j++) for (int i = 0; i < m; i++) { int a = at + j * (m + 1) + i, b = a + m + 1; I.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
    }
    static readonly Color cFlesh = new(.085f, .0045f, .004f), cDark = new(.022f, .001f, .001f), cFat = new(.3f, .15f, .06f), cBone = new(.5f, .37f, .24f), cMarrow = new(.11f, .012f, .01f), cSinew = new(.36f, .2f, .15f);
    static Color Mixed(Color a, Color b, float k) => a.Lerp(b, Math.Clamp(k, 0, 1));
    /// where something's come off: skin torn round the edge, the fat under it, the muscle in its bundles, and the end of the bone, snapped. neck: a spine and a windpipe, and not the one bone. One across, looking up
    public static ArrayMesh Stump(bool neck = false)
    {
        var P = new List<float>(); var N = new List<float>(); var C = new List<Color>(); var I = new List<int>(); var rnd = new Random(neck ? 9 : 5); const int m = 40; var jag = new float[m]; var fine = new float[16, m]; float w = .5f; for (int i = 0; i < m; i++) { w = Math.Clamp(w + (float)rnd.NextDouble() * .7f - .35f, 0, 1); jag[i] = i > m - 6 ? Mathf.Lerp(w, jag[0], (i - m + 6) / 6f) : w; for (int j = 0; j < 16; j++) fine[j, i] = (float)rnd.NextDouble(); }
        (float r, float y)[] rows = { (.97f, -.55f), (1.05f, -.18f), (1.07f, .05f), (1.0f, .16f), (.93f, .1f), (.86f, .15f), (.74f, .24f), (.58f, .2f), (.42f, .1f), (.24f, .04f), (.01f, .02f) };
        // (each muscle is a lump of its own, pulled back a different length, with the dark between them)
        float Bundle(float a, int k) { float q = a * k + .13f * MathF.Sin(a * 19); return MathF.Abs(MathF.Sin(q * MathF.PI)); }
        Rings(P, N, C, I, rows.Length, m, (j, a) =>
        {
            int i = (int)(a * m + .5f) % m; float u = fine[j, i], t = jag[i], b = Bundle(a, neck ? 9 : 7), r = rows[j].r, y = rows[j].y; if (j is 1 or 2 or 3) { y += (t - .45f) * .42f; r *= 1 + (u - .5f) * .07f; } if (j is 4 or 5) y += (t - .5f) * .26f; if (j is 6 or 7) { y += (b - .6f) * .3f + (u - .5f) * .1f; r *= .94f + .1f * b; } if (j is 8 or 9) y += (u - .5f) * .08f;
            return (r, y, j < 2 ? Mixed(cFlesh, cDark, u) : j is 2 ? Mixed(cDark, cFlesh, u) : j is 3 or 4 ? Mixed(cFat, cFlesh, u > .72f ? .9f : u * .55f) : j is 5 ? Mixed(cFlesh, cFat, u > .8f ? .7f : .12f) : j < 8 ? Mixed(cDark, Mixed(cFlesh, cSinew, u > .9f ? .7f : .1f * u), b) : Mixed(cFlesh, cDark, .4f + u * .5f));
        });
        void Bone(float x, float z, float r, float h, float snap, bool hollow) { int k = 12; var s = new float[k]; for (int i = 0; i < k; i++) s[i] = (float)rnd.NextDouble(); int at = P.Count / 3; Rings(P, N, C, I, 7, k, (j, a) => { int i = (int)(a * k + .5f) % k; float top = h + (s[i] - .5f) * snap + MathF.Max(0, MathF.Cos((a - .2f) * Mathf.Tau)) * snap * .8f; return j switch { 0 => (r * 1.02f, -.1f, cMarrow), 1 => (r, h * .45f, Mixed(cBone, cFlesh, s[i] * .7f)), 2 => (r * (.97f + .06f * s[i]), top, cBone), 3 => (r * .72f, top - .03f, Mixed(cBone, cFat, .3f)), 4 => (r * .6f, top - .16f, cMarrow), 5 => (r * .3f, h * .6f, hollow ? cDark : cMarrow), _ => (.01f, h * .55f, hollow ? cDark : cMarrow) }; }); for (int i = at; i < P.Count / 3; i++) { P[i * 3] += x; P[i * 3 + 2] += z; } }
        if (neck)
        {
            Bone(-.34f, 0, .27f, .46f, .14f, false); for (int i = 0; i < 3; i++) { float a = Mathf.Pi + (i - 1) * .95f; var o = new Vector3(-.34f, .2f, 0); var d = new Vector3(Mathf.Cos(a), .1f, Mathf.Sin(a)); Tube(P, N, C, I, new[] { o + d * .2f, o + d * .34f, o + d * .46f }, u => .1f - u * .05f, (u, a2) => Mixed(cBone, cFlesh, .2f + .3f * u)); }   // (the spine, and the wings of it)
            Rings(P, N, C, I, 6, 14, (j, a) => { float n = fine[j, (int)(a * 13)]; return j switch { 0 => (.25f, 0, cFlesh), 1 => (.25f, .3f + n * .05f, Mixed(cSinew, cFat, .4f)), 2 => (.235f, .36f + n * .07f, cSinew), 3 => (.18f, .33f + n * .05f, Mixed(cSinew, cFlesh, .5f)), 4 => (.17f, .0f, cDark), _ => (.01f, -.05f, cDark) }; }); int from = P.Count / 3 - 6 * 15; for (int i = from; i < P.Count / 3; i++) P[i * 3] += .36f;
            foreach (float z in new[] { -.5f, .5f }) Tube(P, N, C, I, new[] { new Vector3(.12f, .05f, z), new(.14f, .34f, z * 1.04f), new(.2f, .5f, z * 1.16f) }, u => .075f, (u, a) => u > .9f ? cDark : Mixed(cFlesh, cSinew, .35f), 8);   // (the big veins)
        }
        else Bone(.06f, .04f, .25f, .62f, .5f, false);
        // strings and rags of it, hanging off the edge
        for (int s = 0; s < (neck ? 9 : 11); s++) { double a = rnd.NextDouble() * Math.Tau; float q = s % 3 == 0 ? .6f : .98f, l = .3f + (float)rnd.NextDouble() * (s % 3 == 0 ? .75f : .5f), th = s % 3 == 0 ? .035f : .075f; var o = new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a)); var k = new Vector3(o.Z, 0, -o.X) * ((float)rnd.NextDouble() - .5f) * .6f; var way = new Vector3[6]; for (int i = 0; i < 6; i++) { float u = i / 5f; way[i] = o * (q + u * l * .55f) + k * u * l + Vector3.Up * (.12f + u * l * .9f - u * u * l * 1.5f); } bool sinew = s % 3 == 0; Tube(P, N, C, I, way, u => th * (1.1f - u) + .006f, (u, _) => sinew ? Mixed(cSinew, cFlesh, u * .8f) : Mixed(cFlesh, cDark, u), 5); }
        return Make(P, N, C, I);
    }
    /// what comes out of a belly that's been opened: loops of it, one over the other, in the hole they came from. One across, looking up
    public static ArrayMesh Insides()
    {
        var P = new List<float>(); var N = new List<float>(); var C = new List<Color>(); var I = new List<int>(); var rnd = new Random(12); double h() => rnd.NextDouble(); var f = new float[24]; for (int i = 0; i < 24; i++) f[i] = (float)h();
        Rings(P, N, C, I, 5, 24, (j, a) => { float u = f[(int)(a * 23.9f)]; return j switch { 0 => (1.12f + u * .25f, -.08f, cDark), 1 => (1.0f + u * .2f, .1f + u * .12f, Mixed(cFlesh, cDark, u)), 2 => (.88f + u * .1f, .1f + u * .05f, Mixed(cFat, cFlesh, u * .9f)), 3 => (.7f, -.12f, cFlesh), _ => (.01f, -.22f, cDark) }; });
        var way = new List<Vector3>(); const int n = 120; for (int i = 0; i < n; i++) { float u = i / (n - 1f), a = u * 31, r = .5f + .22f * MathF.Sin(u * 47) - .12f * u; way.Add(new Vector3(MathF.Cos(a) * r + .28f * MathF.Sin(u * 9), .02f + .5f * u + .13f * MathF.Sin(u * 71), MathF.Sin(a * .83f) * r + .25f * MathF.Cos(u * 7.3f))); }
        // (and a loop that's got away from the rest)
        var last = way[^1]; for (int i = 1; i < 26; i++) { float u = i / 25f; way.Add(last + new Vector3(u * 1.15f, .18f * MathF.Sin(u * 3.1f) - .62f * u * u, .55f * MathF.Sin(u * 5.2f))); }
        Tube(P, N, C, I, way.ToArray(), u => .145f * (1 + .16f * MathF.Sin(u * 260)), (u, a) => { float k = .5f + .5f * MathF.Sin(u * 130 + a * 6); return Mixed(Mixed(new Color(.17f, .034f, .03f), cFat, k * .2f), cFlesh, MathF.Sin(u * 43 + a * 9) > .55f ? .8f : .15f); }, 9);
        return Make(P, N, C, I);
    }
}

public partial class Main
{
    partial class Walker { /// what's off him that's still pumping, and for how long yet; and where he last left a smear
        public People.Part? Cut; public double Pump, PumpAt, Gurgled = -9, SmearX, SmearY; public bool Opened; }
    // a head off; a belly, with a shotgun up close; an arm off; one round through him, and another in the face; a leg off
    void GoreStage(int f, Action<Walker, double, double> stand)
    {
        if (f == 19 && sound is { Ready: false, Trouble: "" }) { goreN = 19; return; } life = 100; gardaOff = true; hush = true; blamed = false; if (f == 0) { cast = folk.FindAll(w => !Young(w) && w.Law == null && !w.Stays).GetRange(0, 5).ToArray(); var (kx, ky, ka) = KerbCar(px, py, 60); px = kx - Math.Sin(ka) * 20; py = ky + Math.Cos(ka) * 20; pface = yaw = ka; mine.Sim.X += 400; for (int i = 0; i < 5; i++) stand(cast[i], 30 + i * 34, 0); }
        foreach (var d in drivers) d.C.Sim.X = 1e7; if (f < 20) foreach (var w in cast) w.Mood = Mood.Calm; if (f == 250)
        {
            int bad = 0; void Is(string what, bool ok, string more = "") { if (!ok) bad++; GD.Print($"  {what}: {(ok ? "yes" : "NO")}{(more == "" ? "" : $" ({more})")}"); } int P(string k) => sound?.Played.GetValueOrDefault(k) ?? 0;
            Is("all five are dead and down", Array.TrueForAll(cast, w => w.Mood == Mood.Dead && w.Rag != null)); Is("a head, an arm and a leg are off, and nothing else", cast[0].B.Gone != 0 && cast[2].B.Gone != 0 && cast[4].B.Gone != 0 && cast[1].B.Gone == 0 && cast[3].B.Gone == 0);
            Is("the shotgun opened the belly, and nobody else's", cast[1].Opened && !Array.Exists(cast, w => w != cast[1] && w.Opened)); Is("one round makes two holes, in and out", cast[3].B.Holes == 4, $"{cast[3].B.Holes} from two rounds"); Is("a neck pumps, and runs down", cast[0].Pump > 0 && cast[0].Pump < 6, $"{cast[0].Pump:0.0} s left"); Is("there's blood and lumps about", blood.Live > 25, $"{blood.Live} stains");
            if (sound != null) { string said = ""; bool all = true; foreach (string k in new[] { "squelch", "splat", "rip", "spurt" }) { said += $"{k} {P(k)}, "; all &= P(k) > 0; } Is("and it was heard", all && P("spurt") < 60, said.TrimEnd(',', ' ')); Is("no sound asked for that isn't there", sound.Missing().Count == 0, string.Join(" ", sound.Missing())); float lo = 9, hi = 0; foreach (var (n, d) in sound.Clips()) if (n.StartsWith("squ") || n.StartsWith("spl") && !n.StartsWith("splash") || n.StartsWith("rip") || n.StartsWith("gurg") || n.StartsWith("spurt")) { float m = 0; foreach (float v in d) m = float.IsNaN(v) ? 99 : Math.Max(m, Math.Abs(v)); lo = Math.Min(lo, m); hi = Math.Max(hi, m); } Is("the made ones are all sound", lo > .5f && hi <= 1, $"peaks {lo:0.00} to {hi:0.00}"); }
            if (DisplayServer.GetName() == "headless") Mended(cast[1]); if (DisplayServer.GetName() == "headless") Is("and mended, he's whole", cast[1].B.Holes == 0 && !cast[1].Opened && cast[1].B.Wounds == 0); GD.Print(bad == 0 ? "gore: all as it should be" : $"gore: {bad} WRONG"); if (DisplayServer.GetName() == "headless") GetTree().Quit();
        }
        if (f != 20) return; var way = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); for (int i = 0; i < 5; i++)
        {
            var w = cast[i]; var b = Base(w); var pts = new Vector3[Rag.NP]; Rag.Points(Bones(w), pts); var belly = (pts[2] + pts[3]) / 2 + Vector3.Up * 1.5f; var hits = new List<(Vector3, int)>(); if (i == 0) hits.Add((b + pts[Rag.HD], 0)); else if (i == 1) for (int k = 0; k < 7; k++) hits.Add((b + belly + new Vector3(Gn(-1.5, 1.5), Gn(-1.5, 2.5), Gn(-1.5, 1.5)), 1)); else if (i == 2) hits.Add((b + (pts[Rag.EL] + pts[Rag.WL]) / 2, 2)); else if (i == 3) { hits.Add((b + (pts[0] + pts[1]) / 2 - Vector3.Up * 2, 1)); hits.Add((b + pts[Rag.HD], 0)); } else hits.Add((b + pts[Rag.KL], 7));
            Harm(w, 150, way, 60, hits, i switch { 0 => 0, 2 => 2, 4 => 7, _ => -1 }, true);
        }
    }
    /// --gore --look=NAME --fixed-fps 60 in a window: the set piece over, then each of them from close by and all round, in NAME-1.png and so on
    int lookN = -1, lookF; (int who, double round, double far, double up)[] looks;
    bool GoreLook()
    {
        if (!args.TryGetValue("look", out var name) || cast == null || goreN < 260) return false; looks ??= new[] { (0, 5.4, 7.0, .7), (0, 4.0, 8, .8), (1, 1.0, 9, 1.5), (1, 3.6, 17, 1.1), (2, 5.0, 7, .9), (3, 1.0, 15, 1.6), (4, 2.0, 8, .8), (4, 4, 17, 1.1) };
        if (lookF++ % 8 == 7) { GetViewport().GetTexture().GetImage().SavePng($"{name}-{lookN + 1}.png"); } if (lookF % 8 == 1 && ++lookN >= looks.Length) { GetTree().Quit(); return true; }
        var (k, a, far, up) = looks[Math.Min(lookN, looks.Length - 1)]; var w = cast[k]; var at = Base(w) + (w.Rag?.Mid ?? Vector3.Up * 20); if (k != 1 && w.Rag != null && w.Cut is { } c) at = CutAt(w, c).at; cam.LookAtFromPosition((at + new Vector3((float)(Math.Cos(a) * far), (float)(far * up), (float)(Math.Sin(a) * far))) / U, at / U, Vector3.Up); return true;
    }
    readonly Random goreDice = new(61);   // (its own, so the tests fall as they did)
    float Gn(double a, double b) => (float)(a + (b - a) * goreDice.NextDouble());

    void Pumping(Walker w, People.Part p) { w.Cut = p; w.Pump = p == People.Part.Head ? 9 : 7; w.PumpAt = 0; }
    /// where that is now, and which way it's looking
    (Vector3 at, Vector3 way) CutAt(Walker w, People.Part p) { var c = People.Cuts[(int)p]; var b = w.Rag.M[c.stays]; return (new Vector3((float)w.Rag.Ax, (float)w.Rag.Ah, (float)w.Rag.Ay) + b * c.at, (b.Basis * c.way).Normalized()); }
    /// somebody lying bleeding: it comes in beats out of what's been cut, weaker each time; he leaves a smear where he slides; and he bubbles a while
    void Bleeding(Walker w, double dt)
    {
        if (w.Pump > 0 && w.Cut is { } p)
        {
            w.Pump -= dt; w.PumpAt += dt; double beat = w.PumpAt * 1.9 % 1, k = Math.Clamp(w.Pump / 6, 0, 1); var (at, way) = CutAt(w, p); bool squirt = beat < .34; if (beat < dt * 1.9 && k > .12) At("spurt", at.X, at.Z, (float)(.35 + .6 * k), Gn(.9, 1.1));
            if (squirt && Far(at.X, at.Z, px, py) < 900) for (int i = 0; i < 2; i++) { float v = (float)((40 + 120 * k) * (1 - beat * 1.6)) * Gn(.8, 1.1); blood.Fling(at.X, at.Y, at.Z, way.X * v + Gn(-9, 9), way.Y * v + 30 * (float)k + Gn(-6, 10), way.Z * v + Gn(-9, 9), Gn(.5, 1.3) * (float)(.5 + .6 * k), .22f); }
        }
        if (w.Rag is not { } r || w.Life > 55) return; var m = r.Mid; double x = r.Ax + m.X, y = r.Ay + m.Z, d = Far(x, y, w.SmearX, w.SmearY);
        if (d > 60) { w.SmearX = x; w.SmearY = y; } else if (d > 6 && r.Ah + m.Y - feel.Ground(x, y) < 7) { blood.Ground(Blood.Smear, (x + w.SmearX) / 2, (y + w.SmearY) / 2, Gn(4, 5.5), Math.Atan2(y - w.SmearY, x - w.SmearX) + Gn(-.2, .2), Gn(.45, .75), 260, cut: Gn(.2, .42)); if (d > 9) At("squelch", x, y, .22f, 1.15f, 0, .25); w.SmearX = x; w.SmearY = y; }
        if (w.Mood == Mood.Dead && w.T < 7 && w.T > .8 && w.T - w.Gurgled > 1.7 && (w.B.Gone & 4) == 0) { w.Gurgled = w.T; if (goreDice.NextDouble() < .6) { var q = r.X[Rag.HD]; At("gurgle", r.Ax + q.X, r.Ay + q.Z, .5f, Gn(.85, 1.1)); blood.Burst(r.Ax + q.X, r.Ah + q.Y + 1, r.Ay + q.Z, Vector3.Up, 3, 40, 16, .6f); } }
    }
    /// a belly opened by a shotgun up close
    void Opened(Walker w, Vector3 way)
    {
        if (w.Opened || w.Rag == null) return; w.Opened = true; w.B.Spill(); At("rip", w.X, w.Y, .9f); At("squelch", w.X, w.Y, 1, .8f, .12); var c = new Vector3((float)w.Rag.Ax, (float)w.Rag.Ah, (float)w.Rag.Ay) + w.Rag.Mid; for (int i = 0; i < 7; i++) { var v = way * Gn(20, 130) + new Vector3(Gn(-60, 60), Gn(30, 130), Gn(-60, 60)); blood.Meat(c.X, c.Y, c.Z, v.X, v.Y, v.Z, Gn(.3, .75)); }
    }
}
