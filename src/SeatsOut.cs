using Godot;
using System;
using System.Collections.Generic;

/// People coming out of cars, and why: dragged out by him, shot at, run into, frightened, or the car on fire. They are walkers like any other from then on, made when first wanted and used over and over, that know which car was theirs; if nobody has touched it they go back to it.
/// For the rest of the game: HitRider (a shot into a car), OnFire (it's on fire), Blown (it's gone up), Evict (somebody is taking it), Bail (out they get and run)
public partial class Main
{
    // Do: 1 back to the car, 2 over to give him an earful, 3 after his stolen car, 0 nothing in particular
    class Out4 { public bool Among, Asks; public Car Of; public int Crew, Do, Said; public Rider R; public double T, SayT; public string[] Lines; }
    partial class Walker { public Out4 Ex; } readonly List<Walker> exes = new(); const int MostExes = 18; double shoutT = -1, earT = -9, burstT = -9; string shout = ""; Walker ranter; int thrownOut, shotInCars, walkedBack, ranOff, knockedOut;
    static readonly string[] Robbed = { "\"ME CAR! Me GOOD car!\"", "\"He took the CAR! With me LUNCH in it!\"", "\"Come back wi' that, ye skitter! It's not PAID for!\"", "\"There's a chicken curry on that seat, hi!\"", "\"The clutch is GONE in it! Ha! ...Me car!\"", "\"I know yer mother! I KNOW YER MOTHER!\"" }, Fright2 = { "\"JAYSUS, drive! DRIVE!\"", "\"He's a gun! He's a GUN, Bridie!\"", "\"Lord save us, and me only out for milk!\"", "\"Out! Everybody OUT!\"" }, Grand = { "\"Ach, no harm done!\"", "\"Sorry! Wait, YOU hit ME!\"", "\"It was like that already!\"", "\"Mind yerself, ye clift!\"", "\"Did ye get that licence in a cornflakes box?\"" }, Afire = { "\"It's on FIRE! The heater never worked till now!\"", "\"Out! She's goin' up!\"" };
    static readonly string[][] Rants = { new[] { "\"Would ye LOOK at me bumper!\"", "\"That bumper was a CHRISTENIN' present!\"", "\"Twenty euro and we'll say no more.\"" }, new[] { "\"Where did ye get yer licence? A cornflakes box?\"", "\"I've a perfect record! HAD a perfect record!\"", "\"Twenty euro. Cash.\"" }, new[] { "\"Ye didn't indicate. Ye didn't even LOOK.\"", "\"I've me mother-in-law in the back! ...Was she in the back?\"", "\"That'll be twenty euro.\"" }, new[] { "\"I only had it washed! In 2019!\"", "\"Thon's goin' to need filler. And so are you.\"", "\"Twenty euro. For the filler.\"" } };
    void Shout(string s, double wait, Walker by = null, Car from = null) { shout = s; shoutT = t + wait; shoutBy = by; shoutCar = from; } string AnyOf(string[] l) => l[seatDice.Next(l.Length)];

    // ---------------------------------------------------------------- out of the car and onto his feet, or his ear
    Walker NewEx() { var w = new Walker { B = people.Make(root, 1, seatDice.NextDouble()), X = 1e7, Y = 1e7, Off = 3 + seatDice.NextDouble() * 9, Want = 27 + seatDice.NextDouble() * 12, Side = 1, Ex = new Out4() }; w.B.Root.Visible = false; exes.Add(w); return w; }   // (all of them made at the start; one goes in with the other walkers when it is first wanted, between frames, as somebody may be going through that list)
    Walker Spare()
    {
        foreach (var w in exes) if (!w.B.Root.Visible) return w; if (exes.Count < MostExes) { return NewEx(); }
        Walker best = null; double bd = 400; var h = Him(); foreach (var w in exes) { double d = Far(w.X, w.Y, h.x, h.y); if (d > bd && !Seen(w.X, w.Y)) { bd = d; best = w; } } if (best != null) Gone(best); return best;
    }
    void Gone(Walker w) { Mended(w); w.B.Root.Visible = false; w.X = w.Y = 1e7; w.Ex.Of = null; w.Ex.R = null; w.Ex.Do = 0; if (ranter == w) ranter = null; }
    (Walker w, double side) Beside(Car c, Rider r)
    {
        var w = Spare(); if (w == null) return (null, 1); Mended(w); w.B.Become(r.Kind); w.Life = r.Life; w.Hard = r.Off < .42 && people.NameOf(r.Kind) is not ("granny" or "priest"); var (at, _) = Chair(c, r.Seat); double side = at.Z >= 0 ? 1 : -1; if (Room(c).Seats == 1) side = 1; if (feel.Inside(Door(c, side).x, Door(c, side).y, 5) || Tight(c.Sim, Door(c, side).x, Door(c, side).y) && !Tight(c.Sim, Door(c, -side).x, Door(c, -side).y)) side = -side;
        double back = r.Seat > 1 ? -9 : 0; (w.X, w.Y) = Door(c, side); w.X += Math.Cos(c.Sim.Angle) * back; w.Y += Math.Sin(c.Sim.Angle) * back; w.Face = c.Sim.Angle + side * Math.PI / 2; w.Speed = 0; w.Ga = -2; w.Wait = 0; w.B.Root.Visible = true; w.B.Show(w.X, w.Y, feel.Ground(w.X, w.Y), w.Face, 0, .016); if (r.Wounds != null) foreach (var (a, to) in r.Wounds) w.B.Wound(a, to); var e = w.Ex; e.Of = null; e.R = r; e.Do = 0; e.T = 0; e.Said = 0; return (w, side);
    }
    /// on his feet beside it
    Walker StepOut(Car c, Rider r) { Leave(c, r); var (w, side) = Beside(c, r); if (w == null) return null; Push(ref w.X, ref w.Y, 6, true); if (r.Seat > 1 || !Opens(c, side, .9)) At("bump", c.Sim.X, c.Sim.Y, .3f, 1.4f); return w; }
    /// on his ear beside it, from the way he was sitting. through: which way he goes, or out of the side
    Walker Tip(Car c, Rider r, Vector3? through = null)
    {
        c.In.Remove(r); var (w, side) = Beside(c, r); if (w == null) { Unsit(r); return null; } var body = c.Root.Transform.Basis * c.Body.Basis; var (at, _) = Chair(c, r.Seat); double g = feel.Ground(w.X, w.Y); var from = c.Root.Transform * (c.Body.Transform * at); var o = new Vector3(0, from.Y - (float)g, 0); if (through != null) { w.X = c.Sim.X + Math.Cos(c.Sim.Angle) * (c.Sim.Len / 2 + 4); w.Y = c.Sim.Y + Math.Sin(c.Sim.Angle) * (c.Sim.Len / 2 + 4); g = feel.Ground(w.X, w.Y); o.Y += 4; }
        var m = people.Pose(r.Kind, r.Dead ? r.Seat == 0 ? People.SlumpD : People.SlumpP : r.Seat == 0 ? People.AtWheel + 2 : People.Ride); for (int i = 0; i < 34; i++) { m[i] = new Transform3D(body, o) * m[i]; } Unsit(r); double s = Math.Sin(c.Sim.Angle), k = Math.Cos(c.Sim.Angle); var way = through ?? new Vector3((float)(-s * side), 0, (float)(k * side)) * 85 + new Vector3((float)c.Sim.Vx, 0, (float)c.Sim.Vy) * .5f + Vector3.Up * 35;
        w.Rag = new Rag(feel, m, w.X, g, w.Y, way, through != null ? .8f : .35f, 0) { Thump = Thumped }; w.Rag.Alive(r.Dead ? 0 : .55f); w.B.Lay(w.Rag.M, w.X, g, w.Y); w.FromX = c.Sim.X; w.FromY = c.Sim.Y; if (r.Dead) { w.Mood = Mood.Dead; w.T = 0; w.Life = Math.Min(w.Life, -1); } else { w.Mood = Mood.Down; w.T = through != null ? 3 : .9; } return w;
    }
    // off he goes, away from there
    void RunFrom(Walker w, double x, double y, double secs) { if (w == null || w.Mood is Mood.Down or Mood.Dead) return; w.Mood = Mood.Flee; w.T = secs; w.FromX = x; w.FromY = y; }

    /// he's getting into it: whoever is in it is put out on the road
    void Evict(Car c)
    {
        if (c == null || CopOf(c) is { Do: not Beat.Taken }) return; bool any = false; c.Crew++; for (int i = c.In.Count - 1; i >= 0; i--)
        {
            var r = c.In[i]; if (r.Me || r.Put && r.Seat != 0) continue; if (r.Dead) { Tip(c, r); continue; } if (r.Seat == 0) { var w = Tip(c, r); if (w != null) { w.Ex.Do = 3; w.Ex.Of = c; w.Ex.Crew = c.Crew; w.Ex.T = 0; Cry(w.X, w.Y, .5f, .8); thrownOut++; any = true; } }
            else { var w = StepOut(c, r); RunFrom(w, px, py, 8 + seatDice.NextDouble() * 3); if (w != null) { Cry(w.X, w.Y, .5f, .5, .3); any = true; } }
        }
        foreach (var w in exes) if (w.Ex.Of == c && w.Ex.Do is 1 or 2) { w.Ex.Do = 3; w.Ex.T = 0; w.Ex.Crew = c.Crew; any = true; } if (any) Shout(AnyOf(Robbed), 1.1);
    }
    /// everybody out, and away from there. They'll be back for it, if it's still there and not on fire
    void Bail(Car c, double fromX, double fromY)
    {
        if (c == null || c == car || CopOf(c) != null || Aboard(c) == 0) return; var d = drivers.Find(q => q.C == c); for (int i = c.In.Count - 1; i >= 0; i--) { var r = c.In[i]; if (r.Put || r.Me || r.Dead) continue; bool drove = r.Seat == 0; var w = StepOut(c, r); if (w == null) continue; if (drove && d != null) { c.Held = d; drivers.Remove(d); d = null; } w.Ex.Of = c; w.Ex.Crew = c.Crew; w.Ex.Do = 1; RunFrom(w, fromX, fromY, 7 + seatDice.NextDouble() * 5); ranOff++; } if (d != null && c.Driver == null) { drivers.Remove(d); c.Held = d; } Settled(c);
    }
    void Settled(Car c) { if (c.FastT > -1) { c.FastT = -9; var d = c.Held ?? c.Has; if (d != null) d.V0 = c.V0; } }
    /// it's on fire: out they get. Say so once, when it starts
    void OnFire(Car c) { if (c == null || c.Ablaze) return; c.Ablaze = true; if (Aboard(c) > 0) { Shout(AnyOf(Afire), .3, null, c); if (CopOf(c) is { In: > 0 } q) Out(q, q.In); else Bail(c, c.Sim.X, c.Sim.Y); } SeatsFright(c.Sim.X, c.Sim.Y, 420, .6); }
    /// it has gone up, and anybody still in it with it. A Garda car's crew the same (the driver last: with him dead, any guard still alive gets out)
    void Blown(Car c, bool his = true) { if (c == null) return; c.Ablaze = true; for (int s = 3; s >= 0; s--) if (c.SeatOf(s) is { Dead: false, Put: false, Me: false } r) DieIn(c, r, his); }

    // ---------------------------------------------------------------- shot at
    readonly Vector3[] sitPts = new Vector3[Rag.NP];
    /// a shot that has met a car: whether it met anybody in it. from: where from, in the game's units with y the height; way: which way it was going, one long; hurt: as a pellet or a bullet into the body would be. his: it was him that fired
    bool HitRider(Car c, Vector3 from, Vector3 way, double hurt, bool his = true)
    {
        if (c == null) return false; Rider got = null; float best = 1e9f; int zone = 1; Vector3 where = default; var T = c.Root.Transform * c.Body.Transform; way = way.Normalized(); foreach (var r in c.In)
        {
            if (r.Me || r.Put || r.Seat >= Room(c).Shown) continue; var (at, size) = Chair(c, r.Seat); var S = T * new Transform3D(Basis.FromScale(Vector3.One * size), at); Rag.Points(people.Pose(r.Kind, r.Dead ? r.Seat == 0 ? People.SlumpD : People.SlumpP : r.Seat == 0 ? People.AtWheel + 2 : People.Ride), sitPts); for (int i = 0; i < Rag.NP; i++) sitPts[i] = S * sitPts[i];
            void Try(Vector3 a, Vector3 b, float rad, int z) { var q = Geometry3D.GetClosestPointsBetweenSegments(from, from + way * 1600, a, b); if (q[0].DistanceTo(q[1]) > rad) return; float u = (q[0] - from).Length(); if (u < best) { best = u; got = r; zone = z; where = q[0]; } } Try(sitPts[Rag.HD] - Vector3.Up * .1f, sitPts[Rag.HD] + Vector3.Up * .1f, 2.2f, 0); Try((sitPts[0] + sitPts[1]) / 2, (sitPts[2] + sitPts[3]) / 2, 3.1f, 1);
        }
        if (got == null) { if (his) Panic(c, from.X, from.Z); return false; }
        // (what comes in under the glass has a door to get through first)
        double n = hurt * (zone == 0 ? 3.2 : where.Y < T.Origin.Y + (c.Kind.Name == "tractor" ? 20 : c.Kind.Name == "van" ? 17 : 14.5) ? .55 : 1); bool was = got.Dead; got.Life -= n; got.Wounds ??= new(); if (got.Wounds.Count < 4) { var w = (zone == 0 ? new Vector3(-.02f, 1.63f, seatDice.Next(2) * .14f - .07f) : new Vector3(.09f, 1.15f + seatDice.NextSingle() * .22f, seatDice.NextSingle() * .24f - .12f), .07f + seatDice.NextSingle() * .1f); got.Wounds.Add(w); got.At?.B.Wound(w.Item1, w.Item2); }
        blood.Burst(where.X, where.Y, where.Z, way, 8, 160, 40, 1.1f); Blow(where.X, where.Z, true); if (!was) { if (got.Life <= 0) DieIn(c, got, his); else { if (his) Crime(c.Sim.X, c.Sim.Y, CopOf(c) != null ? 3 : 1.9); Cry(c.Sim.X, c.Sim.Y, .55f, .8, .05); if (his) Panic(c, from.X, from.Z, true); } } return true;
    }
    void DieIn(Car c, Rider r, bool his)
    {
        r.Dead = true; r.Life = Math.Min(r.Life, 0); shotInCars++; if (his) killed++; var q = CopOf(c); if (his) Crime(c.Sim.X, c.Sim.Y, q != null && q.Do != Beat.Taken ? 5 : 2.8); if (q != null) { q.In = Math.Max(0, q.In - 1); if (r.Seat == 0 && q.In > 0) Out(q, q.In); q.OutT = 0; } if (r.Seat != 0) { if (q == null && his) Panic(c, px, py, true); return; }
        // nobody driving: it goes on as it was till it stops, a bit to the one side
        drivers.RemoveAll(d => d.C == c); c.Held = null; Settled(c); c.Drift = (seatDice.NextDouble() - .5) * .5; c.Lone = .01; if (seatDice.NextDouble() < .5) c.Honk = 5.5; c.FastT = Aboard(c) > 0 ? t + 9 : -9;
    }
    // what a car does with nobody at the wheel
    Pedals Loose(Car c) { if (c.Stun > 0) return new Pedals { Down = c.Sim.Speed > 8, DownAmt = .5, Steer = c.Drift }; return c.SeatOf(0) is { Dead: true } ? new Pedals { Steer = Math.Abs(c.Sim.Speed) > 20 ? c.Drift : 0 } : new Pedals { Hand = Math.Abs(c.Sim.Speed) < 40, Down = c.Sim.Speed > 14, DownAmt = .6 }; }

    // ---------------------------------------------------------------- frightened
    /// shooting, or worse, over there: those in cars about it put the foot down, or get out and run
    void SeatsFright(double x, double y, double reach, double odds) { if (reach < 400 || !ready) return; for (int i = 0; i < cars.Count; i++) { var c = cars[i]; if (c == car || c.Has == null || Math.Abs(c.Sim.X - x) > reach || Math.Abs(c.Sim.Y - y) > reach || seatDice.NextDouble() > odds) continue; Panic(c, x, y); } }
    void Panic(Car c, double x, double y, bool hurt = false)
    {
        var d = c.Has; if (d == null || c == car || CopOf(c) != null || c.Driver == null || c.FastT > t && !hurt) return; if (t - burstT > 5) { burstT = t; Shout(AnyOf(Fright2), .7, null, c); } double dx = x - c.Sim.X, dy = y - c.Sim.Y, far = Math.Sqrt(dx * dx + dy * dy), ahead = (dx * Math.Cos(c.Sim.Angle) + dy * Math.Sin(c.Sim.Angle)) / Math.Max(1, far), v = Math.Abs(c.Sim.Speed); bool stuck = d.Gap < 70 && d.What != null;
        if (v < 90 && far < 520 && !hurt && (stuck || c.Ablaze || seatDice.NextDouble() < (ahead > .3 ? .55 : .25))) { Bail(c, x, y); return; } if (c.FastT < t) c.V0 = d.V0; c.FastT = t + 8 + seatDice.NextDouble() * 5; c.SlowT = 0; d.V0 = c.Kind.Name == "tractor" ? 190 : 430; if (ahead > .4 && far < 600 && d.Way.Count > 1 && v < 220) { d.Way = new List<int> { d.Way[1], d.Way[0] }; d.Jam = 0; d.Back = far < 260 ? .9 : 0; }   // (straight at it: round he turns)
        if (Math.Abs(c.Sim.X - px) < 900 && Math.Abs(c.Sim.Y - py) < 900 && seatDice.NextDouble() < .4) Horn(c, .8f, .95f);
    }

    // ---------------------------------------------------------------- run into, and coming round after it
    void Knocks(Car c, double dt)
    {
        var s = c.Sim; double ax = s.Vx - c.WasVx, ay = s.Vy - c.WasVy, dv = Math.Sqrt(ax * ax + ay * ay), vx = c.WasVx, vy = c.WasVy; c.WasVx = s.Vx; c.WasVy = s.Vy; if (AtWheel(c) || CopOf(c) != null || jack?.C == c) return;
        if (c.Honk > 0) { c.Honk -= dt; if (c.SeatOf(0) is { Dead: true }) Horn(c, .55f); else c.Honk = 0; } if (c.FastT > -1 && c.FastT < t && c.Driver != null) Settled(c);
        if (c.Stun > 0) { c.Stun -= dt; if (c.Stun <= 0 && c.Held is { } h && c.Driver != null) { c.Stun = 0; if (c.Honk < 0) c.Honk = 0; if (c.Lone < 0 && ranter == null && car != null && Far(car.Sim.X, car.Sim.Y, s.X, s.Y) < 420) Earful(c); else BackOn(c, h); c.Lone = 0; } return; }
        // shot, and the others still in it: out when it has stopped
        if (c.SeatOf(0) is { Dead: true }) { if (Aboard(c) > 0 && Math.Abs(s.Speed) < 45) { Bail(c, px, py); foreach (var w in exes) if (w.Ex.Of == c && w.Ex.Do == 1) { w.Ex.Of = null; w.Ex.Do = 0; } } return; }
        if (c.Has is not { } d || c.Driver == null) return; if (c.FastT > t && Math.Abs(s.Speed) < 25) { if ((c.SlowT += dt) > 1.8) { Bail(c, px, py); return; } } else c.SlowT = 0; if (dv < 60 || dt <= 0) return;
        bool him = car != null && Far(car.Sim.X, car.Sim.Y, s.X, s.Y) < 110; if (dv > 215)
        {
            // hard: he sees stars. Harder: he is out through the windscreen
            double v = Math.Sqrt(vx * vx + vy * vy); if (dv > 400 && v > 330 && c.Kind.Name != "tractor") { var r = c.Driver; c.Held = d; drivers.Remove(d); r.Life -= 25 + (dv - 400) * .16; if (r.Life <= 0) r.Dead = true; var w = Tip(c, r, new Vector3((float)vx, 0, (float)vy) * .75f + Vector3.Up * 90); knockedOut++; if (w != null) { blood.Burst(w.X, feel.Ground(w.X, w.Y) + 20, w.Y, new Vector3((float)(vx / v), .2f, (float)(vy / v)), 22, 190, 60, 1.2f); w.B.Wound(new Vector3(.09f, 1.64f, .02f), .13f); if (!r.Dead) { w.Ex.Of = c; w.Ex.Crew = c.Crew; w.Ex.Do = 1; } else { c.Held = null; if (him) { killed++; Crime(s.X, s.Y, 2.4); } } Cry(w.X, w.Y, .6f, .9); } for (int i = c.In.Count - 1; i >= 0; i--) if (!c.In[i].Dead) { var o = StepOut(c, c.In[i]); RunFrom(o, s.X, s.Y, 5); if (o != null && !r.Dead) { o.Ex.Of = c; o.Ex.Crew = c.Crew; o.Ex.Do = 1; } } return; }
            c.Stun = 1.4 + dv / 240; c.Drift = (seatDice.NextDouble() - .5) * .6; c.Lone = him && seatDice.NextDouble() < .7 ? -1 : 0; c.Held = d; drivers.Remove(d); knockedOut++; if (seatDice.NextDouble() < .3) c.Honk = c.Stun; return;
        }
        if (him && t - earT > 7) { earT = t; Horn(c, .8f, .9f); if (ranter == null && Math.Abs(s.Speed) < 170 && seatDice.NextDouble() < .45) { c.Held = d; drivers.Remove(d); c.Stun = .8; c.Lone = -1; } else { Shout(AnyOf(Grand), .4, null, c); c.Cross = t + 2; } }
    }
    // out he gets, to tell him what he thinks of him
    void Earful(Car c) { var w = StepOut(c, c.Driver); if (w == null) return; ranter = w; w.Ex.Of = c; w.Ex.Crew = c.Crew; w.Ex.Do = 2; w.Ex.T = 0; w.Ex.Said = 0; w.Ex.SayT = .6; w.Ex.Lines = Rants[seatDice.Next(Rants.Length)]; }
    // (offered from here and not from Homing: that comes before PartsOn, which begins by forgetting what was offered)
    void Twenty(Walker w, double far) { if (money >= 20) Offer("Give him the twenty", far, () => { if (w.Ex.Do != 2 || w.Ex.Said != 3 || !Spend(20)) return; w.Ex.Said = 9; w.Ex.Asks = false; paidOff++; Shout("\"Yer a gentleman. The brakes were gone anyway.\"", 0, w); }); } int paidOff;
    // and off down the road again, by whatever bit of it is nearest the way he's facing
    void BackOn(Car c, Traffic.Driver d) { c.Held = null; if (!drivers.Contains(d)) drivers.Add(d); d.Jam = d.Stuck = d.Back = d.PassT = d.ShoveT = d.Dodge = d.Veer = 0; d.To = -1; d.Bad = 0; d.What = null; d.Gap = 1e9; int i = Road(c.Sim.X, c.Sim.Y); if (i < 0) return; var n = traffic.ND[i]; int j = n.To[0]; double best = -9; foreach (int k in n.To) { double u = Math.Cos(Math.Atan2(traffic.ND[k].Y - n.Y, traffic.ND[k].X - n.X) - c.Sim.Angle); if (u > best) { best = u; j = k; } } d.Way = new List<int> { i, j }; }

    // ---------------------------------------------------------------- on foot, and calm: what somebody out of a car does with himself. False: he goes for a stroll
    bool Homing(Walker w, double dt)
    {
        var e = w.Ex; if (e.Do == 0 || e.Of == null) { e.Do = 0; return false; } var c = e.Of; e.T += dt; double d = Far(w.X, w.Y, c.Sim.X, c.Sim.Y); var h = Him(); double hd = Far(w.X, w.Y, h.x, h.y); void Stop(double to) { w.Speed *= Math.Max(0, 1 - dt * 9); w.Face += CarSim.WrapA(to - w.Face) * Math.Min(1, dt * 8); } void Done() { e.Do = 0; e.Of = null; w.Ga = -2; if (ranter == w) ranter = null; }
        if (e.Do == 3) { if (c != car && jack?.C != c || e.T > 7 || d > 700) { Done(); if (hd < 600) Shout("\"Ach, it was failin' the NCT anyway\"", .5, w); return false; } Run(w, Math.Atan2(c.Sim.Y - w.Y, c.Sim.X - w.X), d > 45 ? 112 : 0, dt); return true; }
        if (e.R.Seat != 0 && c.Held == null && c.Has == null) { Done(); return false; }
        if (c.Crew != e.Crew || c == car || c.Ablaze || !cars.Contains(c) || d > 1700 || e.T > 60) { bool his = c == car; if (his && hd < 700) { Shout(AnyOf(Robbed), .2, w); e.Do = 3; e.T = 0; return true; } Done(); return false; }
        e.Asks = false; if (e.Do == 2)
        {
            if (hd > 700 || w.Life < 70 || e.T > 40 || e.Said > 3) { if (e.Said <= 3 && hd > 700) Shout("\"That's right! Drive off! I KNOW YER SISTER!\"", .1); e.Do = 1; e.T = 0; if (ranter == w) ranter = null; return true; }
            if (hd > (car != null ? 46 : 26)) Run(w, Way(w.Legs, w.X, w.Y, h.x, h.y, 6, dt), 66, dt); else { Stop(Math.Atan2(h.y - w.Y, h.x - w.X)); e.Asks = e.Said == 3; if ((e.SayT -= dt) < 0) { if (e.Said < 3) { Shout(e.Lines[e.Said++], 0, w); e.SayT = e.Said == 3 ? 9 : 2.9; } else { e.Said = 9; Shout("\"I'll see ye in the small claims court!\"", 0, w); } } } return true;
        }
        // back to it
        var place = Chair(c, e.R.Seat).at.Z >= 0 ? 1 : -1; var (dx, dy) = Door(c, place); if (Math.Abs(c.Sim.Speed) > 40 && d < 120) { Stop(Math.Atan2(c.Sim.Y - w.Y, c.Sim.X - w.X)); return true; } if (Far(w.X, w.Y, dx, dy) > 15 && d > 27) { Run(w, Way(w.Legs, w.X, w.Y, dx, dy, 6, dt), 64, dt); return true; }
        var r = e.R; if (c.SeatOf(r.Seat) != null) { Done(); return false; } r.Life = Math.Max(20, w.Life); if (w.B.Gone != 0) { Done(); return false; } bool was = r.Wounds != null; Gone(w); c.In.Add(r); r.At = null; walkedBack++; if (r.Seat > 1 || !Opens(c, place, .3)) At("bump", c.Sim.X, c.Sim.Y, .3f, 1.4f); if (r.Seat == 0 || c.Driver != null && c.Held != null) c.Lone = 0; return true;
    }
    // ---------------------------------------------------------------- every frame
    void SeatsOut(double dt)
    {
        if (shoutT > 0 && t > shoutT) { shoutT = -1; if (Aloud(shout)) { } else if (t - sayAt > 1.6) Say(shout); else shoutT = t + .8; } var h = Him();
        foreach (var w in exes)
        {
            if (!w.B.Root.Visible) continue; if (!w.Ex.Among) { w.Ex.Among = true; folk.Add(w); } double d = Far(w.X, w.Y, h.x, h.y); if (w.X > 9e6) { Gone(w); continue; } if (w.Mood == Mood.Dead ? w.T > 45 && d > 300 && !Seen(w.X, w.Y) || w.T > 240 && !Seen(w.X, w.Y) : d > 2300 || d > 900 && w.Mood == Mood.Calm && w.Ex.Do == 0 && !Seen(w.X, w.Y)) { Gone(w); continue; }
        }
        if (indoors == null && ranter is { Ex: { Asks: true, Do: 2 }, Mood: Mood.Calm } r && !(car != null && byPad)) Twenty(r, Far(r.X, r.Y, h.x, h.y));   // (in a car, right on the cross is the steering: with a controller he gets out to him)
        // off again when all that are coming back are back
        for (int i = 0; i < cars.Count; i++) { var c = cars[i]; if (c.Held == null || c.Stun > 0 || c == car || jack?.C == c || c.Driver == null || c.Ablaze) continue; bool wait = false; if ((c.Lone += dt) < 9) foreach (var w in exes) wait |= w.B.Root.Visible && w.Ex.Of == c && w.Ex.Crew == c.Crew && w.Ex.Do == 1 && w.Mood is not Mood.Dead && Far(w.X, w.Y, c.Sim.X, c.Sim.Y) < 420; if (!wait) { c.Lone = 0; BackOn(c, c.Held); } }
        Orphans();
    }
}
