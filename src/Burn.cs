using Godot;
using System;
using System.Collections.Generic;

/// Where shots land and what comes of it: holes and dust, cars that smoke, take fire and go up, burning petrol, and people alight.
/// For anybody else's file: CarShot(c, at, hurt) hurts a car; CarHit, CarLit and CarBlown are told of it (somebody may be sitting in it); Boom() is an explosion; Petrol() is a fire on the ground; Burnt(c) says a car is a wreck
public partial class Main
{
    Reek reek; OmniLight3D flare; double flareT, flareFor, flareK; readonly OmniLight3D[] glows = new OmniLight3D[3];
    static readonly Color cDust = new(.30f, .27f, .22f, .55f), cClay = new(.10f, .07f, .045f, .7f), cSpark = new(5, 2.6f, .8f), cHot = new(6, 3.2f, 1.1f), cFire = new(4.2f, 1.3f, .2f), cSmoke = new(.32f, .32f, .33f, .30f), cBlack = new(.018f, .017f, .016f, .74f), cGrey = new(.20f, .20f, .20f, .48f);

    // ---------------------------------------------------------------- what's in the way of a straight line
    enum What { Air, Ground, Wall, Tree, Car, Body }
    struct Hit { public What Is; public Walker Who; public int Zone; public Car C; public Vector3 At, N; public float Far; }
    readonly List<Car> inWay = new();
    /// the first thing on the way from o, going d (one long), as far as reach. not: a car to see through
    Hit Cast(Vector3 o, Vector3 d, float reach, Car not = null, bool people = true)
    {
        var h = new Hit { Far = reach, N = Vector3.Up };
        // the ground, houses, walls and trees, a step at a time; then back a bit to the very spot
        for (float u = 0, was = 0; u < h.Far;)
        {
            var p = o + d * u; using var lev = Feel.From(p.Y); double g = feel.Ground(p.X, p.Z); if (InTheWay(p, g, out var w, out var n)) { float a = was, b = u; for (int i = 0; i < 6; i++) { float m = (a + b) / 2; var q = o + d * m; if (InTheWay(q, feel.Ground(q.X, q.Z), out var w2, out var n2)) { b = m; w = w2; n = n2; } else a = m; } h.Is = w; h.N = n; h.Far = b; break; }
            was = u; float clear = (float)(p.Y - g); u += clear > 85 ? Math.Min(30, 6 + (clear - 85) * .6f) : 6;
        }
        foreach (var c in cars) { if (c == not || !c.Root.Visible) continue; var m = new Vector3((float)c.Sim.X, o.Y, (float)c.Sim.Y) - o; float along = m.X * d.X + m.Z * d.Z; if (along < -60 || along > h.Far + 60 || Math.Abs(m.X * d.Z - m.Z * d.X) > 60) continue; if (Through(c, o, d, h.Far, out float far, out var n)) { h.Is = What.Car; h.C = c; h.Far = far; h.N = n; } }
        if (people) { Bodies(o, d, h.Far, out var who, out int zone, out float far); if (who != null) { h.Is = What.Body; h.Who = who; h.Zone = zone; h.Far = far; h.N = -d; } } h.At = o + d * h.Far; return h;
    }
    bool InTheWay(Vector3 p, double g, out What w, out Vector3 n)
    {
        w = What.Air; n = Vector3.Up; if (p.Y < g) { w = What.Ground; const double e = 3; n = new Vector3((float)(feel.Ground(p.X - e, p.Z) - feel.Ground(p.X + e, p.Z)), (float)(2 * e), (float)(feel.Ground(p.X, p.Z - e) - feel.Ground(p.X, p.Z + e))).Normalized(); return true; }
        // indoors: the ceiling, and whatever of the room's own is as high as that
        if (IsIndoors(p.X, p.Z)) { if (p.Y > g + 58) { w = What.Wall; n = Vector3.Down; return true; } if (!feel.Hits(p.X, p.Z, p.Y - g, 0)) return false; w = What.Wall; foreach (var b in feel.BoxesBy(p.X, p.Z)) { double x = p.X, y = p.Z; if (b.Top >= p.Y - g && Feel.PushOut(ref x, ref y, b.X, b.Y, b.W / 2, b.H / 2, b.A, 0)) { n = new Vector3((float)(x - p.X), 0, (float)(y - p.Z)); n = n.LengthSquared() < 1e-9f ? Vector3.Up : n.Normalized(); break; } } return true; }
        if (p.Y > g + 82) return false;
        foreach (var b in feel.BoxesBy(p.X, p.Z)) { double far = (b.W + b.H) / 2; if (Math.Abs(p.X - b.X) > far || Math.Abs(p.Z - b.Y) > far || p.Y > feel.Ground(b.X, b.Y) + (b.Low ? 11 : 80)) continue; double x = p.X, y = p.Z; if (Feel.PushOut(ref x, ref y, b.X, b.Y, b.W / 2, b.H / 2, b.A, 0)) { w = What.Wall; n = new Vector3((float)(x - p.X), 0, (float)(y - p.Z)); n = n.LengthSquared() < 1e-9f ? Vector3.Up : n.Normalized(); return true; } }
        if (p.Y < g + 21) foreach (int i in feel.LowsBy(p.X, p.Z)) { ref readonly var l = ref feel.LowNo(i); if (l.T is 1 or 2 or 3 || p.Y > g + l.H) continue; double d = l.Far(p.X, p.Z, out double qx, out double qy); if (d > l.Half) continue; w = What.Wall; n = d < .01 ? Vector3.Up : new Vector3((float)((p.X - qx) / d), 0, (float)((p.Z - qy) / d)); return true; }   // (a wall stops a shot. A hedge, a fence or a gate doesn't)
        foreach (var q in feel.TreesBy(p.X, p.Z)) { double dx = p.X - q.X, dy = p.Z - q.Y; if (dx * dx + dy * dy < q.Trunk * q.Trunk) { w = What.Tree; n = new Vector3((float)dx, 0, (float)dy).Normalized(); return true; } } return false;
    }
    // a car is two boxes: the body, and what's above the doors
    bool Through(Car c, Vector3 o, Vector3 d, float reach, out float far, out Vector3 n)
    {
        var s = c.Sim; using var lev = Feel.From(s.Lev.Z); float ca = (float)Math.Cos(s.Angle), sa = (float)Math.Sin(s.Angle), g = (float)feel.Ground(s.X, s.Y); Vector3 In(Vector3 v) => new(v.X * ca + v.Z * sa, v.Y, -v.X * sa + v.Z * ca); var q = In(o - new Vector3((float)s.X, g, (float)s.Y)); var e = In(d); float l = (float)s.Len / 2 - 1, w = (float)s.Wid / 2 - 1.5f; bool tall = s.Len > 78; float best = reach; var m = Vector3.Zero;
        void Box(float x0, float x1, float y0, float y1, float z) { float a = 0, b = best; int axis = -1; for (int i = 0; i < 3; i++) { float lo = i == 0 ? x0 : i == 1 ? y0 : -z, hi = i == 0 ? x1 : i == 1 ? y1 : z; if (Math.Abs(e[i]) < 1e-6f) { if (q[i] < lo || q[i] > hi) return; continue; } float t0 = (lo - q[i]) / e[i], t1 = (hi - q[i]) / e[i]; if (t0 > t1) (t0, t1) = (t1, t0); if (t0 > a) { a = t0; axis = i; } b = Math.Min(b, t1); if (a > b) return; } if (axis < 0 || a >= best) return; best = a; m = Vector3.Zero; m[axis] = -Math.Sign(e[axis]); }
        if (tall) { Box(-l, l * .72f, 4, 37, w); Box(l * .7f, l, 4, 22, w); } else { Box(-l, l, 3.5f, 15, w); Box(-l * .72f, l * .42f, 15, 24.5f, w * .86f); } far = best; n = new Vector3(m.X * ca - m.Z * sa, m.Y, m.X * sa + m.Z * ca); return best < reach;
    }

    /// a round lands on something that isn't a person. k: which of the bits that came out of the barrel it was
    void Lands(in Hit h, Vector3 way, Tool a, int k)
    {
        double e = (h.At - cam.GlobalPosition * U).Length(); if (h.Is == What.Air || e > 3200) return; bool near = e < 1500; float big = a.N > 1 ? .7f : a.Dmg > 100 ? 1.5f : 1; var back = (h.N * 1.4f - way * .4f).Normalized();
        if (h.Is == What.Car) { if (near && (k < 5 || a.N == 1)) { reek.Dent(Reek.Tin, h.At, h.N, 1.1f * big, 200, h.C); reek.Sparks(h.At, back, a.N > 1 ? 3 : 7, 210, cSpark); reek.Glow(h.At + h.N, default, 5 * big, .06f, cHot); if (k == 0) reek.Smoke(h.At, h.N * 20, 1.5f, 7, .5f, cSmoke); } if (k < 2) { Synth(Sound.Wave.Square, Rn(1500, 2500), 600, .05f, .14f, h.At.X, h.At.Z); Synth(Sound.Wave.Band, 3600, 1400, .07f, .2f, h.At.X, h.At.Z); } return; }
        if (h.Is == What.Ground && feel.Water(h.At.X, h.At.Z, out double sea) < 0 && h.At.Y <= sea + 1.5) { for (int i = 0; i < 5; i++) reek.Smoke(h.At, new Vector3(Rn(-14, 14), Rn(50, 120) * big, Rn(-14, 14)), 1.2f, 4, .5f, new Color(.7f, .78f, .8f, .5f), 260, .5f); if (k == 0) Synth(Sound.Wave.Band, 1500, 500, .12f, .2f, h.At.X, h.At.Z); return; }
        bool soft = h.Is == What.Ground && !feel.OnRoad(h.At.X, h.At.Z); if (near && h.Is != What.Tree && k < 6) reek.Dent(soft ? Reek.Dirt : Reek.Hole, h.At, h.N, Rn(1.3, 2) * big, 90); if (k < 6) for (int i = 0; i < (k == 0 ? 4 : 2); i++) reek.Smoke(h.At, back * Rn(15, 75) + new Vector3(Rn(-14, 14), Rn(0, 26), Rn(-14, 14)), Rn(1, 2), Rn(6, 13) * big, Rn(.35, .9), soft ? cClay : h.Is == What.Tree ? new Color(.16f, .09f, .045f, .6f) : cDust, 30, 3);
        if (soft || h.Is == What.Tree) { for (int i = 0; i < (k == 0 ? 4 : 1); i++) reek.Chunk(h.At, back * Rn(30, 120) + new Vector3(Rn(-40, 40), Rn(20, 90), Rn(-40, 40)), new Vector3(Rn(.3, .9), Rn(.2, .5), Rn(.2, .5)), h.Is == What.Tree ? new Color(.22f, .13f, .06f, 0) : new Color(.05f, .035f, .02f, 0), Rn(1.5, 3)); } else if (k < 4) reek.Sparks(h.At, back, 3, 150, cSpark, .18f); if (k == 0) Synth(Sound.Wave.Band, soft ? 700 : Rn(2000, 3400), 300, .08f, .2f, h.At.X, h.At.Z);
        if (k == 0 && !soft && h.Is != What.Tree && a.N == 1 && rnd2.NextDouble() < .16) Synth(Sound.Wave.Sine, Rn(2600, 3800), 900, .34f, .05f, h.At.X, h.At.Z);   // (and now and then one that whines off)
    }
    /// flame and smoke at the end of a barrel, and the light of it
    void Flash(Vector3 at, Vector3 way, float k)
    {
        reek.Streak(at - way * .5f, at + way * 11 * k, 2.6f * k, cHot, .045f); reek.Star(at + way * 1.2f, 7.5f * k, cSpark); reek.Glow(at + way * 2, default, 9 * k, .055f, cFire); for (int i = 0; i < 4 * k; i++) reek.Glow(at, way * Rn(120, 340) + new Vector3(Rn(-55, 55), Rn(-40, 60), Rn(-55, 55)), Rn(.3, .55), Rn(.05, .14), cSpark, .03f, 200);
        for (int i = 0; i < 4 * k; i++) reek.Smoke(at + way * 2, way * Rn(15, 150) + new Vector3(Rn(-14, 14), Rn(-4, 16), Rn(-14, 14)), Rn(1, 2), Rn(7, 13) * k, Rn(.35, .9), new Color(.45f, .45f, .44f, .16f), -10, 3.2f); Lit(at + way * 5 + Vector3.Up * 2, 14, 3 * k, .05);
    }
    void Lit(Vector3 at, float range, float k, double secs) { if (flareT > .1 && k < flareK * .5) return; flare.Position = at; flare.OmniRange = range; flareK = k; flareT = flareFor = secs; flare.LightEnergy = k; flare.Visible = true; }

    // ---------------------------------------------------------------- cars
    /// how a car is that's been knocked about. Lit: how long it has been on fire; Dead: how long since it went up (both under 0 till they are)
    class Wreck { public double Hp = 100, Lit = -1, Dead = -1, Puff, Told = -9, Hop, HopV, Tip, TipV, Unseen; public bool His; }
    readonly Dictionary<Car, Wreck> wrecks = new(); readonly List<Car> wreckL = new(); static readonly StringName gBurnt = "burnt";
    /// a car was hit there, that hard; one is on fire (whoever is in it had better get out); one has gone up with whoever is still in it
    event Action<Car, Vector3, double> CarHit; event Action<Car> CarLit, CarBlown;
    bool Burnt(Car c) => wrecks.TryGetValue(c, out var w) && w.Dead >= 0; bool Alight(Car c) => wrecks.TryGetValue(c, out var w) && w.Lit >= 0 && w.Dead < 0;
    /// a car hurt at a spot. A hundred and it's on fire; a pistol does it 6 a shot, a deer rifle 24
    void CarShot(Car c, Vector3 at, double hurt) => CarShot(c, at, hurt, true);
    void CarShot(Car c, Vector3 at, double hurt, bool his)
    {
        if (c.Remote != null) { RemoteCarHurt(c, hurt, his); return; } if (!wrecks.TryGetValue(c, out var w)) { wrecks[c] = w = new Wreck(); wreckL.Add(c); } CarHit?.Invoke(c, at, hurt); if (w.Dead >= 0) return; w.Hp -= hurt * Armoured(c); w.His |= his; // (frightening whoever is driving is Panic's work, in SeatsOut.cs)
        if (his && c != mine && c != car && t - w.Told > 3) { w.Told = t; Crime(c.Sim.X, c.Sim.Y, CopOf(c) != null ? 1.6 : .7); } if (w.Hp <= 0 && w.Lit < 0) Alight(c, w);
    }
    void Alight(Car c, Wreck w)
    {
        w.Lit = 0; Synth(Sound.Wave.Hiss, 500, 1800, .5f, .5f, c.Sim.X, c.Sim.Y); if (c == car) Say("She's on fire! GET OUT!"); if (CopOf(c) is { } q) { Out(q, q.In, true); if (c != car) q.Do = Beat.Taken; } CarLit?.Invoke(c); drivers.RemoveAll(d => d.C == c);
    }
    /// up she goes
    void Blow(Car c, Wreck w)
    {
        w.Dead = 0; w.Lit = 0; w.HopV = 150; w.TipV = Rn(-1.1, 1.1); c.Sim.Vx *= .4; c.Sim.Vy *= .4; c.Sim.Speed *= .4; c.Sim.Player = false; foreach (var b in c.Bits) b.SetInstanceShaderParameter(gBurnt, 1f); drivers.RemoveAll(d => d.C == c); CarBlown?.Invoke(c); if (CopOf(c) is { } q) { Blue(q, false); q.In = 0; q.Do = Beat.Taken; if (w.His) Crime(c.Sim.X, c.Sim.Y, 3); } else if (w.His && c != mine) Crime(c.Sim.X, c.Sim.Y, 2);
        bool in_ = c == car; if (in_) { c.Sim.Speed = c.Sim.Vx = c.Sim.Vy = 0; InOut(); } if (pal != null) EachOf(() => { if (ride == c) RideOut(true); else if (car == c) { c.Sim.Speed = c.Sim.Vx = c.Sim.Vy = 0; PalOut(); } }); var T = c.Root.Transform; for (int i = 0; i < 22; i++) { var p = T * new Vector3(Rn(-30, 30), Rn(8, 22), Rn(-14, 14)); bool glass = i > 13; reek.Chunk(p, new Vector3(Rn(-150, 150), Rn(120, 420), Rn(-150, 150)), glass ? new Vector3(Rn(.5, 1.3), .15f, Rn(.4, 1)) : i < 4 ? new Vector3(Rn(9, 15), .5f, Rn(7, 13)) : new Vector3(Rn(1, 5), Rn(.4, 1.6), Rn(.5, 2)), glass ? new Color(.12f, .16f, .17f, 1) : new Color(.022f, .02f, .018f, .1f), Rn(9, 25)); }
        double h = feel.Ground(c.Sim.X, c.Sim.Y); Boom(c.Sim.X, h + 12, c.Sim.Y, 135, 150, w.His, c); Petrol(c.Sim.X, c.Sim.Y, 26, 9, w.His);
    }
    /// an explosion: how far it reaches, and how much it hurts at the middle. but: a car it doesn't hurt (its own)
    void Boom(double x, double h, double y, double reach, double hurt, bool his = true, Car but = null)
    {
        var o = new Vector3((float)x, (float)h, (float)y); float k = (float)(reach / 135); reek.Glow(o + Vector3.Up * 14, default, 170 * k, .16f, new Color(7, 4, 1.6f), 0, 0, 0, 1.3f); for (int i = 0; i < 16; i++) reek.Glow(o + new Vector3(Rn(-16, 16), Rn(0, 22), Rn(-16, 16)) * k, new Vector3(Rn(-70, 70), Rn(30, 150), Rn(-70, 70)) * k, Rn(26, 52) * k, Rn(.25, .6), cFire, 0, -30, 2.5f, 1.8f);
        for (int i = 0; i < 26; i++) reek.Smoke(o + new Vector3(Rn(-20, 20), Rn(0, 26), Rn(-20, 20)) * k, new Vector3(Rn(-75, 75), Rn(30, 170), Rn(-75, 75)) * k, Rn(10, 20) * k, Rn(45, 85) * k, Rn(1.6, 4.2), i % 3 == 0 ? new Color(.05f, .045f, .04f, .55f) : cBlack, -22, 1.6f); for (int i = 0; i < 14; i++) { double a = i * Math.Tau / 14; reek.Smoke(o, new Vector3((float)Math.Cos(a) * 260, Rn(0, 14), (float)Math.Sin(a) * 260) * k, 8 * k, 34 * k, Rn(.7, 1.3), cDust, 0, 3.4f); }
        reek.Sparks(o + Vector3.Up * 8, Vector3.Up, 44, 430 * k, cSpark, 1.1f); Lit(o + Vector3.Up * 30, 60 * k, 26, .5); reek.Dent(Reek.Scorch, new Vector3((float)x, (float)feel.Ground(x, y), (float)y), Rise(x, y), 95 * k, 240);
        Synth(Sound.Wave.Sine, 95, 22, 1.1f, 1.5f, x, y); Synth(Sound.Wave.Hiss, 5200, 90, .9f, 1.5f, x, y); Synth(Sound.Wave.Hiss, 900, 50, 2.6f, .7f, x, y, .05); Synth(Sound.Wave.Hiss, 420, 60, 3.2f, .25f, x, y, .5); At("crash", x, y, 1.2f, .7f); At("blast", x, y, 1.2f); At("glass", x, y, .8f, .9f, .04); At("tinkle", x, y, .7f, 1, .5); for (int i = 0; i < 5; i++) At("tick", x + Rn(-90, 90), y + Rn(-90, 90), .8f, Rn(.5, .9), Rn(.5, 1.6));
        for (int i = folk.Count - 1; i >= 0; i--) { var w = folk[i]; if (!w.B.Root.Visible) continue; var b = Base(w) + (w.Rag?.Mid ?? Vector3.Up * 14); var l = b - o; float d = l.Length(); if (d > reach || d > 30 && !Open(x, y, w.X, w.Y)) continue; double n = hurt * (1 - d / reach) * 1.15; var way = (l / Math.Max(1, d) + Vector3.Up * .55f).Normalized(); int off = n > 95 && w.Rag == null && rnd2.NextDouble() < .55 ? new[] { 2, 3, 7, 8, 0 }[rnd2.Next(5)] : -1; blamed = his; Harm(w, n, way, 130 + (float)n * 1.6f, new() { (b - way * 2, 1) }, off, true); blamed = true; if (n > 45 && w.Mood == Mood.Dead) Torch(w, 5, his); }
        for (int i = cars.Count - 1; i >= 0; i--) { var c = cars[i]; if (c == but) continue; double dx = c.Sim.X - x, dy = c.Sim.Y - y, d = Math.Sqrt(dx * dx + dy * dy); if (d > reach + 25) continue; double q = Math.Clamp(1 - (d - 25) / reach, 0, 1); c.Sim.Vx += dx / Math.Max(1, d) * 190 * q; c.Sim.Vy += dy / Math.Max(1, d) * 190 * q; c.Sim.Shake = Math.Max(c.Sim.Shake, 18 * q); CarShot(c, new Vector3((float)(c.Sim.X - dx * .3), (float)h, (float)(c.Sim.Y - dy * .3)), 75 * q, his); }
        void Near_() { var h0 = Him(); double d = Far(h0.x, h0.y, x, y); quake = Math.Max(quake, Math.Clamp(1.3 - d / (reach * 5), 0, 1)); if (car == null && ride == null && inRoom == null && meRag == null && liftT < 0 && d < reach && (d < 30 || Open(x, y, px, py))) { double n = hurt * (1 - d / reach) * .9; var way = new Vector3((float)(px - x), 0, (float)(py - y)).Normalized(); if (n > 12) { life -= n; hurtT = t; Grunt(); Floor(way * (float)(60 + n * 1.5) + Vector3.Up * (float)(70 + n)); if (life > 0) Say("Blew ye clean off yer feet"); } } } EachOf(Near_); Fright(x, y, 1500, 1, "blast");
    }
    double quake; bool blamed = true; Vector3 Rise(double x, double y) { const double e = 6; return new Vector3((float)(feel.Ground(x - e, y) - feel.Ground(x + e, y)), (float)(2 * e), (float)(feel.Ground(x, y - e) - feel.Ground(x, y + e))).Normalized(); }
    /// good as new
    void Mend(Car c) { if (!wrecks.Remove(c)) return; c.Ablaze = false; for (int i = c.In.Count - 1; i >= 0; i--) if (c.In[i].Dead) Leave(c, c.In[i]); wreckL.Remove(c); foreach (var b in c.Bits) b.SetInstanceShaderParameter(gBurnt, 0f); reek.Clean(c); }
    void Wrecked(float dt)
    {
        for (int i = wreckL.Count - 1; i >= 0; i--)
        {
            var c = wreckL[i]; var w = wrecks[c]; var s = c.Sim; bool there = c.Root.Visible && Math.Abs(s.X) < 1e6, seen = there && (Seen(s.X, s.Y) || Far(s.X, s.Y, px, py) < 300 || AtWheel(c)); w.Unseen = seen ? 0 : w.Unseen + dt;
            // whatever is out of sight long enough is mended, and back on the road if that's where it came from
            if (w.Dead < 0 && w.Lit < 0) { if (w.Unseen > 25 || !there) { Mend(c); continue; } } else if (!there || w.Dead > 20 && w.Unseen > 12 || drivers.Exists(q => q.C == c)) { Mend(c); if (there && c != mine && CopOf(c) == null && JobOf(c) == null && !drivers.Exists(q => q.C == c)) { var h = Him(); int n = Ahead(h.x, h.y, 1500); if (n >= 0) { var v = new Traffic.Driver { C = c, V0 = c.Kind.Name == "tractor" ? 110 : 165 + rnd2.NextDouble() * 80 }; s.Player = false; traffic.Put(v, n); drivers.Add(v); } } continue; }
            if (!there) continue; var T = c.Root.Transform * c.Body.Transform; float L = (float)s.Len; var nose = T * new Vector3(L * .30f, c.Kind.Len > 78 ? 20 : 16.5f, 0); var going = new Vector3((float)s.Vx, 0, (float)s.Vy); w.Puff -= dt; bool close = (nose - cam.GlobalPosition * U).Length() < 3500;
            if (w.Lit >= 0) w.Lit += dt; if (w.Dead >= 0) { w.Dead += dt; if (w.Hop > 0 || w.HopV > 0) { w.HopV -= 420 * dt; w.Hop += w.HopV * dt; w.Tip += w.TipV * dt; if (w.Hop <= 0) { w.Hop = 0; if (w.HopV < -60) { At("crash", s.X, s.Y, .8f, .8f); w.HopV *= -.25; w.TipV *= -.6; } else w.HopV = 0; w.Tip *= .4; if (w.HopV == 0) w.Tip = 0; } } if (w.Hop > 0) c.Root.Transform = new Transform3D(new Basis(T.Basis.X.Normalized(), (float)w.Tip) * c.Root.Transform.Basis, c.Root.Position + Vector3.Up * (float)w.Hop); }
            float fire = w.Lit < 0 ? 0 : w.Dead < 0 ? (float)Math.Min(1, w.Lit / 1.5) : (float)Math.Clamp(1.25 - w.Dead / 24, 0, 1); if (w.Lit > 4.2 + i % 3 * .7 && w.Dead < 0) { Blow(c, w); continue; } if (!close) continue;
            if (fire > 0) { int n = w.Dead < 0 ? 5 : 9; for (int k = 0; k < n; k++) { float q = (k * .618f) % 1, x = w.Dead < 0 ? L * (.16f + .3f * q) : L * (q - .5f) * .8f, z = ((k * .382f) % 1 - .5f) * (float)s.Wid * .7f; float hi = (18 + 17 * ((k * .77f) % 1)) * (.55f + .45f * fire); reek.Flame(T * new Vector3(x, w.Dead < 0 ? 13 : 9, z), hi * .72f, hi, Math.Min(1, fire * 1.6f), k * .37f + i * .13f); } }
            if (w.Puff <= 0) { bool bad = w.Hp < 25 || w.Lit >= 0; if (w.Lit < 0 && w.Hp > 62) { w.Puff = .3; continue; } w.Puff = w.Lit >= 0 ? w.Dead > 24 ? .3 : .09 : bad ? .10 : .17; if (w.Dead > 90) { w.Puff = 1; continue; } reek.Smoke(nose + new Vector3(Rn(-7, 7), 2, Rn(-7, 7)), going * .35f + new Vector3(Rn(-8, 8), Rn(34, 62), Rn(-8, 8)), bad ? 9 : 6, w.Lit >= 0 ? Rn(55, 78) : bad ? 46 : 32, w.Lit >= 0 ? Rn(2.4, 4.4) : Rn(1.4, 2.4), bad ? cBlack : cGrey, -12, .7f); if (w.Lit >= 0 && w.Dead < 24) reek.Glow(nose, new Vector3(Rn(-20, 20), Rn(50, 120), Rn(-20, 20)) + going * .3f, Rn(.4, .8), Rn(.4, 1.1), cSpark, .02f, -20, .6f); }
        }
    }

    // ---------------------------------------------------------------- burning petrol, and people alight
    class Fire { public double X, Y, T, Life, R; public float H, Seed; public bool His; } readonly List<Fire> fires = new(); double crackT; readonly List<Walker> lit = new(); double meLit, singeT;
    partial class Walker { public double Lit, Told = -9; public bool LitByHim; }
    /// fire on the ground: how wide, and for how long
    void Petrol(double x, double y, double r, double secs, bool his = true)
    {
        if (feel.Wet(x, y, 0)) { for (int i = 0; i < 8; i++) reek.Smoke(new((float)x, (float)feel.Ground(x, y) + 6, (float)y), new Vector3(Rn(-30, 30), Rn(20, 60), Rn(-30, 30)), 4, 22, 1.2f, new Color(.7f, .72f, .74f, .4f)); return; } if (fires.Count >= 9) fires.RemoveAt(0); fires.Add(new Fire { X = x, Y = y, R = r, Life = secs, H = (float)feel.Ground(x, y), Seed = Rn(0, 1), His = his }); reek.Dent(Reek.Scorch, new((float)x, (float)feel.Ground(x, y), (float)y), Rise(x, y), (float)r * 2.5f, 200);
    }
    /// the bottle bursts
    void Splash(Vector3 at, bool his)
    {
        for (int i = 0; i < 12; i++) reek.Chunk(at, new Vector3(Rn(-120, 120), Rn(40, 190), Rn(-120, 120)), new Vector3(Rn(.4, 1.1), .14f, Rn(.3, .8)), new Color(.05f, .13f, .03f, .8f), Rn(4, 9)); for (int i = 0; i < 12; i++) reek.Glow(at + Vector3.Up * 2, new Vector3(Rn(-95, 95), Rn(20, 120), Rn(-95, 95)), Rn(12, 26), Rn(.18, .45), cFire, 0, 60, 2, 1.7f); reek.Sparks(at, Vector3.Up, 16, 220, cSpark, .6f); for (int i = 0; i < 6; i++) reek.Smoke(at + Vector3.Up * 8, new Vector3(Rn(-30, 30), Rn(40, 100), Rn(-30, 30)), 8, 36, Rn(1.2, 2.2), cBlack);
        At("glass", at.X, at.Z, .9f, 1.1f); Synth(Sound.Wave.Band, 6200, 3000, .12f, .2f, at.X, at.Z); Synth(Sound.Wave.Square, 3900, 2600, .04f, .12f, at.X, at.Z); Synth(Sound.Wave.Hiss, 300, 1500, .28f, .8f, at.X, at.Z, .03); Synth(Sound.Wave.Hiss, 1300, 160, .8f, .6f, at.X, at.Z, .2); Lit(at + Vector3.Up * 14, 26, 9, .3); double x = at.X, y = at.Z; Push(ref x, ref y, 5, false); Petrol(x, y, 34, 11, his); Fright(x, y, 700, 1);
        for (int i = 0; i < cars.Count; i++) if (Far(cars[i].Sim.X, cars[i].Sim.Y, x, y) < 42) { CarShot(cars[i], at, 32, his); break; } foreach (var w in folk) if (w.B.Root.Visible && Far(w.X, w.Y, x, y) < 26) Torch(w, 6, his);
    }
    /// somebody set alight
    void Torch(Walker w, double secs, bool his) { if (Charmed(w) || w.Lit > 0 || !w.B.Root.Visible || lit.Count >= 10 || feel.Wet(w.X, w.Y, 0)) return; w.Lit = secs; w.LitByHim = his; lit.Add(w); if (w.Mood == Mood.Dead) return; Cry(w.X, w.Y, .75f, 1, .05); if (w.Law == null && w.Rag == null) { w.Mood = Mood.Flee; w.T = secs + 4; w.FromX = w.X + Rn(-9, 9); w.FromY = w.Y + Rn(-9, 9); } if (his && w.Told < t - 1.5) { w.Told = t; Crime(w.X, w.Y, w.Law != null ? 3 : 1.9); } }
    static readonly int[] torchAt = { Rag.HD, Rag.SL, Rag.SR, Rag.HL, Rag.EL, Rag.KR, Rag.HR, Rag.ER };
    void Flames(Transform3D[] m, Vector3 b, float k, float seed) { Rag.Points(m, pts); for (int i = 0; i < torchAt.Length; i++) { float hi = (9 + 6 * ((i * .618f + seed) % 1)) * (.5f + .5f * k); reek.Flame(b + pts[torchAt[i]] - Vector3.Up * 2.5f, hi * .62f, hi, k, seed + i * .29f); } }
    void Burning(float dt)
    {
        var eye = cam.GlobalPosition * U; double loud = 0, lx = 0, ly = 0; for (int i = fires.Count - 1; i >= 0; i--)
        {
            var f = fires[i]; f.T += dt; if (f.T > f.Life) { fires.RemoveAt(i); continue; } float k = (float)(Math.Min(1, f.T / .35) * Math.Clamp((f.Life - f.T) / 3, 0, 1)); double d = Far(f.X, f.Y, eye.X, eye.Z); if (loud < k / (d + 60)) { loud = k / (d + 60); lx = f.X; ly = f.Y; }
            if (d < 3500) { int n = f.R > 30 ? 13 : 9; for (int j = 0; j < n; j++) { double a = j * 2.4 + f.Seed * 6, r = f.R * Math.Sqrt((j + .5) / n) * .86; double x = f.X + Math.Cos(a) * r, y = f.Y + Math.Sin(a) * r; if (feel.Inside(x, y, 0)) continue; float hi = (17 + 13 * ((j * .618f) % 1)) * (1.15f - .5f * j / n) * (.4f + .6f * k); reek.Flame(new((float)x, (float)feel.Ground(x, y), (float)y), hi * .85f, hi, k, f.Seed + j * .31f); } if (rnd2.NextDouble() < dt * 9 * k) reek.Smoke(new((float)f.X + Rn(-14, 14), f.H + 16, (float)f.Y + Rn(-14, 14)), new Vector3(Rn(-8, 8), Rn(36, 66), Rn(-8, 8)), 9, Rn(46, 64), Rn(1.8, 3.4), new Color(.03f, .028f, .026f, .55f), -10, .6f); if (rnd2.NextDouble() < dt * 10 * k) reek.Glow(new((float)f.X + Rn(-18, 18), f.H + 8, (float)f.Y + Rn(-18, 18)), new Vector3(Rn(-14, 14), Rn(40, 90), Rn(-14, 14)), Rn(.4, .7), Rn(.5, 1.3), cSpark, .02f, -16, .5f); }
            if (k < .15) continue; foreach (var w in folk) if (w.Lit <= 0 && w.B.Root.Visible && w.Mood != Mood.Dead && Math.Abs(w.X - f.X) < f.R && Math.Abs(w.Y - f.Y) < f.R && Far(w.X, w.Y, f.X, f.Y) < f.R * .92) Torch(w, 6, f.His); for (int j = 0; j < cars.Count; j++) if (cars[j] is var c && Math.Abs(c.Sim.X - f.X) < f.R + 22 && Math.Abs(c.Sim.Y - f.Y) < f.R + 22 && !Burnt(c)) { fireK += dt; if (fireK > .25) { fireK = 0; CarShot(c, new((float)f.X, f.H + 8, (float)f.Y), 4.5, f.His); } }
            void Singe() { if (car == null && ride == null && meRag == null && liftT < 0 && Far(px, py, f.X, f.Y) < f.R * .9) { if (meLit <= 0) { Say("Ye're on fire, ye eejit! MOVE!"); Grunt(); } meLit = 1.6; } } EachOf(Singe);
        }
        for (int i = lit.Count - 1; i >= 0; i--)
        {
            var w = lit[i]; w.Lit -= dt; if (w.Lit <= 0 || !w.B.Root.Visible || feel.Wet(w.X, w.Y, 0)) { w.Lit = 0; lit.RemoveAt(i); continue; } Flames(Bones(w), Base(w), (float)Math.Min(1, w.Lit), w.Side > 0 ? .2f : .7f); if (w.Mood == Mood.Dead) continue; if (w.Remote != null) { if (w.LitByHim && (int)(w.Lit * 2) != (int)((w.Lit + dt) * 2)) Harm(w, 8.5, Vector3.Up, 0, new(), -1, false); continue; } double was = w.Life; w.Life -= dt * 17; if (w.Mood == Mood.Flee && rnd2.NextDouble() < dt * 1.7) { double a = rnd2.NextDouble() * 6.28; w.FromX = w.X + Math.Cos(a) * 60; w.FromY = w.Y + Math.Sin(a) * 60; w.T = Math.Max(w.T, 4); } if ((int)(was / 24) != (int)(w.Life / 24)) Cry(w.X, w.Y, .7f, .8);
            if (w.Life <= 0) { if (w.Rag == null) Fell(w, new Vector3((float)Math.Cos(w.Face) * 40, 10, (float)Math.Sin(w.Face) * 40), .3f, .2f); Die(w); w.Lit = Math.Max(w.Lit, 7); if (w.LitByHim) { killed++; Blame(w, true, false); } }
        }
        void Burning_() { if (meLit > 0) { meLit -= dt; if (car != null || ride != null || liftT >= 0 || feel.Wet(px, py, 0)) meLit = 0; else { var g = (float)feel.Ground(px, py); Flames(meRag != null ? meRag.M : meUp != null ? meUp.M : me.Take(), meRag != null ? new((float)meRag.Ax, (float)meRag.Ah, (float)meRag.Ay) : meUp != null ? new((float)meUp.X, (float)feel.Ground(meUp.X, meUp.Y), (float)meUp.Y) : new((float)px, g, (float)py), (float)Math.Min(1, meLit) * (first ? .35f : 1), .4f); if (meRag == null) { life -= dt * 16; hurtT = t; if ((singeT -= dt) < 0) { singeT = .7; Grunt(); } if (life <= 0) Floor(new Vector3((float)pvx, 30, (float)pvy)); } } } } EachOf(Burning_);
        if (loud > 0 && (crackT -= dt) < 0) { crackT = .19; Synth(Sound.Wave.Band, Rn(700, 1100), 480, .27f, .16f, lx, ly); if (rnd2.NextDouble() < .5) Synth(Sound.Wave.Hiss, 3800, 1800, .03f, .16f, lx, ly, .07); }
        // the light of the nearest three
        for (int i = 0; i < glows.Length; i++) { Vector3 at = default; float k = 0; double bd = 2600; void Is(double x, double y, float h, float e) { double d = Far(x, y, eye.X, eye.Z); if (d >= bd) return; for (int j = 0; j < i; j++) if (glows[j].Visible && Math.Abs(glows[j].Position.X - x) < 25 && Math.Abs(glows[j].Position.Z - y) < 25) return; bd = d; at = new((float)x, h, (float)y); k = e; } foreach (var f in fires) Is(f.X, f.Y, f.H + 17, (float)(Math.Min(1, f.T / .35) * Math.Clamp((f.Life - f.T) / 3, 0, 1))); foreach (var c in wreckL) { var w = wrecks[c]; if (w.Lit >= 0 && w.Dead < 22 && c.Root.Visible) Is(c.Sim.X, c.Sim.Y, (float)feel.Ground(c.Sim.X, c.Sim.Y) + 30, w.Dead < 0 ? .7f : (float)Math.Clamp(1.2 - w.Dead / 22, 0, 1)); } foreach (var w in lit) Is(w.X, w.Y, (float)feel.Ground(w.X, w.Y) + 22, .45f); var g = glows[i]; bool on = k > .02f; if (g.Visible != on) g.Visible = on; if (on) { g.Position = at; g.LightEnergy = k * (5.2f + 1.3f * (float)Math.Sin(t * 23 + i * 2) + .9f * (float)Math.Sin(t * 37.7 + i)); } }
    }
    double fireK;
    void BurnMake()
    {
        reek = new Reek(world, feel) { Clink = (x, y, s) => { if (s < .8f) Synth(Sound.Wave.Sine, Rn(4200, 5600), 3800, .05f, .035f, x, y); else if (s > 6) At("bump", x, y, .5f, 1.4f, 0, .08); } }; root.AddChild(reek); OmniLight3D L(Color c, float r) { var l = new OmniLight3D { LightColor = c, OmniRange = r, Visible = false }; root.AddChild(l); return l; } flare = L(new Color(1, .75f, .42f), 14); for (int i = 0; i < glows.Length; i++) glows[i] = L(new Color(1, .5f, .16f), 17);
    }
    void BurnOn(float dt) { reek.From(cam.GlobalTransform, U); Warm(); if (flareT > 0) { flareT -= dt; flare.LightEnergy = (float)(flareK * Math.Clamp(flareT / flareFor * 1.6, 0, 1)); if (flareT <= 0) flare.Visible = false; } Wrecked(dt); Burning(dt); reek.Tick(dt); quake = Math.Max(0, quake - dt * 1.5); }
    /// the ground jumps
    void Quake() { if (quake <= .01) return; float k = (float)(quake * quake) * 2.2f; cam.Position += new Vector3(Rn(-k, k), Rn(-k, k), Rn(-k, k)) / U; cam.RotateObjectLocal(Vector3.Back, Rn(-.012, .012) * k); }
}
