using Godot;
using System;
using System.Collections.Generic;

/// Taking a car the way it's done: over to the door, a hand on it, and in. And out of it again. F and the controller's top button come here (Climb); InOut in Main.cs is still the same thing done at once, for everything that hasn't time to watch.
/// Till he's sat in it he is on foot as far as the rest of the game knows: he can be hit, lifted and run over, and then it just stops, with him standing at the door. Test: --jack (JackTest.cs)
public partial class Main
{
    enum Go { Walk, Handle, Latch, Open, Haul, Round, In, Out }
    class Jacking { public Car C; /* the seat he's for: 0 is the wheel */ public int Seat; public Go Step; public double T, Side, Hx, Hy, Turn, WasX, WasY, Away, Dir, Cling; public bool Pushing, Lit, Took, Dead; public float Size; public Transform3D[] From; public Walker Who; public Vector3 A, B, C3; }
    Jacking jack; Transform3D[] jackM, mixM = new Transform3D[34], mixM2; readonly Transform3D[] seatM = new Transform3D[34]; readonly Random jackDice = new(53);
    const double FastOnFoot = 128, Slip = 290;   // (he runs to it; and what's left he's slid, too quick to see)
    // where a hand goes on each: along from the middle, how high, how far out from the side
    static Vector3 HandleOf(Car c) => c.Kind.Name switch { "polo" => new(-1.8f, 16.6f, 0), "micra" => new(-1.1f, 16.7f, 0), "subaru" => new(-.1f, 14.9f, 0), "van" => new(1, 18.2f, 0), "tractor" => new(4, 24, -3), _ => Showroom.Of(c.Kind.Name) is { } f ? new(f.Hip.X + 1.5f, f.Hip.Y + 3, .2f) : new(-2, 16, .2f) };
    static Transform3D Shell(Car c) => c.Root.Transform * c.Body.Transform;
    static (double x, double y) OnCar(CarSim c, double lx, double ly) { double k = Math.Cos(c.Angle), s = Math.Sin(c.Angle); return (c.X + lx * k - ly * s, c.Y + lx * s + ly * k); }
    static (double x, double y) OffCar(CarSim c, double x, double y) { double k = Math.Cos(c.Angle), s = Math.Sin(c.Angle), dx = x - c.X, dy = y - c.Y; return (dx * k + dy * s, -dx * s + dy * k); }
    static double Stood(Car c) => c.Sim.Wid / 2 + 6;
    /// he's been floored in the middle of it: how he was standing, for his body to fall from (null: as he stands)
    Transform3D[] JackFell() { if (jack == null) return null; if (jack.Step >= Go.Haul && jack.Step != Go.Out) JackStop(); var m = jackM; JackGone(); return m; }

    /// the button: into the nearest car, or out of this one. Again while he's still going over to it, and he thinks better of it
    void Climb()
    {
        if (taxiT >= 0) return; if (ride != null) { RideOut(false); return; } if (FoyleClimb()) return; if (jack != null) { if (jack.Step < Go.Haul) JackStop(); else jack.Cling = 0; return; } if (MeDown || liftT >= 0 || dimT >= 0 && !dimSwap) return; if (car != null) { ClimbOut(); return; }   // (nor on his way in at a door)
        Car best = null, fast = null; double bd = 62, fd = 62; foreach (var c in cars) { if (JobDriven(c) && !With(c) || Burnt(c) || Over_(c) || Jacked(c)) continue; double d = Far(c.Sim.X, c.Sim.Y, px, py); if (d < 62 && Sunk(c)) continue; bool quick = Math.Abs(c.Sim.Speed) > 90; if (quick ? d < fd : d < bd) if (quick) { fd = d; fast = c; } else { bd = d; best = c; } }
        if (best == null) { if (fast != null) Say("Ye'd need to stop it first"); return; }
        if (CopOf(best) is { Do: not Beat.Taken }) { Evict(best); Nick(best); GetIn(best); return; }
        int seat = 0; if (With(best)) { for (int i = 1; i < Room(best).Seats && seat == 0; i++) if (best.SeatOf(i) == null) seat = i; if (seat == 0) { Say("There's no room in it"); return; } }
        RemoteTake(best); var s = best.Sim; var (lx, ly) = OffCar(s, px, py); var h = HandleOf(best); double side = Room(best).Seats > 1 && best.In.Count == 0 && ly < 0 ? -1 : 1; if (seat > 0) side = seat == 2 ? 1 : -1; bool Shut(double q) { var (x, y) = OnCar(s, h.X, q * Stood(best)); return feel.Shut(x, y, 4); } if (Shut(side) && !Shut(-side) && (side > 0 || Room(best).Seats > 1)) side = -side;
        var (f, r) = Stick(); jack = new Jacking { C = best, Seat = seat, Side = side, Hx = h.X - 3.5 - (seat > 1 ? 10 : 0), Turn = lx + h.X > 0 ? 1 : -1, WasX = px, WasY = py, Pushing = f * f + r * r > .1, Dir = yaw + Math.Atan2(r, f), Lit = Alight(best) }; aiming = false; gun.Visible = dot.Visible = false;
    }
    static (double f, double r) Stick() => ((K(Key.W) || K(Key.Up) ? 1 : 0) - (K(Key.S) || K(Key.Down) ? 1 : 0) - Curve(Axis(JoyAxis.LeftY), .2, 1), (K(Key.D) || K(Key.Right) ? 1 : 0) - (K(Key.A) || K(Key.Left) ? 1 : 0) + Curve(Axis(JoyAxis.LeftX), .18, 1.7));
    // the right stick looks about, whatever he's at
    void PadLook(double dt) { double lx = Curve(Axis(JoyAxis.RightX), .2, 1), ly = Curve(Axis(JoyAxis.RightY), .2, 1); if (lx == 0 && ly == 0 || wheelOpen || Look(lx * 2.8 * dt, ly * 1.8 * dt)) return; yaw += lx * 2.6 * dt; pitch = Math.Clamp(pitch + ly * 1.4 * dt, aiming ? -.5 : -.05, .9); lookT = t; }
    /// is there no room to stand there, or a wall between that and the car
    bool Tight(CarSim s, double x, double y) => feel.Shut(x, y, 5) || feel.LowBetween(s.X, s.Y, x, y, 6);
    void ClimbOut()
    {
        var c = car; InOut(); if (car != null) return; var s = c.Sim; if (c.SeatOf(0) is { Me: true } r) Leave(c, r); double hx = c.Doored ? Aside(c) : HandleOf(c).X - 2, side = 0; foreach (int q in new[] { 1, -1 }) { var (x, y) = OnCar(s, hx, q * (Stood(c) + 1)); if (side == 0 && !Tight(s, x, y)) side = q; } if (side == 0) foreach (int q in new[] { 1, -1 }) { var (x, y) = OnCar(s, hx, q * (Stood(c) + 1)); if (side == 0 && !feel.Inside(x, y, 5)) side = q; }
        if (side == 0) { var (ax, ay) = OffCar(s, px, py); hx = ax; side = ay < 0 ? -1 : 1; } (px, py) = OnCar(s, hx, side * (Stood(c) + 1)); pface = s.Angle + side * .9; jack = new Jacking { C = c, Side = side, Hx = hx, Step = Go.Out, WasX = px, WasY = py, Lit = true }; camK = 0; if (Opens(c, side, 1.2)) jack.T = -.15; else At("bump", s.X, s.Y, .3f, 1.5f);   // (the door first)
    }
    /// it stops here, whatever he was at: on his feet, beside it
    void JackStop() { if (jack is not { } j) return; if (j.Step is Go.In or Go.Haul or Go.Round) { (px, py) = OnCar(j.C.Sim, j.Hx, j.Side * Stood(j.C)); } if (j.Step != Go.Out) Push(ref px, ref py, 7, true); JackGone(); pvx = pvy = 0; me.Root.Visible = true; me.Show(px, py, feel.Ground(px, py), pface, 0, 0); }
    void JackGone() { if (jack is { Who: { } w } j) { j.Who = null; if (w.Rag != null) { LetGo(j, w, 25); if (!j.Dead) { w.Ex.Do = 1; w.Ex.T = 0; } } } jack = null; jackM = null; }   // (a car he never got into: whoever drove it goes back to it)

    /// true while he's at it
    bool Jack(double dt)
    {
        if (jack is not { } j) return false; var c = j.C; var s = c.Sim; lmb = false; gun.Visible = dot.Visible = aiming = false; if (Far(px, py, j.WasX, j.WasY) > 45) { JackGone(); return false; }   // (somebody else has put him somewhere)
        if (!cars.Contains(c) || Burnt(c) || j.Step != Go.Out && (Math.Abs(s.Speed) > 95 || !j.Lit && Alight(c) || JobDriven(c) && j.Seat == 0 || j.Seat > 0 && (!With(c) || c.SeatOf(j.Seat) != null))) { JackStop(); return false; }
        // whoever is driving it sees him coming, and stands on the brake
        if (j.Step < Go.Haul && c.Held == null && Far(px, py, s.X, s.Y) < 52 && drivers.Find(q => q.C == c) is { } drove) { c.Held = drove; drivers.Remove(drove); c.Stun = 0; Settled(c); }
        if (j.Step == Go.Walk && Far(px, py, s.X, s.Y) > 130) { JackStop(); return false; }   // (it's away without him)
        PadLook(dt); j.T += dt; double hx = j.Hx, hy = j.Side * Stood(c), into = s.Angle - j.Side * Math.PI / 2; var (lx, ly) = OffCar(s, px, py); pvx = pvy = 0;
        if (j.Step == Go.Walk)
        {
            var (f, r) = Stick(); double dir = yaw + Math.Atan2(r, f); bool on = f * f + r * r > .1; if (!on || Math.Cos(dir - j.Dir) < .7) j.Pushing = false; j.Away = on && !j.Pushing && Math.Cos(Math.Atan2(s.Y - py, s.X - px) - dir) < -.3 ? j.Away + dt : 0; if (j.Away > .14) { JackStop(); return false; }
            // round the end of it if he's on the wrong side
            double hl = s.Len / 2, tx = hx, ty = hy; if (ly * j.Side < s.Wid / 2 + 3) { tx = j.Turn * (hl + 8); ty = Math.Abs(lx) > hl + 5 ? hy : ly * j.Side > -s.Wid / 2 - 3 ? ly : -hy; } double dx = tx - lx, dy = ty - ly, d = Math.Sqrt(dx * dx + dy * dy); bool there = tx == hx && ty == hy;
            if (there && d < 5 || j.T > 1.5) { j.Step = Go.Handle; j.T = 0; }
            else { double a = Math.Atan2(dy, dx) + s.Angle, v = Math.Min(FastOnFoot * Math.Min(1, .45 + j.T * 4), d / dt); pvx = Math.Cos(a) * v; pvy = Math.Sin(a) * v; double ox = px, oy = py; px += pvx * dt; py += pvy * dt; Push(ref px, ref py, 7, true); if (Math.Abs(s.Speed) > 4) { px += s.Vx * dt; py += s.Vy * dt; } pface += CarSim.WrapA(a - pface) * Math.Min(1, dt * 14); me.Show(px, py, feel.Ground(px, py), pface, Math.Max(20, v), dt); jackM = me.Take(jackM); }
        }
        if (j.Step is Go.Handle or Go.Latch)
        {
            // what's left of the way, and round to face it
            double dx = hx - lx, dy = hy - ly, d = Math.Sqrt(dx * dx + dy * dy), v = Math.Min(d, Slip * dt); if (d > .01) { lx += dx / d * v; ly += dy / d * v; } (px, py) = OnCar(s, lx, ly); pface += CarSim.WrapA(into - pface) * Math.Min(1, dt * 16); me.Show(px, py, feel.Ground(px, py), pface, d > 6 ? 90 : 0, dt); var m = jackM = me.Take(jackM); double u = j.Step == Go.Handle ? j.T / .22 : 1; float k = Ease(u); var F = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface));
            Limbs.Stoop(m, F, .42f * k, 1.6f * k, .6f * k); var h = HandleOf(c); var to = Shell(c) * new Vector3(h.X, h.Y, (float)j.Side * ((float)s.Wid / 2 + h.Z)) - Base(); if (j.Step == Go.Latch) to -= F * (.9f * (float)Math.Sin(Math.PI * Math.Min(1, j.T / .16)));
            bool right = j.Side > 0; Rag.Reach(m, right, Rag.Joint(m, right ? Rag.FoR : Rag.FoL, right ? Rag.WR : Rag.WL).Lerp(to - F * 1.3f, k), Vector3.Down + new Vector3(-F.Z, 0, F.X) * (right ? .5f : -.5f)); Rag.Fist(m, right, .75f * k);
            Laid(m); if (j.Step == Go.Handle && u >= 1) { j.Step = Go.Latch; j.T = 0; Latch(s); } else if (j.Step == Go.Latch && j.T > (c.Doored ? .1 : .16)) { if (Opens(c, j.Side, 5, false)) { j.Step = Go.Open; j.T = 0; } else InAfter(j); }
        }
        else if (j.Step == Go.Open)
        {
            // it swings, his hand on it, and him back out of the way of it
            double u = Math.Min(1, j.T / .26), to = Aside(c); float k = Ease(u); double x = hx + (to - hx) * k, y = hy + (ly - hy) * (1 - Math.Min(1, j.T / .1)); (px, py) = OnCar(s, x, y); pface += CarSim.WrapA(into - j.Side * .35 * k - pface) * Math.Min(1, dt * 16); me.Show(px, py, feel.Ground(px, py), pface, 45, dt); var m = jackM = me.Take(jackM); var F = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); Limbs.Stoop(m, F, .42f - .2f * k, 1.6f - .8f * k, .6f - .4f * k);
            var h = HandleOf(c); bool right = j.Side > 0; var at = Shell(c) * c.OnDoor(j.Side, new Vector3(h.X, h.Y, (float)j.Side * ((float)s.Wid / 2 + h.Z))) - Base(); float off = Ease((u - .7) / .3); Rag.Reach(m, right, (at - F * .8f).Lerp(Rag.Joint(m, right ? Rag.FoR : Rag.FoL, right ? Rag.WR : Rag.WL), off), Vector3.Down + new Vector3(-F.Z, 0, F.X) * (right ? .5f : -.5f)); Rag.Fist(m, right, .75f * (1 - off)); Laid(m); if (u >= 1) { j.Hx = to; InAfter(j); }
        }
        else if (j.Step == Go.Haul) Haul(j, dt);
        else if (j.Step == Go.Round)
        {
            // and round again to the door
            double u = Math.Min(1, j.T / .2), dx = hx - lx, dy = hy - ly, d = Math.Sqrt(dx * dx + dy * dy), v = Math.Min(d, 75 * dt); if (d > .01) { lx += dx / d * v; ly += dy / d * v; } (px, py) = OnCar(s, lx, ly); pface += CarSim.WrapA(into + j.Side * .5 - pface) * Math.Min(1, dt * 15); me.Show(px, py, feel.Ground(px, py), pface, 60, dt); jackM = me.Take(jackM); if (j.From != null) { var k = Ease(u); Limbs.Mix(j.From, jackM, stackalloc float[] { k, k, k, k, k, k }, Limbs.Hip(j.From).Lerp(Limbs.Hip(jackM), k), mixM); (jackM, mixM2) = (mixM, jackM); mixM = mixM2; } Laid(jackM); if (u >= 1) GoIn(j);
        }
        else if (j.Step == Go.In)
        {
            double u = j.T / .46; var S = Shell(c); var to_ = Chair(c, j.Seat).at; double z = j.Hy + (to_.Z - j.Hy) * Ease(u), x = hx + (to_.X - hx) * Ease(u); (px, py) = OnCar(s, x, z); pface = into + CarSim.WrapA(s.Angle - into) * Ease(u); Sat(c, seatM, j.Seat); Swing(j.From, seatM, (float)Math.Min(1, u), (float)j.Side, mixM); jackM ??= new Transform3D[34]; Limbs.All(mixM, new Transform3D(Basis.Identity, -Base()) * S, jackM); Laid(jackM);
            if (u >= 1) { if (c.Doored) c.Shut(j.Side); else At("bump", s.X, s.Y, .45f, 1.25f); if (j.Seat > 0) { JackGone(); UpOff(); ride = c; rideSat = Seat(c, j.Seat, 0); rideSat.Put = true; me.Root.Visible = false; chase = false; if (j.Seat < Room(c).Shown) Sit(c, rideSat); camK = 0; return true; } GetIn(c); var r = c.SeatOf(0); if (r is not { Me: true }) { if (r != null) Leave(c, r); r = Seat(c, 0, 0); r.Me = true; } if (!first) { if (r.At == null) Sit(c, r); camK = 0; } return true; }
        }
        else if (j.Step == Go.Out)
        {
            var (f, r) = Stick(); if (f * f + r * r > .1) j.T += dt * .5; double u = Math.Max(0, j.T / .48); (px, py) = OnCar(s, hx, j.Side * (Stood(c) + 1)); me.Show(px, py, feel.Ground(px, py), pface, 0, dt); var S = Shell(c); jackM = me.Take(jackM); var local = S.AffineInverse() * new Transform3D(Basis.Identity, Base()); Limbs.All(jackM, local, mixM); Sat(c, seatM, j.Seat); Swing(mixM, seatM, (float)Math.Max(0, 1 - u), (float)j.Side, seatM); Limbs.All(seatM, local.AffineInverse(), jackM);
            if (u >= 1) { JackGone(); if (c.Doored) c.Shut(j.Side); else At("bump", s.X, s.Y, .4f, 1.2f); Push(ref px, ref py, 7, true); return true; } Laid(jackM);
        }
        j.WasX = px; j.WasY = py; return true;
    }
    void InAfter(Jacking j) { if (j.Seat > 0) GoIn(j); else if (j.C.SeatOf(0) is { Me: false }) Grab(j); else GoIn(j); }
    Vector3 Base() => new((float)px, (float)feel.Ground(px, py), (float)py);
    void Laid(Transform3D[] m) { var b = Base(); me.Lay(m, b.X, b.Y, b.Z); }
    void Latch(CarSim s) { Synth(Sound.Wave.Square, 520, 300, .03f, .1f, s.X, s.Y); At("bump", s.X, s.Y, .25f, 1.7f); }
    /// how he'll be sitting, measured from the car's own middle
    void Sat(Car c, Transform3D[] into, int seat = 0) { var (at, size) = Chair(c, seat); wheelPose ??= people.Pose(0, People.AtWheel + 2); ridePose ??= people.Pose(0, People.Ride); Limbs.All(seat > 0 ? ridePose : wheelPose, new Transform3D(Basis.FromScale(Vector3.One * size), at), into); } Transform3D[] wheelPose, ridePose;
    // in he goes: whoever is left in it is out of it, and it's his
    void GoIn(Jacking j) { if (!j.Took && j.Seat == 0) { Evict(j.C); Nick(j.C); } j.Took = true; Seated(j); var (x, y) = OffCar(j.C.Sim, px, py); j.Hx = x; j.Hy = y; j.Step = Go.In; j.T = 0; }
    // how he is this minute, measured from the car's own middle: where getting in begins from
    void Seated(Jacking j) { j.From ??= new Transform3D[34]; Limbs.All(jackM, Shell(j.C).AffineInverse() * new Transform3D(Basis.Identity, Base()), j.From); }
    /// between standing at the door (a) and sat behind the wheel (b), u of the way in: the near foot first, then the backside with the head well down, and the other foot after
    static void Swing(Transform3D[] a, Transform3D[] b, float u, float side, Transform3D[] into)
    {
        float k = Ease(u), arm = Ease(u * 1.25); Vector3 la = Limbs.Ankle(a, false), ra = Limbs.Ankle(a, true), lb = Limbs.Ankle(b, false), rb = Limbs.Ankle(b, true), fa = a[Rag.Chest].Basis.Column0.Normalized(); var hip = Limbs.Hip(a).Lerp(Limbs.Hip(b), k) + Vector3.Down * (1.2f * Mathf.Sin(Mathf.Pi * u)); hip.X = Mathf.Lerp(Limbs.Hip(a).X, Limbs.Hip(b).X, Ease(u * 1.6));   // (along to the doorway before he's in through it)
        Limbs.Mix(a, b, stackalloc float[] { k, k, k, k, arm, arm }, hip, into);
        Limbs.Turn(into, Limbs.Top, into[Rag.Abd] * new Vector3(0, 1.0f, 0), Vector3.Up.Cross(new Vector3(.6f, 0, -side).Normalized()), .62f * Mathf.Sin(Mathf.Pi * Math.Clamp(u * 1.1f, 0, 1)));
        foreach (bool right in new[] { false, true }) { bool inner = right == side < 0; float w = inner ? Math.Clamp(u / .6f, 0, 1) : Math.Clamp((u - .38f) / .62f, 0, 1), q = Ease(w); var to = (right ? ra : la).Lerp(right ? rb : lb, q) + Vector3.Up * (3.6f * Mathf.Sin(Mathf.Pi * w)); if (u < 1) Rag.Leg(into, right, to, fa.Lerp(new Vector3(1, .7f, 0), q)); }
    }

    // ---------------------------------------------------------------- along with the other player (Halves.cs)
    /// the car he's a passenger in, and where he's sat in it
    Car ride; Rider rideSat;
    /// it's the other player that's driving that, so there's a seat in it for him
    bool With(Car c) => pal != null && c != null && c == pal.Car;
    void AlongWith(double dt)
    {
        var c = ride; if (Burnt(c) || !cars.Contains(c) || !c.In.Contains(rideSat)) { RideOut(true); Behind(dt); return; } px = c.Sim.X; py = c.Sim.Y; pvx = pvy = 0; pface = yaw = c.Sim.Angle; bool eyes = first; car = c; first = false;
        try { MyLevel(); CamFrom(); Chase(dt); RoundCar(dt); CamTo(dt); CarGun(dt); } finally { car = null; first = eyes; }   // (for that much of it, it's his)
    }
    /// out of it. now: no time to do it nicely
    void RideOut(bool now)
    {
        var c = ride; var s = c.Sim; if (!now && Math.Abs(s.Speed) > 60) { Say("Ye'd need to wait til it stops"); return; } int seat = rideSat.Seat; ride = null; if (c.In.Contains(rideSat)) Leave(c, rideSat); rideSat = null; double side = seat == 2 ? 1 : -1, hx = (c.Doored ? Aside(c) : HandleOf(c).X - 2) - (seat > 1 ? 10 : 0);
        { var (x, y) = OnCar(s, hx, side * (Stood(c) + 1)); if (Tight(s, x, y)) side = -side; (px, py) = OnCar(s, hx, side * (Stood(c) + 1)); } pvx = pvy = 0; pface = s.Angle + side * .9; yaw = s.Angle; cinit = chase = false; me.Root.Visible = true; outK = outT = 0; gun.Visible = false; if (sleeve != null) sleeve.Visible = false; if (now) { Push(ref px, ref py, 7, true); return; }
        jack = new Jacking { C = c, Seat = seat, Side = side, Hx = hx, Step = Go.Out, WasX = px, WasY = py, Lit = true }; camK = 0; if (Opens(c, side, 1.2)) jack.T = -.15; else At("bump", s.X, s.Y, .3f, 1.5f);
    }

    // ---------------------------------------------------------------- what's seen
    // out of his own eyes: wherever his head has got to
    void JackEyes(double dt) { if (jackM == null || jack == null) { Eyes(dt); return; } var h = Base() + Rag.Joint(jackM, Rag.Head, Rag.HD); double want = jack.Step == Go.Out ? pface : jack.C.Sim.Angle - (jack.Step == Go.In ? 0 : jack.Side * .9); double down = 0; if (jack is { Step: Go.Haul, Who.Rag: { } r }) { var to = new Vector3((float)r.Ax, (float)r.Ah, (float)r.Ay) + r.X[Rag.HD] - h; double off = Math.Sqrt(to.X * to.X + to.Z * to.Z); if (off > 2) want = Math.Atan2(to.Z, to.X); down = Math.Clamp(Math.Atan2(-to.Y, Math.Max(4, off)), 0, .8); } yaw += CarSim.WrapA(want - yaw) * Math.Min(1, dt * 7); gaze += (down - gaze) * Math.Min(1, dt * 4); var on = new Vector3((float)Math.Cos(yaw), .5f, (float)Math.Sin(yaw)); cam.Transform = new Transform3D(new Basis(Vector3.Up, (float)(-yaw - Math.PI / 2)) * new Basis(Vector3.Right, (float)-gaze), (h + on * 1.6f) / U); cam.Fov = (float)ffov; eyeZ = double.NaN; }   // (it's the other man he's looking at, while he has a hold of him)
    // from the one camera to the other without a cut. camK: 0 to 1 while it's going, and over 1 when it isn't
    double camK = 9; Transform3D camA; float camF; void CamFrom() { if (camK == 0) { camA = cam.Transform; camF = cam.Fov; } } void CamTo(double dt) { if (camK > 1) return; camK = Math.Max(1e-6, camK); float k = Ease(camK); cam.Transform = camA.InterpolateWith(cam.Transform, k); cam.Fov = camF + (cam.Fov - camF) * k; camK += dt / .45; }
}
