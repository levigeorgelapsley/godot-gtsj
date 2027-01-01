using System;
using System.Collections.Generic;

/// The roads as the game joined them up (data/base.gz), and how the traffic follows them: follow, ahead and drive of game/roam.js and game/worldcars.js, less the bus stops and the rows
public class Traffic
{
    public record struct Node(double X, double Y, double Hw, int Code, int[] To); public readonly List<Node> ND = new(); readonly Random rnd = new(7);
    public Dual Two; public readonly Roundabouts Ring = new(); public class Driver { /* on the dual carriageway: does he like the fast lane, how long he is staying in it, and how far over he is */ public (double x, double y) Who; public bool Hasty; public double FastT, FastK; /* put by for the night, off the map (Quiet.cs) */ public bool Home; public Car C; public List<int> Way = new(); /* police keep to their own side of the border */ public bool? Side; public double V0, SeeT, Gap = 1e9, Ov, Stuck, Back, Dodge, Jam; public bool Person; public double PassT, ShoveT; public CarSim What; public int No; public bool Tight; public double Veer, BadX, BadY; /* turning in the road, which way he is at it (1 forward, -1 back) and for how long */ public int Round; public double RoundT; /* how far round he has turned since he last got anywhere, and where that was */ public double Wound, WasA, AtX, AtY; /* times stuck without getting far, and the bit of road he's making for since */ public int Bad, To = -1; }
    public readonly Feel.Grid<int> By = new(1000);
    readonly Feel feel;
    public Traffic(Feel f) { feel = f; void Pairs() => Two = new Dual(this, (x, y) => x < -60000); foreach (var n in f.Base.J.GetProperty("nodes").EnumerateArray()) { var t = new List<int>(); foreach (var j in n[4].EnumerateArray()) t.Add(j.GetInt32()); ND.Add(new Node(n[0].GetDouble(), n[1].GetDouble(), n[2].GetDouble(), n[3].GetInt32(), t.ToArray())); } Merge(); Pairs(); for (int i = 0; i < ND.Count; i++) By.Put(i, ND[i].X, ND[i].Y, ND[i].X, ND[i].Y); Ring.Turn(this); }
    /// ---- the bottom deck of the Craigavon Bridge (Levels.cs): which points are under the top one, and how high they are. More road can be put in, once the bridge is made
    readonly Dictionary<int, double> lowZ = new(); readonly HashSet<int> onTop = new(), lower = new(); public bool IsLow(int i) => lowZ.ContainsKey(i); public double LowZ(int i) => lowZ.TryGetValue(i, out double z) ? z : double.NaN;
    /// how high each of the people is, in the order they're given to Drive
    public List<double> PeopleZ;
    /// is that point on the same level as somebody there, at that height
    public bool SameLevel(int i, double x, double y, double z) { if (lowZ.Count == 0 || !feel.ByLevels(x, y)) return true; bool u = lowZ.ContainsKey(i); return !u && !onTop.Contains(i) || u == feel.Level(x, y, z) < 2; }
    public int At(double x, double y, double r = 6) { int b = -1; r *= r; foreach (int i in By.At(x, y)) { double d = (ND[i].X - x) * (ND[i].X - x) + (ND[i].Y - y) * (ND[i].Y - y); if (d < r) { r = d; b = i; } } return b; }
    public int More(double x, double y, double hw) { ND.Add(new Node(x, y, hw, 0, Array.Empty<int>())); By.Put(ND.Count - 1, x, y, x, y); lower.Add(ND.Count - 1); return ND.Count - 1; }
    public bool Tie(int a, int b) { if (a < 0 || b < 0 || a == b) return false; if (Array.IndexOf(ND[a].To, b) >= 0) return true; ND[a] = ND[a] with { To = [.. ND[a].To, b] }; ND[b] = ND[b] with { To = [.. ND[b].To, a] }; return true; }
    /// takes out the road along that line, all but its two ends
    public int Shut(params (double x, double y)[] P)
    {
        var l = new HashSet<int>(); for (int k = 1; k < P.Length; k++) { double dx = P[k].x - P[k - 1].x, dy = P[k].y - P[k - 1].y, L = Math.Sqrt(dx * dx + dy * dy); for (double u = 0; u <= L; u += 4) { int i = At(P[k - 1].x + dx * u / L, P[k - 1].y + dy * u / L, 5); if (i >= 0 && !(feel.OnTopLine(ND[i].X, ND[i].Y) && Array.FindAll(ND[i].To, j => feel.OnTopLine(ND[j].X, ND[j].Y)).Length > 1)) l.Add(i); } }   // (not what crosses over it, up on the top deck)
        l.Remove(At(P[0].x, P[0].y)); l.Remove(At(P[^1].x, P[^1].y)); foreach (int i in l) { foreach (int j in ND[i].To) ND[j] = ND[j] with { To = Array.FindAll(ND[j].To, q => q != i) }; ND[i] = ND[i] with { To = Array.Empty<int>() }; } return l.Count;
    }
    public void Levels() { lowZ.Clear(); onTop.Clear(); for (int i = 0; i < ND.Count; i++) { var n = ND[i]; if (feel.Level(n.X, n.Y, -1000) == 2) continue; double z = feel.UnderAt(n.X, n.Y); if (!lower.Contains(i) && feel.OnTopLine(n.X, n.Y) || feel.Level(n.X, n.Y, z) == 2) onTop.Add(i); else lowZ[i] = z; } }

    // a junction is written down as a point for each road that meets there, all on the one spot: made into one here, or a driver between two of them has no way to face
    void Merge()
    {
        var at = new Dictionary<(int, int), int>(); var to = new int[ND.Count]; var l = new List<Node>(); var on = new List<List<int>>(); for (int i = 0; i < ND.Count; i++) { var n = ND[i]; var k = ((int)Math.Round(n.X * 2), (int)Math.Round(n.Y * 2)); if (at.TryGetValue(k, out int j)) l[j] = l[j] with { Hw = Math.Max(l[j].Hw, n.Hw), Code = Math.Min(l[j].Code, n.Code) }; else { at[k] = j = l.Count; l.Add(n); on.Add(new()); } to[i] = j; }
        for (int i = 0; i < ND.Count; i++) foreach (int o in ND[i].To) { int a = to[i], b = to[o]; if (a != b && !on[a].Contains(b)) on[a].Add(b); } ND.Clear(); for (int i = 0; i < l.Count; i++) ND.Add(l[i] with { To = on[i].ToArray() });
    }
    /// a bit of road between so near and so far from him, or -1
    public int Some(double x, double y, double from, double to, Func<int, bool> ok) { for (int n = 0; n < 40; n++) { double a = rnd.NextDouble() * 6.2832, d = from + (to - from) * rnd.NextDouble(); var l = By.At(x + Math.Cos(a) * d, y + Math.Sin(a) * d); if (l.Count == 0) continue; int i = l[rnd.Next(l.Count)]; var q = ND[i]; double r = Math.Sqrt((q.X - x) * (q.X - x) + (q.Y - y) * (q.Y - y)); if (r >= from && r <= to && q.Code <= 2 && q.To.Length > 1 && !Stub(-1, i, 4000) && ok(i)) return i; } return -1; }
    /// the shortest way by road (the big ones for choice)
    public List<int> Route(int from, int to) { var best = new Dictionary<int, (double d, int by)> { [from] = (0, -1) }; var q = new PriorityQueue<int, double>(); q.Enqueue(from, 0); while (q.TryDequeue(out int i, out double d)) { if (i == to) break; if (d > best[i].d) continue; foreach (int j in ND[i].To) { double dx = ND[j].X - ND[i].X, dy = ND[j].Y - ND[i].Y, e = d + Math.Sqrt(dx * dx + dy * dy) * (Two.Wrong(i, j) ? 12 : ND[j].Code == 0 ? 1 : ND[j].Code <= 2 ? 1.25 : 2); if (!best.TryGetValue(j, out var b) || e < b.d) { best[j] = (e, i); q.Enqueue(j, e); } } } var w = new List<int>(); if (best.ContainsKey(to)) for (int i = to; i >= 0; i = best[i].by) w.Insert(0, i); return w; }
    public static double Lane(double hw) => Math.Clamp(hw * 0.48, 13, 42);
    /// which bits of road are in the North (Border.cs)
    public bool[] Nth; public int Onward(int from, int at, bool? side = null)
    {
        var n = ND[at]; var o = new List<int>(); foreach (int j in n.To) if (j != from && !Two.Wrong(at, j) && !(side is { } s && Nth[j] != s && Nth[at] == s)) o.Add(j); if (o.Count == 0) return from; if (o.Count == 1) return o[0]; double a0 = Math.Atan2(n.Y - ND[from].Y, n.X - ND[from].X); var through = o.FindAll(j => !Stub(at, j)); if (through.Count > 0) o = through; if (o.Count == 1) return o[0]; var ok = o.FindAll(j => Math.Abs(CarSim.WrapA(Math.Atan2(ND[j].Y - n.Y, ND[j].X - n.X) - a0)) < 2.1 && ND[j].Code < 4); return (ok.Count > 0 ? ok : o)[rnd.Next((ok.Count > 0 ? ok : o).Count)];
    }
    // all there is to drive on up there, without coming back through where he is, comes to next to nothing: the end of a lane, a yard, a loop round a green. Nobody out for a drive goes in there, or he'd be in it turning round all day
    readonly Dictionary<long, bool> stubs = new();
    bool Stub(int from, int at, double least = 1500)
    {
        long k = (long)from * 1000003 + at; if (stubs.TryGetValue(k, out bool was)) return was; double go = 0; var seen = new HashSet<int> { at }; if (from >= 0) seen.Add(from); var q = new Queue<int>(); q.Enqueue(at); while (go < least && q.TryDequeue(out int i)) foreach (int j in ND[i].To) if (seen.Add(j)) { go += Math.Sqrt((ND[i].X - ND[j].X) * (ND[i].X - ND[j].X) + (ND[i].Y - ND[j].Y) * (ND[i].Y - ND[j].Y)); q.Enqueue(j); } return stubs[k] = go < least;
    }
    public void Put(Driver d, int i)
    {
        var n = ND[i]; int j = n.To[rnd.Next(n.To.Length)]; if (Two.Wrong(i, j)) foreach (int k in n.To) if (!Two.Wrong(i, k)) j = k; if (d.Side is { } own && Nth[j] != own) foreach (int k in n.To) if (Nth[k] == own) j = k; var m = ND[j]; double a = Math.Atan2(m.Y - n.Y, m.X - n.X), l = Keep(i, j, 0, Math.Max(1, Math.Sqrt((m.X - n.X) * (m.X - n.X) + (m.Y - n.Y) * (m.Y - n.Y)))); var c = d.C.Sim; c.X = n.X + Math.Sin(a) * l; c.Y = n.Y - Math.Cos(a) * l; c.Angle = a; c.Speed = d.V0 * 0.6; c.Vx = Math.Cos(a) * c.Speed; c.Vy = Math.Sin(a) * c.Speed; d.Way = new List<int> { i, j }; d.Jam = d.Stuck = d.PassT = d.ShoveT = d.Dodge = d.Back = 0; d.Gap = 1e9; d.What = null; d.Bad = 0; d.To = -1; d.Round = 0; c.Lev.Set(c.X, c.Y, LowZ(i));
    }
    // how far from the middle of the road to keep, every 40 along each bit of it, so as to miss the houses and walls that stand out into it. Worked out the first time anybody drives there
    readonly Dictionary<long, float[]> lanes = new();
    double Keep(int a, int b, double s, double l)
    {
        long k = (long)a * 1000003 + b; if (!lanes.TryGetValue(k, out var t))
        {
            using var lev = Feel.From(IsLow(a) ? LowZ(a) : LowZ(b)); var p = ND[a]; var q = ND[b]; double h = Math.Atan2(q.Y - p.Y, q.X - p.X), sa = Math.Sin(h), ca = Math.Cos(h), o0 = Lane(Math.Min(p.Hw, q.Hw)); t = new float[(int)(l / 40) + 2]; double at = l / (t.Length - 1); for (int i = 0; i < t.Length; i++) { double x = p.X + ca * at * i, y = p.Y + sa * at * i, o = o0; while (o > -o0 && feel.Inside(x + sa * o, y - ca * o, 25)) o -= 3; if (o <= -o0) { o = o0; while (o > -o0 && feel.Inside(x + sa * o, y - ca * o, 22)) o -= 3; if (o <= -o0) o = o0; } t[i] = (float)o; }
            var w = (float[])t.Clone(); for (int i = 0; i < t.Length; i++) { if (i > 0) t[i] = Math.Min(t[i], w[i - 1]); if (i + 1 < t.Length) t[i] = Math.Min(t[i], w[i + 1]); } lanes[k] = t;   // (pulls out before it gets there)
        }
        double u = Math.Clamp(s / l, 0, 1) * (t.Length - 1); int n = Math.Min((int)u, t.Length - 2); return t[n] + (t[n + 1] - t[n]) * (u - n);
    }
    (double x, double y, double h) Point(Driver c, double u, double L, double d) { var w = c.Way; int k = 0; double s = u + d, l = L; Node p = ND[w[0]], q = ND[w[1]]; while (s > l && k + 2 < w.Count && !Sharp(w[k], w[k + 1], w[k + 2])) { s -= l; k++; p = ND[w[k]]; q = ND[w[k + 1]]; l = Math.Max(1, Math.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Y - p.Y) * (q.Y - p.Y))); } s = Math.Min(s, l); double h = Math.Atan2(q.Y - p.Y, q.X - p.X), o = Keep(w[k], w[k + 1], s, l) - c.Dodge; if (c.FastK > 0 && Two.On(w[k], w[k + 1])) o -= (o + 30) * c.FastK; return (p.X + (q.X - p.X) * s / l + Math.Sin(h) * o, p.Y + (q.Y - p.Y) * s / l - Math.Cos(h) * o, h); }
    public Pedals Drive(Driver d, double dt, List<CarSim> cars, List<(double x, double y)> people)
    {
        var c = d.C.Sim; using var lev = Feel.From(c.High); var w = d.Way; double L, u; int gone = 0; while (true) { while (w.Count < 9) w.Add(Onward(w[^2], w[^1], d.Side)); var a = ND[w[0]]; var b = ND[w[1]]; double dx = b.X - a.X, dy = b.Y - a.Y; L = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)); u = ((c.X - a.X) * dx + (c.Y - a.Y) * dy) / L; bool sharp = Sharp(w[0], w[1], w[2]); /* (no more than so many: a guard at the border can have nowhere to go but up and down the one short bit, and be past the end of it both ways) */ if (gone < 8 && (u >= L - (sharp ? 60 : 4) || d.Round == 0 && !sharp && Nearer(c, a, b, ND[w[2]]))) { w.RemoveAt(0); gone++; } else break; } u = Math.Clamp(u, 0, L);
        double v = Math.Abs(c.Speed); var P = Point(d, u, L, (d.Tight ? 30 : 48) + v * (d.Tight ? 0.12 : 0.32)); if (d.Bad > 0 && Math.Abs(c.X - d.BadX) + Math.Abs(c.Y - d.BadY) > 260) d.Bad = 0; if (d.Bad == 0) { d.BadX = c.X; d.BadY = c.Y; }
        if (d.To >= 0) { var n = ND[d.To]; double dx = n.X - c.X, dy = n.Y - c.Y; P.x = n.X; P.y = n.Y; double off = Math.Abs(CarSim.WrapA(Math.Atan2(dy, dx) - c.Angle)); if (dx * dx + dy * dy < 45 * 45 || dx * dx + dy * dy < 130 * 130 && off > .9) { int to = n.To[0]; double most = -9; foreach (int j in n.To) { double q = Math.Cos(Math.Atan2(ND[j].Y - n.Y, ND[j].X - n.X) - c.Angle) - (Two.Wrong(d.To, j) ? 5 : 0); if (q > most) { most = q; to = j; } } d.Way = new List<int> { d.To, to }; w = d.Way; d.To = -1; L = Math.Max(1, Math.Sqrt((ND[to].X - n.X) * (ND[to].X - n.X) + (ND[to].Y - n.Y) * (ND[to].Y - n.Y))); u = 0; } }
        double diff = CarSim.WrapA(Math.Atan2(P.y - c.Y, P.x - c.X) - c.Angle), h0 = Math.Atan2(ND[w[1]].Y - ND[w[0]].Y, ND[w[1]].X - ND[w[0]].X), bend = Math.Abs(diff) * 0.5; for (int i = 0; i < 3; i++) bend = Math.Max(bend, Math.Abs(CarSim.WrapA(Point(d, u, L, (i == 0 ? 50 : i == 1 ? 110 : 180) + v * 0.5).h - h0)) / 1.4); double steer = Math.Clamp(diff * 2.6, -1, 1);
        if (d.Back > 0) { d.Back -= dt; return new Pedals { Down = true, DownAmt = 1, Steer = Math.Clamp(-steer - d.Veer, -1, 1) }; }
        // whatever the reason, nobody goes round and round: after a turn and a half on the one spot he takes whatever road is before him
        d.Wound += CarSim.WrapA(c.Angle - d.WasA); d.WasA = c.Angle; if (Math.Abs(c.X - d.AtX) + Math.Abs(c.Y - d.AtY) > 260) { d.AtX = c.X; d.AtY = c.Y; d.Wound = 0; } if (Math.Abs(d.Wound) > Math.PI * 3 && !c.Player) { d.Wound = 0; d.Round = 0; if (d.To < 0) d.To = Open(c); if (d.To < 0) d.To = Open(c, true); }
        if (Turning(d, diff, dt) is { } turn) return turn;
        d.SeeT -= dt; if (d.SeeT <= 0) { d.SeeT = 0.1 + rnd.NextDouble() * 0.03; Look(d, 70 + v * 0.75, cars, people); var W = Point(d, u, L, 48 + v * 0.32); d.Tight = false; for (int i = 1; i <= 4 && !d.Tight; i++) d.Tight = feel.Inside(c.X + (W.x - c.X) * i / 4, c.Y + (W.y - c.Y) * i / 4, 20); Veer(d); } else d.Gap -= Math.Max(0, c.Speed) * dt * 0.5;
        steer = Math.Clamp(steer + Knot(d) + d.Veer * Math.Clamp(1.6 - v / 160, .3, 1), -1, 1);
        // something in front that has stopped for good: back a bit and pull out round it if the other side is clear. A knot of cars all waiting for each other: one of them shoves through (never his)
        d.PassT = Math.Max(0, d.PassT - dt); d.ShoveT = Math.Max(0, d.ShoveT - dt); d.Dodge += ((d.PassT > 0 ? Lane(ND[w[0]].Hw) * 1.7 : 0) - d.Dodge) * Math.Min(1, dt * 1.8);
        if (d.Gap < 1e8 && !d.Person && d.What != null && Math.Abs(d.What.Speed) < 14 && Math.Abs(c.Speed) < 14) { if (d.Jam > 2.4 && d.PassT <= 0 && ND[w[0]].Hw > 40 && Free(d, cars)) { d.PassT = 6; d.Back = 0.7; } else if (d.Jam > 5 && d.ShoveT <= 0 && !d.What.Player) { d.ShoveT = 1 + rnd.NextDouble() * 2; d.Jam -= 1.5; } }
        bool two = Two.On(w[0], w[1]) && Two.On(w[^2], w[^1]) && d.C.Kind.Name != "tractor"; if (two && d.Gap < 190 && !d.Person && d.What is { } slow && slow.Speed < d.V0 * 1.3 && d.FastK < .1 && Passable(d, cars)) d.FastT = 7; d.FastT -= dt; d.FastK += ((two && (d.Hasty || d.FastT > 0) ? 1 : 0) - d.FastK) * Math.Min(1, dt * 1.1); double want = d.V0 * (two ? d.Hasty ? 1.85 : 1.55 : 1) * (1 - 0.62 * Math.Min(1, bend * 1.25)); if (d.Tight || d.To >= 0) want = Math.Min(want, 95); if (d.ShoveT > 0 && !d.Person && d.What?.Player != true) want = Math.Min(want, 70); else if (d.Gap < 1e8) { want = d.Gap < 16 ? 0 : Math.Min(want, d.Ov * 0.85 + (d.Gap - 12) * 1.7); if (Math.Abs(c.Speed) < 14) d.Jam += dt; } else d.Jam = Math.Max(0, d.Jam - dt * 2);
        if (Math.Abs(c.Speed) < 9 && want > 40) { d.Stuck += dt; if (d.Stuck > (d.Veer != 0 || d.Tight || feel.Inside(c.X, c.Y, c.R + 2) ? 1 : 2.4)) { d.Stuck = 0; d.Back = 1.1; d.Jam += 3; if (++d.Bad >= 2 && !c.Player) { d.To = Open(c); if (d.To < 0) d.To = Open(c, true); if (d.Bad >= 5) d.Jam = 9; } } } else d.Stuck = 0;
        return new Pedals { Up = c.Speed < want, UpAmt = 1, Down = c.Speed > want + (want < 5 ? 2 : 25), DownAmt = 1, Steer = steer };
    }
    // back the way he came, or as good as
    bool Sharp(int a, int b, int e) { if (a == e) return true; var A = ND[a]; var B = ND[b]; var E = ND[e]; return Math.Abs(CarSim.WrapA(Math.Atan2(E.Y - B.Y, E.X - B.X) - Math.Atan2(B.Y - A.Y, B.X - A.X))) > 2.5; }
    // past the corner already: nearer to the next bit of road, and along it, than to the bit he was on. (He can't turn in less than about 52, and some corners are tighter than that: he'd go round and round looking for the end of it)
    static bool Nearer(CarSim c, in Node a, in Node b, in Node e)
    {
        double dx = c.X - b.X, dy = c.Y - b.Y; if (dx * dx + dy * dy > 140 * 140) return false; double ex = e.X - b.X, ey = e.Y - b.Y, l = Math.Sqrt(ex * ex + ey * ey); if (l < 1) return true; double on = (dx * ex + dy * ey) / l; return on > 4 && Off(c, b, e) < Off(c, a, b) - 2;
        static double Off(CarSim c, in Node a, in Node b) { double x = b.X - a.X, y = b.Y - a.Y, t = Math.Clamp(((c.X - a.X) * x + (c.Y - a.Y) * y) / Math.Max(1, x * x + y * y), 0, 1); x = a.X + x * t - c.X; y = a.Y + y * t - c.Y; return Math.Sqrt(x * x + y * y); }
    }
    // the road he wants is behind him (the end of a lane, or the border for a guard): he turns in the road as anybody would, over to the far side, back, and away. left: how far round it is to where he wants to go
    Pedals? Turning(Driver d, double left, double dt)
    {
        var c = d.C.Sim; double v = Math.Abs(c.Speed); if (d.To >= 0 || c.Player && d.Round == 0) { d.Round = 0; return null; }
        if (d.Round == 0) { if (Math.Abs(left) < (Math.Abs(d.Wound) > Math.PI * 1.25 ? .9 : 2.1)) return null; if (v > 90) return c.Speed > 0 ? new Pedals { Down = true, DownAmt = 1 } : new Pedals { Up = true, UpAmt = 1 }; d.Round = 1; d.RoundT = 0; d.Stuck = 0; }
        if (Math.Abs(left) < .8) { d.Round = 0; return null; } d.RoundT += dt; double way = Math.Abs(left) > 2.6 ? 1 : Math.Sign(left);   // (to the right, across the road, as he drives on the left)
        double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle), nose = d.Round * (c.Len / 2 + 9); bool wall = feel.Shut(c.X + ca * nose, c.Y + sa * nose, 7) || feel.Wet(c.X + ca * nose, c.Y + sa * nose, 0), stop = d.RoundT > .7 && v < 7;
        if (d.RoundT > .35 && (wall || stop || d.RoundT > 1.7)) { d.Round = -d.Round; d.RoundT = 0; } return d.Round > 0 ? new Pedals { Up = c.Speed < 62, UpAmt = 1, Down = c.Speed > 80, DownAmt = 1, Steer = way } : new Pedals { Down = c.Speed > -55, DownAmt = 1, Steer = c.Speed > 0 ? way : -way };
    }
    // stuck, and stuck again: the nearest bit of road he can drive straight to, or -1. (hard: through a hedge if need be)
    int Open(CarSim c, bool hard = false) { int best = -1; double bd = 1e18; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) foreach (int i in By.At(c.X + a * 700, c.Y + b * 700)) { var n = ND[i]; double dx = n.X - c.X, dy = n.Y - c.Y, d = dx * dx + dy * dy; if (d >= bd || d < 60 * 60 || d > 700 * 700 || n.Code > 3 || n.To.Length == 0 || !SameLevel(i, c.X, c.Y, c.Lev.Z)) continue; int m = (int)(Math.Sqrt(d) / 14) + 1; bool ok = true; for (int k = 2; k <= m && ok; k++) ok = !feel.Shut(c.X + dx * k / m, c.Y + dy * k / m, 20, hard) && !feel.Wet(c.X + dx * k / m, c.Y + dy * k / m, 0); if (ok) { bd = d; best = i; } } return best; }
    // a wall close by one side of the nose: turn from it
    void Veer(Driver d) { var c = d.C.Sim; bool At(double a, double far) => feel.Shut(c.X + Math.Cos(c.Angle + a) * far, c.Y + Math.Sin(c.Angle + a) * far, 6); bool l = At(-.75, 32) || At(-.4, 48), r = At(.75, 32) || At(.4, 48); d.Veer = l == r ? 0 : l ? 1 : -1; }
    // two at a junction, each waiting on the other: the one with the lower number goes, and leans away from the other
    readonly Dictionary<CarSim, Driver> of = new(); int nos;
    double Knot(Driver d) { var c = d.C.Sim; if (d.No == 0) { d.No = ++nos; of[c] = d; } if (d.What == null || d.Gap > 60) return 0; if (Math.Abs(c.Speed) < 14 && d.Jam > 1 && d.ShoveT <= 0 && !d.What.Player && of.TryGetValue(d.What, out var o) && o.No > d.No && o.What == c && Math.Abs(d.What.Speed) < 14) d.ShoveT = 1.6; if (d.ShoveT <= 0) return 0; double y = -(d.What.X - c.X) * Math.Sin(c.Angle) + (d.What.Y - c.Y) * Math.Cos(c.Angle); return y > 6 ? -.45 : y < -6 ? .45 : 0; }
    // is there room beside him in the fast lane, and nobody coming up it?
    static bool Passable(Driver d, List<CarSim> cars) { var c = d.C.Sim; double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle); foreach (var o in cars) { if (o == c) continue; double dx = o.X - c.X, dy = o.Y - c.Y, lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca; if (lx > -260 && lx < 230 && ly > 34 && ly < 105) return false; } return true; }
    // is the other side of the road clear enough to pull out?
    static bool Free(Driver d, List<CarSim> cars) { var c = d.C.Sim; var but = d.What; double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle); foreach (var o in cars) { if (o == c || o == but) continue; double dx = o.X - c.X, dy = o.Y - c.Y, lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca + d.Dodge; if (lx > -c.Len && lx < (Math.Cos(o.Angle - c.Angle) < 0 ? 600 : 260) && ly > 14 && ly < 100) return false; } return true; }
    void Look(Driver d, double reach, List<CarSim> cars, List<(double x, double y)> people)
    {
        var c = d.C.Sim; double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle); d.Gap = 1e9; d.Ov = 0; d.What = null; bool See(double x, double y, double half, double side) { double dx = x - c.X, dy = y - c.Y; if (Math.Abs(dx) > reach + 80 || Math.Abs(dy) > reach + 80) return false; double lx = dx * ca + dy * sa - c.Len / 2 - half, ly = Math.Abs(-dx * sa + dy * ca); if (lx > -half * 2 && lx < reach && ly < c.Wid / 2 + side && lx < d.Gap) { d.Gap = lx; return true; } return false; }
        bool by = feel.ByLevels(c.X, c.Y); foreach (var o in cars) if (o != c && !(by && feel.Apart(c.X, c.Y, c.Lev.Z, o.X, o.Y, o.Lev.Z)) && See(o.X, o.Y, o.Len / 2 * 0.8, o.Wid / 2 + (d.PassT > 0 ? 0 : 4))) { d.What = o; d.Ov = Math.Max(0, o.Speed) * Math.Max(0, Math.Cos(o.Angle - c.Angle)); d.Person = false; } for (int i = 0; i < people.Count; i++) if (people[i] is var p && !(by && PeopleZ != null && i < PeopleZ.Count && feel.Apart(c.X, c.Y, c.Lev.Z, p.x, p.y, PeopleZ[i])) && See(p.x, p.y, 6, 9)) { d.What = null; d.Ov = 0; d.Person = true; d.Who = p; }
    }
}
