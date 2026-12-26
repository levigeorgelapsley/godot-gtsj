using Godot;
using System;
using System.Collections.Generic;

/// Trying out the Garda. --stars=3 starts him with that many. --chase (with --headless, and --fixed-fps 60 before the --) does wrong, drives off, stops, hides, and says how it all went
public partial class Main
{
    bool starred; int chN; double chT, chAt; int chStage, chBad, carsWas; double firstSeen = -1, firstClose = -1, chaseFor, wedgedFor, wantedFor, chNear = 1e9; readonly Dictionary<Cop, double> nearest = new(); int most, mostMen, liftWas, grabs; double slowFor, vSum; string said = ""; double huntedFor;
    void GardaTests(double dt)
    {
        if (!starred) { starred = true; if (args.TryGetValue("stars", out var n)) { Wanted(int.Parse(n)); copT = 0; } if (args.ContainsKey("garage")) Garage(); if (args.ContainsKey("flee")) fled = new Cop { C = mine }; } if (args.ContainsKey("chase")) ChaseTest(dt);
    }
    /// --garage=TURN,UP,FAR: one of them stood in the road with its lights going and its crew out, and a look at it from there, for a picture
    void Garage()
    {
        gardaOff = true; var n = traffic.ND[Road(px + Math.Cos(yaw) * 200, py + Math.Sin(yaw) * 200)]; var m = traffic.ND[n.To[0]]; double a = Math.Atan2(m.Y - n.Y, m.X - n.X); var q = cops[0]; Stand(q, n.X, n.Y, a, 0); q.Do = Beat.Taken; q.In = 2; Show(q, true); Wanted(4); hunted = true; Out(q, 2); for (int i = 0; i < 2; i++) { var w = law[i]; w.Law.Post = true; w.X = n.X + Math.Cos(a) * 14 - Math.Sin(a) * (i * 2 - 1) * 40; w.Y = n.Y + Math.Sin(a) * 14 + Math.Cos(a) * (i * 2 - 1) * 40; w.Law.Armed = i == 0; } foreach (var o in cars) if (o != q.C && Far(o.Sim.X, o.Sim.Y, n.X, n.Y) < 300) { o.Sim.X += 900; o.Root.Visible = false; } px = n.X - Math.Cos(a) * 220; py = n.Y - Math.Sin(a) * 220;
    }
    // the look at it (after the game's own cameras have had their say)
    void GardaLook() { if (!args.TryGetValue("garage", out var s) || s == "" || !cops[0].C.Root.Visible) return; var f = Array.ConvertAll(s.Split(','), v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)); var c = cops[0].C.Sim; double a = c.Angle + f[0]; var at = new Vector3((float)c.X, (float)feel.Ground(c.X, c.Y) + 13, (float)c.Y); cam.LookAtFromPosition((at + new Vector3((float)Math.Cos(a) * f[2], f[1], (float)Math.Sin(a) * f[2])) / U, at / U, Vector3.Up); cam.Fov = 50; Blue(cops[0], true); }
    // --flee (with --auto): a driver with no manners, off to Lifford as fast as the bends let him
    Cop fled; Pedals Getaway(double dt) { var q = fled; var to = feel.Towns.Find(v => v.Name == "LIFFORD"); q.WayT -= dt; if (q.Back > 0) { q.Back -= dt; return new Pedals { Down = true, DownAmt = 1, Steer = q.BackS }; } var (s, v) = ByRoad(q, car.Sim, to.X, to.Y, 620, dt); return Going(q, car.Sim, s, v, 20, dt); }
    void Is(string what, bool ok) { GD.Print($"  {what}: {(ok ? "yes" : "NO")}"); if (!ok) chBad++; }
    void Next() { chStage++; chT = 0; chN = 0; }
    void ChaseTest(double dt)
    {
        chT += dt; chAt += dt; int f = chN++; if (stars != most && stars > 0) { most = stars; GD.Print($"  {chAt:0.0} s: {stars} stars, heat {heat:0.0}, \"{saying}\""); } int men = 0, on = 0; foreach (var w in law) if (w.B.Root.Visible) men++; foreach (var q in cops) if (q.Do != Beat.Off) on++; mostMen = Math.Max(mostMen, men); var h = Him(); if (float.IsNaN((float)h.x)) { GD.Print("chase: WRONG, he's nowhere"); GetTree().Quit(); return; }
        foreach (var q in cops) if (q.Do == Beat.Chase && q.In > 0) { double d = Far(q.C.Sim.X, q.C.Sim.Y, h.x, h.y); nearest[q] = Math.Min(nearest.GetValueOrDefault(q, 1e9), d); if (firstSeen < 0 && Seen(q.C.Sim.X, q.C.Sim.Y) && Open(cam.GlobalPosition.X * U, cam.GlobalPosition.Z * U, q.C.Sim.X, q.C.Sim.Y)) firstSeen = chT; if (firstClose < 0 && d < 200) firstClose = chT; if (chStage == 1) { if (q.Want > 60 && q.Back <= 0) { wantedFor += dt; if (Math.Abs(q.C.Sim.Speed) < 16) wedgedFor += dt; } } }
        switch (chStage)
        {
            case 0: // on foot: a dig, a shot
                if (f == 0) { carsWas = cars.Count; for (int i = 0; i < 4; i++) { var w = folk[i]; Mended(w); w.B.Root.Visible = true; w.X = px + Math.Cos(pface) * (16 + i * 34) - Math.Sin(pface) * (i % 2 * 20); w.Y = py + Math.Sin(pface) * (16 + i * 34) + Math.Cos(pface) * (i % 2 * 20); w.Wait = 60; w.Hard = false; } } if (f is > 20 and < 200 && f % 24 == 0) Trigger(); if (f == 210) { GD.Print($"  four digs: {stars} stars, heat {heat:0.0}"); weapon = 1; } if (f is 240 or 300 or 460 or 520) { var w = folk[1 + (f > 400 ? 1 : 0)]; var b = Base(w) + (w.Rag?.Mid ?? Vector3.Up * 17); aimAt = new Vector3((float)(b.X - px), (float)(b.Y - feel.Ground(px, py) - 24), (float)(b.Z - py)).Normalized(); Trigger(); }
                if (f == 560) { aimAt = null; weapon = 0; Is("stars rise with what he does", stars >= 2); GD.Print($"  after two shot at: {stars} stars, heat {heat:0.0}, {killed} dead"); int to = Near(feel.Towns.Find(v => v.Name == "LIFFORD").X, feel.Towns.Find(v => v.Name == "LIFFORD").Y), from = Near(px, py); if (stars < 3) Wanted(3); GetIn(mine); auto = true; fled = new Cop { C = mine }; var way = traffic.Route(from, to); int k = 0; while (Far(traffic.ND[way[k]].X, traffic.ND[way[k]].Y, px, py) < 900) k++; var a = traffic.ND[way[k]]; var b = traffic.ND[way[k + 1]]; mine.Sim.X = a.X; mine.Sim.Y = a.Y; mine.Sim.Angle = Math.Atan2(b.Y - a.Y, b.X - a.X); liftWas = timesLifted; Next(); } break;
            case 1: // off by car, with the auto driver
                if (hunted) huntedFor += dt; chaseFor = chT; vSum += h.v * dt; if (h.v < 45) slowFor += dt; if (f % 300 == 299) Tell(on, men); if (chT > 25 && chT - dt <= 25) Wanted(4); if (chT > 50 && chT - dt <= 50) Wanted(5); if (chT > 80 || liftT >= 0) { var l = new List<string>(); foreach (var d in nearest.Values) l.Add($"{d / U:0}"); GD.Print($"  drove for {chaseFor:0.0} s ({(liftT >= 0 ? "then lifted" : "not lifted")}): first Garda car in sight after {firstSeen:0.0} s, within 27 m after {firstClose:0.0} s; nearest each came, metres: {string.Join(", ", l)}; rammed {rams} times; he averaged {vSum / chaseFor * .19:0} km/h and was at a stand {slowFor / chaseFor * 100:0}% of it; they had him by the door long enough to lift him {grabs} times; road blocks {blocks}; in their sight {huntedFor / chaseFor * 100:0}% of it; their cars stuck {wedgedFor / Math.Max(.1, wantedFor) * 100:0.0}% of the time they were trying to go; shots at him {shotsAt}, hit {shotsIn}"); Is("a Garda car got to him", firstClose >= 0); Next(); } break;
            case 2: // stops, and sits there
                if (f == 0 && liftT < 0) { auto = false; fled = null; GD.Print("  stops"); } if (liftT >= 0 || timesLifted > liftWas) { GD.Print($"  lifted {chT:0.0} s after stopping"); Is("lifted when he stops", true); Next(); } else if (chT > 45) { Tell(on, men); Is("lifted when he stops", false); Next(); Lift(); } break;
            case 3: // and out again
                auto = false; if (liftT < 0) { GD.Print($"  out again after {chT:0.0} s at {liftedAt}, {feel.Edge(px, py):0} from the road's edge, in a wall {feel.Inside(px, py, 1)}"); Is("stars gone after it", stars == 0); Is("nobody left after him", on == 0 && men == 0); Next(); } break;
            case 4: // on foot, two stars, and he stands there
                if (f == 0) { Wanted(2); liftWas = timesLifted; } if (timesLifted > liftWas) { GD.Print($"  stood still on foot with two stars: lifted after {chT:0.0} s, life {life:0}, most guards about {mostMen}"); Is("lifted on foot", true); Next(); } else if (chT > 60) { Tell(on, men); Is("lifted on foot", false); Lift(); Next(); } break;
            case 5: if (liftT < 0) Next(); break;
            case 6: // hides: put a long way off, where nobody saw him go
                if (f == 0) Wanted(3); if (f == 90) { Tell(on, men); int i = traffic.Some(px, py, 5000, 7000, j => true); if (i >= 0) { px = traffic.ND[i].X; py = traffic.ND[i].Y; cinit = false; } GD.Print("  away out of sight"); chAt = 0; } if (f > 90 && stars == 0) { GD.Print($"  lost them after {chAt:0.0} s: \"{saying}\""); Is("stars go when nobody sees him", true); Next(); } else if (chT > 120) { Is("stars go when nobody sees him", false); Next(); } break;
            case 7: if (f == 0) patrolT = 1e9; if (f % 900 == 899) Tell(on, men); if (chT > 90 || chT > 5 && on == 0 && men == 0) { Tell(on, men); Is("nothing left behind", on == 0 && men == 0 && sims.Count == cars.Count && cars.Count == carsWas && folk.TrueForAll(w => w.Law == null || w.X > 1e6)); GD.Print(chBad == 0 ? "chase: all as it should be" : $"chase: {chBad} WRONG"); GetTree().Quit(); } break;
        }
    }
    void Tell(int on, int men) { var h = Him(); var l = ""; foreach (var q in cops) if (q.Do != Beat.Off) l += $" [{q.Do} {Far(q.C.Sim.X, q.C.Sim.Y, h.x, h.y) / U:0} m, going {q.C.Sim.Speed:0} wants {q.Want:0}, {q.In} in{(q.Sees ? ", sees him" : "")}{(q.Straight ? ", straight" : "")}{(q.Wedged > 0 ? $", wedged {q.Wedged}" : "")}]"; foreach (var w in law) if (w.B.Root.Visible) l += $" ({w.Mood} {Far(w.X, w.Y, h.x, h.y) / U:0} m)"; GD.Print($"    {chT:0} s: {stars} stars{(hunted ? ", hunted" : $", cool {coolK:0.00}")}, he's going {h.v:0}, life {life:0}, cars {on}, men {men}:{l}"); }
}
