using System;
using System.Collections.Generic;

/// Getting about on foot without walking into things. Way() is what everybody uses: straight there while nothing is in between, and otherwise a way round worked out over a small grid of the ground
/// between here and there. It's only worked out when something is in the way, and never for more than three people in one frame
public partial class Main
{
    /// what somebody on foot remembers of the way he's going
    class Foot
    {
        /// Side: which way he's sidling to get off a corner he's caught on
        public double Side, T, Still, X, Y; /// keeps off the road where he can (somebody out for a walk; not somebody running)
        public bool Kerb; /// nobody could find a way: he's as near as he can get
        public bool Lost; internal bool Half;
        // the corners still to go round, where that way was meant to end, when he looks again, how old the way is
        internal readonly List<(double x, double y)> By = new(); internal int At; internal double Gx = 1e9, Gy, Look, Age;
    }
    partial class Walker { public readonly Foot Legs = new(); public double Gx, Gy, Best, Since, StX, StY, StT; public int Lost, Ga = -1, Gb = -1, Gs; }

    const double Cell = 7; const int Grid = 151; readonly byte[] land = new byte[Grid * Grid]; readonly int[] came = new int[Grid * Grid]; readonly float[] cost = new float[Grid * Grid]; readonly PriorityQueue<int, float> open = new(); readonly List<int> back = new(); int gridI, gridJ; double gridX, gridY; bool gridKerb; int searches; double searchT = -1, searchAll, searchMost; int searchN, searchLong;

    // what stands still never changes, so each square of ground is looked at once and written down: 1 room anywhere in it, 2 none at its middle, 4 road, 8 looked at, 16 a wall or a hedge at its middle, 32 none of those near it. In tiles of 64 by 64, the oldest thrown away
    sealed class Tile { public readonly byte[] G = new byte[4096]; public double Used; } readonly Dictionary<long, Tile> tiles = new(); long tileK = long.MinValue; Tile tile; const double Body = 7.4;
    int Ground4(int i, int j)
    {
        long k = (long)(i >> 6) * 1000003 + (j >> 6); if (feel.ByLevels(i * Cell, j * Cell)) k += (2 - feel.Level(i * Cell, j * Cell, Feel.Eye)) * 4000000000000L; if (k != tileK) { if (!tiles.TryGetValue(k, out tile)) { if (tiles.Count > 700) { var l = new List<KeyValuePair<long, Tile>>(tiles); l.Sort((a, b) => a.Value.Used.CompareTo(b.Value.Used)); for (int n = 0; n < 200; n++) tiles.Remove(l[n].Key); } tiles[k] = tile = new Tile(); } tileK = k; tile.Used = t; }
        ref byte v = ref tile.G[(j & 63) * 64 + (i & 63)]; if (v != 0) return v; double x = i * Cell, y = j * Cell; bool wet = feel.Wet(x, y, 0); double nl = feel.LowNear(x, y); v = (byte)(8 | (nl < Body ? 16 : 0) | (nl > Body + Cell * .75 ? 32 : 0) | (wet || !Bare(x, y, Body) ? 2 : !wet && Bare(x, y, Body + Cell * .75) ? 1 : 0) | (feel.OnTar(x, y, 2) ? 4 : 0)); return v;
    }
    bool Bare(double x, double y, double r) { if (feel.Inside(x, y, r)) return false; foreach (var q in feel.TreesBy(x, y)) { double m = q.Trunk + r; if ((q.X - x) * (q.X - x) + (q.Y - y) * (q.Y - y) < m * m) return false; } return true; }
    /// is there room for somebody that wide to stand there
    bool Clear(double x, double y, double r)
    {
        int v = Ground4((int)Math.Round(x / Cell), (int)Math.Round(y / Cell)); if ((v & 1) == 0 && !Bare(x, y, r) || minds && (v & 32) == 0 && feel.LowNear(x, y) < r) return false;
        foreach (var c in stood) if (Math.Abs(c.X - x) < 60 && Math.Abs(c.Y - y) < 60) { double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle), X = x - c.X, Y = y - c.Y; if (Math.Abs(X * ca + Y * sa) < c.Len / 2 + r * .6 && Math.Abs(-X * sa + Y * ca) < c.Wid / 2 + r * .6) return false; } return true;
    }
    // the cars that are standing still, found once a frame
    readonly List<CarSim> stood = new(); void Standing() { stood.Clear(); foreach (var c in sims) if (Math.Abs(c.Speed) < 12) stood.Add(c); }
    /// can he go straight from there to there
    bool Straight(double x, double y, double tx, double ty, double r) { double dx = tx - x, dy = ty - y, l = Math.Sqrt(dx * dx + dy * dy); int n = (int)(l / 5) + 1; for (int i = 1; i <= n; i++) if (!Clear(x + dx * i / n, y + dy * i / n, r)) return false; return true; }

    /// which way to face at x, y to get to tx, ty round whatever is in the way (r: how wide he is). The place he's going may move
    double Way(Foot f, double x, double y, double tx, double ty, double r, double dt) { minds = f.Kerb; double a = Ways(f, x, y, tx, ty, r, dt); minds = true; return a; }
    /// does whoever it is mind walls and hedges, or go over them
    bool minds = true;
    double Ways(Foot f, double x, double y, double tx, double ty, double r, double dt)
    {
        double dx = tx - x, dy = ty - y, far = Math.Sqrt(dx * dx + dy * dy); if (far < 1) return Math.Atan2(dy, dx);
        f.Look -= dt; f.Age += dt; double moved = Math.Abs(tx - f.Gx) + Math.Abs(ty - f.Gy);
        // hardly moving, though he's trying to: look again
        f.T += dt; if (f.T > .5) { f.Still = (x - f.X) * (x - f.X) + (y - f.Y) * (y - f.Y) < 36 ? f.Still + f.T : 0; f.T = 0; f.X = x; f.Y = y; if (f.Still >= 1) { f.Look = 0; f.Age = 9; } f.Side = f.Still >= 1.4 ? rnd.Next(2) * 2 - 1 : 0; }
        if (f.Look <= 0 || moved > 400)
        {
            if (searchT != t) { searchT = t; searches = 0; Standing(); }
            // straight there (or the next sixty metres of it)? Then no way need be worked out
            double k = Math.Min(1, 450 / far), gx = x + dx * k, gy = y + dy * k; bool there = f.By.Count > 0; if (f.Still < 1 && Straight(x, y, x + dx * Math.Min(1, 200 / far), y + dy * Math.Min(1, 200 / far), r + .4) && (far < 200 || !there || Straight(x, y, gx, gy, r + .4))) { f.By.Clear(); f.At = 0; f.Lost = false; f.Look = .2 + .1 * rnd.NextDouble(); }
            else if (f.By.Count == 0 || moved > Math.Max(20, far * .2) || f.Age > 4 || f.At >= f.By.Count)
            {
                if (searches >= 2) f.Look = 0; else { searches++; long s0 = System.Diagnostics.Stopwatch.GetTimestamp(); Search(f, x, y, gx, gy, r); double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - s0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; searchAll += ms; searchMost = Math.Max(searchMost, ms); searchN++; if (ms > 4) searchLong++; f.Gx = tx; f.Gy = ty; f.Age = 0; f.Look = f.Half ? 0 : (f.Lost ? 2 : .25) + .1 * rnd.NextDouble(); if (f.Half) f.Age = 9; }
            }
            else { while (f.At + 1 < f.By.Count && Straight(x, y, f.By[f.At + 1].x, f.By[f.At + 1].y, r + .4)) f.At++; f.Look = .25 + .1 * rnd.NextDouble(); }
        }
        while (f.At < f.By.Count) { var q = f.By[f.At]; double ex = q.x - x, ey = q.y - y; if (ex * ex + ey * ey > 25) return Math.Atan2(ey, ex) + f.Side * 1.2; f.At++; }
        return Math.Atan2(dy, dx) + f.Side * 1.2;
    }

    // (close to where he stands and where he's going, a tighter squeeze will do: he may have got himself in behind something)
    int endA = -1, endB = -1; static bool By(int k, int e) => e >= 0 && Math.Abs(k % Grid - e % Grid) <= 6 && Math.Abs(k / Grid - e / Grid) <= 6;
    // a square of the grid: 1 he can stand there, 2 he can't, 4 it's road, 8 anywhere in it. Only looked at when it's wanted
    int GridAt(int k) { int v = land[k]; if (v != 0) return v; v = Ground4(gridI + k % Grid, gridJ + k / Grid); if (gridKerb) { if ((v & 16) != 0) v |= 2; if ((v & 32) == 0) v &= ~1; } if ((v & 2) != 0 && (By(k, endA) || By(k, endB))) { double x = gridX + k % Grid * Cell, y = gridY + k / Grid * Cell; if (Bare(x, y, 6.1) && !feel.Wet(x, y, 0) && !(gridKerb && feel.LowNear(x, y) < 6.1)) v &= 4; } return land[k] = (byte)((v & 2) != 0 ? 2 : (gridKerb && (v & 4) != 0 ? 5 : 1) | (v & 1) << 3); }
    bool GridLine(int a, int b) { double ax = a % Grid, ay = a / Grid, bx = b % Grid, by = b / Grid; int n = (int)Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by)) * 2; for (int i = 1; i < n; i++) { double u = ax + (bx - ax) * i / n, v = ay + (by - ay) * i / n; int k = (int)Math.Round(v) * Grid + (int)Math.Round(u), g = GridAt(k); if ((g & 6) != 0 || (g & 8) == 0 && (!Bare(gridX + u * Cell, gridY + v * Cell, 6.5) || gridKerb && feel.LowNear(gridX + u * Cell, gridY + v * Cell) < 6.5)) return false; } return true; }
    // nothing solid between two places close together
    bool Through(double x, double y, double tx, double ty) { for (int i = 1; i <= 8; i++) if (feel.Inside(x + (tx - x) * i / 8, y + (ty - y) * i / 8, 1)) return false; return true; }
    void Search(Foot f, double x, double y, double tx, double ty, double r)
    {
        Array.Clear(land); Array.Clear(cost); open.Clear(); back.Clear(); f.By.Clear(); f.At = 0; f.Lost = false; gridKerb = f.Kerb; const int mid = Grid / 2;
        // the grid's middle is half way between, so there's as much room as there can be round both ends
        gridI = (int)Math.Round((x + tx) / 2 / Cell) - mid; gridJ = (int)Math.Round((y + ty) / 2 / Cell) - mid; gridX = gridI * Cell; gridY = gridJ * Cell; int Of(double a, double b) => (int)Math.Clamp(Math.Round((b - gridY) / Cell), 0, Grid - 1) * Grid + (int)Math.Clamp(Math.Round((a - gridX) / Cell), 0, Grid - 1); int s = Of(x, y), g = Of(tx, ty);
        foreach (var c in stood) { if (Math.Abs(c.X - gridX - mid * Cell) > mid * Cell + 50 || Math.Abs(c.Y - gridY - mid * Cell) > mid * Cell + 50) continue; double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle); for (double u = -c.Len / 2 - 4; u <= c.Len / 2 + 4; u += 5) for (double v = -c.Wid / 2 - 4; v <= c.Wid / 2 + 4; v += 5) { int i = (int)Math.Round((c.X + u * ca - v * sa - gridX) / Cell), j = (int)Math.Round((c.Y + u * sa + v * ca - gridY) / Cell); if (i >= 0 && j >= 0 && i < Grid && j < Grid) land[j * Grid + i] = 2; } }
        int Free(int k, bool from) { if ((GridAt(k) & 2) == 0) return k; int b = k; double bd = 1e9; for (int j = -5; j <= 5; j++) for (int i = -5; i <= 5; i++) { int X = k % Grid + i, Y = k / Grid + j; if (X < 0 || Y < 0 || X >= Grid || Y >= Grid || i * i + j * j >= bd || (GridAt(Y * Grid + X) & 2) != 0 || from && !Through(x, y, gridX + X * Cell, gridY + Y * Cell)) continue; bd = i * i + j * j; b = Y * Grid + X; } return b; }
        endA = s; endB = g; s = Free(s, true); g = Free(g, false); int gx = g % Grid, gy = g / Grid; float H(int k) { int a = Math.Abs(k % Grid - gx), b = Math.Abs(k / Grid - gy); return Math.Max(a, b) + .414f * Math.Min(a, b); } cost[s] = 1; came[s] = s; open.Enqueue(s, H(s)); int best = s, n = 0; float bh = H(s); bool half = false; long s0 = System.Diagnostics.Stopwatch.GetTimestamp(), most = System.Diagnostics.Stopwatch.Frequency / 400;
        while (open.TryDequeue(out int k, out _) && n++ < 6000)
        {
            if ((n & 63) == 0 && System.Diagnostics.Stopwatch.GetTimestamp() - s0 > most) { half = true; break; }   // (new ground takes longest, and what's been looked at is kept: leave it there and go on with it next frame)
            float h = H(k); if (h < bh) { bh = h; best = k; } if (k == g) break; int X = k % Grid, Y = k / Grid; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
            {
                if (i == 0 && j == 0 || X + i < 0 || Y + j < 0 || X + i >= Grid || Y + j >= Grid) continue; int o = (Y + j) * Grid + X + i, v = GridAt(o); if ((v & 2) != 0) continue; if (i != 0 && j != 0 && ((GridAt(Y * Grid + X + i) & 2) != 0 || (GridAt((Y + j) * Grid + X) & 2) != 0)) continue;
                float c = cost[k] + (i != 0 && j != 0 ? 1.414f : 1) * ((v & 4) != 0 ? 2.5f : 1); if (cost[o] != 0 && c >= cost[o] - .001f) continue; cost[o] = c; came[o] = k; open.Enqueue(o, c + H(o));
            }
        }
        f.Half = half; f.Lost = best != g && !half; for (int k = best; k != s; k = came[k]) back.Add(k); back.Add(s); back.Reverse();
        // only the corners of it: as far along as can be seen from the last one, each time
        (double, double) P(int k) => (gridX + k % Grid * Cell, gridY + k / Grid * Cell); f.By.Add(P(s)); for (int i = 0; i < back.Count - 1;) { int j = i + 1; while (j + 1 < back.Count && GridLine(back[i], back[j + 1])) j++; f.By.Add(P(back[j])); i = j; } if (f.By.Count > 1 && Straight(x, y, f.By[1].x, f.By[1].y, r + .2)) f.At = 1;
    }

    // ---- out for a walk
    // where a walker is making for: the footpath by the next bit of road, or the nearest clear ground to it if there's a house there
    (double x, double y) Aim(Walker w)
    {
        if (w.Ga == w.A && w.Gb == w.To && w.Gs == (int)w.Side) return (w.Gx, w.Gy); w.Ga = w.A; w.Gb = w.To; w.Gs = (int)w.Side; w.Best = 1e9; w.Since = 0; (w.Gx, w.Gy) = Beside(w, traffic.ND[w.To]); if (feel.OnTar(w.Gx, w.Gy, -8) || traffic.Ring.Middle(w.Gx, w.Gy)) { var was = (w.Gx, w.Gy); w.Side = -w.Side; w.Gs = (int)w.Side; (w.Gx, w.Gy) = Beside(w, traffic.ND[w.To]); if (feel.OnTar(w.Gx, w.Gy, -8)) { (w.Gx, w.Gy) = was; w.Side = -w.Side; w.Gs = (int)w.Side; } } return (w.Gx, w.Gy);
    }
    static readonly double[] Outs = { 0, 0, 0, 8, 14, 20, 27, 35, -4, 45, 58, -11, 75, 95, 120, 150 };
    (double x, double y) Beside(Walker w, in Traffic.Node at)
    {
        { var (qx, qy) = Path(w, at); if (traffic.Ring.Middle(qx, qy)) w.Side = -w.Side; }   // (nobody walks round the middle of a roundabout)
        var n = traffic.ND[w.A]; var m = traffic.ND[w.To]; double a = Math.Atan2(m.Y - n.Y, m.X - n.X), sa = Math.Sin(a), ca = Math.Cos(a), was = w.Off; (double, double) best = Path(w, at); double bd = 1e9;
        // out from the kerb and back along the way he came, a bit at a time: the first that's clear, and not on another road, does
        for (int j = 0; j < 7; j++) for (int i = 0; i < Outs.Length; i++) { double o = (at.Hw + (i == 0 ? was : i < 3 ? was - i * 3 : Outs[i])) * w.Side, back = j * 14, x = at.X + sa * o - ca * back, y = at.Y - ca * o - sa * back; if (!Clear(x, y, 8) || feel.Wet(x, y, 0)) continue; double d = (i < 3 ? i * 2 : Math.Abs(Outs[i])) + back + (feel.OnTar(x, y, -12) ? 200 : feel.OnTar(x, y, 0) ? 40 : 0); if (d < bd) { bd = d; best = (x, y); } if (bd < 1) return best; } return best;
    }
    // everybody keeps a bit of room round him. How far he's shoved, and (turn) which way he leans to get by somebody in front
    void Room(Walker w, double dt, out double turn)
    {
        turn = 0; double fx = Math.Cos(w.Face), fy = Math.Sin(w.Face), sx = 0, sy = 0; foreach (var o in folk) { double dx = o.X - w.X, dy = o.Y - w.Y; if (dx > 34 || dx < -34 || dy > 34 || dy < -34 || o == w || o.Rag != null || !o.B.Root.Visible) continue; double d = Math.Sqrt(dx * dx + dy * dy), on = dx * fx + dy * fy, side = -dx * fy + dy * fx; if (d < 12) { if (d < .1) { dx = o.GetHashCode() > w.GetHashCode() ? 1 : -1; dy = .3; d = 1; } double k = (12 - d) * .5; sx -= dx / d * k; sy -= dy / d * k; } if (on > 0 && Math.Abs(side) < 11) turn += (side > 0 ? -1 : side < 0 ? 1 : 1) * (1 - on / 34) * .8; } double l = Math.Sqrt(sx * sx + sy * sy), most = 40 * dt; if (l > most) { sx *= most / l; sy *= most / l; } w.X += sx; w.Y += sy; turn = Math.Clamp(turn, -.8, .8);
    }
    // he's run off somewhere: it's from here that he goes on
    void Settle(Walker w) { int b = -1; double bd = 1e18; for (int a = -1; a <= 1; a++) for (int c = -1; c <= 1; c++) foreach (int i in traffic.By.At(w.X + a * 1000, w.Y + c * 1000)) { var n = traffic.ND[i]; double d = (n.X - w.X) * (n.X - w.X) + (n.Y - w.Y) * (n.Y - w.Y); if (d < bd && n.To.Length > 0 && n.Code <= 2 && traffic.SameLevel(i, w.X, w.Y, w.Lev.Z)) { bd = d; b = i; } } w.Ga = -1; if (b < 0) return; var q = traffic.ND[b]; w.To = b; w.A = q.To[rnd.Next(q.To.Length)]; var m = traffic.ND[w.A]; w.Side = (w.X - q.X) * (q.Y - m.Y) - (w.Y - q.Y) * (q.X - m.X) > 0 ? 1 : -1; }
    /// standing where a car has stopped for him (at Old Town bridge, where there's no footpath, one had a rest at the very edge and held up the whole road): he goes on, and if nobody sees him he's somebody else, somewhere else
    bool HoldsUp(Walker w) { bool By(Traffic.Driver d) => d != null && d.Person && Math.Abs(d.C.Sim.Speed) < 14 && Math.Abs(d.Who.x - w.X) < 12 && Math.Abs(d.Who.y - w.Y) < 12; if (By(autoD)) return true; foreach (var d in drivers) if (By(d)) return true; return false; }
    bool Rooted(Walker w, double dt) { if (Far(w.X, w.Y, w.StX, w.StY) > 20) { w.StX = w.X; w.StY = w.Y; w.StT = 0; return false; } if ((w.StT += dt) < 3 || !HoldsUp(w)) return false; w.StT = 0; w.Wait = 0; if (!Seen(w.X, w.Y)) { w.X = 1e7; return true; } (w.A, w.To) = (w.To, w.A); w.Ga = -1; w.Climbs = t + 10; w.Legs.Look = 0; return false; }
    /// one frame of somebody out for a walk
    void Stroll(Walker w, double dt)
    {
        if (Over(ref w.Over, ref w.X, ref w.Y, w.B, dt)) return; if (Rooted(w, dt)) return; double speed = 0; if (w.Wait > 0) w.Wait -= dt; else
        {
            if (w.Ga == -2) Settle(w);
            var (tx, ty) = Aim(w); double dx = tx - w.X, dy = ty - w.Y, d = Math.Sqrt(dx * dx + dy * dy); if (w.Legs.Lost && t > w.Climbs + 6) { w.Climbs = t + 10; w.Legs.Look = 0; w.Since = 0; } w.Legs.Kerb = t > w.Climbs; /* (no way round it: he goes over, then) */ if (d < w.Best - 6) { if (!w.Legs.Lost) w.Lost = 0; w.Best = d; w.Since = 0; } else w.Since += dt;
            if (d < 14 || d < 40 && w.Since > .8 && !Clear(tx, ty, 6)) { int o = w.A; w.A = w.To; w.To = traffic.Onward(o, w.A); if (!InTown(w.To)) { w.To = o; w.Side = -w.Side; } if (rnd.NextDouble() < 0.05) w.Wait = 2 + rnd.NextDouble() * 6; }
            else if (w.Since > (w.Legs.Lost ? 2 : d > 250 ? 9 : 5)) { if (w.Legs.Lost && ++w.Lost > 4 && !Seen(w.X, w.Y)) { w.Lost = 0; w.X = 1e7; return; } int o = w.A; w.A = w.To; w.To = o; w.Side = -w.Side; w.Ga = -1; if (w.Legs.Lost && rnd.Next(2) == 0) w.Side = -w.Side; Aim(w); }   // (no nearer for five seconds: back the way he came)
            else { double turn = CarSim.WrapA(Way(w.Legs, w.X, w.Y, tx, ty, 6, dt) + (Lean(w, dt)) - w.Face); w.Face += turn * Math.Min(1, dt * 6); speed = w.Want * Math.Max(0.2, Math.Cos(turn)); }
        }
        if (w.Wait > 0) Room(w, dt, out _); w.Speed += (speed - w.Speed) * Math.Min(1, dt * 5); w.X += Math.Cos(w.Face) * w.Speed * dt; w.Y += Math.Sin(w.Face) * w.Speed * dt; Push(ref w.X, ref w.Y, 6, true); if (lowHit >= 0) LeanOn(ref w.Over, w.X, w.Y, w.Face, speed > 8, w.Legs.Kerb ? 1.1 : .3, 6, dt);
    }
    double Lean(Walker w, double dt) { Room(w, dt, out double a); if (a != 0 && !Clear(w.X + Math.Cos(w.Face + a) * 15, w.Y + Math.Sin(w.Face + a) * 15, 5)) a = -a; return a; }

    // ---- running away: of seven ways more or less away from it, the one with the most room, looked at again every second or so
    double Away(Walker w, double dt)
    {
        w.Since -= dt; double dx = w.Gx - w.X, dy = w.Gy - w.Y; if (w.Ga != -2 || w.Since <= 0 || dx * dx + dy * dy < 400)
        {
            minds = false; w.Ga = -2; w.Since = 1.2 + rnd.NextDouble() * .8; double a0 = Math.Atan2(w.Y - w.FromY, w.X - w.FromX), best = -1e9, most = 0; for (int i = -4; i <= 4; i++) { double a = a0 + i * .42 + Math.Sin(w.Off * 9 + i) * .15, ca = Math.Cos(a), sa = Math.Sin(a), l = 0; if (searchT != t) { searchT = t; searches = 0; Standing(); } while (l < 240 && Clear(w.X + ca * (l + 12), w.Y + sa * (l + 12), 7) && !feel.Wet(w.X + ca * (l + 12), w.Y + sa * (l + 12), 0)) l += 12; double score = l * (1.1 + Math.Cos(i * .42)) + 40 * Math.Cos(a - w.Face); if (score > best) { best = score; most = l; w.Gx = w.X + ca * Math.Max(20, l); w.Gy = w.Y + sa * Math.Max(20, l); } }
            if (most < 90) { w.Gx = w.X + Math.Cos(a0) * 420; w.Gy = w.Y + Math.Sin(a0) * 420; w.Since = 4; }   // (in a corner: a way out of it worked out properly)
            minds = true;
        }
        w.Legs.Kerb = false; return Way(w.Legs, w.X, w.Y, w.Gx, w.Gy, 6, dt) + Lean(w, dt) * .6;
    }
}
