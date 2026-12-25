using Godot;
using System;
using System.Collections.Generic;

/// What cars and people feel: how high the ground is, where the road is, and what's in the way. In the browser game's units (x east, y south)
public class Feel
{
    public record struct Box(double X, double Y, double W, double H, double A); public record struct Tree(double X, double Y, double R); public record struct Lap(int I, double X, double Y, double Hw, double A, double Curv, int Vil);
    readonly float[] h, e; readonly byte[] side; readonly int sn; readonly double gx, gy, gs, ex, ey, es; readonly int gn, en; public readonly List<Lap> Road = new(); public readonly double[] At; public readonly System.Text.Json.JsonElement Drives;
    readonly Dictionary<long, List<Box>> boxes = new(); readonly Dictionary<long, List<Tree>> trees = new(); const double C = 400; static long K(double x, double y) => (long)Math.Floor(x / C) * 100003 + (long)Math.Floor(y / C);
    static readonly List<Box> noBox = new(); static readonly List<Tree> noTree = new(); public int Boxes;
    public Feel()
    {
        var p = Pack.Open("feel.gz"); var J = p.J; Drives = J.GetProperty("drives"); At = Array.ConvertAll(Pack.Fs(J.GetProperty("at")), v => (double)v); var g = J.GetProperty("ground"); h = p.Floats(g.GetProperty("h")); gx = g.GetProperty("x0").GetDouble(); gy = g.GetProperty("y0").GetDouble(); gs = g.GetProperty("step").GetDouble(); gn = g.GetProperty("n").GetInt32();
        g = J.GetProperty("edge"); e = p.Floats(g.GetProperty("d")); ex = g.GetProperty("x0").GetDouble(); ey = g.GetProperty("y0").GetDouble(); es = g.GetProperty("step").GetDouble(); en = g.GetProperty("n").GetInt32();
        g = J.GetProperty("side"); side = p.Bytes(g.GetProperty("d")); sn = g.GetProperty("n").GetInt32();
        foreach (var b in J.GetProperty("boxes").EnumerateArray()) { var q = new Box(b[0].GetDouble(), b[1].GetDouble(), b[2].GetDouble(), b[3].GetDouble(), b[4].GetDouble()); Boxes++; double r = (q.W + q.H) / 2 + 60; for (double x = Math.Floor((q.X - r) / C); x <= Math.Floor((q.X + r) / C); x++) for (double y = Math.Floor((q.Y - r) / C); y <= Math.Floor((q.Y + r) / C); y++) { long k = (long)x * 100003 + (long)y; if (!boxes.TryGetValue(k, out var l)) boxes[k] = l = new(); l.Add(q); } }
        if (Pack.Has(J, "deck")) { g = J.GetProperty("deck"); var dk = p.Ints(g.GetProperty("k")); var dh = p.Floats(g.GetProperty("h")); for (int i = 0; i < dk.Length; i++) deck[dk[i]] = dh[i]; }
        foreach (var t in J.GetProperty("trees").EnumerateArray()) { var q = new Tree(t[0].GetDouble(), t[1].GetDouble(), t[2].GetDouble()); for (int i = -1; i < 2; i++) for (int j = -1; j < 2; j++) { long k = K(q.X + i * 80, q.Y + j * 80); if (!trees.TryGetValue(k, out var l)) trees[k] = l = new(); if (!l.Contains(q)) l.Add(q); } }
        foreach (var t in J.GetProperty("lap").EnumerateArray()) Road.Add(new Lap(t[0].GetInt32(), t[1].GetDouble(), t[2].GetDouble(), t[3].GetDouble(), t[4].GetDouble(), t[5].GetDouble(), t[6].GetInt32()));
    }
    public double Ground(double x, double y)
    {
        double g0 = Land(x, y); if (deck.Count == 0) return g0; double u = (x - ex) / 5, w = (y - ey) / 5; int i = (int)Math.Floor(u), j = (int)Math.Floor(w); double s = 0, t = 0; for (int a = 0; a < 4; a++) if (deck.TryGetValue((j + a / 2) * 4096 + i + a % 2, out var d)) { double m = (a % 2 == 0 ? 1 - u + i : u - i) * (a < 2 ? 1 - w + j : w - j); s += d * m; t += m; } return t > 0.4 ? Math.Max(g0, s / t) : g0;
    }
    readonly Dictionary<int, float> deck = new();   // (bridges: how high the road on them is, every 5 units)
    double Land(double x, double y)
    {
        double c = Math.Clamp((x - gx) / gs, 0, gn - 1.0001), r = Math.Clamp((y - gy) / gs, 0, gn - 1.0001); int ci = (int)c, ri = (int)r, k = ri * gn + ci; double fx = c - ci, fy = r - ri;
        return fx >= fy ? h[k] * (1 - fx) + h[k + 1] * (fx - fy) + h[k + gn + 1] * fy : h[k] * (1 - fy) + h[k + gn] * (fy - fx) + h[k + gn + 1] * fx;
    }
    /// how far outside the road's edge (less than 0: on it)
    public double Edge(double x, double y)
    {
        double c = Math.Clamp((x - ex) / es, 0, en - 1.0001), r = Math.Clamp((y - ey) / es, 0, en - 1.0001); int ci = (int)c, ri = (int)r, k = ri * en + ci; double fx = c - ci, fy = r - ri;
        return (e[k] * (1 - fx) + e[k + 1] * fx) * (1 - fy) + (e[k + en] * (1 - fx) + e[k + en + 1] * fx) * fy;
    }
    /// on a road or a footpath, near enough
    public bool OnRoad(double x, double y) { if (Edge(x, y) < 8) return true; int c = (int)Math.Round((x - ex) / 4), r = (int)Math.Round((y - ey) / 4); return c >= 0 && r >= 0 && c < sn && r < sn && side[r * sn + c] != 0; }
    public List<Box> BoxesBy(double x, double y) => boxes.TryGetValue(K(x, y), out var l) ? l : noBox;
    public List<Tree> TreesBy(double x, double y) => trees.TryGetValue(K(x, y), out var l) ? l : noTree;
    public bool Inside(double x, double y, double pad) { foreach (var b in BoxesBy(x, y)) { double ca = Math.Cos(b.A), sa = Math.Sin(b.A), X = x - b.X, Y = y - b.Y; if (Math.Abs(X * ca + Y * sa) < b.W / 2 + pad && Math.Abs(-X * sa + Y * ca) < b.H / 2 + pad) return true; } return false; }
    public static bool PushOut(ref double px, ref double py, double x, double y, double hw, double hh, double a, double r)
    {
        double ca = Math.Cos(a), sa = Math.Sin(a), X = px - x, Y = py - y, lx = X * ca + Y * sa, ly = -X * sa + Y * ca, ox = hw + r - Math.Abs(lx), oy = hh + r - Math.Abs(ly); if (ox <= 0 || oy <= 0) return false;
        if (ox < oy) lx = (lx < 0 ? -1 : 1) * (hw + r); else ly = (ly < 0 ? -1 : 1) * (hh + r); px = x + lx * ca - ly * sa; py = y + lx * sa + ly * ca; return true;
    }
}
