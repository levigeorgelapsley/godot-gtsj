using Godot;
using System;
using System.Collections.Generic;

/// Getting about without driving: Eugene's taxi. F (or the right shoulder) on the big map puts up the towns he has been in already, nearest first (nearest the pin, if he has put one in), and what each costs. The clock goes on by as long as it would take, and the picture stays black till the town is there.
/// His own car comes too if he's in it or beside it; any other car is left where it is. It won't come for him with the guards after him, in the middle of a job, on the water, or with drums or salmon on him, or it would be a way round the guards, the customs and the bailiffs. Test: --travel
public partial class Main
{
    readonly HashSet<string> taxiBeen = new(); double taxiT = -1; string taxiTo = ""; bool taxiTows; const double TaxiNear = 150;
    void TaxiMake() => keeps["taxi"] = (() => { var l = new List<string>(taxiBeen); l.Sort(string.CompareOrdinal); return string.Join("|", l); }, s => { taxiBeen.Clear(); foreach (var n in s.Split('|')) if (feel.Towns.Exists(q => q.Name == n)) taxiBeen.Add(n); });
    /// every frame: a town he's in is one he has been to
    void TaxiOn() { if (town != "") taxiBeen.Add(town); }

    // (as the crow flies and a bit more: near enough, and no waiting on the road being worked out)
    double TaxiKm(Feel.Town q) { var (x, y) = Street(); return Far(x, y, q.X, q.Y) * 1.3 / 7500; }
    static int TaxiFare(double km) => 4 + (int)Math.Round(km * 1.2);
    static double TaxiHours(double km) => .2 + km * .1;

    /// why he can't have one now, or null if he can
    string TaxiNo()
    {
        if (MeDown || life <= 0 || liftT >= 0 || jack != null || dimT >= 0) return "Ye're in no state to ring anybody";
        if (ride != null) return "Get out o' the car first";
        if (stars > 0 || hunted) return "\"I'm not stoppin' for ye wi' THEM behind ye\"";
        if (run != null) return "Ye've a job on. Finish that first";
        if (inRoom != null || indoors != null) return "Go on out intil the street first";
        if (boat != null || swims || drownT > 0) return "\"It's a taxi, Dezzie, not a lifeboat\"";
        if (car != null && Math.Abs(car.Sim.Speed) > 25) return "Pull in first";
        if (car?.Hold != null || loadIn != null) return "\"I'm not goin' near them drums\"";
        if (bag.Count > 0) return "\"Ye're not puttin' them fish in my car\"";
        return null;
    }
    /// where he can go from here
    List<(Feel.Town q, double km)> TaxiList()
    {
        var l = new List<(Feel.Town q, double km)>(); foreach (var q in feel.Towns) if (taxiBeen.Contains(q.Name) && q.Name != town) l.Add((q, TaxiKm(q)));
        if (wayOn && !goalPin) l.Sort((a, b) => Far(a.q.X, a.q.Y, wayX, wayY).CompareTo(Far(b.q.X, b.q.Y, wayX, wayY))); else l.Sort((a, b) => a.km.CompareTo(b.km)); return l;
    }
    /// asked for, from the big map
    void BigTaxi()
    {
        BigOpen(false); if (TaxiNo() is { } no) { Note(no); return; } var l = TaxiList(); if (l.Count == 0) { Note("Eugene only goes where ye've been before. Away and see the place first"); return; }
        Menu("EUGENE'S TAXI", l.ConvertAll<(string words, int price, Action pick)>(o => ($"{Title(o.q.Name)}, {o.km:0.0} km", TaxiFare(o.km), () => TaxiGo(o.q))));
    }
    void TaxiGo(Feel.Town q)
    {
        if (TaxiNo() is { } no) { Note(no); return; } double km = TaxiKm(q), hours = TaxiHours(km); int fare = TaxiFare(km); if (money < fare) { Say("Ye haven't the money"); return; }
        taxiTows = (car == mine || Far(mine.Sim.X, mine.Sim.Y, car?.Sim.X ?? px, car?.Sim.Y ?? py) < TaxiNear) && mine != pal?.Car && mine.Hold == null && !Burnt(mine) && !mine.Ablaze && !feel.Wet(mine.Sim.X, mine.Sim.Y, 0);
        if (car != null) { car.Sim.Speed = car.Sim.Vx = car.Sim.Vy = 0; InOut(); } At("latch", px, py, .8f); dimTo = null; dimT = 0; dimSwap = false;
        // (it's black by now. If he was knocked down or lifted while it went black, Rooms.cs drops this, and nothing is paid)
        dimRest = () =>
        {
            if (stars > 0 || ride != null || !Spend(fare)) return; double from = hour; hour = (hour + hours) % 24; if (hour < from) days++; hourSeen = hour; drunk = Math.Max(0, drunk - hours * .5); wind = 1;
            foreach (var w in folk) if (w.Mood == Mood.Fight) w.Mood = Mood.Calm; StandBy(q.X, q.Y); Push(ref px, ref py, 7, true); pvx = pvy = 0; pitch = .2; cinit = false; eyeZ = double.NaN;
            if (taxiTows) { var k = KerbCar(px, py, 60); SetCar(mine, k.x, k.y, k.a); Shift(mine); Push(ref px, ref py, 7, true); } SetNight(true); taxiTo = q.Name; taxiT = 0;
        };
    }
    /// true while it's to stay black: the town isn't there yet. (It gives up waiting in the end, as Nicked does.) Rooms.cs asks
    bool TaxiWaits(double dt)
    {
        if (taxiT < 0) return false; taxiT += dt; if (taxiT < 14 && !(taxiT > 1 && valley.Has(px, py) && valley.Missing(px, py) > 700)) return true;
        taxiT = -1; signAt = ui; Say(taxiTows ? $"{Title(taxiTo)}. Eugene's cousin brought yer car over" : $"{Title(taxiTo)}. \"Mind yerself, Dezzie\""); KeepNow(); return false;
    }
}
