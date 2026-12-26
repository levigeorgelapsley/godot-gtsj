using Godot;
using System;
using System.Collections.Generic;

/// --jobs, with --headless --fixed-fps 60: a robot plays every job from the talk to the pay. It goes wrong once at every place there is to try again from (battered, lifted, too slow, wrecked, got away), and tries again. It's put down near where it's wanted and goes the last of it itself.
/// --jobs=2/3: the second of three lots (they can be done side by side). --jobs=race,tail: only those. --jobs=save: only the saving and the story. --real: it drives every yard of it and never goes wrong on purpose, to see how long there is and how hard it is
public partial class Main
{
    Pedals? jobHands; List<Job> jtDo; int jtI, jtS = -1, jtBad, jtK = -9, jtHow, jtFails, jtMoney, jtLifts, jtWant; double jtClock, jtLast, jtT, jtAll, jtE, jtHurt, jtLife, jtGunT, jtStuck, jtSX, jtSY, jtRamT; readonly HashSet<int> jtFailed = new(); Cop jtMind; readonly Foot jtFoot = new(); string jtWhy = "", jtReal = ""; bool jtPlaced;
    void Jt(string what, bool ok) { GD.Print($"  {what}: {(ok ? "yes" : "NO")}"); if (!ok) jtBad++; } void JtPress(Key k) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on }); }
    void JobsTest(double dt)
    {
        bool real = args.ContainsKey("real"); jtT += dt; jtAll += dt; jobHands = car != null ? Whoa(car.Sim) : null; var h = Him(); if (jtS == 1 && life < jtLife) jtHurt += jtLife - life; jtLife = life;
        switch (jtS)
        {
            case -1:
                {
                    string a = args["jobs"]; jtDo = new(jobs); if (a.Contains('/')) { var f = a.Split('/'); int n = int.Parse(f[0]) - 1, of = int.Parse(f[1]); jtDo.Clear(); for (int i = 0; i < jobs.Count; i++) if (i % of == n) jtDo.Add(jobs[i]); if (n == 0) { JtStory(); JtSave(a.Replace('/', '-')); } } else if (a == "save") { jtDo.Clear(); JtStory(); JtSave("s"); } else if (a != "" && a != "1") jtDo.RemoveAll(j => Array.IndexOf(a.Split(','), j.Id) < 0); else { JtStory(); JtSave("all"); } jtS = 0; jtT = 0; keysTill = 0; return;
                }
            case 0:
                if (jtI >= jtDo.Count) { GD.Print(jtBad == 0 ? $"jobs: all as it should be ({jtDo.Count} played, {jtFails} times botched and tried again, {jtAll / 60:0} minutes of game)" : $"jobs: {jtBad} WRONG"); GetTree().Quit(); jtS = 99; return; }
                if (jtT < .1) return; { var j = jtDo[jtI]; if (!jtPlaced) { done.Clear(); void With(string id) { foreach (var q in JobOf(id).After) { With(q); done[q] = 1; } } With(j.Id); foreach (var o in jobs) if (o != j && o.Who == j.Who && !o.Side && !Did(o.Id)) done[o.Id] = 1; if (car != null) { car.Sim.Speed = car.Sim.Vx = car.Sim.Vy = 0; InOut(); } Forgiven(null); life = 100; talk.Clear(); var w = givers[j.Who]; double a = w.StayFace; px = w.StayX + Math.Cos(a) * 26; py = w.StayY + Math.Sin(a) * 26; pface = yaw = a + Math.PI; pvx = pvy = 0; cinit = false; var k = KerbCar(px, py, 90); SetCar(mine, k.x, k.y, k.a); jtPlaced = true; jtT = .1; jtMoney = money; openedT = 0; GD.Print($"{j.Id}, {j.Name}"); return; }
                    if (jtT < 1.5) return; if (jtT < 1.5 + dt * 1.5) { var w = givers[j.Who]; Jt($"{Called(j.Who)} is standing there with it (\"{offerNow}\")", w.B.Root.Visible && offerNow.StartsWith("Talk to") || j.Side && offerNow.Contains(":")); JtPress(Key.E); return; }
                    if (jtT < 2.2) return; if (run == null || run.J != j) { Jt("the job begins", false); jtPlaced = false; jtI++; jtT = 0; return; } jtS = 1; jtK = -9; jtT = jtHurt = 0; jtFailed.Clear(); jtHow = jtI; jtReal = ""; }
                return;
            case 1:
                if (run == null) { if (again != null) { if (real) { GD.Print($"    botched: {failWhy} (tryin' again)"); jtFails++; if (++jtWant > 25) { Jt("it can be done", false); again = null; } else jtS = 3; jtT = 0; return; } Jt($"nothing goes wrong by itself (\"{failWhy}\")", false); again = null; jtS = 4; jtT = 0; return; } jtS = 4; jtT = 0; return; }
                jtClock = run.Clock; if (args.ContainsKey("say") && (int)(jtT * 60) % 300 == 0) { GD.Print($"      {jtT:0}: he's at {h.x:0},{h.y:0} goin' {h.v:0}; {run.V:0.00} {run.Count} {bid}"); foreach (var (k, q) in run.Cars) GD.Print($"        {k} {q.Mode} at {q.C.Sim.X:0},{q.C.Sim.Y:0} goin' {q.C.Sim.Speed:0}, {Far(q.C.Sim.X, q.C.Sim.Y, h.x, h.y):0} off, {q.Hp:0} left, put on {putOn}"); } if (run.K != jtK) { if (real && jtK >= 0) GD.Print($"    step {jtK} took {jtT:0} s{(run.Clock > 0 ? $", {run.Clock:0} on the clock" : "")}{(jtHurt > 0 ? $", {jtHurt:0} hurt" : "")}"); jtK = run.K; jtT = jtHurt = jtRamT = jtStuck = 0; jtMind = null; if (goal == null && run.Now.To != null) goal = run.Now.To(); }
                if (veilT > .3) return; if (!real && run.From == run.K && !jtFailed.Contains(run.K) && run.Since > 1.2 && meRag == null) { jtFailed.Add(run.K); JtBotch(); return; }
                if (jtT > (real ? 900 : 150)) { var w = run.Now; Jt($"step {run.K}, \"{(w.Words != null ? w.Words() : w.Text)}\" gets done (he's at {h.x:0},{h.y:0}, it's at {goal?.x:0},{goal?.y:0}; \"{bid}\", {run.Count}, {run.V:0.0})", false); foreach (var f in run.Foes) if (!f.Foe.Out) GD.Print($"      {f.Foe.Name} at {f.X:0},{f.Y:0} {f.Mood} life {f.Life:0}"); talk.Clear(); Tidy(); again = null; jtS = 5; jtT = 0; return; }
                jtLast = jtT; if (jtT > .5) JtPlay(h, dt, real); return;
            case 2:   // (it should have gone wrong)
                if (run == null) { Jt($"  step {jtK} botched: \"{failWhy}\"", again != null && failWhy.Contains(jtWhy)); jtFails++; jtS = 3; jtT = 0; return; } if (jtT > 6) { Jt($"  step {jtK} goes wrong ({jtWhy})", false); jtS = 1; jtT = 0; } return;
            case 3:
                if (again == null) { Jt($"  he can go again (after {jtT:0} s)", run != null && run.K == run.From && run.Again); jtS = run != null ? 1 : 4; jtK = -9; jtT = 0; if (run != null) { var s = run.Now; if (run.At.Car != null) { Jt("  and he's in what he was in", car != null && (run.At.Car == "mine" ? car == mine : run.Cars.TryGetValue(run.At.Car, out var q) ? car == q.C : true)); } foreach (var w in run.Foes) if (w.B.Root.Visible == false) Jt("  they're there", false); } return; }
                if (jtT > 60) { Jt("  he's let go again", false); again = null; jtS = 4; return; } if (meRag == null && liftT < 0 && againT > 1 && (int)(jtT * 60) % 40 == 0) { if (!real || jtT > 1) JtPress(Key.E); } return;
            case 4:
                { if (jtT < .3) return; var j = jtDo[jtI]; Jt($"it's done and paid (€{money - jtMoney})", Did(j.Id) && run == null && money - jtMoney >= (j.Side ? 10 : j.Pay) - (j.Id == "circuit" ? 25 : 0)); if (real) GD.Print($"    the last step took {jtLast:0} s, {jtClock:0} on the clock"); if (car != null) { car.Sim.Speed = car.Sim.Vx = car.Sim.Vy = 0; InOut(); } jtS = 5; jtT = 0; return; }
            case 5:   // well away from there: is it all tidied up
                if (jtT < .3) { var p = JobPlace(Math.Abs(h.y - 60000) < 40000 ? "airstrip2" : "pier2"); px = p.x; py = p.y; cinit = false; return; } if (jtT < 12) return; { int on = 0; foreach (var w in actors) if (w.B.Root.Visible) on++; int left = 0; foreach (var q in jcars) if (q.C != car) left++; Jt($"nobody and nothing left lyin' about ({on} people, {left} cars; {folk.Count} people and {cars.Count} cars in the world)", on == 0 && left == 0); } CullLoose(true); jtI++; jtS = 0; jtT = 0; jtPlaced = false; jtWant = 0; return;
        }
    }
    /// makes a hames of it, a different way every time
    void JtBotch()
    {
        var s = run.Now; jtT = 0; jtS = 2; for (int i = 0; i < 9; i++) switch (jtHow++ % 6)
            {
                case 0: jtWhy = "tar bate"; if (car != null) { car.Sim.Speed = car.Sim.Vx = car.Sim.Vy = 0; InOut(); } life = 1; Hurt(50, new Vector3(1, 0, 0), 80); return;
                case 1: if (run.Clock <= 0) continue; jtWhy = ""; run.Clock = .02; return;
                case 2: if (car == null || JobOf(car) is not { } q) continue; jtWhy = "wrecked"; q.Hp = .01; q.Last = -9; q.Skip = 0; car.Sim.Vx += 400; return;
                case 3: if (s.Kind is not (Do.Stop or Do.Tail or Do.Catch or Do.Beat)) continue; jtWhy = ""; { int n = traffic.Some(Him().x, Him().y, 6000, 9000, j => true); var at = traffic.ND[n]; if (car != null) SetCar(car, at.X, at.Y, 0); else { px = at.X; py = at.Y; } } if (s.Kind == Do.Beat) run.Lost = 11.8; else run.Lost = 9.9; return;
                case 4: if (jtLifts >= 2) continue; jtLifts++; jtWhy = "Lifted"; Lift(); return;
                case 5: if (s.Kind != Do.Race) continue; jtWhy = "first"; foreach (var (k, r) in run.Cars) if (k == "rival1") { var e = traffic.ND[r.Way[^1]]; SetCar(r.C, e.X, e.Y, 0); } run.Since = 5; return;
            }
    }
    /// does what the step asks, as anybody would
    void JtPlay((double x, double y, double vx, double vy, double v) h, double dt, bool real)
    {
        var r = run; var s = r.Now; if (real && life < 25 && s.Kind == Do.Beat) { } else if (life < 40) { life = 100; jtLife = 100; } if (!real && stars > 0 && s.Kind != Do.Lose) Forgiven(null); if (meRag != null || liftT >= 0) return; if (goal == null && s.To != null) goal = s.To();
        if (s.Kind is Do.Stop or Do.Tail && car == null && r.Cars.Count > 0) { SetCar(mine, h.x + 60, h.y, 0); px = mine.Sim.X; py = mine.Sim.Y; }
        bool want = s.Kind == Do.Ride || s.Ride != null && s.Ride != "foot" && !InIt(s.Ride) || s.Kind == Do.Fetch && car == null;
        if (want) { if (s.Kind == Do.Ride && car != null && !InIt(s.Ride)) { JtOut(); return; } if (car != null) { JtOut(); return; } Car c = s.Ride != null && r.Cars.TryGetValue(s.Ride, out var q) ? q.C : mine; if (c == mine && Far(c.Sim.X, c.Sim.Y, px, py) > 400) { var k = KerbCar(px, py, 60); SetCar(mine, k.x, k.y, k.a); } if (jtT < 1) return; px = c.Sim.X + Math.Sin(c.Sim.Angle) * 32; py = c.Sim.Y - Math.Cos(c.Sim.Angle) * 32; InOut(); if (car != c && car != null) GetIn(c); return; }
        switch (s.Kind)
        {
            case Do.Go: case Do.Fetch: if (goal is { } g) { if (s.Ride == "foot" && car != null && Far(g.x, g.y, h.x, h.y) < 260) { JtOut(); return; } if (car == null && s.Ride == null && Far(g.x, g.y, h.x, h.y) > 800) { if (Far(mine.Sim.X, mine.Sim.Y, px, py) > 300) { var k = KerbCar(px, py, 60); SetCar(mine, k.x, k.y, k.a); } px = mine.Sim.X; py = mine.Sim.Y; GetIn(mine); return; } if (car != null) { if ((int)(jtT * 60) % 1800 == 1799) GD.Print($"    (still at it: {h.x:0},{h.y:0} to {g.x:0},{g.y:0}, goin' {h.v:0}, {bid})"); JtDrive(g.x, g.y, 620, dt, real, true); } else JtWalk(g.x, g.y, 110, dt); } return;
            case Do.Use: if (car != null) { JtOut(); return; } if (goal is { } u) { double d = Far(u.x, u.y, px, py); if (offerNow == s.Ask && t - jtE > .5) { jtE = t; JtPress(Key.E); } if (d > 14) JtWalk(u.x, u.y, 100, dt); } return;
            case Do.Stay: { var q = s.To(); if (Far(q.x, q.y, px, py) > 45) JtWalk(q.x, q.y, 100, dt); if (!Pulled() && t - jtGunT > .8) { jtGunT = t; Change(); } return; }
            case Do.Beat: JtFight(dt); return;
            case Do.Lose: { if (real) { JtFlee(h, dt); return; } if (hunted && (jtT - jtE > 6 || jtT < jtE)) { jtE = jtT; int n = traffic.Some(h.x, h.y, 6000, 9000, j => traffic.ND[j].Code <= 2); var a = traffic.ND[n]; if (car != null) SetCar(car, a.X, a.Y, 0); else { px = a.X; py = a.Y; } } return; }
            case Do.Tail: { var c = r.Cars["tail"].C.Sim; double d = Far(c.X, c.Y, h.x, h.y); if (!real && jtT is > 20 and < 20.1) { var q = r.Cars["tail"]; var e = traffic.ND[q.Way[^9]]; q.D.Way = q.Way.GetRange(q.Way.Count - 9, 9); SetCar(q.C, e.X, e.Y, 0); var b = traffic.ND[q.Way[^30]]; SetCar(car, b.X, b.Y, 0); return; } JtDrive(c.X, c.Y, Math.Max(0, Math.Abs(c.Speed) + (d - 620) * .45), dt, true, false); return; }
            case Do.Race: { if (real) { if (r.Since > 3.2) JtDrive(goal.Value.x, goal.Value.y, 640, dt, true, false); } else if (r.Since > 6 && t - jtE > 2) { jtE = t; if (r.N == 0) foreach (var (k, q) in r.Cars) if (k.StartsWith("rival")) Jt($"  {q.Name} is off (goin' {q.C.Sim.Speed:0})", q.C.Sim.Speed > 60); var g2 = r.Gates[r.N]; int n = Road(g2.x, g2.y); SetCar(car, traffic.ND[n].X, traffic.ND[n].Y, 0); } return; }
            case Do.Stop: { var q = r.Cars["run"]; var c = q.C.Sim; double d = Far(c.X, c.Y, h.x, h.y); jtRamT += dt; if (!real && jtRamT > 45) { Jt($"  his car can be stopped (still {q.Hp:0} left in it after 45 s, {d:0} off)", false); q.Hp = 0; } if (!real && d > 900 && jtT > 2) { SetCar(car, c.X - Math.Cos(c.Angle) * 260, c.Y - Math.Sin(c.Angle) * 260, c.Angle); car.Sim.Speed = c.Speed; car.Sim.Vx = c.Vx; car.Sim.Vy = c.Vy; return; } if (d < 420) { double lead = d / 600; jtMind ??= new Cop { C = car }; jobHands = Going(jtMind, car.Sim, CarSim.WrapA(Math.Atan2(c.Y + c.Vy * lead - h.y, c.X + c.Vx * lead - h.x) - car.Sim.Angle) * 2.4, Math.Abs(c.Speed) + 190, 10, dt); if (jobHands is { } p) { p.Boost = true; jobHands = p; } } else JtDrive(c.X, c.Y, 640, dt, true, false); return; }
            case Do.Catch: { if (r.Men.TryGetValue("keeper", out var w)) { if (offerNow.StartsWith("Grab") && t - jtE > .3) { jtE = t; JtPress(Key.E); } JtWalk(w.X, w.Y, wind > .15 ? 119 : 60, dt, true); wind = Math.Clamp(wind - dt / 9, 0, 1); if (wind < .15) wind = 0.9; } return; }
        }
    }
    // away from the nearest guard, in his own car if it's to hand
    double jtFX, jtFY, jtFT; void JtFlee((double x, double y, double vx, double vy, double v) h, double dt)
    {
        if (car == null) { if (Far(mine.Sim.X, mine.Sim.Y, px, py) < 45) { InOut(); return; } JtWalk(mine.Sim.X, mine.Sim.Y, wind > .15 ? 119 : 90, dt, true); return; }
        if ((jtFT -= dt) < 0 || Far(jtFX, jtFY, h.x, h.y) < 900) { jtFT = 25; double gx = 0, gy = 0, bd = 1e18; foreach (var (x, y, _) in Guards()) { double d = Far(x, y, h.x, h.y); if (d < bd) { bd = d; gx = x; gy = y; } } int best = -1; double bs = -9; for (int i = 0; i < 24; i++) { int n = traffic.Some(h.x, h.y, 5000, 11000, j => traffic.ND[j].Code <= 2 && traffic.ND[j].To.Length > 0); if (n < 0) continue; var q = traffic.ND[n]; double s = bd > 1e17 ? 1 : -((q.X - h.x) * (gx - h.x) + (q.Y - h.y) * (gy - h.y)) / Far(q.X, q.Y, h.x, h.y) / Math.Max(1, bd); if (s > bs) { bs = s; best = n; } } if (best >= 0) { jtFX = traffic.ND[best].X; jtFY = traffic.ND[best].Y; } }
        JtDrive(jtFX, jtFY, 660, dt, true, false);
    }
    void JtOut() { if (car == null) return; if (Math.Abs(car.Sim.Speed) < 55) InOut(); }
    void JtWalk(double x, double y, double v, double dt, bool far = false) { double d = Far(x, y, px, py); if (d > 700 && !far) { var k = Ring(x, y, 160, Math.Atan2(py - y, px - x)); px = k.x; py = k.y; cinit = false; return; } double a = d < 26 ? Math.Atan2(y - py, x - px) : Way(jtFoot, px, py, x, y, 7, dt); px += Math.Cos(a) * v * dt; py += Math.Sin(a) * v * dt; pface = yaw = a; Push(ref px, ref py, 7, true); }
    void JtDrive(double x, double y, double top, double dt, bool real, bool stop)
    {
        var c = car.Sim; double d = Far(x, y, c.X, c.Y); if (!real && d > 1500) { int n = traffic.Some(x, y, 700, 1200, j => traffic.ND[j].Code <= 2 && traffic.ND[j].To.Length > 0); if (n >= 0) { var a = traffic.ND[n]; var b = traffic.ND[a.To[0]]; SetCar(car, a.X, a.Y, Math.Atan2(b.Y - a.Y, b.X - a.X)); Shift(car); jtMind = null; return; } }
        jtMind ??= new Cop { C = car }; jtMind.C = car; jtMind.WayT -= dt; if (jtMind.Back > 0) { jtMind.Back -= dt; jobHands = new Pedals { Down = true, DownAmt = 1, Steer = jtMind.BackS }; return; }
        jtStuck += dt; if (jtStuck > 8) { if (Far(c.X, c.Y, jtSX, jtSY) < 60 && (!stop || d > 130)) { int n = Road(c.X, c.Y); var l = new List<int>(); if (Seek(n, Road(x, y), l, 60000) && l.Count > 4) { var a = traffic.ND[l[3]]; var b = traffic.ND[l[4]]; SetCar(car, a.X, a.Y, Math.Atan2(b.Y - a.Y, b.X - a.X)); Shift(car); } } jtStuck = 0; jtSX = c.X; jtSY = c.Y; }
        double gx = x, gy = y; if (d > 2600) { if (jtMind.Way.Count == 0 || jtMind.Way.Count < 6) { } } double t2 = stop ? Math.Min(top, Math.Max(40, (d - 60) * 1.1)) : top; if (stop && d < 85) { jobHands = Whoa(c); return; }
        // (a long way off it goes from bend to bend of the whole way, as the ones in the jobs do)
        if (d > 1500) { if (jtLong == null || jtLong.Count == 0 || Far(traffic.ND[jtLong[^1]].X, traffic.ND[jtLong[^1]].Y, x, y) > 700) { jtLong ??= new(); jtAt = 0; Seek(Road(c.X, c.Y), Road(x, y), jtLong, 60000); } if (jtLong.Count > 0) { int i = jtAt; double bd = 1e18; for (int k = jtAt; k < Math.Min(jtLong.Count, jtAt + 60); k++) { double e = Far(traffic.ND[jtLong[k]].X, traffic.ND[jtLong[k]].Y, c.X, c.Y); if (e < bd) { bd = e; i = k; } } if (bd > 900) jtLong.Clear(); else { jtAt = i; int a = i; while (a < jtLong.Count - 1 && Far(traffic.ND[jtLong[a]].X, traffic.ND[jtLong[a]].Y, c.X, c.Y) < 1100) a++; gx = traffic.ND[jtLong[a]].X; gy = traffic.ND[jtLong[a]].Y; } } }
        var (st, v) = ByRoad(jtMind, c, gx, gy, t2, dt); jobHands = Going(jtMind, c, st, v, 20, dt);
    }
    List<int> jtLong; int jtAt;
    void JtFight(double dt)
    {
        if (car != null) { JtOut(); return; } Walker w = null; double bd = 1e18; foreach (var q in run.Foes) if (!q.Foe.Out && q.Mood != Mood.Down) { double d = Far(q.X, q.Y, px, py) * (run.Now.Text.StartsWith("Keep") && q.Foe.Goal ? .5 : 1); if (d < bd) { bd = d; w = q; } } if (w == null) { return; } double dd = Far(w.X, w.Y, px, py); bool armed = HasGun("shotgun") || run.J.Id is "siege" or "rescue" or "finale"; if (armed != Pulled() && t - jtGunT > .8) { jtGunT = t; Change(); }
        double a = Math.Atan2(w.Y - py, w.X - px); pface = yaw = a; if (armed && Pulled()) { if (dd > 130 || !Open(px, py, w.X, w.Y, true)) JtWalk(w.X, w.Y, 100, dt); pface = yaw = a; if (dd < 170 && t - fireT > .75 && loadT <= 0) { if (shells == 0) loadT = 1.5; else { aiming = true; aimAt = new Vector3((float)Math.Cos(a), (float)((feel.Ground(w.X, w.Y) + (w.Mood == Mood.Rise ? 8 : 14) - feel.Ground(px, py) - 17) / Math.Max(20, dd)), (float)Math.Sin(a)).Normalized(); Trigger(); } } }
        else { if (dd > 17) JtWalk(w.X, w.Y, 100, dt); pface = yaw = a; if (dd < 24 && swingT > .5) Trigger(); }
    }

    // ---------------------------------------------------------------- the story by itself, and the save
    void JtStory()
    {
        GD.Print($"the story: {jobs.FindAll(j => !j.Side).Count} jobs, {jobs.FindAll(j => j.Side).Count} on the side"); done.Clear(); int most = 0, least = 99, left = 0; foreach (var j in jobs) if (!j.Side) left++; string order = ""; while (left > 0) { var open = jobs.FindAll(j => !j.Side && OpenJob(j)); if (open.Count == 0) break; most = Math.Max(most, open.Count); least = Math.Min(least, open.Count); done[open[0].Id] = 1; order += (order == "" ? "" : ", ") + $"{open[0].Id} ({open.Count})"; left--; } Jt($"it can all be done, in some order, with 1 to 4 to choose from at any time: {order}", left == 0 && least >= 1 && most <= 4); done.Clear();
        int bad = 0; foreach (var j in jobs) { if (!People_.ContainsKey(j.Who) || !givers.ContainsKey(j.Who)) { bad++; GD.Print($"    nobody called {j.Who}"); } foreach (var l in new[] { j.Intro, j.Outro }) foreach (var (who, w) in l) if (Wrap(Piece.Plain, w, 30, 880).Count > 3) { bad++; GD.Print($"    too long: {w}"); } } Jt("everybody with a job is somebody, and nobody goes on too long", bad == 0);
        bad = 0; foreach (var id in givers.Keys) { var w = givers[id]; double road = 1e18; foreach (int a in traffic.By.At(w.StayX, w.StayY)) road = Math.Min(road, Far(traffic.ND[a].X, traffic.ND[a].Y, w.StayX, w.StayY)); bool ok = !feel.Wet(w.StayX, w.StayY, 0) && !feel.Under(w.StayX, w.StayY, 0) && Bare(w.StayX, w.StayY, 6); if (!ok) { bad++; GD.Print($"    {id} is in a bad place: {w.StayX:0},{w.StayY:0}"); } } Jt("they're all standin' on dry clear ground", bad == 0);
        bad = 0; foreach (var id in new[] { "start", "post", "bingo", "packie", "chipper", "garda", "hall_killea", "west", "pub_carrigans", "killea", "health", "garage", "oldstation", "liffordgarda", "pub_strabane", "tinnie", "ballindrait", "bapvan", "shed", "quay", "pub_derry", "pub_stjohnston", "church", "shop", "bridie", "green", "chapel", "mart", "bookies", "tinnies", "bridge", "lifford", "courthouse", "dogs", "monreagh", "racers", "station", "foyle", "home", "diamond" }) { var p = JobPlace(id); var q = spotAt.GetValueOrDefault(id, (p.x, p.y)); double off = Far(p.x, p.y, q.x, q.y); var l = new List<int>(); bool way = Seek(Road(-6350, 4545), Road(p.x, p.y), l, 90000); if (off > 900 || feel.Wet(p.x, p.y, 0) || !way) { bad++; GD.Print($"    {id}: {p.x:0},{p.y:0} is {off:0} from where it's meant to be{(way ? "" : ", and there's no road to it")}"); } } Jt("every place in them can be driven to", bad == 0);
    }
    void JtSave(string part)
    {
        GD.Print("the save"); string real = ProjectSettings.GlobalizePath("user://gtsj.json"), was = System.IO.File.Exists(real) ? System.IO.File.ReadAllText(real) + System.IO.File.GetLastWriteTimeUtc(real).Ticks : ""; keepFile = $"jobs-test-{part}.json"; string at = KeepPath; foreach (string x in new[] { "", ".old", ".new" }) System.IO.File.Delete(at + x); Jt("no file is no trouble", !KeepRead());
        done.Clear(); done["pension"] = 1; done["taxi"] = 4; money = 321; keptWas = ""; KeepNow(true); done.Clear(); money = 5; Jt("what's done and what he has come back", KeepRead() && money == 321 && Did("pension") && done["taxi"] == 4 && !Did("race") && keepSaid == "the file");
        money = 400; KeepNow(true); System.IO.File.WriteAllText(at, "{\"money\":\"4"); money = 5; done.Clear(); Jt("half a file, and the one before it does", KeepRead() && money == 321 && Did("pension") && keepSaid == "the spare"); money = 500; KeepNow(true); Jt("a broken file never becomes the spare", Whole(at + ".old") != null);
        System.IO.File.WriteAllText(at, "\0\0rubbish"); System.IO.File.WriteAllText(at + ".old", ""); money = 7; Jt("both of them broken, and it goes on", !KeepRead() && money == 7); System.IO.File.WriteAllText(at, "{\"money\":\"lots\",\"jobs\":\"race:x,,:,pension\",\"nonsense\":\"1\",\"where\":null}"); money = 7; Jt("a good file with rubbish in it is read as far as it can be", KeepRead() && Did("race") && Did("pension")); System.IO.File.WriteAllText(at, "{\"jobs\":7}"); System.IO.File.Delete(at + ".old"); Jt("nor does the wrong kind of thing trouble it", !KeepRead());
        done["race"] = 1; money = 99; paused = true; jobBook = true; sure = 0; BookKey(Key.Delete); bool one = Did("race"); BookKey(Key.Delete); bool two = Did("race"); BookKey(Key.Delete); Jt("starting over asks twice, and then it's all gone", one && two && !Did("race") && money == 40 && !paused); money = 1; Jt("and that's written down", KeepRead() && money == 40 && done.Count == 0);
        foreach (string x in new[] { "", ".old", ".new" }) System.IO.File.Delete(at + x); keepFile = ""; Jt("his own save was never touched", was == (System.IO.File.Exists(real) ? System.IO.File.ReadAllText(real) + System.IO.File.GetLastWriteTimeUtc(real).Ticks : ""));
    }
}
