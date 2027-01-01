using System;
using System.Collections.Generic;

/// Wet sounds, made and not recorded: bubbles that open and shut in something thick, a slurp of hiss that catches as it goes, and a thump under it. The same every time the game starts
public static class Squelch
{
    record struct Of(string Name, int N, double Secs, int Bubbles, double Lo, double Hi, double Slurp, double From, double To, double Catch, double Thump, double Early);
    static readonly Of[] All =
    {
        new("squelch", 6, .36, 26, 180, 950, .8, 500, 1500, .75, .75, 2.2),   // something going into flesh
        new("splat", 5, .24, 14, 260, 1300, 1, 2400, 500, .45, .55, 3.2),     // a lump of it landing
        new("rip", 4, .62, 34, 150, 800, 1.1, 2100, 420, .92, .9, 1.3),       // something coming off
        new("gurgle", 4, .95, 30, 110, 420, .28, 380, 620, .6, 0, 1),         // his last breaths, through it
        new("spurt", 4, .3, 12, 500, 1900, .7, 1500, 3000, .55, 0, 1.6),      // the beat of it out of a neck
        new("squish", 5, .2, 12, 300, 1100, .6, 700, 1700, .7, .3, 2),        // a shoe in it
    };
    public static IEnumerable<(string name, float[] d)> Make(float sr) { int seed = 400; foreach (var o in All) for (int i = 1; i <= o.N; i++) yield return (o.Name + i, One(o, sr, new Random(seed++))); }
    static float[] One(Of o, float sr, Random r)
    {
        double R(double a, double b) => a + (b - a) * r.NextDouble(); int n = (int)(o.Secs * sr * R(.88, 1.15)); var d = new double[n];
        for (int k = 0; k < o.Bubbles; k++)
        {
            int at = (int)(Math.Pow(r.NextDouble(), o.Early) * n * .86); double f = o.Lo * Math.Pow(o.Hi / o.Lo, r.NextDouble()), up = R(1.25, 2.6), s = R(.012, .05) * Math.Pow(400 / f, .3), g = R(.25, 1) * Math.Pow(300 / f, .25), ph = 0; int m = Math.Min(n - at, (int)(s * 5 * sr));
            for (int i = 0; i < m; i++) { double u = i / (s * sr); ph += Math.Tau * f * (1 + (up - 1) * Math.Min(1, u / 2.5)) / sr; d[at + i] += Math.Sin(ph) * g * Math.Exp(-u) * Math.Min(1, i / (.0015 * sr)); }
        }
        // the slurp: hiss through a narrow gap that opens and shuts
        double lo = 0, band = 0, gate = 0, want = 1, wob = 0; int next = 0; for (int i = 0; i < n; i++)
        {
            double u = i / (double)n; if (i >= next) { next = i + (int)(R(.004, .022) * sr); want = r.NextDouble() < o.Catch * .6 ? R(0, .15) : R(.45, 1); wob = R(-.35, .35); } gate += (want - gate) * Math.Min(1, 420 / sr); double f = o.From * Math.Pow(o.To / o.From, u) * (1 + wob * gate), c = 2 * Math.Sin(Math.PI * Math.Min(f, sr / 7) / sr), hi = r.NextDouble() * 2 - 1 - lo - .42 * band; band += c * hi; lo += c * band;
            d[i] += band * gate * o.Slurp * 1.1 * Math.Min(1, u * 40) * Math.Pow(1 - u, 1.3);
        }
        if (o.Thump > 0) { double ph = 0; for (int i = 0; i < n; i++) { double s = i / (double)sr; ph += Math.Tau * (48 + 95 * Math.Exp(-s * 34)) / sr; d[i] += Math.Sin(ph) * o.Thump * 1.9 * Math.Exp(-s * 21) * Math.Min(1, s * 700); } }
        double top = 1e-6; for (int i = 0; i < n; i++) { d[i] = Math.Tanh(d[i] * .7); top = Math.Max(top, Math.Abs(d[i])); } var q = new float[n]; int tail = (int)(.03 * sr); for (int i = 0; i < n; i++) q[i] = (float)(d[i] / top * .92 * Math.Min(1, (n - 1 - i) / (double)tail)); return q;
    }
}
