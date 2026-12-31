using Godot;
using System;
using System.Collections.Generic;

/// --travel (--headless, --fixed-fps 60): Eugene's taxi (Taxi.cs). Asked for by the key and the button, refused when it should be, there with his car and without it, past midnight, and kept in the save
public partial class Main
{
    IEnumerator<double> txRun; double txWait = 1; int txBad; void TxIs(string what, bool ok, string more = "") { GD.Print($"  {what}: {(ok ? "yes" : "NO")}{(more == "" ? "" : " (" + more + ")")}"); if (!ok) txBad++; }
    void TaxiTest(double dt) { if ((txWait -= dt) > 0) return; txRun ??= TaxiTries().GetEnumerator(); if (txRun.MoveNext()) { txWait = txRun.Current; return; } GD.Print(txBad == 0 ? "travel: all as it should be" : $"travel: {txBad} WRONG"); args.Remove("travel"); GetTree().Quit(txBad == 0 ? 0 : 1); }
    IEnumerable<double> TaxiTries()
    {
        Feel.Town T(string n) => feel.Towns.Find(q => q.Name == n); Feel.Town sj = T("ST JOHNSTON"), ca = T("CARRIGANS"), lk = T("LETTERKENNY"); void Ask() { BigOpen(true); BigKey(new InputEventKey { PhysicalKeycode = Key.F, Pressed = true }); } bool Pick(Feel.Town q) { menuI = menuL.FindIndex(o => o.words.StartsWith(Title(q.Name))); if (menuI < 0) return false; MenuPick(); return true; }
        void Beside() { var k = KerbCar(px, py, 60); SetCar(mine, k.x, k.y, k.a); } double Off() => Far(mine.Sim.X, mine.Sim.Y, px, py);
        if (car != null) InOut(); Quiet(); gardaOff = true; money = 500; hour = 12; StandBy(sj.X, sj.Y); cinit = false; yield return 2;
        TxIs("a town he stands in is one he's been to", town == sj.Name && taxiBeen.Contains(sj.Name)); taxiBeen.Clear(); taxiBeen.Add(sj.Name); note = ""; Ask(); TxIs("with nowhere else seen, there's no list, and he's told why", !menuOpen && !bigOpen && note != "", note);
        taxiBeen.Add(ca.Name); taxiBeen.Add(lk.Name); Ask(); TxIs("F on the map puts up the two he's been to, and not where he is", menuOpen && !bigOpen && menuL.Count == 2, menuOpen ? string.Join("; ", menuL.ConvertAll(o => $"{o.words} {o.price}")) : "no list"); if (!menuOpen) yield break;
        TxIs("the nearer is first, and cheaper", menuL[0].words.StartsWith(Title(ca.Name)) && menuL[0].price < menuL[1].price); MenuShut(); BigOpen(true); BigPad(JoyButton.RightShoulder); TxIs("so does the right shoulder", menuOpen && !bigOpen); MenuShut();
        Mark(lk.X, lk.Y); Ask(); TxIs("with a pin in, the one nearest the pin is first", menuL[0].words.StartsWith(Title(lk.Name))); MenuShut(); Unmark();

        // when it won't come
        void No(string what, Action on, Action off) { on(); string s = TaxiNo(); off(); TxIs($"not {what}", s != null && TaxiNo() == null, s ?? "it came"); }
        No("with the guards after him", () => stars = 1, () => Quiet()); No("in the water", () => swims = true, () => swims = false); No("with a salmon on him", () => bag.Add(9), () => bag.Clear());
        No("with drums in the boot", () => { Beside(); mine.Hold = new Car.Haul { What = "kero", N = 1, Paid = 1 }; GetIn(mine); }, () => { mine.Hold = null; InOut(); }); No("till he has pulled in", () => { GetIn(mine); mine.Sim.Speed = 200; }, () => { mine.Sim.Speed = 0; InOut(); });
        money = 1; Ask(); Pick(lk); TxIs("nor without the fare", menuOpen && dimT < 0 && money == 1); MenuShut(); money = 500;

        // with his own car, out of the driving seat
        Beside(); GetIn(mine); Ask(); int fare = menuL[0].price; double h0 = hour; Pick(ca); TxIs("picked: he's out of the car, and it's going black", car == null && dimT >= 0); double wait = 0; while ((dimT >= 0 || taxiT >= 0) && wait < 20) { yield return .1; wait += .1; }
        TxIs($"he's in Carrigans, in {wait:0.0} s", Far(px, py, ca.X, ca.Y) < ca.R && town == ca.Name && !feel.Inside(px, py, 5) && !feel.Wet(px, py, 0)); TxIs("and the ground's there", valley.Has(px, py)); TxIs("the fare's paid, once", money == 500 - fare, $"{money}"); TxIs("the clock has gone on", hour - h0 is > .2 and < 3, $"{hour - h0:0.00} h"); TxIs("his car came too, and he's not in it", Off() < 1500 && car == null, $"{Off() / 7.5:0} m off");

        // without it, and past midnight
        SetCar(mine, mine.Sim.X - 1200, mine.Sim.Y, 0); double mx = mine.Sim.X, my = mine.Sim.Y; hour = 23.5; hourSeen = hour; int d0 = days; Ask(); TxIs("St Johnston's on the list now, and Carrigans isn't", menuL.Exists(o => o.words.StartsWith(Title(sj.Name))) && !menuL.Exists(o => o.words.StartsWith(Title(ca.Name)))); Pick(lk); wait = 0; while ((dimT >= 0 || taxiT >= 0) && wait < 20) { yield return .1; wait += .1; }
        TxIs($"he's in Letterkenny, in {wait:0.0} s", Far(px, py, lk.X, lk.Y) < lk.R && valley.Has(px, py)); TxIs("it's the next day, and only the one", days == d0 + 1 && hour < 6, $"{days - d0} days, {hour:0.0}"); TxIs("the car he left is where he left it", Far(mine.Sim.X, mine.Sim.Y, mx, my) < 200);
        yield return 1; TxIs("and he can walk about", !menuOpen && !bigOpen && dimT < 0 && taxiT < 0 && car == null && me.Root.Visible && !dim.Visible);

        // lifted while it's going black: nobody's paid, and he goes nowhere
        int m0 = money; double x0 = px, y0 = py; Ask(); Pick(sj); stars = 1; wait = 0; while (dimT >= 0 && wait < 5) { yield return .1; wait += .1; } Quiet(); TxIs("the guards on to him as it goes black: he isn't taken, and doesn't pay", money == m0 && Far(px, py, x0, y0) < 300 && taxiT < 0);
        var keep = keeps["taxi"]; string was = keep.get(); keep.set(""); bool none = taxiBeen.Count == 0; keep.set(was + "|NOWHERE"); TxIs("where he's been is kept, and a place that isn't one is let go", none && taxiBeen.Contains(lk.Name) && taxiBeen.Contains(ca.Name) && keep.get() == was, was);
    }
}
