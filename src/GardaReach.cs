using Godot;
using System;
using System.Collections.Generic;

/// Getting at him where no car can go: the middle of the Peace Bridge, a pier, up a lane too tight for them. The ground is walked outwards from where he is, a bit each frame, till it comes to roads a car can use. Those are where the guards park and get out, at both ends of a bridge if it has two,
/// and the way it was walked is the way they go to him on foot. Only worked out while he's on his feet, wanted, and off the road. Test: --cutoff (with --headless --fixed-fps 60); --noreach plays without it
public partial class Main
{
    /// Side: how wide a square of it is. Most: how many squares it looks at before it gives up
    const double RchCell = 14; const int RchN = 241, RchMost = 26000; const double RchNear = 190, RchOff = 130;
    sealed class Walkable { public double X, Y, Z; public int I, J; public bool Done, On; public readonly float[] Cost = new float[RchN * RchN]; public readonly int[] From = new int[RchN * RchN]; public readonly PriorityQueue<int, float> Open = new(); public readonly List<(double x, double y, float far)> Ends = new(); public int Looked; public double Born; }
    // (two of them: the one that's used, and the one being worked out to take its place)
    Walkable rch, rchNew; readonly Walkable[] rchKept = { new(), new() }; double rchT;

    /// is there a road a car can use that close to there
    bool CarNear(double x, double y, double m) { foreach (double a in new[] { -m, 0, m }) foreach (double b in new[] { -m, 0, m }) if (feel.OnTar(x + a, y + b, m * .5)) return true; return false; }
    /// where he is, or where they think he is, if it's somewhere no car gets to
    void Reaching(double x, double y)
    {
        if (args.ContainsKey("noreach")) return; if (stars == 0 || car != null || boat != null || inRoom != null || liftT >= 0) { rch = rchNew = null; rchT = 0; return; }
        if ((rchT -= 1) < 0)
        {
            rchT = 15; bool off = !CarNear(x, y, RchOff) && !feel.Wet(x, y, 0); if (!off) { rch = rchNew = null; }
            else if (rchNew == null && (rch == null || Far(rch.X, rch.Y, x, y) > 120)) Begin(x, y); else if (rchNew != null && Far(rchNew.X, rchNew.Y, x, y) > 600) Begin(x, y);
        }
        if (rchNew != null) { Walked(rchNew); if (rchNew.Done) { rch = rchNew; rchNew = null; foreach (var q in cops) q.Parked = false;   /* (somewhere new to look: they can park for that) */ } }
        void Begin(double x, double y)
        {
            var r = rchNew = rch == rchKept[0] ? rchKept[1] : rchKept[0]; r.X = x; r.Y = y; r.Z = Feel.Eye; r.I = (int)Math.Round(x / RchCell) - RchN / 2; r.J = (int)Math.Round(y / RchCell) - RchN / 2; r.Done = r.On = false; Array.Clear(r.Cost); r.Open.Clear(); r.Ends.Clear(); r.Looked = 0; r.Born = t;
            int s = RchN / 2 * RchN + RchN / 2; for (int k = 0; k < 9 && !RchRoom(r, s); k++) s = (RchN / 2 + k / 3 - 1) * RchN + RchN / 2 + k % 3 - 1; r.Cost[s] = .01f; r.From[s] = s; r.Open.Enqueue(s, 0);
        }
    }
    bool RchRoom(Walkable r, int k) { int v = Ground4((r.I + k % RchN) * 2, (r.J + k / RchN) * 2); return (v & 2) == 0; }
    // a bit more of it, for a thousandth of a second or so
    void Walked(Walkable r)
    {
        using var lev = Feel.From(r.Z); long s0 = System.Diagnostics.Stopwatch.GetTimestamp(), most = System.Diagnostics.Stopwatch.Frequency / 900; int n = 0; while (true)
        {
            if ((++n & 15) == 0 && System.Diagnostics.Stopwatch.GetTimestamp() - s0 > most) return; if (!r.Open.TryDequeue(out int k, out float c) || ++r.Looked > RchMost) break; if (c > r.Cost[k] + .001f) continue; int X = k % RchN, Y = k / RchN; double x = (r.I + X) * RchCell, y = (r.J + Y) * RchCell;
            // at a road? The first is the nearest. Another only if it's well away from that one, the other end of the bridge, and not three times the walk
            if (r.Ends.Count > 0 && c > r.Ends[0].far * 3 + 300 || r.Ends.Count > 1 && c > r.Ends[1].far + 600) break; if (r.Ends.Count < 2 && feel.OnTar(x, y, 0) && !r.Ends.Exists(e => Far(e.x, e.y, x, y) < 700)) { int q = Road(x, y); if (q >= 0 && Far(traffic.ND[q].X, traffic.ND[q].Y, x, y) < 420 && nth[q] == up && Joined(q)) { r.Ends.Add((x, y, c)); } }
            if (X < 1 || Y < 1 || X >= RchN - 1 || Y >= RchN - 1) continue; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { if (i == 0 && j == 0) continue; int o = k + j * RchN + i; float d = c + (i != 0 && j != 0 ? 1.414f : 1) * (float)RchCell; if (r.Cost[o] != 0 && d >= r.Cost[o] - .001f || !RchRoom(r, o) || i != 0 && j != 0 && (!RchRoom(r, k + i) || !RchRoom(r, k + j * RchN))) continue; r.Cost[o] = d; r.From[o] = k; r.Open.Enqueue(o, d); }
        }
        r.Done = true; r.On = r.Ends.Count > 0;
    }
    /// can a car get to that bit of road from any distance off, or is it a street cut off from the rest
    readonly Dictionary<int, bool> onNet = new(); bool Joined(int node)
    {
        if (onNet.TryGetValue(node, out bool is_)) return is_; var been = new HashSet<int> { node }; var go = new Queue<int>(); go.Enqueue(node); while (go.Count > 0 && been.Count < 500) foreach (int j in traffic.ND[go.Dequeue()].To) if (traffic.ND[j].Code <= 3 && nth[j] == nth[node] && been.Add(j)) go.Enqueue(j); return onNet[node] = been.Count >= 500;
    }
    /// where a guard at x, y goes next to get to him, if he has to go round by somewhere. How far it is by that
    bool RchStep(double x, double y, out double tx, out double ty, out double far)
    {
        tx = ty = far = 0; if (rch is not { On: true } r) return false; int X = (int)Math.Round(x / RchCell) - r.I, Y = (int)Math.Round(y / RchCell) - r.J; int k = -1; float b = 1e9f; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int a = X + i, c = Y + j; if (a < 0 || c < 0 || a >= RchN || c >= RchN) continue; int o = c * RchN + a; if (r.Cost[o] > 0 && r.Cost[o] + (i == 0 && j == 0 ? 0 : 8) < b) { b = r.Cost[o] + (i == 0 && j == 0 ? 0 : 8); k = o; } }
        if (k < 0) return false; far = r.Cost[k]; for (int n = 0; n < 6 && r.From[k] != k; n++) k = r.From[k]; tx = (r.I + k % RchN) * RchCell; ty = (r.J + k / RchN) * RchCell; return far > 70;
    }
    /// where that car is to park for him, if it can't be driven to him from where it is
    bool RchPark(Cop q, double x, double y, out double ex, out double ey)
    {
        ex = ey = 0; if (rch is not { On: true } r || Far(r.X, r.Y, x, y) > 700) return false; var e = r.Ends[(q.Role + q.End) % r.Ends.Count]; foreach (var o in r.Ends) if (Far(q.C.Sim.X, q.C.Sim.Y, o.x, o.y) < RchNear) e = o;   /* (it's at one of them already: that one will do) */ ex = e.x; ey = e.y; return true;
    }
    /// over open ground to there: nothing in the road, no wall, no water
    bool Drives(double ax, double ay, double bx, double by) { if (!Open(ax, ay, bx, by, true, 14) || feel.LowBetween(ax, ay, bx, by, 14, true)) return false; int n = (int)(Far(ax, ay, bx, by) / 25) + 1; for (int k = 1; k <= n; k++) if (feel.Wet(ax + (bx - ax) * k / n, ay + (by - ay) * k / n, 0) || feel.Deck(ax + (bx - ax) * k / n, ay + (by - ay) * k / n) > -1e8) return false; return true; }

    // ---- --cutoff: he stands where no car can get to, wanted, and they come for him. So many goes at it
    int coGo = -1, coBad, coWas = -1; double coT, coNear, coCar, coOut; Random coDice = new(5);
    void CutoffTest(double dt)
    {
        if (coGo < 0 && coWas < 0 && int.TryParse(args["cutoff"], out int co1)) coGo = co1 - 1; if (coWas < 0 || timesLifted > coWas || coT > 75)
        {
            if (coWas >= 0) { bool got = timesLifted > coWas; if (!got) coBad++; GD.Print($"  {coNow}: {(got ? $"they got him, {coT:0} s" : "NO, never got to him")}; the first of them out on his feet at {(coOut < 0 ? "no time" : $"{coOut:0} s")}, the nearest car {coCar:0} off and the nearest guard {coNear:0}"); }
            if (++coGo >= 4 || coWas >= 0 && args["cutoff"] != "") { GD.Print(coBad == 0 ? "cutoff: they came for him every time" : $"cutoff: {coBad} WRONG"); args.Remove("cutoff"); GetTree().Quit(coBad == 0 ? 0 : 1); return; }
            if (car != null) InOut(); liftT = -1; black.Visible = false; AllForgiven(); foreach (var q in cops) Off(q); foreach (var w in law) Home(w); meRag = null; me.Mend(); life = 100; coT = 0; coNear = coCar = 1e9; coOut = -1; coWas = timesLifted; rch = rchNew = null;
            var l = city.Walk; var p = coGo < 3 ? l[l.Length * (coGo == 0 ? 50 : coGo == 1 ? 30 : 75) / 100] : default; coNow = coGo == 0 ? "the middle of the Peace Bridge" : coGo == 1 ? "a third of the way over it" : coGo == 2 ? "three quarters over it" : "the end of a jetty"; if (coGo == 3) { var j = jetties[0]; p = new((float)j.x, (float)j.y); } px = p.X; py = p.Y; pvx = pvy = 0; cinit = false; BorderOn(0); Wanted(2); copT = 0;
        }
        coT += dt; life = 100; stars = Math.Max(stars, liftT >= 0 ? 0 : 2); if (stars > 2) stars = 2; foreach (var q in cops) if (q.Do == Beat.Chase) coCar = Math.Min(coCar, Far(q.C.Sim.X, q.C.Sim.Y, px, py)); foreach (var w in law) if (w.B.Root.Visible) { if (coOut < 0) coOut = coT; coNear = Math.Min(coNear, Far(w.X, w.Y, px, py)); }
        if (args.ContainsKey("tellall") && (int)coT != (int)(coT - dt)) GD.Print($"    {coT:0} s: stars {stars} hunted {hunted} unseen {unseen:0} rch {(rch == null ? "none" : $"{rch.On} looked {rch.Looked} ends {string.Join(" ", rch.Ends.ConvertAll(e => $"{e.x:0},{e.y:0} ({e.far:0})"))}")} new {rchNew?.Looked}; {string.Join("; ", cops.FindAll(q => q.Do != Beat.Off).ConvertAll(q => $"{q.Do} in {q.In} at {q.C.Sim.X:0},{q.C.Sim.Y:0} v {q.C.Sim.Speed:0} way {q.Way.Count}, he is {Far(px, py, q.C.Sim.X, q.C.Sim.Y):0} off, looked for {Far(px, py, seekX, seekY):0} from there, {(RchPark(q, seekX, seekY, out double ex, out double ey) ? $"to park at {ex:0},{ey:0}, road {Road(ex, ey)} at {traffic.ND[Road(ex, ey)].X:0},{traffic.ND[Road(ex, ey)].Y:0}" : "not to park")}, parkT {q.ParkT:0} on road {Road(q.C.Sim.X, q.C.Sim.Y)} at {traffic.ND[Road(q.C.Sim.X, q.C.Sim.Y)].X:0},{traffic.ND[Road(q.C.Sim.X, q.C.Sim.Y)].Y:0} end {q.End} wedged {q.Wedged}"))}");
    } string coNow = "";
}
