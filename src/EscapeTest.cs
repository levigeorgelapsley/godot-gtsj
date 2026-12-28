using Godot;
using System;
using System.Collections.Generic;

/// --escape=2 (that many stars; --goes=6): a getaway driver starts with their first car already behind him, and drives for up to two minutes. How often he loses them, how long it takes, and how often he's lifted. The driver is a plain one: no boost, no short cuts, no hiding, and he stops for nothing
public partial class Main
{
    int esGo = -1, esLost, esLifted, esWas; double esT, esSum, esHunt; static readonly string[] EsFrom = { "STJOHNSTON", "CARRIGANS", "MANORCUNNINGHAM", "KILLEA", "LIFFORD", "NEWTOWNCUNNINGHAM" };
    void EscapeTest(double dt)
    {
        int s = int.Parse(args["escape"]), goes = int.Parse(args.GetValueOrDefault("goes", "6"));
        if (esGo < 0 || stars == 0 && esT > 1 || timesLifted > esWas || esT > 120)
        {
            if (esGo >= 0) { bool got = timesLifted > esWas, lost = !got && stars == 0; if (lost) { esLost++; esSum += esT; } if (got) esLifted++; GD.Print($"  from {EsFrom[esGo % EsFrom.Length]}: {(lost ? $"lost them after {esT:0} s" : got ? $"lifted after {esT:0} s" : "still after him")}, in their sight {esHunt / esT * 100:0} in 100 of it"); }
            if (++esGo >= goes) { GD.Print($"escape at {s} stars: lost them {esLost} times in {goes}, in {(esLost > 0 ? esSum / esLost : 0):0} s, lifted {esLifted}"); GetTree().Quit(); return; }
            liftT = -1; black.Visible = false; AllForgiven(); foreach (var q in cops) Off(q); foreach (var w in law) Home(w); meRag = null; me.Mend(); life = 100; esT = esHunt = 0; esWas = timesLifted; if (car == null) GetIn(mine); auto = true; var town = feel.Towns.Find(v => v.Name.Replace(" ", "") == EsFrom[esGo % EsFrom.Length]); int from = Near(town.X, town.Y); px = town.X; py = town.Y; BorderOn(0); fled = new Cop { C = mine }; fledAt = 0;
            var l = Bolt(); var best = traffic.ND[from]; Feel.Town to = null; double bd = 0; foreach (var v in feel.Towns) if (North(v.X, v.Y) == up) { double d = Far(v.X, v.Y, best.X, best.Y); if (d is > 22000 and < 60000 && dice.NextDouble() * (bd + 1) < 1) { to = v; bd++; } } fledBy = BoltBy(from, Near((to ?? l).X, (to ?? l).Y)); var a = traffic.ND[fledBy[0]]; var b = traffic.ND[fledBy[1]]; Mend(mine); mine.Sim.X = a.X; mine.Sim.Y = a.Y; mine.Sim.Angle = Math.Atan2(b.Y - a.Y, b.X - a.X); mine.Sim.Vx = mine.Sim.Vy = mine.Sim.Speed = 0; Wanted(s); met = true; copT = 0; var c0 = cops.Find(q => q.F == Here); Stand(c0, a.X - Math.Cos(mine.Sim.Angle) * 260, a.Y - Math.Sin(mine.Sim.Angle) * 260, mine.Sim.Angle, 200); c0.In = 2; c0.Do = Beat.Chase; Show(c0, true); return;
        }
        esT += dt; if (hunted) esHunt += dt; life = 100; if (stars > s) { stars = s; heat = Lines[s] - .1; }
    }
}
