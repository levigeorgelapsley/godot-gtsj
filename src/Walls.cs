using Godot;
using System;
using System.Collections.Generic;

/// Tests of what's bumped into, and of people and cars getting about: --walls and --folk
public partial class Main
{
    /// --walls: what's drawn against what's bumped into, both ways round, as it was and as it is. --walls=make writes data/walls.gz again, --walls=odd and =kinds say what's there
    void Walls()
    {
        void Say(string q) => GD.Print(q); string dir = ProjectSettings.GlobalizePath("res://data/"), what = args["walls"]; var s = new Solid(feel, dir + "valley/"); if (what == "kinds") { s.Kinds(Say); return; } if (what == "odd") { s.Odd(Say); return; } if (what == "make") { s.Make(dir + "walls.gz", Say); return; } if (what == "fit") { s.Before(Say); return; } if (what == "stop") { LowsStop(Say); return; } if (what == "lows") { s.Lows(dir + "lows.gz", Say); return; }
        var was = new Feel(false); Say($"boxes: {was.Boxes} before, {feel.Boxes} now"); foreach (var (n, f) in new[] { ("before", was), ("now", feel) }) { var (all, free, worst) = Solid.Through(s, f); Say($"  {n}: {all:0} m of building wall drawn, {free:0} m of it can be walked through. Most at{worst}"); }
        s.Lines(Say, ("before", was, 0.3, 0.55), ("now", feel, 0, 0));
    }

    // ---------------------------------------------------------------- --folk: walkers and cars in five towns, then a fright, then thirty people after him, some of them starting behind buildings
    static readonly string[] FolkTowns = { "carrigans", "stjohnston", "lifford", "strabane", "derry" }; int folkAt = -1, folkN, chaseN, chaseGot; readonly Dictionary<Walker, (double x, double y)> wasW = new(); readonly Dictionary<Car, (double x, double y)> wasC = new(); readonly double[] sumW = new double[16], allW = new double[16]; readonly List<double> chaseT = new(); readonly HashSet<Walker> chasers = new(); (double x, double y) heGoes; readonly Dictionary<Walker, int> halted = new(); readonly Foot heFoot = new(); double folkMs, folkWorst; readonly Dictionary<string, int> stuckAt = new();
    const int Calm = 45, Fled = 15, FolkAfter = 25;
    // where somebody can get to from there, by plain filling: a check on Way() that shares nothing with it
    HashSet<(int, int)> Reach(double x, double y, double r, double far) { const double c = 6; var had = new HashSet<(int, int)>(); var q = new Queue<(int, int)>(); var s = ((int)Math.Round(x / c), (int)Math.Round(y / c)); q.Enqueue(s); had.Add(s); while (q.TryDequeue(out var k)) foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var o = (k.Item1 + a, k.Item2 + b); double X = o.Item1 * c, Y = o.Item2 * c; if (Math.Abs(X - x) > far || Math.Abs(Y - y) > far || had.Contains(o) || feel.Inside(X, Y, r) || feel.Wet(X, Y, 0)) continue; had.Add(o); q.Enqueue(o); } return had; }
    void FolkTest(double dt)
    {
        if (args.TryGetValue("map", out var ma)) { MapAt(ma); return; }
        int f = folkN++, sec = f / 60; if (folkAt < 0 || sec >= Calm + Fled + FolkAfter)
        {
            if (folkAt >= 0) FolkSay(args["folk"] != "" ? args["folk"] : FolkTowns[folkAt]); if (++folkAt >= FolkTowns.Length || args["folk"] != "" && folkAt > 0) { Array.Copy(allW, sumW, 16); FolkSay("ALL"); var l = new List<KeyValuePair<string, int>>(stuckAt); l.Sort((a, b) => b.Value.CompareTo(a.Value)); foreach (var (k, v) in l.GetRange(0, Math.Min(14, l.Count))) GD.Print($"    {v / 60.0:0.0} s {k}"); GetTree().Quit(); return; }
            folkN = 1; f = sec = 0; Array.Clear(sumW); wasW.Clear(); halted.Clear(); wasC.Clear(); chasers.Clear(); chaseN = chaseGot = 0; chaseT.Clear(); string name = args["folk"] != "" ? args["folk"] : FolkTowns[folkAt]; var q = feel.Towns.Find(v => v.Name.Replace(" ", "").Equals(name, StringComparison.OrdinalIgnoreCase)); StandBy(q.X, q.Y); foreach (var w in folk) { w.X = 1e7; w.B.Root.Visible = true; } mine.Sim.X = px + 5000;
            foreach (var w in folk) { Mended(w); w.Wait = 0; int i = traffic.Some(px, py, 0, 1500, j => InTown(j)); if (i < 0) i = Near(px, py); w.A = i; w.To = traffic.ND[i].To[rnd.Next(traffic.ND[i].To.Length)]; (w.X, w.Y) = Beside(w, traffic.ND[i]); } foreach (var d in drivers) { int i = traffic.Some(px, py, 100, 2600, j => !sims.Exists(c => Math.Abs(c.X - traffic.ND[j].X) < 150 && Math.Abs(c.Y - traffic.ND[j].Y) < 150)); if (i >= 0) traffic.Put(d, i); }
        }
        life = 100; f = folkN - 1; if (f % 60 != 59 || sec < 3) { } else
        {
            // once a second: how far has each got since a second ago
            void Note(string what, double x, double y) { string k = $"{what} near {Math.Round(x / 40) * 40:0},{Math.Round(y / 40) * 40:0}"; stuckAt[k] = stuckAt.GetValueOrDefault(k) + 60; }
            foreach (var w in folk) { bool had = wasW.TryGetValue(w, out var a); wasW[w] = (w.X, w.Y); if (!had || w.Rag != null || Math.Abs(a.x - w.X) > 300 || Math.Abs(w.X - px) > 3000) continue; double went = Math.Sqrt((a.x - w.X) * (a.x - w.X) + (a.y - w.Y) * (a.y - w.Y)); bool rub = feel.Inside(w.X, w.Y, 6.4); if (w.Wait > 0) halted[w] = f; if (w.Mood == Mood.Calm && w.Wait <= 0 && f - halted.GetValueOrDefault(w, -999) > 100) { sumW[0]++; if (went < w.Want * .35) { sumW[1]++; Note("a walker", w.X, w.Y); if (args.ContainsKey("why") && rnd.Next(6) == 0) GD.Print($"  {w.X:0},{w.Y:0} to {w.Gx:0},{w.Gy:0}, away {Math.Sqrt((w.Gx - w.X) * (w.Gx - w.X) + (w.Gy - w.Y) * (w.Gy - w.Y)):0}, no nearer for {w.Since:0.0}, corner {w.Legs.At} of {w.Legs.By.Count}, still {w.Legs.Still:0.0}, lost {w.Legs.Lost}, speed {w.Speed:0} of {w.Want:0}, went {went:0}, rub {rub}, goal clear {Clear(w.Gx, w.Gy, 6)}"); } if (rub) sumW[2]++; if (feel.OnTar(w.X, w.Y, -12)) { sumW[3]++; if (args.ContainsKey("tar") && rnd.Next(30) == 0) GD.Print($"  on the road {w.X:0},{w.Y:0} to {w.Gx:0},{w.Gy:0} (road ends {traffic.ND[w.A].X:0},{traffic.ND[w.A].Y:0} {traffic.ND[w.A].Hw:0} {traffic.ND[w.To].X:0},{traffic.ND[w.To].Y:0} {traffic.ND[w.To].Hw:0} side {w.Side} off {w.Off:0}), corners {w.Legs.By.Count}, goal on road {feel.OnTar(w.Gx, w.Gy, 0)}"); } foreach (var o in folk) if (o != w && Math.Abs(o.X - w.X) < 6 && Math.Abs(o.Y - w.Y) < 6) { sumW[4]++; break; } if (feel.Inside(w.X, w.Y, 0)) sumW[5]++; } else if (w.Mood == Mood.Flee) { sumW[6]++; if (went < 104 * .35) { sumW[7]++; Note("running away", w.X, w.Y); } if (rub) sumW[8]++; } }
            foreach (var d in drivers) { var c = d.C.Sim; bool had = wasC.TryGetValue(d.C, out var a); wasC[d.C] = (c.X, c.Y); if (!had || Math.Abs(a.x - c.X) > 900) continue; double went = Math.Sqrt((a.x - c.X) * (a.x - c.X) + (a.y - c.Y) * (a.y - c.Y)); sumW[9]++; if (went < 15 && args.ContainsKey("cars!") && rnd.Next(12) == 0) GD.Print($"  car {c.X:0},{c.Y:0} v {c.Speed:0} gap {Math.Min(d.Gap, 9999):0} person {d.Person} jam {d.Jam:0.0} stuck {d.Stuck:0.0} back {d.Back:0.0} pass {d.PassT:0.0} shove {d.ShoveT:0.0} what {(d.What == null ? "-" : $"{d.What.X - c.X:0},{d.What.Y - c.Y:0} v {d.What.Speed:0} turned {CarSim.WrapA(d.What.Angle - c.Angle) * 57:0}")} wall {feel.Inside(c.X, c.Y, 24)} off road {feel.SideClear(c.X, c.Y):0} turned {CarSim.WrapA(c.Angle - Math.Atan2(traffic.ND[d.Way[1]].Y - traffic.ND[d.Way[0]].Y, traffic.ND[d.Way[1]].X - traffic.ND[d.Way[0]].X)) * 57:0} hw {traffic.ND[d.Way[0]].Hw:0}"); if (went < 15) { if (d.Gap > 1e8 && alone.Contains(d)) { sumW[10]++; Note("a car", c.X, c.Y); } else sumW[11]++; } if (d.Gap > 1e8) alone.Add(d); else alone.Remove(d); if (feel.Inside(c.X, c.Y, 21)) { sumW[12]++; Note("a car against a wall", c.X, c.Y); } }
        }
        if (f == Calm * 60) foreach (var w in folk) if (w.Rag == null) { w.Mood = Mood.Flee; w.T = Fled; w.FromX = px; w.FromY = py; }
        if (f == (Calm + Fled) * 60)
        {
            var n = traffic.ND[Near(px, py)]; for (int i = 0; i < 300; i++) { double x = n.X + (rnd.NextDouble() - .5) * 500, y = n.Y + (rnd.NextDouble() - .5) * 500; if (!feel.Inside(x, y, 9) && !feel.OnSide(x, y, 10) && !feel.Wet(x, y, 0) && Reach(x, y, 7.5, 460).Count > 6000) { px = x; py = y; break; } }
            var ok = new List<(int, int)>(Reach(px, py, 7.5, 460)); foreach (var w in folk) { w.B.Root.Visible = true; if (chaseN >= 30) { w.Wait = 99; continue; } Mended(w); (int, int) k; double d; int go = 0; do { k = ok[rnd.Next(ok.Count)]; d = Math.Sqrt(Math.Pow(k.Item1 * 6 - px, 2) + Math.Pow(k.Item2 * 6 - py, 2)); } while ((d < 150 || d > 440) && go++ < 200); w.X = k.Item1 * 6; w.Y = k.Item2 * 6; w.Mood = Mood.Fight; w.T = 99; chasers.Add(w); chaseN++; } heGoes = (px, py);
        }
        if (f > (Calm + Fled) * 60)
        {
            // half way through he starts walking
            double at = f / 60.0 - Calm - Fled; if (at > 10) { if (Math.Abs(heGoes.x - px) + Math.Abs(heGoes.y - py) < 20) { var l = traffic.ND[Near(px, py)]; heGoes = (l.X + rnd.Next(-200, 200), l.Y + rnd.Next(-200, 200)); } double a = Way(heFoot, px, py, heGoes.x, heGoes.y, 7, dt); px += Math.Cos(a) * 40 * dt; py += Math.Sin(a) * 40 * dt; } Push(ref px, ref py, 7, false);
            foreach (var w in folk) if (chasers.Contains(w)) { w.T = 99; if (w.Mood != Mood.Fight && w.Rag == null) w.Mood = Mood.Fight; if (Math.Abs(w.X - px) < 24 && Math.Abs(w.Y - py) < 24 && (w.X - px) * (w.X - px) + (w.Y - py) * (w.Y - py) < 24 * 24) { chasers.Remove(w); chaseGot++; chaseT.Add(at); Mended(w); w.Wait = 99; int j = traffic.Some(px, py, 600, 1500, InTown); if (j >= 0) { w.A = j; w.To = traffic.ND[j].To[0]; (w.X, w.Y) = Beside(w, traffic.ND[j]); } } } if (meRag != null) meRag = null;
            if (f == (Calm + Fled + FolkAfter) * 60 - 2) foreach (var w in chasers) GD.Print($"    never got to him ({px:0},{py:0}): {w.X:0},{w.Y:0} corner {w.Legs.At} of {w.Legs.By.Count} lost {w.Legs.Lost} still {w.Legs.Still:0.0} speed {w.Speed:0} mood {w.Mood} straight {Straight(w.X, w.Y, px, py, 6)}");
        }
    }
    /// --folk --map=x:y,x:y : a plan of what's in the way there. # solid, + no room for a person, - none for a car, o a bit of road's end, : on a road
    void MapAt(string at) { foreach (var q in at.Split(',')) { var f = q.Split(':'); double X = double.Parse(f[0]), Y = double.Parse(f[1]); GD.Print(q); for (int j = -20; j <= 20; j++) { string s = "   "; for (int i = -42; i <= 42; i++) { double x = X + i * 4, y = Y + j * 8; s += i == 0 && j == 0 ? '@' : traffic.By.At(x, y).Exists(n => Math.Abs(traffic.ND[n].X - x) <= 2 && Math.Abs(traffic.ND[n].Y - y) <= 4) ? 'o' : feel.Inside(x, y, 0) ? '#' : !Bare(x, y, 6) ? '+' : !Bare(x, y, 22) ? '-' : feel.OnTar(x, y, 0) ? ':' : ' '; } GD.Print(s); } foreach (var b in feel.BoxesBy(X, Y)) if (Math.Abs(b.X - X) < 160 && Math.Abs(b.Y - Y) < 160) GD.Print($"   box {b.X - X:0},{b.Y - Y:0} {b.W:0}x{b.H:0} turned {b.A * 57.3:0}"); } GetTree().Quit(); }
    readonly HashSet<Traffic.Driver> alone = new();   // (nothing was in front of them a second ago either)
    void FolkSay(string where)
    {
        double P(int a, int b) => sumW[a] * 100 / Math.Max(1, sumW[b]); chaseT.Sort(); if (where != "ALL") { sumW[13] = chaseN; sumW[14] = chaseGot; for (int i = 0; i < 16; i++) allW[i] += sumW[i]; }
        GD.Print($"{where}: walking {sumW[0]:0} person-seconds: getting nowhere {P(1, 0):0.00} in 100, rubbing along a wall {P(2, 0):0.00}, well out on the road {P(3, 0):0.0}, through each other {P(4, 0):0.00}, inside something {P(5, 0):0.00}; running away {sumW[6]:0}: nowhere {P(7, 6):0.00}, rubbing {P(8, 6):0.00}; cars {sumW[9]:0} car-seconds: stopped with nothing in front {P(10, 9):0.00}, waiting for somebody {P(11, 9):0.0}, against a wall {P(12, 9):0.00}; after him {sumW[14]:0} of {sumW[13]:0} got to him{(chaseT.Count > 0 ? $", half of them in {chaseT[chaseT.Count / 2]:0.0} s, the last in {chaseT[^1]:0.0}" : "")}; people {folkMs / Math.Max(1, folkFrames):0.000} ms a frame, most {folkWorst:0.0}; ways worked out {searchN}, {searchAll / Math.Max(1, searchN):0.00} ms each, most {searchMost:0.0}, over 4 ms {searchLong}");
    }
    int folkFrames;
}
