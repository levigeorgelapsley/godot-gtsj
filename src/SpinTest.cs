using Godot;
using System;
using System.Collections.Generic;

/// --spin: the traffic by itself about every town, looking for anybody going round and round on the one spot. Half the time a car is shoved off the road now and then, as he does to them. --spin=town: only that one
public partial class Main
{
    void SpinTest()
    {
        var dice = new Random(11); var none = new List<(double, double)>(); const double dt = 1 / 60.0; double gone = 0; int all = 0, shown = 0, shoves = 0, stood = 0; double hours = 0; string only = args["spin"]; if (only == "1" || only == "true") only = ""; var why = new SortedDictionary<string, int>(); long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        foreach (var town in feel.Towns) foreach (bool shove in new[] { false, true })
            {
                if (only != "" && !town.Name.Replace(" ", "").Equals(only, StringComparison.OrdinalIgnoreCase)) continue; int spun = 0; var l = new List<CarSim>(); foreach (var d in drivers) l.Add(d.C.Sim); void Away(Traffic.Driver d) { int i = traffic.Some(town.X, town.Y, 0, 2800, j => !l.Exists(c => Math.Abs(c.X - traffic.ND[j].X) < 110 && Math.Abs(c.Y - traffic.ND[j].Y) < 110)); if (i >= 0) traffic.Put(d, i); }
                foreach (var d in drivers) Away(d); int n = drivers.Count; var sum = new double[n]; var was = new double[n]; var ax = new double[n]; var ay = new double[n]; var still = new double[n]; for (int i = 0; i < n; i++) was[i] = l[i].Angle;
                for (int f = 0; f < 60 * 150; f++)
                {
                    if (shove && f % 240 == 100) { var c = l[dice.Next(n)]; double a = dice.NextDouble() * 6.28; for (double r = 170; r > 50; r -= 20) { double x = c.X + Math.Cos(a) * r, y = c.Y + Math.Sin(a) * r; if (feel.Shut(x, y, 26) || feel.Wet(x, y, 10)) continue; c.X = x; c.Y = y; c.Angle = dice.NextDouble() * 6.28; c.Speed = c.Vx = c.Vy = 0; shoves++; break; } }
                    for (int i = 0; i < n; i++) l[i].Step(traffic.Drive(drivers[i], dt, l, none), dt); for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) CarSim.Collide(l[i], l[j]);
                    for (int i = 0; i < n; i++)
                    {
                        var c = l[i]; var d = drivers[i]; gone += Math.Abs(c.Speed) * dt; sum[i] += CarSim.WrapA(c.Angle - was[i]); was[i] = c.Angle; still[i] = Math.Abs(c.Speed) < 12 ? still[i] + dt : 0; if (Far(c.X, c.Y, ax[i], ay[i]) > 230) { ax[i] = c.X; ay[i] = c.Y; sum[i] = 0; }
                        if (still[i] > 40) { stood++; still[i] = 0; Away(d); continue; } if (Math.Abs(sum[i]) < Math.PI * 4) continue; spun++; string k = (d.To >= 0 ? "making for a bit of road" : "on his way") + (d.Tight ? ", tight" : "") + (d.Bad > 0 ? ", been stuck" : ""); why[k] = why.GetValueOrDefault(k) + 1; var g = traffic.ND[d.To >= 0 ? d.To : d.Way[1]];
                        if (shown++ < 14) GD.Print($"    {town.Name}: {d.C.Kind.Name} at {c.X:0},{c.Y:0}, {k}, goin' {c.Speed:0}, turn {c.Turn:0.00}, {Far(c.X, c.Y, g.X, g.Y):0} from it; way {string.Join(" ", d.Way.ConvertAll(q => $"{traffic.ND[q].X:0},{traffic.ND[q].Y:0}").GetRange(0, 3))}"); sum[i] = 0; Away(d);
                    }
                }
                all += spun; hours += n * 150 / 3600.0; GD.Print($"  {town.Name}{(shove ? ", with some shoved off the road" : "")}: {spun} went round and round");
            }
        foreach (var (k, v) in why) GD.Print($"  {v}: {k}"); GD.Print($"  {hours:0.0} hours of driving at {gone / hours / 3600:0} on average, {shoves} shoved, {stood} stood still for 40 s; {(System.Diagnostics.Stopwatch.GetTimestamp() - t0) / (double)System.Diagnostics.Stopwatch.Frequency:0} s"); all += SpinLaw(only); GD.Print(all == 0 ? "spin: all as it should be" : $"spin: {all} WRONG"); GetTree().Quit();
    }
    // the ones who are after somebody or in a hurry (guards, and the cars in the jobs) steer by other sums: from anywhere, faced any way, off by road to somewhere else
    int SpinLaw(string only)
    {
        var dice = new Random(5); const double dt = 1 / 60.0; int all = 0, runs = 0, there = 0, shown = 0; var c = drivers[0].C; var s = c.Sim;
            // the scraps of lane a guard can only go up and down, as he can't cross the border: the game stopped for good there once
            for (int i = 0, scraps = 0; i <= traffic.ND.Count; i++) { if (i == traffic.ND.Count) { GD.Print($"  scraps of lane by the border with no way out for a guard: {scraps}, and drove on every one"); break; } var n = traffic.ND[i]; foreach (bool side in new[] { true, false }) if (n.To.Length > 0 && traffic.Nth[i] == side) foreach (int j in n.To) if (traffic.Nth[j] == side && traffic.Onward(j, i, side) == j && traffic.Onward(i, j, side) == i && Far(n.X, n.Y, traffic.ND[j].X, traffic.ND[j].Y) < 125 && (n.To.Length > 1 || traffic.ND[j].To.Length > 1)) { scraps++; var d = new Traffic.Driver { C = c, V0 = 190, Side = side, Way = new List<int> { i, j } }; SetCar(c, n.X, n.Y, 0); for (int f = 0; f < 600; f++) s.Step(traffic.Drive(d, dt, sims, new List<(double x, double y)>()), dt); } }
            foreach (var town in feel.Towns)
            {
                if (only != "" && !town.Name.Replace(" ", "").Equals(only, StringComparison.OrdinalIgnoreCase)) continue; foreach (var d in drivers) if (d.C != c) { int i = traffic.Some(town.X, town.Y, 200, 3500, j => true); if (i >= 0) traffic.Put(d, i); }
                for (int run = 0; run < 14; run++)
                {
                    int a = traffic.Some(town.X, town.Y, 0, 2500, j => true), b = traffic.Some(town.X, town.Y, 2500, 5500, j => true); if (a < 0 || b < 0) continue; var A = traffic.ND[a]; var B = traffic.ND[b]; double x = A.X + dice.Next(-60, 60), y = A.Y + dice.Next(-60, 60); if (feel.Shut(x, y, 26)) { x = A.X; y = A.Y; } SetCar(c, x, y, dice.NextDouble() * 6.28); var q = new Cop { C = c }; double sum = 0, was = s.Angle, ax = x, ay = y, best = 1e9; runs++;
                    for (int f = 0; f < 60 * 45; f++)
                    {
                        Pedals p; if (q.Back > 0) { q.Back -= dt; p = new Pedals { Down = true, DownAmt = 1, Steer = q.BackS }; } else { q.WayT -= dt; var (st, v) = ByRoad(q, s, B.X, B.Y, 480, dt); p = Going(q, s, st, v, 20, dt); } s.Step(p, dt); double far = Far(s.X, s.Y, B.X, B.Y); best = Math.Min(best, far); if (far < 170) { there++; break; }
                        sum += CarSim.WrapA(s.Angle - was); was = s.Angle; if (Far(s.X, s.Y, ax, ay) > 230) { ax = s.X; ay = s.Y; sum = 0; } if (Math.Abs(sum) > Math.PI * 4) { all++; if (shown++ < 8) GD.Print($"    in a hurry, {town.Name}: round and round at {s.X:0},{s.Y:0}, goin' {s.Speed:0}, {far:0} from where he's goin', way {q.Way.Count} long, at {q.At}: {string.Join(" ", q.Way.ConvertAll(k => $"{traffic.ND[k].X:0},{traffic.ND[k].Y:0}").GetRange(0, Math.Min(5, q.Way.Count)))}"); break; }
                    }
                }
            }
        GD.Print($"  in a hurry: {runs} goes, {there} got there in 45 s, {all} went round and round"); return all;
    }
}
