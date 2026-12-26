using Godot;
using System;
using System.Collections.Generic;

/// The guards out of their cars. Ten of them, among the folk with a flag on them, so they are hit, fall, bleed and get up as anybody does; but they come and go by the rules here and not the walkers'
public partial class Main
{
    class Guard { public Cop Of; public readonly Foot Go = new(); public bool Sees, Reach, Armed, Post; public double Cd, Aim, Rest, Ran, Puff, Side, OffT, OX, OY, BackT, Idle, Swing = 9, Lit; public int Shots; public MeshInstance3D Stick, Gun, Flash; }
    partial class Walker { public Guard Law; } readonly List<Walker> law = new(); int gardaKind; double batT; MeshInstance3D trace; double traceT;

    void MenMake()
    {
        var one = folk.Find(w => w.B.Name == "garda"); for (int i = 1; i < people.Kinds; i++) { var b = people.Make(root, i, 0); if (b.Name == "garda") gardaKind = i; b.Free(); }
        // nobody goes about dressed as a guard but the guards
        foreach (var w in folk) if (w.B.Kind == gardaKind && !gardaOff) { var tr = w.B.Root.Visible; w.B.Free(); int k = 1 + dice.Next(people.Kinds - 1); while (k == gardaKind) k = 1 + dice.Next(people.Kinds - 1); w.B = people.Make(root, k, dice.NextDouble()); w.B.Root.Visible = tr; }
        if (gardaOff) return; ShaderMaterial M(float r, float g, float b) { var m = new ShaderMaterial { Shader = world.Sh("plain") }; m.SetShaderParameter("col", new Vector4(r, g, b, 1)); m.SetShaderParameter("grain", 0f); return m; } var black = M(.012f, .012f, .014f); var st = new SurfaceTool(); void Part(Vector3 size, Vector3 at) { var m = new BoxMesh { Size = size }; st.AppendFrom(m, 0, new Transform3D(Basis.Identity, at)); } Part(new(6.5f, .5f, .5f), new(7.2f, 1.2f, 0)); Part(new(6, 1.5f, 1), new(2, .9f, 0)); Part(new(1, 2.6f, .7f), new(2.4f, -.8f, 0)); Part(new(.9f, 1.8f, .8f), new(-.6f, -.7f, 0)); Part(new(3.6f, 1.5f, .8f), new(-3, .4f, 0)); Part(new(1.6f, .5f, .5f), new(2, 2, 0)); var gm = st.Commit(); var stick = new CylinderMesh { TopRadius = .36f, BottomRadius = .3f, Height = 8, RadialSegments = 8, Rings = 1 };
        var fm = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1, .75f, .35f), BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha }; var fl = new SphereMesh { Radius = 1.3f, Height = 5, RadialSegments = 8, Rings = 4 };
        for (int i = 0; i < 10; i++)
        {
            var w = new Walker { B = people.Make(root, gardaKind, dice.NextDouble()), Hard = true, Law = new Guard { Side = i % 2 == 0 ? 1 : -1 }, Off = i, Mood = Mood.Duty, A = 0, X = 1e7, Y = 1e7 }; MeshInstance3D Held(Mesh m, Material a) { var o = new MeshInstance3D { Mesh = m, MaterialOverride = a, Visible = false, VisibilityRangeEnd = 90 }; w.B.Root.AddChild(o); return o; } w.Law.Stick = Held(stick, black); w.Law.Gun = Held(gm, black); w.Law.Flash = Held(fl, fm); w.Law.Flash.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; w.B.Root.Visible = false; folk.Add(w); law.Add(w);
        }
        trace = new MeshInstance3D { Mesh = new BoxMesh { Size = new(1, .22f, .22f) }, MaterialOverride = fm, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 50 }; root.AddChild(trace);
    }
    /// away with him, till he's wanted again
    void Home(Walker w) { w.In = null; Mended(w); w.Mood = Mood.Duty; w.B.Root.Visible = false; w.X = w.Y = 1e7; var g = w.Law; g.Of = null; g.Sees = g.Reach = g.Armed = g.Post = false; g.Aim = g.Rest = g.Ran = g.Puff = g.OffT = g.BackT = g.Idle = g.Lit = 0; g.Swing = 9; g.Stick.Visible = g.Gun.Visible = g.Flash.Visible = false; }
    // beside the car: his door, or the other fellow's
    static (double x, double y) Door(CarSim c, double side) { double s = Math.Sin(c.Angle), k = Math.Cos(c.Angle), b = side * (c.Wid / 2 + 10); return (c.X + k * 5 - s * b, c.Y + s * 5 + k * b); }
    /// so many of them out of the car (thrown: by him, on their ear)
    void Out(Cop q, int n, bool thrown = false)
    {
        int side = 1; bool any = false; for (int k = 0; k < n && q.In > 0; k++)
        {
            Walker w = null; foreach (var o in law) if (!o.B.Root.Visible) { w = o; break; } if (w == null) break; q.In--; any = true; Home(w); (w.X, w.Y) = Door(q.C.Sim, side); w.Law.Side = side; Push(ref w.X, ref w.Y, 6, true); w.Face = q.C.Sim.Angle + side * Math.PI / 2; w.B.Root.Visible = true; w.Speed = 0; w.Law.Of = thrown ? null : q; w.Law.Armed = stars >= 4 && !thrown; w.Law.Cd = Dice(.4, .9); w.Law.Rest = Dice(.1, 1); side = -side; if (thrown) { w.B.Show(w.X, w.Y, feel.Ground(w.X, w.Y), w.Face, 0, .016); Fell(w, new Vector3((float)Math.Cos(w.Face), .4f, (float)Math.Sin(w.Face)) * 70, .5f, 0); w.Mood = Mood.Down; w.T = 2; }
        }
        if (any) { q.OutT = 0; At("bump", q.C.Sim.X, q.C.Sim.Y, .35f, 1.4f); }
    }
    void Men((double x, double y, double vx, double vy, double v) h, double dt)
    {
        batT -= dt; if (trace != null && trace.Visible && (traceT -= dt) < 0) trace.Visible = false;
        foreach (var w in law)
        {
            if (!w.B.Root.Visible) continue; var g = w.Law; if (w.Mood is Mood.Calm or Mood.Flee or Mood.Fight) { w.Mood = Mood.Duty; w.Wits = 45; } double d = Far(w.X, w.Y, h.x, h.y); if (w.Rag != null) { g.Reach = false; g.Stick.Visible = g.Gun.Visible = g.Flash.Visible = false; } if (w.In != null) continue;
            // gone, when nobody's looking: the dead after a while, and those left behind
            g.Idle = w.Mood == Mood.Dead || stars == 0 || g.Of == null && d > 700 ? g.Idle + dt : 0; if ((g.Idle > (w.Mood == Mood.Dead ? 25 : 12) || d > (g.Post ? 4300 : 2300)) && (d > 3200 || !Seen(w.X, w.Y))) { var q = g.Of; bool alive = w.Mood != Mood.Dead; Home(w); if (alive && q != null && q.Do is Beat.Chase or Beat.Block or Beat.Leave && q.In < 2) { q.In++; Aboard(q); } }
        }
    }
    // are they all back in that are coming back?
    void Aboard(Cop q) { foreach (var w in law) if (w.Law.Of == q && w.B.Root.Visible && w.Mood != Mood.Dead && Far(w.X, w.Y, q.C.Sim.X, q.C.Sim.Y) < 500) return; Again(q); }

    // what a guard on his feet does with himself
    void Duty(Walker w, double dt)
    {
        if (RoomDuty(w, dt)) return; var g = w.Law; var h = HimFor(w); double x0 = w.X, y0 = w.Y, dx = h.x - w.X, dy = h.y - w.Y, d = Math.Sqrt(dx * dx + dy * dy), ground = feel.Ground(w.X, w.Y); g.Cd -= dt; g.Swing += dt; g.Reach = false; g.Lit -= dt; bool gunUp = false;
        void Stand(double to) { w.Speed *= Math.Max(0, 1 - dt * 9); w.X += Math.Cos(w.Face) * w.Speed * dt; w.Y += Math.Sin(w.Face) * w.Speed * dt; w.Face += CarSim.WrapA(to - w.Face) * Math.Min(1, dt * 9); Push(ref w.X, ref w.Y, 6, true); }
        void Go(double x, double y, double v) => Run(w, Way(g.Go, w.X, w.Y, x, y, 6, dt), w.Hit > 0 ? v * .25 : v, dt);
        // his car coming at him: out of the road
        double off = -dx * h.vy + dy * h.vx; if (car != null && h.v > 160 && d < 60 + h.v * .5 && -(dx * h.vx + dy * h.vy) > 0 && Math.Abs(off) / h.v < 34) { double a = Math.Atan2(h.vy, h.vx) + (off > 0 ? -1 : 1) * Math.PI / 2; Run(w, a, 120, dt); }
        else if (liftT >= 0 || meRag != null && d < 300) { if (d > 34 && d < 600) Go(h.x, h.y, 60); else Stand(Math.Atan2(dy, dx)); g.Reach = d < 26; }
        else if (stars == 0) Homeward(70);
        else if (!hunted && unseen > 1.5)
        {
            // lost him: a look about where he was, and then back to the car
            if (g.Of != null && (g.BackT += dt) > 6) Homeward(90); else { if ((g.OffT -= dt) < 0) { g.OffT = Dice(3, 6); double a = Dice(0, 6.283), r = Dice(20, 260); g.OX = seekX + Math.Cos(a) * r; g.OY = seekY + Math.Sin(a) * r; } if (Far(w.X, w.Y, g.OX, g.OY) > 16) Go(g.OX, g.OY, 72); else Stand(t * 1.3 + w.Off * 2); }
        }
        else
        {
            g.BackT = 0; double reach = d; if (car != null) { var c = car.Sim; double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle), lx = Math.Max(0, Math.Abs(dx * ca + dy * sa) - c.Len / 2), ly = Math.Max(0, Math.Abs(-dx * sa + dy * ca) - c.Wid / 2); reach = Math.Sqrt(lx * lx + ly * ly); }
            if (g.Post && d > 380 || g.Post && car != null && h.v > 60) { if (!Fire()) Stand(Math.Atan2(dy, dx)); }
            else if (car != null && (h.v > 130 && d > 90 || d > 330) && g.Of != null && !g.Post) { if (!Fire()) Homeward(118); }
            else if (reach > 40 && Fire()) { }
            else if (reach > (car != null ? 9 : 15))
            {
                // after him, till he's out of puff
                g.Post = false; double v = 104 + stars * 2.4; if (g.Puff > 0) { g.Puff -= dt; v = 52; } else if (d > 60 && (g.Ran += dt) > 11 + stars * 2 + w.Off % 3) { g.Ran = 0; g.Puff = 3; } if (d < 45) v = Math.Min(v, 70 + h.v * .6); double side = car == null && d > 40 ? g.Side * 14 : 0; Go(h.x + h.vx * .2 - dy / Math.Max(1, d) * side, h.y + h.vy * .2 + dx / Math.Max(1, d) * side, v); foreach (var o in law) if (o != w && o.Rag == null && Math.Abs(o.X - w.X) < 12 && Math.Abs(o.Y - w.Y) < 12) { double ex = w.X - o.X, ey = w.Y - o.Y, e = Math.Max(.1, Math.Sqrt(ex * ex + ey * ey)); if (e < 12) { w.X += ex / e * 30 * dt; w.Y += ey / e * 30 * dt; } }
            }
            else Stand(Math.Atan2(dy, dx));
            g.Reach = reach < (car != null ? 16 : 21); if (car == null && d < 25 && stars > 1 && g.Cd < 0 && batT < 0 && w.Hit <= 0 && meRag == null) { g.Cd = Dice(1.1, 1.8); batT = stars > 3 ? .6 : 1; g.Swing = 0; w.Struck = false; Whoosh(w.X, w.Y); }
        }
        if (!w.B.Root.Visible) return; w.B.Show(w.X, w.Y, ground = feel.Ground(w.X, w.Y), w.Face, Math.Min(w.Speed, dt > 0 ? Far(w.X, w.Y, x0, y0) / dt + 8 : w.Speed), dt);
        if (g.Swing > .13 && !w.Struck) { w.Struck = true; if (car == null && meRag == null && Far(w.X, w.Y, px, py) < 27) Hurt(4 + stars + dice.NextDouble() * 3, new Vector3((float)(dx / Math.Max(1, d)), 0, (float)(dy / Math.Max(1, d))), 45); }
        // what's in his hands
        bool stick = !gunUp && stars > 1 && (d < 70 || g.Swing < .4); if (stick || gunUp)
        {
            var m = w.B.Take(); if (gunUp)
            {
                var top = (Rag.Joint(m, Rag.ArL, Rag.SL) + Rag.Joint(m, Rag.ArR, Rag.SR)) / 2; var way = new Vector3((float)dx, (float)(feel.Ground(h.x, h.y) + 17 - ground) - top.Y, (float)dy).Normalized(); var r = way.Cross(Vector3.Up).Normalized(); var n = r.Cross(way); var at = top + way * 4.8f + r * 1.9f; Rag.Reach(m, true, at - way * .8f, Vector3.Down + r * .8f); Rag.Reach(m, false, at + way * 3.6f - n * .5f, Vector3.Down - r * .5f); Rag.Fist(m, true, .85f); Rag.Fist(m, false, .7f); g.Gun.Transform = new Transform3D(new Basis(way, n, r), at); g.Flash.Transform = new Transform3D(new Basis(n, way, -r), at + way * 12.5f + n * 1.2f);
            }
            else { double u = g.Swing < .34 ? g.Swing / .34 : 1; Boxing(m, w.Face, u, true, 0); var a = Rag.Joint(m, Rag.FoR, Rag.WR); var f = new Vector3((float)Math.Cos(w.Face), 0, (float)Math.Sin(w.Face)); var y = (u < 1 ? f + Vector3.Up * (float)(1.4 - 2.4 * u) : f * .5f + Vector3.Up).Normalized(); var z = new Vector3(-f.Z, 0, f.X); g.Stick.Transform = new Transform3D(new Basis(y.Cross(z).Normalized(), y, z), a + y * 3); }
            w.B.Lay(m, w.X, ground, w.Y);
        }
        g.Stick.Visible = stick; g.Gun.Visible = gunUp; g.Flash.Visible = gunUp && g.Lit > 0;

        void Homeward(double v)
        {
            var q = g.Of; if (q == null || q.Do is Beat.Off or Beat.Taken || Far(w.X, w.Y, q.C.Sim.X, q.C.Sim.Y) > 1300) { if (q != null) g.Of = null; if ((g.OffT -= dt) < 0) { g.OffT = 8; double a = Math.Atan2(-dy, -dx) + Dice(-.6, .6); g.OX = w.X + Math.Cos(a) * 600; g.OY = w.Y + Math.Sin(a) * 600; } Go(g.OX, g.OY, 50); return; }
            var c = q.C.Sim; double side = (w.X - c.X) * -Math.Sin(c.Angle) + (w.Y - c.Y) * Math.Cos(c.Angle) > 0 ? 1 : -1; var (x, y) = Door(c, side); if (Far(w.X, w.Y, x, y) < 15 || Far(w.X, w.Y, c.X, c.Y) < 34) { At("bump", c.X, c.Y, .3f, 1.4f); Home(w); q.In = Math.Min(2, q.In + 1); Aboard(q); return; } Go(x, y, v);
        }
        // stand, take aim, a few shots, and on again. Not many of them at it at once, and the faster he's going the worse they shoot
        bool Fire()
        {
            if (!g.Armed || stars < 4 || d > 520 || w.Hit > 0) { g.Aim = 0; return false; } if (g.Aim <= 0) { if ((g.Rest -= dt) > 0) return false; int n = 0; foreach (var o in law) if (o != w && o.Law.Aim > 0) n++; if (n >= stars - 1 || !Open(w.X, w.Y, h.x, h.y, true)) { g.Rest = .5; return false; } g.Aim = 1; g.Shots = 3; g.Cd = .75; }
            Stand(Math.Atan2(dy, dx)); gunUp = true; if (g.Cd > 0) return true; g.Cd = Dice(.45, .8); g.Lit = .05; GunShot(w, d, h.v); if (--g.Shots <= 0) { g.Aim = 0; g.Rest = Dice(1.2, 2.6) - stars * .1; } return true;
        }
    }
    int shotsAt, shotsIn; void GunShot(Walker w, double d, double v)
    {
        shotsAt++; double g0 = feel.Ground(w.X, w.Y); var h = HimFor(w); Synth(Sound.Wave.Hiss, 9000, 600, .07f, 1, w.X, w.Y); Synth(Sound.Wave.Hiss, 2200, 140, .32f, .6f, w.X, w.Y); Synth(Sound.Wave.Sine, 170, 45, .2f, .6f, w.X, w.Y); double ux = (h.x - w.X) / Math.Max(1, d), uy = (h.y - w.Y) / Math.Max(1, d); bool hit = dice.NextDouble() < Math.Clamp(.62 - d / 900 - v * .0016, .06, .6) && Open(w.X, w.Y, h.x, h.y, true); double miss = hit ? 0 : Dice(8, 26) * (dice.Next(2) * 2 - 1), end = hit ? d - (car != null ? 16 : 3) : d + 160;
        var a = new Vector3((float)(w.X + ux * 17), (float)g0 + 24, (float)(w.Y + uy * 17)); var b = new Vector3((float)(w.X + ux * end - uy * miss), (float)feel.Ground(h.x, h.y) + 17, (float)(w.Y + uy * end + ux * miss)); var l = b - a; trace.Transform = new Transform3D(new Basis(l, Vector3.Up, l.Normalized().Cross(Vector3.Up)), (a + b) / 2); trace.Visible = true; traceT = .04; if (!hit) { if (car != null) return; At("tick", h.x, h.y, .5f, .7f); return; } shotsIn++;
        if (car == null) { if (meRag == null) Hurt(8 + dice.NextDouble() * 6, new Vector3((float)ux, 0, (float)uy), 30); } else { At("bump", h.x, h.y, .8f, 1.7f); Synth(Sound.Wave.Square, 2400, 900, .05f, .12f, h.x, h.y); car.Sim.Shake = Math.Max(car.Sim.Shake, 5); life = Math.Max(12, life - 4); hurtT = t; }   // (the door takes the worst of it)
    }
}
