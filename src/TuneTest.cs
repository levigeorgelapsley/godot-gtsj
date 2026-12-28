using Godot;
using System;
using System.Collections.Generic;

/// --tune: everything the People's Garage sells, what each does to the car, that it's kept, and who he won't serve. --tune=look, car, menu: pictures (with --shot; --tunecam=TURN,UP,FAR; --mods=3.3.3.2.3.2.4.1)
public partial class Main
{
    int tuStep, tuBad, tuLook; double tuT, tuA; string tuSay = "";
    void TuneTest(double dt)
    {
        string how = args["tune"]; if (how is "look" or "car" or "menu")
        {
            if (tuLook++ > 0) { if (tuLook == 30 && how == "menu") Tune(); return; } var q = TunePull(); money = 1500; SetCar(mine, q.x, q.y, tuneWall.A + HalfPi); if (args.TryGetValue("mods", out var ms)) { var f = ms.Split('.'); for (int i = 0; i < Mod.All && i < f.Length; i++) owned[ownI].Mods[i] = Math.Min(int.Parse(f[i]), Most(i)); Dress(mine, owned[ownI]); }
            var (sx, sy) = TuneAt(30, -10); px = sx; py = sy; yaw = pface = tuneWall.A + Math.PI; if (tuner == null) TunerOut(); if (how == "menu") return; var c = args.GetValueOrDefault("tunecam", how == "car" ? "-0.9,34,120" : "0.25,46,190").Split(','); double turn = Num(c[0]) + (how == "car" ? mine.Sim.Angle + Math.PI : tuneWall.A), far = Num(c[2]); var m = how == "car" ? q : TuneAt(0, 0); double x = m.x + Math.Cos(turn) * far, y = m.y + Math.Sin(turn) * far, g = feel.Ground(m.x, m.y); args["cam"] = FormattableString.Invariant($"{x},{Math.Max(g, feel.Ground(x, y)) + Num(c[1])},{y},{m.x},{g + (how == "car" ? 12 : 26)},{m.y},50"); return;
        }
        void Is(string what, bool ok, string say = "") { if (!ok) tuBad++; GD.Print($"  {what}: {(ok ? "yes" : "NO")} {say}"); } void Pick(string starts) { int i = menuOpen ? menuL.FindIndex(m => m.words.StartsWith(starts)) : -1; if (i < 0) { Is($"there's a '{starts}' in the list", false, menuOpen ? string.Join(" | ", menuL.ConvertAll(m => m.words)) : "no list"); return; } menuI = i; MenuPick(); } void Next() { tuStep++; tuT = 0; } tuT += dt; if (tuT > 30) { Is($"step {tuStep} was got through", false); tuStep = 99; }
        // how far it goes, and how fast, from a stand in so long; or how long it takes to stop. On its own, on a flat bit of nowhere in particular: only the sums
        (double v, double x) Run(double secs, bool boost) { var s = mine.Sim; double X = s.X, Y = s.Y, A = s.Angle; s.Speed = s.Vx = s.Vy = 0; s.Boost = 1; double far = 0; for (int i = 0; i < secs * 60; i++) { s.X = X; s.Y = Y; s.Angle = A; s.Step(new Pedals { Up = true, UpAmt = 1, Boost = boost }, 1 / 60.0); far += s.Speed / 60; } double v = s.Speed; s.X = X; s.Y = Y; s.Angle = A; s.Speed = s.Vx = s.Vy = 0; return (v, far); }
        double Stop() { var s = mine.Sim; double X = s.X, Y = s.Y, A = s.Angle; s.Speed = 500; s.Vx = 500 * Math.Cos(A); s.Vy = 500 * Math.Sin(A); double far = 0; for (int i = 0; i < 300 && s.Speed > 5; i++) { s.X = X; s.Y = Y; s.Angle = A; s.Step(new Pedals { Down = true, DownAmt = 1 }, 1 / 60.0); far += s.Speed / 60; } s.X = X; s.Y = Y; s.Speed = s.Vx = s.Vy = 0; s.Boost = 1; return far; }
        var o = owned[ownI]; switch (tuStep)
        {
            case 0: { Is("it's up", tuneOn); var q = TunePull(); Is("there's road before it to pull up on", feel.Edge(q.x, q.y) < 0 && !feel.Inside(q.x, q.y, 20), $"{q.x:0},{q.y:0}"); if (tuner == null) TunerOut(); Is("the Commissar's not in a wall", !feel.Inside(tuner.X, tuner.Y, 6)); SetCar(mine, q.x, q.y, tuneWall.A + HalfPi); if (car != null) InOut(); GetIn(mine); money = 0; Next(); break; }
            case 1: if (tuT < .5) break; Is("he's offered it from the wheel", offerNow.StartsWith("Get ") && offerNow == yardSays, offerNow); Use(); Is("and E puts up the list", menuOpen && menuTitle == TuneName); Pick("Engine"); Is("with no money, nothing's done", o.Mods[Mod.Engine] == 0 && money == 0); MenuShut(); money = 20000; Next(); break;
            case 2:
                {
                    var (v0, x0) = Run(12, false); var (_, b0) = Run(6, true); double s0 = Stop(); var k = mine.Kind; int spent = 0; Is("nothing's changed on a car that's had nothing done", mine.Sim.MaxSpeed == k.MaxSpeed && mine.Sim.Accel == k.Accel && mine.Sim.Mass == k.Mass && mine.Sim.Hold == k.Hold && mine.Sim.Turn == k.Turn);
                    foreach (var w in Upgrades) for (int i = 0; i < w.Cost.Length; i++) { int m0 = money; if (!menuOpen) Tune(); Pick(w.Name); spent += w.Cost[i]; if (o.Mods[w.Id] != i + 1 || money != m0 - w.Cost[i]) Is($"{w.Name}, step {i + 1}", false, $"{o.Mods[w.Id]}, {m0 - money}"); } int m1 = money; Pick("Engine"); Is($"every step of all five bought, for {spent}, and no more after", money == m1 && o.Mods[Mod.Engine] == 3 && m1 == 20000 - spent); if (menuOpen) MenuShut();
                    var (v1, x1) = Run(12, false); var (_, b1) = Run(6, true); double s1 = Stop(); Is("it's faster", v1 > v0 * 1.1 && v1 < v0 * 1.25, $"{v0:0} to {v1:0}"); Is("and quicker away", x1 > x0 * 1.1, $"{x0:0} to {x1:0}"); Is("boosting, further again", b1 > b0 * 1.15, $"{b0:0} to {b1:0}"); Is("and it stops shorter", s1 < s0 * .7, $"{s0:0} to {s1:0}"); Next(); break;
                }
            case 3:
                {
                    CarShot(mine, Vector3.Zero, 30, false); double hp = wrecks[mine].Hp; Is("the armour takes two thirds of a shot", Math.Abs(hp - (100 - 30 * .34)) < .01, $"{hp:0.0}"); Mend(mine); Tune(); Pick("A coat"); Pick("Purple"); Is("painted, and still in it", o.Paint == 0x5a1f8a && car == mine); knownCar = mine; Tune(); Pick("A coat"); Pick("Gold"); Is("and the guards don't know it", knownCar == null);
                    Tune(); Pick("Horn"); Pick("La Cucaracha"); Is("a tune on the horn", o.Mods[Mod.Horn] == 2 && OwnHorn(mine, 1)); Tune(); Pick("Lights"); Pick("Purple"); Is("lights underneath", mine.Under != null); Tune(); Pick("A wing"); Is("and a wing on the back", o.Mods[Mod.Wing] == 1 && mine.Extras != null); if (menuOpen) MenuShut(); mine.Hold = new Car.Haul { What = "kero", N = Holds(mine.Kind.Name), Paid = 60 }; double a = mine.Sim.Accel; Weigh(mine); Is("a load still tells on it", mine.Sim.Accel < a * .75 && mine.Sim.Accel > mine.Kind.Accel * .7 * 1.3); Unload(mine); Is("and it's as it was without", Math.Abs(mine.Sim.Accel - a) < .01); tuA = a; Next(); break;
                }
            case 4: { InOut(); tuSay = keeps["tuned"].get(); string was = keeps["cars"].get(); GD.Print($"  kept as {tuSay}"); keeps["cars"].set(blank["cars"]); keeps["tuned"].set(blank["tuned"]); Is("a new start has nothing done", Array.TrueForAll(owned[0].Mods, m => m == 0)); keeps["cars"].set(was); keeps["tuned"].set(tuSay); Next(); break; }
            case 5: if (tuT < .5) break; Is("read back out of the save, and on the car", keeps["tuned"].get() == tuSay && Math.Abs(mine.Sim.Accel - tuA) < .01 && mine.Under != null); foreach (string bad in new[] { "", "polo", "polo=", "polo=9.9.9.9.9.9.9.9.9", "nosuch=1", "polo=-1.x", "= = =" }) { keeps["tuned"].set(bad); for (int i = 0; i < Mod.All; i++) if (owned[ownI].Mods[i] < 0 || owned[ownI].Mods[i] > Most(i)) Is($"a bad save '{bad}' does no harm", false); } keeps["tuned"].set(tuSay); money = 5000; owned.Add(new Owned { Kind = "subaru" }); { var q = TunePull(); Bring(1, (q.x, q.y, tuneWall.A + HalfPi)); } Is("another car of his has had nothing done", mine.Mods[Mod.Engine] == 0 && mine.Sim.Accel == mine.Kind.Accel); Bring(0); Is("and the first is as it was left", Math.Abs(mine.Sim.Accel - tuA) < .01); Next(); break;
            case 6: { var c = drivers.Find(d => d.C.Kind.Name == "micra").C; GetIn(c); int m0 = money; Tune(); Is("not one that isn't his", !menuOpen && money == m0); InOut(); Wanted(2); Tune(); Is("nor with the guards after him", !menuOpen); AllForgiven(); foreach (var k in kinds.Keys) { var z = OwnMake(new Owned { Kind = k }); var w = new Owned { Kind = k }; w.Mods[Mod.Glow] = 2; w.Mods[Mod.Wing] = 1; Dress(z, w); if (Winged(k) && (TailTop(z, -k.Length) < 8 || tails[k] > 52)) Is($"the {k}'s wing sits on it", false, $"{tails[k]:0}"); z.Root.QueueFree(); } Next(); break; }
            case 7: if (tuT < .1) { if (tuner == null) TunerOut(); var q = TunePull(); StandBy(q.x, q.y); tuner.X = tuner.StayX + 90; tuner.Y = tuner.StayY; Push(ref tuner.X, ref tuner.Y, 7, false); tuner.Mood = Mood.Calm; tuT = .1; } else if (Far(tuner.X, tuner.Y, tuner.StayX, tuner.StayY) < 15 || tuT > 20) { Is("frightened off, he comes back to his door", tuT <= 20, $"{tuT:0.0} s"); Next(); } break;
            default: GD.Print(tuBad == 0 ? "tune: all as it should be" : $"tune: {tuBad} WRONG"); GetTree().Quit(); tuStep = 100; break;
            case 100: break;
        }
    }
}
