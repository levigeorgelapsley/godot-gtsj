using Godot;
using System;
using System.Collections.Generic;

/// --purse: what being lifted and killed costs him, tills and the pension, and buying, selling, spraying, burning and saving cars at Hughie's
public partial class Main
{
    int puStep, puBad, puLook; double puT; string puSay = "";
    void PurseTest(double dt)
    {
        if (args["purse"] == "look") { puLook++; var g = JobPlace("garage"); if (puLook == 1) { money = 640; StandBy(g.x, g.y); px = g.x + Math.Cos(g.face) * 60; py = g.y + Math.Sin(g.face) * 60; HughieOut(g); var c = drivers.Find(d => d.C.Kind.Name == "tractor").C; drivers.RemoveAll(d => d.C == c); var k = YardKerb(); SetCar(c, k.x, k.y, k.a); cameIn = c; yaw = pface = g.face + Math.PI; } if (puLook == 30) Yard(); return; }
        void Is(string what, bool ok, string how = "") { if (!ok) puBad++; GD.Print($"  {what}: {(ok ? "yes" : "NO")} {how}"); } void Pick(string starts) { int i = menuOpen ? menuL.FindIndex(m => m.words.StartsWith(starts)) : -1; if (i < 0) { Is($"there's a '{starts}' in the list", false, menuOpen ? string.Join(" | ", menuL.ConvertAll(m => m.words)) : "no list"); return; } menuI = i; MenuPick(); }
        void Next() { puStep++; puT = 0; } puT += dt; if (puT > 60) { Is($"step {puStep} was got through", false); Next(); if (puStep > 20) puStep = 99; }
        switch (puStep)
        {
            case 0: money = 1000; GiveGun("rifle", 30); Take(GunNo("rifle")); Wanted(3); worstStars = 3; Lift(); Is("lifted at three stars with 1000: 120 gone and the rifle with it", money == 880 && !HasGun("rifle") && held.Count == 1, $"{money}, {lostSay}"); Next(); break;
            case 1: if (liftT >= 0) break; Is("and let out with his other gun", HasGun("shotgun") && stars == 0); money = 100; Wanted(5); Lift(); Is("lifted at five with 100: 30 gone, no more", money == 70, $"{money}"); Next(); break;
            case 2: if (liftT >= 0) break; { var l = new List<(string words, int price, Action pick)>(); GunsBack(l); money = 1000; Is("the rifle's for sale at the station", l.Count >= 1, l.Count > 0 ? $"{l[0].words} {l[0].price}" : ""); if (l.Count > 0) l[0].pick(); Is("and bought back", HasGun("rifle") && money < 1000 && held.TrueForAll(h => h.id != "rifle"), $"{money}"); } money = 1000; life = 0; Floor(Vector3.Up * 60); Next(); break;
            case 3: if (meRag != null || life <= 0 || liftT >= 0) break; Is("killed with 1000: 100 gone", money == 900, $"{money}"); { played = 5000; pensionAt = 5000; double was = HourAll; days++; Is("sleeping does not fill a till", HourAll == was); var r = roomBy["shop"]; int m0 = money; Cash(r); played += 6 * 60; bool six = TillLeft(r); played += 18.1 * 60; Is("a till robbed is empty six hours on, and full a day on", !six && TillLeft(r) && money > m0); Forgiven(null); } { var g = JobPlace("garage"); money = 1000; StandBy(g.x, g.y); px = g.x + 380; py = g.y; Push(ref px, ref py, 7, true); hughieT = 0; } Next(); break;
            case 4: { if (hughie == null) break; Is("Hughie's standing before the garage", true); var c = drivers.Find(d => d.C.Kind.Name == "micra").C; drivers.RemoveAll(d => d.C == c); var k = YardKerb(); SetCar(c, k.x, k.y, k.a); cameIn = c; px = hughie.X + 20; py = hughie.Y; int all = cars.Count, m0 = money, n = Offered(c); bool half = Array.IndexOf(Board(), "micra") >= 0; Yard(); Pick("Sell the wee car"); Is("a wee car stolen and sold", money == m0 + n && n == (half ? 150 : 60) && cars.Count == all && cameIn == null, $"{money - m0}, {cars.Count} cars about, as before"); Is("the next one the same day is worth half that", Offered(c) == n / 2); Next(); break; }
            case 5: { int all = cars.Count; money = 1000; Yard(); Pick("Buy a car"); Pick("The rally car"); Is("the rally car bought for 800", mine.Kind.Name == "subaru" && money == 200 && owned.Count == 2 && cars.Contains(mine) && cars.Count == all, $"{money}"); knownCar = mine; Yard(); Pick("Spray"); Pick("Bog green"); Is("sprayed green, and the guards don't know it", owned[1].Paint == 0x2c5a40 && money == 140 && knownCar == null && cars.Count == all); Next(); break; }
            case 6: { string s = keeps["cars"].get(), p = keeps["purse"].get(); puSay = s; keeps["cars"].set(blank["cars"]); Next(); break; }
            case 7: if (puT < .3) break; Is("a save with nothing about cars in it: the oul' one, free", mine.Kind.Name == "polo" && owned.Count == 1); keeps["cars"].set(puSay); Next(); break;
            case 8: { if (puT < .3) break; Is("and the kept ones read back", mine.Kind.Name == "subaru" && owned.Count == 2 && owned[1].Paint == 0x2c5a40 && ownI == 1, puSay); foreach (string bad in new[] { "", "9 polo:0:0", "0 nosuch:1:0", "1" }) { keeps["cars"].set(bad); if (owned.Count < 1 || ownI >= owned.Count) Is($"a bad save '{bad}' does no harm", false); } keeps["cars"].set(puSay); Next(); break; }
            case 9: if (puT < .3) break; GetIn(mine); { bool same = car == mine; int was = ownI; Bring(0); Is("nothing's swapped while he's sitting in it", same && car == mine && ownI == was); InOut(); } var far = JobPlace("home"); { var c = mine; Fires(c); } StandBy(far.x, far.y); Next(); break;
            case 10: if (ownI != 0) { if (wrecks.TryGetValue(mine, out var w)) { w.Unseen = 99; w.Dead = Math.Max(w.Dead, 13); } break; } Is("burnt out: Hughie has it, and he has the oul' one", mine.Kind.Name == "polo" && owned[1].Burnt); money = 1000; MyCars(); Pick("The rally car: put back"); Is("put back together for a quarter", money == 800 && mine.Kind.Name == "subaru" && !owned[1].Burnt && !Burnt(mine), $"{money}"); MyCars(); Pick("Sell him the rally car"); Is("and sold for half", money == 1200 && owned.Count == 1 && mine.Kind.Name == "polo", $"{money}"); Next(); break;
            default: GD.Print(puBad == 0 ? "purse: all as it should be" : $"purse: {puBad} WRONG"); GetTree().Quit(); puStep = 99; break;
        }
    }
    void Fires(Car c) { var s = c.Sim; for (int i = 0; i < 12 && !Burnt(c); i++) CarShot(c, new Vector3((float)s.X, (float)feel.Ground(s.X, s.Y) + 12, (float)s.Y), 60, false); }
}
