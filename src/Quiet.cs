using Godot;
using System;

/// How busy it is by the hour. By day everybody there is (--cars, --people) is out; of an evening they go home, and in the small hours there's hardly a sinner. Whoever isn't out is put by, off the map, and comes out again when there's room for him. Nobody goes or comes where it can be seen
public partial class Main
{
    /// how much of the day's crowd is about: hour, cars, people. In between it slides
    static readonly (double h, double cars, double folk)[] Abroad = { (0, .20, .17), (1, .14, .10), (5, .14, .07), (6.5, .5, .3), (8, 1, .9), (9, 1, 1), (18, 1, 1), (19.5, .7, .7), (21, .42, .42), (22.5, .3, .3), (24, .20, .17) };
    static (double cars, double folk) Busy(double h) { if (guest) return (0, 0); /* (the ones about are the host's: Online.cs) */ for (int i = 1; i < Abroad.Length; i++) if (h <= Abroad[i].h) { var (a, b) = (Abroad[i - 1], Abroad[i]); double k = Math.Clamp((h - a.h) / (b.h - a.h), 0, 1); return (a.cars + (b.cars - a.cars) * k, a.folk + (b.folk - a.folk) * k); } return (1, 1); }
    /// nobody's buried in the dark, or buys a cone in it
    static bool ByDay(string kind) => kind is "hearse" or "icecream"; bool Dark => hour is > 18.5 or < 8;
    int CarsOut => drivers.FindAll(d => !d.Home).Count; int FolkOut() { int n = 0; foreach (var w in folk) if (Comes(w) && w.B.Root.Visible) n++; return n; }
    /// he's only one of the crowd
    static bool Comes(Walker w) => w.Law == null && w.Ex == null && w.In == null && !w.Stays && !w.Glass;
    // is this driver's car nobody's business but his?
    bool Loose(Traffic.Driver d) { var c = d.C; return c != car && c != mine && !c.Kept && !c.Ablaze && !wrecks.ContainsKey(c) && !Burnt(c) && CopOf(c) == null && JobOf(c) == null && !c.In.Exists(r => r.Put || r.Me); }
    /// is there one too many on the road, and can this one go home without it being seen? Then he does
    bool Homeward(Traffic.Driver d, double x, double y)
    {
        var c = d.C.Sim; double far = Far(c.X, c.Y, x, y); bool wrong = Dark && ByDay(d.C.Kind.Name); if (d.Home || !wrong && CarsOut <= Math.Max(1, Math.Round(drivers.Count * Busy(hour).cars)) || far < (wrong ? 700 : 1300) || !Loose(d) || Seen(c.X, c.Y)) return d.Home;
        d.Home = true; d.C.Root.Visible = false; c.X = 1e7 + drivers.IndexOf(d) * 400; c.Y = 1e7; c.Vx = c.Vy = c.Speed = 0; return true;
    }
    /// and out again
    bool RoomFor(Traffic.Driver d) => !d.Home || CarsOut < Math.Round(drivers.Count * Busy(hour).cars);
}
