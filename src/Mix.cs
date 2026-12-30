using Godot;
using System;
using System.Collections.Generic;

/// Who is about in each place: the same on foot, in the cars, in the queues, behind the glass of the scope and in the rooms. Letterkenny is mostly African (nine in ten; Levi, 30 December 2026); Derry has some; the villages and the country a few.
/// Everybody who turns up somewhere is picked by Local. The people of the jobs and behind the counters are by name, and don't change
public partial class Main
{
    static readonly Dictionary<string, double> AfricanShare = new() { ["LETTERKENNY"] = .9, ["DERRY"] = .1, ["STRABANE"] = .05, ["LIFFORD"] = .05 }; readonly Random mixDice = new(1922);
    /// how many of the people out at x, y are African, of one
    double ShareAt(double x, double y) { double s = .012, bd = 1; foreach (var v in feel.Towns) { double d = Far(v.X, v.Y, x, y) / Math.Max(1, v.R); if (d < bd) { bd = d; s = AfricanShare.GetValueOrDefault(v.Name, .02); } } return s; }
    /// somebody for that place, out of those the sort of body suits; not one of those about already, if it can be helped. 0 if there's nobody at all
    int Local(double x, double y, Random d, Func<string, bool> suits = null, HashSet<int> about = null)
    {
        // (a robe is for a third of them, near enough: there are fewer of those than of the rest, but it's settled here and not by how many were made)
        bool a = d.NextDouble() < ShareAt(x, y), robe = d.NextDouble() < .3; for (int go = 0; go < 6; go++)
        {
            int n = 0, to = 0; for (int i = 1; i < people.Kinds; i++) { string s = people.NameOf(i); if (i == gardaKind || s.StartsWith("garda") || suits != null && !suits(s)) continue; if (go < 5 && people.African(i) != (go < 4 ? a : !a)) continue; if (go < 2 && a && people.Robed(i) != robe) continue; if (go is 0 or 2 && about != null && about.Contains(i)) continue; if (d.Next(++n) == 0) to = i; } if (to > 0) return to;
        }
        return 0;
    }
    /// those out on foot now
    HashSet<int> About(Walker but) { var l = new HashSet<int>(); foreach (var o in folk) if (o != but && o.B.Root.Visible && o.X < 9e6) l.Add(o.B.Kind); return l; }

    // ---- --mix (--headless, --fixed-fps 60): the shares are what they should be on foot, in the cars, in the pubs and for the robes, and nobody's the only driver there is
    int mixF = -1, mixBad; double mixT;
    void MixIs(string what, bool ok, string more = "") { GD.Print($"  {what}: {(ok ? "yes" : "NO")}{(more == "" ? "" : " (" + more + ")")}"); if (!ok) mixBad++; }
    void MixTest(double dt)
    {
        int f = ++mixF; if (f == 0)
        {
            foreach (var (name, lo, hi) in new[] { ("LETTERKENNY", .87, .93), ("DERRY", .08, .125), ("STRABANE", .035, .07), ("ST JOHNSTON", .01, .035), ("CARRIGANS", .01, .035) })
            {
                var v = feel.Towns.Find(o => o.Name == name); if (v == null) { MixIs(name + " is there", false); continue; } int a = 0, r = 0, bad = 0; var seen = new HashSet<int>(); const int N = 4000; for (int i = 0; i < N; i++) { int k = Local(v.X, v.Y, mixDice); if (k <= 0 || k == gardaKind || k >= people.Psni) bad++; else { seen.Add(k); if (people.African(k)) a++; if (people.Robed(k)) r++; } }
                MixIs($"{name}: {100.0 * a / N:0.0} in 100 African, {100.0 * r / Math.Max(1, a):0} in 100 of those in a robe, {seen.Count} different people, none a guard", bad == 0 && a > lo * N && a < hi * N && (a < 200 || r > .2 * a && r < .4 * a)); int c = 0, all = 0; var at = new HashSet<int>(); var car = cars.Find(o => o != this.car && o != mine && CopOf(o) == null && o.Kind.Name is not ("van" or "tractor") && Room(o).Shown > 3); double ox = car.Sim.X, oy = car.Sim.Y; (car.Sim.X, car.Sim.Y) = (v.X, v.Y); for (int i = 0; i < 700; i++) { Fresh(car, car.Has); foreach (var q in car.In) { all++; if (people.African(q.Kind)) c++; if (people.NameOf(q.Kind) == "woman") at.Add(q.Kind); } } (car.Sim.X, car.Sim.Y) = (ox, oy); Fresh(car, car.Has);
                MixIs($"  and in the cars there {100.0 * c / all:0.0} in 100, with {at.Count} different women", c > lo * .85 * all && c < hi * 1.18 * all + 4 && at.Count > 7);
            }
            foreach (var (id, lo, hi) in new[] { ("pub_letterkenny", .84, .96), ("club_letterkenny", .84, .96), ("pub_stjohnston", 0, .06) }) { int a = 0; for (int i = 0; i < 1500; i++) if (people.African(InRoom(id, mixDice))) a++; MixIs($"{id}: {a / 15.0:0} in 100 of a crowd", a >= lo * 1500 && a <= hi * 1500); }
            var l = feel.Towns.Find(o => o.Name == "LETTERKENNY"); StandBy(l.X, l.Y); return;
        }
        mixT += dt; if (mixF > 1 && mixT < 45) return; if (mixT < 45) return; mixT = 0; int on = 0, of = 0; foreach (var w in folk) if (!w.Stays && w.B.Root.Visible && Far(w.X, w.Y, px, py) < 3000) { of++; if (people.African(w.B.Kind)) on++; } bool lk = mixDone++ == 0;
        MixIs($"after 45 s in {(lk ? "Letterkenny" : "St Johnston")}: {on} of the {of} walking about are African", of > 6 && (lk ? on > of * .7 : on <= of * .15 + 1)); if (lk) { var s = feel.Towns.Find(o => o.Name == "ST JOHNSTON"); StandBy(s.X, s.Y); return; } GD.Print(mixBad == 0 ? "mix: all as it should be" : $"mix: {mixBad} WRONG"); GetTree().Quit();
    }
    int mixDone;
}
