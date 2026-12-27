using Godot;
using System;
using System.Collections.Generic;

/// --showroom: every sort of vehicle there is, made, driven, turned, got into and out of, and the long ones run at walls and sent round the roads by themselves
public partial class Main
{
    int showN; void ShowroomTest()
    {
        CarSim.OneRound = args.ContainsKey("oneround"); int bad = 0; void Is(string what, bool ok, string how) { if (!ok) bad++; GD.Print($"  {what}: {(ok ? "yes" : "NO")} ({how})"); } var (x0, y0) = Open(); double hx = px, hy = py; var luck = new Random(41);
        foreach (var (name, kind) in kinds)
        {
            var c = kind.Make(root, feel); Add(c); var s = c.Sim; s.X = x0; s.Y = y0; s.Angle = .3; for (int i = 0; i < 120; i++) s.Step(new Pedals { Up = true, UpAmt = 1 }, 1 / 60.0); double fast = s.Speed, a0 = s.Angle; for (int i = 0; i < 60; i++) s.Step(new Pedals { Up = true, UpAmt = 1, Steer = 1 }, 1 / 60.0); double turned = Math.Abs(CarSim.WrapA(s.Angle - a0)); s.X = hx + 40; s.Y = hy; s.Vx = s.Vy = s.Speed = 0; c.Show(.016, 0);
            foreach (var o in cars) if (o != c && Far(o.Sim.X, o.Sim.Y, hx, hy) < 200) o.Sim.X += 4000; px = hx; py = hy; InOut(); bool got = car == c; if (got) { InOut(); } bool off = car == null && me.Root.Visible; double out_ = Far(px, py, s.X, s.Y);
            Is(name, c.Wheels.Count >= 4 && fast > 60 && turned > .3 && got && off && out_ > s.Wid / 2 && out_ < 62, $"{c.Wheels.Count} wheels, {fast * 119 / 625:0} on the clock after 2 s in a field, turned {turned:0.0}, {(got ? "in" : "NOT IN")} and {(off ? "out" : "NOT OUT")}"); cars.Remove(c); sims.Remove(s); c.Root.QueueFree();
        }
        foreach (string name in new[] { "polo", "boxlorry", "tanker" })
        {
            if (!kinds.TryGetValue(name, out var kind)) continue; var c = kind.Make(root, feel); var s = c.Sim; int runs = 0, spun = 0, steps = 0, inWall = 0, touch = 0; for (int r = 0; r < 60; r++) { int n = traffic.Some(hx, hy, 0, 2500, j => InTown(j)); if (n < 0) continue; runs++; s.X = traffic.ND[n].X; s.Y = traffic.ND[n].Y; s.Angle = luck.NextDouble() * 6.28; s.Vx = s.Vy = s.Speed = s.Steer = 0; for (int f = 0; f < 150; f++) { double was = s.Angle; s.Step(new Pedals { Up = true, UpAmt = 1, Steer = Math.Sin(r + f * .02) * .5 }, 1 / 60.0); if (Math.Abs(CarSim.WrapA(s.Angle - was)) > .2) spun++; if (f > 40) { steps++; if (feel.Inside(s.X + Math.Cos(s.Angle) * (s.Len / 2 - s.Wid / 2), s.Y + Math.Sin(s.Angle) * (s.Len / 2 - s.Wid / 2), s.Wid / 2 + 5)) touch++; foreach (int e in new[] { -1, 0, 1 }) { double u = e * (s.Len / 2 - s.Wid / 2); if (feel.Inside(s.X + Math.Cos(s.Angle) * u, s.Y + Math.Sin(s.Angle) * u, 0)) { inWall++; break; } } } } }
            var d = new Traffic.Driver { C = c, V0 = Showroom.Of(name)?.V0 is > 0 and var v ? v : 190 }; int at = traffic.Some(hx, hy, 600, 3000, j => traffic.ND[j].Code == 0); if (at < 0) at = Near(hx, hy); traffic.Put(d, at); double gone = 0, still = 0, worst = 0; var only = new List<CarSim> { s }; var none = new List<(double, double)>(); for (int f = 0; f < 60 * 240; f++) { double x = s.X, y = s.Y; s.Step(traffic.Drive(d, 1 / 60.0, only, none), 1 / 60.0); double m = Far(s.X, s.Y, x, y); gone += m; if (Math.Abs(s.Speed) < 12) { still += 1 / 60.0; worst = Math.Max(worst, still); } else still = 0; }
            Is($"{name} against the walls", spun == 0 && inWall * 200 < steps && touch > 200, $"{runs} runs, {spun} sudden turns, an end or the middle inside a wall {100.0 * inWall / Math.Max(1, steps):0.00} steps in 100, its nose against one {100.0 * touch / Math.Max(1, steps):0.0}"); Is($"{name} by itself for four minutes", gone > 240 * 45 && worst < 20, $"{gone / 7.5:0} m, longest stop {worst:0.0} s"); c.Root.QueueFree();
        }
        // everybody in the traffic swapped, over and over: as many cars as before, nobody in two at once, and all of them either about or standing by
        int cars0 = cars.Count, sims0 = sims.Count, sp = spares.Count; for (int i = 0; i < 400; i++) { var d = drivers[i % drivers.Count]; Another(d); traffic.Put(d, traffic.Some(hx, hy, 300, 3000, j => traffic.ND[j].Code <= 2)); } var seen = new HashSet<Car>(cars); foreach (var c in spares) seen.Add(c); bool same = cars.Count == cars0 && sims.Count == sims0 && spares.Count == sp && seen.Count == cars0 + sp; for (int i = 0; i < cars.Count; i++) same &= sims.Contains(cars[i].Sim); Is("cars out of sight are swapped", same && Swapped > 200 && spares.TrueForAll(c => !c.Root.Visible), $"{Swapped} swaps, {cars.Count} about, {spares.Count} standing by");
        GD.Print(bad == 0 ? "showroom: all as it should be" : $"showroom: {bad} WRONG"); GetTree().Quit();
    }
}
