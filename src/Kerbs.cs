using Godot;
using System;
using System.Collections.Generic;

/// Cars that aren't going anywhere: the odd one left at the side of the street or outside a house, with nobody in it, to be lifted. And his own car, sent for (C, or the left stick pressed in): a cousin of Eugene's drives it round to him
public partial class Main
{
    /// how many there are within reach of him, how near they're kept and put, and how often one has an alarm
    const int ParkMost = 8; const double ParkGone = 2900, ParkFrom = 520, ParkTo = 2300, Alarmed = .3;
    readonly List<Car> parks = new(); readonly HashSet<Car> lifted = new(); readonly Random parkDice = new(149); double parkT, alarmT; int parkI, parkPut; Car alarmed; bool parkOff;
    static readonly (string kind, uint paint)[] ParkSorts = { ("micra", 0x8fa3b5), ("polo", 0), ("micra", 0x7a1f1f), ("van", 0), ("subaru", 0), ("micra", 0xd8d4c6), ("polo", 0), ("micra", 0x2f4a3a), ("van", 0) };
    void ParkMake()
    {
        // (the tests count and place the cars there are: none of these in them unless they're asked for)
        foreach (string k in args.Keys) parkOff |= k is not ("q" or "mute" or "host" or "join" or "name" or "save" or "parked" or "shot" or "town" or "hour" or "after"); parkOff &= !args.ContainsKey("parked"); if (parkOff) return;
        for (int i = 0; i < ParkMost; i++) { var (k, p) = ParkSorts[i % ParkSorts.Length]; if (!kinds.ContainsKey(k)) k = "micra"; var own = Showroom.Of(k)?.Paints; if (own != null) p = own[i % own.Length]; var c = kinds[k].Make(root, feel, p != 0 ? new Color((p << 8) | 255).SrgbToLinear() : null); Away(c, i); parks.Add(c); Add(c); }
    }
    static void Away(Car c, int i) { c.Root.Visible = false; c.Sim.X = 2e7 + i * 400; c.Sim.Y = 2e7; c.Sim.Vx = c.Sim.Vy = c.Sim.Speed = 0; }
    /// left where it is, by everybody but whoever's parking it
    /// is either of them so near to there
    bool ByEither(double x, double y, double d) { var h = Him(); return Far(x, y, h.x, h.y) < d || pal != null && Far(x, y, pal.Car?.Sim.X ?? pal.Px, pal.Car?.Sim.Y ?? pal.Py) < d; }
    bool OnKerb(Car c) => parks.Contains(c) && !lifted.Contains(c);
    /// somewhere along that bit of road, tucked in with two wheels up on the kerb: is there room for that car there? And is there a house beside it
    bool KerbBy(int i, Car c, out double X, out double Y, out double A)
    {
        X = Y = A = 0; var n = traffic.ND[i]; if (n.Code > 3 || n.Code < 1 || n.To.Length is 0 or > 2 || traffic.Two.On(i, n.To[0]) || traffic.IsLow(i) || traffic.IsLow(n.To[0])) return false; var m = traffic.ND[n.To[0]]; double l = Far(n.X, n.Y, m.X, m.Y); if (l < 20) return false; double u = .15 + .7 * parkDice.NextDouble(), h = Math.Atan2(m.Y - n.Y, m.X - n.X); int s = parkDice.Next(2) * 2 - 1; var w = c.Sim;
        double hw = n.Hw + (m.Hw - n.Hw) * u, sn = Math.Sin(h), cs = Math.Cos(h); if (hw < 27) return false; double o = Math.Max(hw + 1, w.Wid + 6); X = n.X + (m.X - n.X) * u + sn * s * o; Y = n.Y + (m.Y - n.Y) * u - cs * s * o; A = (s > 0) == (parkDice.NextDouble() < .85) ? h : h + Math.PI;
        for (int k = -1; k <= 1; k++) { double x = X + cs * w.Len * .5 * k, y = Y + sn * w.Len * .5 * k; if (!Bare(x, y, w.Wid / 2 + 3) || feel.Wet(x, y, 14) || feel.Under(x, y, 0) || feel.Deck(x, y) > -1e8) return false; }
        if (Math.Abs(feel.Ground(X + sn * w.Wid / 2, Y - cs * w.Wid / 2) - feel.Ground(X - sn * w.Wid / 2, Y + cs * w.Wid / 2)) > w.Wid * .3) return false; foreach (var q in cars) if (q != c && Far(q.Sim.X, q.Sim.Y, X, Y) < (q.Sim.Len + w.Len) / 2 + 30) return false;
        foreach (var p in spots) if (Far(p.X, p.Y, X, Y) < 75) return false; if (hughie != null && Far(hughie.X, hughie.Y, X, Y) < 110) return false; if (MouthBy(i, n.To[0], X, Y)) return false;
        for (double d = w.Wid; d < 110; d += 12) if (feel.Inside(X + sn * s * d, Y - cs * s * d, 1)) return true; return false;
    }
    // (not in the mouth of another road)
    bool MouthBy(int a, int b, double x, double y) { foreach (int i in traffic.By.At(x, y)) { var n = traffic.ND[i]; if (n.To.Length > 2 && Far(n.X, n.Y, x, y) < n.Hw + 60) return true; } return false; }
    bool Park(Car c, double hx, double hy, double from, double to)
    {
        double X = 0, Y = 0, A = 0; int at = traffic.Some(hx, hy, from, to, i => KerbBy(i, c, out X, out Y, out A) && !Seen(X, Y) && Far(X, Y, hx, hy) > from * .9); if (at < 0) return false;
        Clear(c, true); Mend(c); reek.Clean(c); c.Held = null; c.HadOne = false; c.Stun = 0; c.Honk = 0; c.Root.Visible = true; lifted.Remove(c); if (alarmed == c) alarmed = null; SetCar(c, X, Y, A); c.Sim.Player = false; parkPut++; return true;
    }
    void ParksOn(double dt)
    {
        if (alarmed != null && (alarmT -= dt) > 0) { if ((int)(alarmT * 2.2) != (int)((alarmT + dt) * 2.2)) Horn(alarmed, .75f); } else alarmed = null;
        if (parks.Count == 0 || (parkT -= dt) > 0) return; parkT = .12; var h = Him(); var c = parks[parkI = (parkI + 1) % parks.Count]; if (!cars.Contains(c) || Jacked(c) || c.Hold != null) return;   // (somebody's hands are on it, or his drums are in it: it stays where it is)
        if (guest) { if (c.Root.Visible && !AtWheel(c) && (OnKerb(c) || Far(c.Sim.X, c.Sim.Y, h.x, h.y) > ParkGone && !Seen(c.Sim.X, c.Sim.Y))) Away(c, parkI); return; }
        double d = Far(c.Sim.X, c.Sim.Y, h.x, h.y); if (d < ParkGone || AtWheel(c) || c == mine || c == car || c.Kept || c.Ablaze || CopOf(c) != null || JobOf(c) != null || c.In.Exists(r => r.Put || r.Me) || run?.Lift == c || Seen(c.Sim.X, c.Sim.Y)) return; drivers.RemoveAll(q => q.C == c);
        // (there aren't always houses about: then it waits till there are)
        if (!Park(c, h.x, h.y, d > 1e6 && liftT >= 0 ? 260 : ParkFrom, ParkTo) && c.Root.Visible) Away(c, parkI);
    }
    /// he's in at the wheel of one of them: some of them let the whole street know
    void Lift(Car c) { if (!OnKerb(c)) return; lifted.Add(c); if (parkDice.NextDouble() < Alarmed) { alarmed = c; alarmT = 9; Say("The alarm's goin'! Drive!"); Crime(c.Sim.X, c.Sim.Y, 1.2); } }

    // ---------------------------------------------------------------- his own car, sent for
    sealed class SentFor { public Traffic.Driver D; public double T, Still, X, Y, Wait = -1; public int Kind, Again; public bool His; } SentFor fetch; int fetched;
    /// why it can't be had now, or null if it can
    string FetchNo()
    {
        var (px, py) = Street(); /* (at the wheel of another, px and py are where he got into it) */ if (fetch != null) return "\"I'm comin', I'm comin'\""; if (MeDown || life <= 0 || liftT >= 0 || jack != null) return "Ye're in no state to ring anybody"; if (car == mine || ride == mine) return "Ye're sittin' in it, Dezzie"; if (PalHas(mine)) return "The other fella has it";
        if (stars > 0 || hunted) return "\"I'm not bringin' it near THAT. Lose them first\""; if (run != null) return "Ye've a job on. Finish that first"; if (inRoom != null || indoors != null) return "Go on out intil the street first"; if (boat != null || swims || drownT > 0) return "\"It's a car, Dezzie, not a submarine\"";
        if (Burnt(mine) || mine.Ablaze) return "There's nothin' left of it to bring"; if (mine.Hold != null || loadIn != null) return "\"I'm not touchin' it wi' them drums in it\""; if (JobOf(mine) != null) return "It's in use"; double d = Far(mine.Sim.X, mine.Sim.Y, px, py); return d < 260 && !Sunk(mine) && !feel.Wet(mine.Sim.X, mine.Sim.Y, 0) ? "It's only over there. Ye've legs" : null;
    }
    void Summon()
    {
        var (px, py) = Street(); if (FetchNo() is { } no) { Note(no); return; } if (Road(px, py) < 0) { Note("\"Where ARE ye? Get to a road\""); return; } if (!FetchFrom(900, 0)) { if (!FetchHere()) Note("\"I can't get near ye. Try another road\""); return; } Note("\"Right ye are. I'll bring her round now\"");
    }
    /// out of some road about so far off, and out of sight, with the way from there to him
    bool FetchFrom(double off, int again)
    {
        var (px, py) = Street(); int to = Road(px, py), from = -1; if (to < 0) return false; var l = new List<int>(); for (int i = 0; i < 6 && from < 0; i++) { int a = Ahead(px, py, off); if (a >= 0 && a != to && Seek(a, to, l, 30000) && l.Count > 1) from = a; } if (from < 0) return false;
        Clear(mine, true); mine.Root.Visible = true; var q = new SentFor { D = new Traffic.Driver { C = mine, V0 = 330, Way = new List<int>(l) }, Kind = KindOf("lad", "man"), Again = again, His = noKeys }; var n = traffic.ND[l[0]]; var m = traffic.ND[l[1]]; double h = Math.Atan2(m.Y - n.Y, m.X - n.X), o = Traffic.Lane(n.Hw); SetCar(mine, n.X + Math.Sin(h) * o, n.Y - Math.Cos(h) * o, h); mine.Sim.Lev.Set(mine.Sim.X, mine.Sim.Y, traffic.LowZ(l[0])); Shift(mine); Seat(mine, 0, q.Kind).Put = true; fetch = q; return true;
    }
    /// at the kerb near him, with nobody having seen it come
    bool FetchHere() { var (px, py) = Street(); var k = KerbCar(px, py, 70); if (Far(k.x, k.y, px, py) > 900 || Seen(k.x, k.y)) return false; Clear(mine, true); SetCar(mine, k.x, k.y, k.a); Shift(mine); mine.Root.Visible = true; fetch = null; fetched++; Note("Yer car's been left round the corner"); return true; }
    /// what the cousin does with the pedals
    Pedals FetchDrive(double dt) { var c = mine.Sim; if (fetch.Wait is >= 0 and < 1.5) return new Pedals { Up = c.Speed < 62, UpAmt = .5, Down = c.Speed > 80, DownAmt = .7, Steer = fetch.Wait < .75 ? -.55 : .5 };   /* (in to the side, and straight again) */ if (fetch.Wait >= 0 || fetch.D.Way.Count < 2) return Whoa(c); return traffic.Drive(fetch.D, dt, sims, bodies); }
    void FetchOn(double dt)
    {
        if (fetch is not { } q) return; if (q.His != noKeys) { if (pal == null) { fetch = null; Clear(mine, true); } return; } var (px, py) = Street(); var c = mine.Sim; q.T += dt; double d = Far(c.X, c.Y, px, py);
        if (AtWheel(mine) || Burnt(mine) || mine.Ablaze || mine.SeatOf(0) is not { Dead: false }) { fetch = null; return; }   // (somebody's had him out of it, or worse)
        if (q.Wait < 0) { if (d < 150 || q.D.Way.Count < 2) { q.Wait = 0; Horn(mine, .6f); } else { if (Far(c.X, c.Y, q.X, q.Y) > 40) { q.X = c.X; q.Y = c.Y; q.Still = 0; } else q.Still += dt; if ((q.Still > 7 || q.T > 45) && (d > 2600 || !Seen(c.X, c.Y)) && (q.Again < 3 && FetchFrom(900 - q.Again * 150, q.Again + 1) || FetchHere())) return; if (q.T > 110 && d < 700) q.Wait = 0; } return; }
        q.Wait += dt; if (q.Wait < 1.9 || Math.Abs(c.Speed) > 14) return; TakeOut(mine, q.Kind); c.Speed = c.Vx = c.Vy = 0; double sn = Math.Sin(c.Angle), cs = Math.Cos(c.Angle); var w = Actor("cousin", c.X + sn * (c.Wid / 2 + 9), c.Y - cs * (c.Wid / 2 + 9), c.Angle, q.Kind); w.Go(c.X + sn * 40 - cs * 420, c.Y - cs * 40 - sn * 420, 46); Leave(w); fetch = null; fetched++; Note("\"There she is. Full tank, more or less\"");
    }
}
