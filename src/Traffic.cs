using System;
using System.Collections.Generic;

/// The roads as the game joined them up (data/base.gz), and how the traffic follows them: follow, ahead and drive of game/roam.js and game/worldcars.js, less the bus stops and the rows
public class Traffic
{
    public record struct Node(double X, double Y, double Hw, int Code, int[] To); public readonly List<Node> ND = new(); readonly Random rnd = new(7);
    public class Driver { public Car C; public List<int> Way = new(); public double V0, SeeT, Gap = 1e9, Ov, Stuck, Back, Dodge, Jam; public bool Person; public double PassT, ShoveT; public CarSim What; }
    public readonly Feel.Grid<int> By = new(1000);
    public Traffic(Feel f) { foreach (var n in f.Base.J.GetProperty("nodes").EnumerateArray()) { var t = new List<int>(); foreach (var j in n[4].EnumerateArray()) t.Add(j.GetInt32()); ND.Add(new Node(n[0].GetDouble(), n[1].GetDouble(), n[2].GetDouble(), n[3].GetInt32(), t.ToArray())); } Merge(); for (int i = 0; i < ND.Count; i++) By.Put(i, ND[i].X, ND[i].Y, ND[i].X, ND[i].Y); }
    // a junction is written down as a point for each road that meets there, all on the one spot: made into one here, or a driver between two of them has no way to face
    void Merge()
    {
        var at = new Dictionary<(int, int), int>(); var to = new int[ND.Count]; var l = new List<Node>(); var on = new List<List<int>>(); for (int i = 0; i < ND.Count; i++) { var n = ND[i]; var k = ((int)Math.Round(n.X * 2), (int)Math.Round(n.Y * 2)); if (at.TryGetValue(k, out int j)) l[j] = l[j] with { Hw = Math.Max(l[j].Hw, n.Hw), Code = Math.Min(l[j].Code, n.Code) }; else { at[k] = j = l.Count; l.Add(n); on.Add(new()); } to[i] = j; }
        for (int i = 0; i < ND.Count; i++) foreach (int o in ND[i].To) { int a = to[i], b = to[o]; if (a != b && !on[a].Contains(b)) on[a].Add(b); } ND.Clear(); for (int i = 0; i < l.Count; i++) ND.Add(l[i] with { To = on[i].ToArray() });
    }
    /// a bit of road between so near and so far from him, or -1
    public int Some(double x, double y, double from, double to, Func<int, bool> ok) { for (int n = 0; n < 24; n++) { double a = rnd.NextDouble() * 6.2832, d = from + (to - from) * rnd.NextDouble(); var l = By.At(x + Math.Cos(a) * d, y + Math.Sin(a) * d); if (l.Count == 0) continue; int i = l[rnd.Next(l.Count)]; var q = ND[i]; double r = Math.Sqrt((q.X - x) * (q.X - x) + (q.Y - y) * (q.Y - y)); if (r >= from && r <= to && q.Code <= 2 && q.To.Length > 1 && ok(i)) return i; } return -1; }
    /// the shortest way by road (the big ones for choice)
    public List<int> Route(int from, int to) { var best = new Dictionary<int, (double d, int by)> { [from] = (0, -1) }; var q = new PriorityQueue<int, double>(); q.Enqueue(from, 0); while (q.TryDequeue(out int i, out double d)) { if (i == to) break; if (d > best[i].d) continue; foreach (int j in ND[i].To) { double dx = ND[j].X - ND[i].X, dy = ND[j].Y - ND[i].Y, e = d + Math.Sqrt(dx * dx + dy * dy) * (ND[j].Code == 0 ? 1 : ND[j].Code <= 2 ? 1.25 : 2); if (!best.TryGetValue(j, out var b) || e < b.d) { best[j] = (e, i); q.Enqueue(j, e); } } } var w = new List<int>(); if (best.ContainsKey(to)) for (int i = to; i >= 0; i = best[i].by) w.Insert(0, i); return w; }
    public static double Lane(double hw) => Math.Clamp(hw * 0.48, 13, 42);
    public int Onward(int from, int at)
    {
        var n = ND[at]; var o = new List<int>(); foreach (int j in n.To) if (j != from) o.Add(j); if (o.Count == 0) return from; if (o.Count == 1) return o[0]; double a0 = Math.Atan2(n.Y - ND[from].Y, n.X - ND[from].X); var ok = o.FindAll(j => Math.Abs(CarSim.WrapA(Math.Atan2(ND[j].Y - n.Y, ND[j].X - n.X) - a0)) < 2.1 && ND[j].Code < 4); return (ok.Count > 0 ? ok : o)[rnd.Next((ok.Count > 0 ? ok : o).Count)];
    }
    public void Put(Driver d, int i)
    {
        var n = ND[i]; int j = n.To[rnd.Next(n.To.Length)]; var m = ND[j]; double a = Math.Atan2(m.Y - n.Y, m.X - n.X), l = Lane(n.Hw); var c = d.C.Sim; c.X = n.X + Math.Sin(a) * l; c.Y = n.Y - Math.Cos(a) * l; c.Angle = a; c.Speed = d.V0 * 0.6; c.Vx = Math.Cos(a) * c.Speed; c.Vy = Math.Sin(a) * c.Speed; d.Way = new List<int> { i, j }; d.Jam = d.Stuck = d.PassT = d.ShoveT = d.Dodge = d.Back = 0; d.Gap = 1e9; d.What = null;
    }
    (double x, double y, double h) Point(Driver c, double u, double L, double d) { var w = c.Way; int k = 0; double s = u + d, l = L; Node p = ND[w[0]], q = ND[w[1]]; while (s > l && k + 2 < w.Count) { s -= l; k++; p = ND[w[k]]; q = ND[w[k + 1]]; l = Math.Max(1, Math.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Y - p.Y) * (q.Y - p.Y))); } s = Math.Min(s, l); double h = Math.Atan2(q.Y - p.Y, q.X - p.X), o = Lane(Math.Min(p.Hw, q.Hw)) - c.Dodge; return (p.X + (q.X - p.X) * s / l + Math.Sin(h) * o, p.Y + (q.Y - p.Y) * s / l - Math.Cos(h) * o, h); }
    public Pedals Drive(Driver d, double dt, List<CarSim> cars, List<(double x, double y)> people)
    {
        var c = d.C.Sim; var w = d.Way; double L, u; while (true) { var a = ND[w[0]]; var b = ND[w[1]]; double dx = b.X - a.X, dy = b.Y - a.Y; L = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)); u = ((c.X - a.X) * dx + (c.Y - a.Y) * dy) / L; if (u >= L - 4 && w.Count > 2) w.RemoveAt(0); else break; } while (w.Count < 9) w.Add(Onward(w[^2], w[^1])); u = Math.Clamp(u, 0, L);
        double v = Math.Abs(c.Speed); var P = Point(d, u, L, 48 + v * 0.32); double diff = CarSim.WrapA(Math.Atan2(P.y - c.Y, P.x - c.X) - c.Angle), h0 = Math.Atan2(ND[w[1]].Y - ND[w[0]].Y, ND[w[1]].X - ND[w[0]].X), bend = Math.Abs(diff) * 0.5; for (int i = 0; i < 3; i++) bend = Math.Max(bend, Math.Abs(CarSim.WrapA(Point(d, u, L, (i == 0 ? 50 : i == 1 ? 110 : 180) + v * 0.5).h - h0)) / 1.4); double steer = Math.Clamp(diff * 2.6, -1, 1);
        if (d.Back > 0) { d.Back -= dt; return new Pedals { Down = true, DownAmt = 1, Steer = -steer }; }
        d.SeeT -= dt; if (d.SeeT <= 0) { d.SeeT = 0.1 + rnd.NextDouble() * 0.03; Look(d, 70 + v * 0.75, cars, people); } else d.Gap -= Math.Max(0, c.Speed) * dt * 0.5;
        // something in front that has stopped for good: back a bit and pull out round it if the other side is clear. A knot of cars all waiting for each other: one of them shoves through (never his)
        d.PassT = Math.Max(0, d.PassT - dt); d.ShoveT = Math.Max(0, d.ShoveT - dt); d.Dodge += ((d.PassT > 0 ? Lane(ND[w[0]].Hw) * 1.7 : 0) - d.Dodge) * Math.Min(1, dt * 1.8);
        if (d.Gap < 1e8 && !d.Person && d.What != null && Math.Abs(d.What.Speed) < 14 && Math.Abs(c.Speed) < 14) { if (d.Jam > 2.4 && d.PassT <= 0 && ND[w[0]].Hw > 40 && Free(d, cars)) { d.PassT = 6; d.Back = 0.7; } else if (d.Jam > 5 && d.ShoveT <= 0 && !d.What.Player) { d.ShoveT = 1 + rnd.NextDouble() * 2; d.Jam -= 1.5; } }
        double want = d.V0 * (1 - 0.62 * Math.Min(1, bend * 1.25)); if (d.ShoveT > 0 && !d.Person && d.What?.Player != true) want = Math.Min(want, 70); else if (d.Gap < 1e8) { want = d.Gap < 16 ? 0 : Math.Min(want, d.Ov * 0.85 + (d.Gap - 12) * 1.7); if (Math.Abs(c.Speed) < 14) d.Jam += dt; } else d.Jam = Math.Max(0, d.Jam - dt * 2);
        if (Math.Abs(c.Speed) < 9 && want > 40) { d.Stuck += dt; if (d.Stuck > 2.4) { d.Stuck = 0; d.Back = 1.1; d.Jam += 3; } } else d.Stuck = 0;
        return new Pedals { Up = c.Speed < want, UpAmt = 1, Down = c.Speed > want + (want < 5 ? 2 : 25), DownAmt = 1, Steer = steer };
    }
    // is the other side of the road clear enough to pull out?
    static bool Free(Driver d, List<CarSim> cars) { var c = d.C.Sim; var but = d.What; double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle); foreach (var o in cars) { if (o == c || o == but) continue; double dx = o.X - c.X, dy = o.Y - c.Y, lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca + d.Dodge; if (lx > -c.Len && lx < (Math.Cos(o.Angle - c.Angle) < 0 ? 600 : 260) && ly > 14 && ly < 100) return false; } return true; }
    void Look(Driver d, double reach, List<CarSim> cars, List<(double x, double y)> people)
    {
        var c = d.C.Sim; double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle); d.Gap = 1e9; d.Ov = 0; d.What = null; bool See(double x, double y, double half, double side) { double dx = x - c.X, dy = y - c.Y; if (Math.Abs(dx) > reach + 80 || Math.Abs(dy) > reach + 80) return false; double lx = dx * ca + dy * sa - c.Len / 2 - half, ly = Math.Abs(-dx * sa + dy * ca); if (lx > -half * 2 && lx < reach && ly < c.Wid / 2 + side && lx < d.Gap) { d.Gap = lx; return true; } return false; }
        foreach (var o in cars) if (o != c && See(o.X, o.Y, o.Len / 2 * 0.8, o.Wid / 2 + (d.PassT > 0 ? 0 : 4))) { d.What = o; d.Ov = Math.Max(0, o.Speed) * Math.Max(0, Math.Cos(o.Angle - c.Angle)); d.Person = false; } foreach (var p in people) if (See(p.x, p.y, 6, 9)) { d.What = null; d.Ov = 0; d.Person = true; }
    }
}
