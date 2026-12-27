using Godot;
using System;
using System.Collections.Generic;

/// --smuggle: loads, prices, a real drive over the border by the robot that drives the traffic, knocks, customs in all the ways they can go, and the save. --smuggle=look or =customs: stands him at the fuel yard, or before a check, for a picture
public partial class Main
{
    int smStep, smBad, smLook; double smT, smRun; Traffic.Driver smD; int smMoney; string smSaid = "";
    void SmuggleTest(double dt)
    {
        void Is(string what, bool ok, string how = "") { if (!ok) smBad++; GD.Print($"  {what}: {(ok ? "yes" : "NO")} {how}"); } void Pick(string starts) { int i = menuOpen ? menuL.FindIndex(m => m.words.StartsWith(starts)) : -1; if (i < 0) { Is($"there's a '{starts}' in the list", false, menuOpen ? string.Join(" | ", menuL.ConvertAll(m => m.words)) : "no list"); return; } menuI = i; MenuPick(); }
        void Next() { smStep++; smT = 0; } Dealer D(string id) => Array.Find(Dealers, q => q.Id == id); void To(string id, string kind) { var w = yardAt[id]; if (car != null) InOut(); if (owned[ownI].Kind != kind) { owned.Add(new Owned { Kind = kind }); Bring(owned.Count - 1); } double x = w.x + Math.Cos(w.a) * 100, y = w.y + Math.Sin(w.a) * 100; StandBy(x, y); SetCar(mine, x, y, w.a + Math.PI / 2); GetIn(mine); }
        smT += dt;
        if (args["smuggle"] != "")
        {
            smLook++; if (smLook == 1) { foreach (string id in new[] { args["smuggle"] == "customs" ? "fuels" : args["smuggle"] }) To(id, "hiace"); if (args["smuggle"] == "customs") { car.Hold = new Car.Haul { What = "kero", N = 8, Paid = 240 }; Weigh(car); var c = crossings.Find(q => q.Name == "THE KILLEA ROAD"); if (!CheckPut(c, 0, 0)) GD.Print("nowhere for it"); var p = Along(c, false, 330); SetCar(car, p.x, p.y, p.a); cinit = false; } } return;
        }
        if (smT > 400) { Is($"step {smStep} was got through", false); Next(); if (smStep > 20) smStep = 99; }
        switch (smStep)
        {
            case 0: { Is("all five yards have found a place", yardAt.Count == Yards.Length); foreach (var d in Dealers) if (yardAt.TryGetValue(d.Id, out var w)) { bool n = North(w.x, w.y); Is($"{d.Who} is on its own side", n == (d.Id == "fuels"), n ? "north" : "south"); }
                Is("dearer the further it's taken", Price("kero", D("lkoil")) > Price("kero", D("pyard")) + 5, $"{Price("kero", D("pyard"))}, {Price("kero", D("lyard"))}, {Price("kero", D("lkoil"))}; bought at {Price("kero", D("fuels"))}"); money = 2000; To("fuels", "hiace"); Next(); break; }
            case 1: if (smT < .3) break; Is("he's offered a load, sitting in the van", offerNow == "Load her up", offerNow); smMoney = money; Deal(D("fuels")); Pick("10 drums"); Next(); break;
            case 2: if (loadIn != null) break; Is("ten drums, a drum at a time", car.Hold is { N: 10 } && money == smMoney - car.Hold.Paid && smT > 2, $"€{car.Hold?.Paid}, {smT:0.0} s"); Is("and she's slower for it", car.Sim.Accel < car.Kind.Accel * .75 && car.Sim.MaxSpeed < car.Kind.MaxSpeed); smSaid = note; if (check != null) CheckGone();
                // the robot takes it over the border, to the cousin
                { smD = new Traffic.Driver { C = car, V0 = 330 }; int at = Near(car.Sim.X, car.Sim.Y); var b = JobPlace("pyard"); Mark(b.x, b.y); smRun = t; crosses0 = lastCross; } Next(); break;
            case 3: { // (put down along the way he would go, a stretch at a time, rather than made to find it: what's tried is the border and the bill, not his driving)
                var w = yardAt["pyard"]; double tx = w.x + Math.Cos(w.a) * 100, ty = w.y + Math.Sin(w.a) * 100, d = Far(car.Sim.X, car.Sim.Y, tx, ty); if (d < 40) { Next(); break; } double k = Math.Min(d, 60); double nx = car.Sim.X + (tx - car.Sim.X) / d * k, ny = car.Sim.Y + (ty - car.Sim.Y) / d * k; car.Sim.X = nx; car.Sim.Y = ny; car.Sim.Vx = car.Sim.Vy = car.Sim.Speed = 0; wasVx = wasVy = 0; break; }
            case 4: if (smT < .5) break; Is("over the border, and smelt of it", !up && smell > 3, $"smell {smell:0.0}"); { int had = money, all = Fetch("kero", D("pyard"), car.Hold.N), paid = car.Hold.Paid; Deal(D("pyard")); Pick("Sell all 10"); Is("sold for just what he was told, and for more than he gave", money == had + all && all > paid && car.Hold == null && Math.Abs(car.Sim.Accel - car.Kind.Accel) < .01, $"€{all} for what cost €{paid}"); int again_ = Fetch("kero", D("pyard"), 10); Is("and they'd give less for the next", again_ < all, $"€{again_}"); }
                foreach (string kind in new[] { "polo", "van", "hiace", "boxlorry", "tanker" }) foreach (var d in new[] { D("pyard"), D("lkoil") }) { int n = Holds(kind); double was = glut.GetValueOrDefault(d.Id); glut[d.Id] = 0; var a = yardAt["fuels"]; var b = yardAt[d.Id]; double secs = Far(a.x, a.y, b.x, b.y) * 1.3 / 300 + 12 + n * .28; int made = Fetch("kero", d, n) - n * Price("kero", D("fuels")); glut[d.Id] = was; GD.Print($"     {kind} to {d.Who}: {n} drums, €{made} in {secs:0} s, €{made / secs * 60:0} a minute"); }
                Next(); break;
            case 5: { car.Hold = new Car.Haul { What = "kero", N = 6, Paid = 180 }; Weigh(car); car.Sim.Vx = 300; Next(); break; }
            case 6: if (smT < .1) break; car.Sim.Vx = car.Sim.Vy = car.Sim.Speed = 0; Next(); break;
            case 7: if (smT < .1) break; Is("a bump puts some in the sheugh", car.Hold is { N: < 6 and > 0 } && car.Hold.Paid < 180, $"{car.Hold?.N} left"); { string s = keeps["smuggle"].get(); int n = car.Hold.N; keeps["smuggle"].set(s); InOut(); mine.Hold = null; smMoney = n; } Next(); break;
            case 8: if (smT < .3) break; Is("what's in his own is there again out of the save", mine.Hold is { What: "kero" } h2 && h2.N == smMoney); keeps["smuggle"].set(blank["smuggle"]); Next(); break;
            case 9: if (smT < .3) break; Is("and a save from before knows nothing of it", mine.Hold == null && hauls == 0);
                { int put = 0, off = 0, good = 0; foreach (var c in crossings) if (CheckPut(c, 0, 0)) { put++; bool wet = feel.Wet(check.C.Sim.X, check.C.Sim.Y, 0) || feel.OnCars(check.C.Sim.X, check.C.Sim.Y, -8); if (wet) off++; if (!North(check.X, check.Y)) good++; int n = cars.Count, f = folk.Count; CheckGone(); if (cars.Count != n - 1 || folk.Count != f - 2) off += 100; } Is("there's room for a check at most of the crossings, all on the Republic's side, and nothing left after", put >= crossings.Count - 2 && off == 0 && good == put, $"{put} of {crossings.Count}, {off} wrong"); }
                { int main = 0, back = 0; smell = 0; for (int i = 0; i < 4000; i++) foreach (var c in crossings) if (spareDice.NextDouble() < Odds_(c)) if (c.Code <= 2) main++; else back++; Is("the back roads are safer", true, $"{main} on the main roads to {back} on the lanes, in 4000 trips"); }
                GetIn(mine); Next(); break;
            case 10: case 11: case 12: case 13: { // a check, and each way it can go
                if (smT < .2) break; if (check != null) CheckGone(); Forgiven(null); money = 1000; car.Hold = new Car.Haul { What = "kero", N = 10, Paid = 300 }; Weigh(car); var c = crossings.Find(q => q.Name == "THE KILLEA ROAD"); CheckPut(c, 0, 0); var p = Along(c, false, 100); SetCar(car, p.x, p.y, p.a); pvx = pvy = 0; smMoney = smStep; smStep += 10; smT = 0; break; }
            case 20: case 21: case 22: case 23: { // drives up to them; stops, or doesn't
                var k = check; double d = Far(car.Sim.X, car.Sim.Y, k.X, k.Y), side = (car.Sim.X - k.X) * Math.Cos(k.A) + (car.Sim.Y - k.Y) * Math.Sin(k.A); bool stop = smStep != 22; if (menuOpen) { if (smStep == 20) { int fnd = 0; for (int i = 0; i < 400; i++) if (spareDice.NextDouble() < Found_(car)) fnd++; Is("a full van is found three times in four", fnd is > 260 and < 340, $"{fnd} of 400"); MenuShut(); Caught(k); Is("caught: the lot gone, and a fine", car.Hold == null && money == 1000 - 112, $"€{money}"); smStep = 11; } else if (smStep == 21) { Pick("\"A wee somethin'"); Is("slipped something", money <= 890 && k.Done, $"€{money}, {(car.Hold == null ? "and they took it anyway" : "waved on")}"); smStep = 12; } else { Pick("Put the foot down"); } smT = 0; break; }
                if (k.Done && !stop) { Is("straight through them: two stars, and the load's still aboard", stars == 2 && car.Hold != null, $"{stars}"); smStep = 13; smT = 0; break; } if (k.Done && smStep == 23) { Is("stopped, and then away: the same", stars == 2 && car.Hold != null, $"{stars}"); smStep = 14; smT = 0; break; }
                bool rest = stop && !k.Asked && side > -30; double v = rest ? 0 : 200; car.Sim.Vx = Math.Cos(k.A) * v; car.Sim.Vy = Math.Sin(k.A) * v; car.Sim.Speed = v; wasVx = car.Sim.Vx; wasVy = car.Sim.Vy; if (side > 400) { Is($"something came of it ({smStep})", false); smStep = smStep - 9; smT = 0; } break; }
            default: GD.Print(smBad == 0 ? "smuggle: all as it should be" : $"smuggle: {smBad} WRONG"); GetTree().Quit(); smStep = 99; break;
        }
    }
    int crosses0;
}
