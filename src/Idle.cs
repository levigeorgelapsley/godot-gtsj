using Godot;
using System;
using System.Collections.Generic;

/// What they do when they're not walking: a smoke outside the pub, a queue at the chipper and the post office that shuffles up as the first of them goes in, a word on the phone, a back against the wall, two of them stood talking.
/// They're the same people as are out for a walk (Walk.cs), and when something frightens them they drop it and go like anybody else (Nature.cs). Nobody is put there where it can be seen: he's there when Dezzie comes round the corner, or he walks up
public partial class Main
{
    enum Doing { Smoke, Phone, Lean, Chat, Queue }
    /// X, Y is where he's to stand and Face the way he looks. At: whose door it is (null: he only stopped on his way). In: gone inside, till it runs out
    sealed class Idle { public Doing Do; public double X, Y, Face, T, K, C, In, Going; public string At; public int Slot; public bool There, Enters, Done; }
    partial class Walker { public Idle Idle; }
    const int MostIdle = 15; double idleTick, haltT = 6; readonly Random idleDice = new(31); readonly Dictionary<string, double> served = new(); bool idleOff; int idleIn, idleOut, idleHalts;

    /// who's wanted before that door at that hour: what they're at, and which place in it
    IEnumerable<(Doing, int)> Wanted(Spot s, double h)
    {
        bool late = h >= 22 || h < 1.2, eve = h >= 18 && !late, day = h is >= 9 and < 18;
        switch (s.Kind)
        {
            case "pub": if (day || eve || late) { yield return (Doing.Smoke, 0); if (h > 13 || late) yield return (Doing.Smoke, 1); if (eve || late) { yield return (Doing.Chat, 0); yield return (Doing.Chat, 1); } else if (h > 11) yield return (Doing.Lean, 0); } break;
            case "club": if (eve || late || h < 4) { yield return (Doing.Smoke, 0); yield return (Doing.Smoke, 1); if (late) yield return (Doing.Phone, 0); } break;
            case "chipper": { int n = h is >= 12 and < 14.5 || h is >= 16.5 and < 21 ? 4 : late ? 4 : h is >= 10 and < 22 ? 2 : 0; for (int i = 0; i < n; i++) yield return (Doing.Queue, i); break; }
            case "post": if (h is >= 9 and < 17.5) for (int i = 0; i < 4; i++) yield return (Doing.Queue, i); break;
            case "bookies": if (h is >= 10 and < 21) { yield return (Doing.Smoke, 0); yield return (Doing.Phone, 0); } break;
            case "shop": if (h is >= 8 and < 21) { yield return (Doing.Lean, 0); if (day) { yield return (Doing.Chat, 0); yield return (Doing.Chat, 1); } } break;
            case "bingo": if (h is >= 18.5 and < 20.5) for (int i = 0; i < 4; i++) yield return (Doing.Queue, i); else if (h is > 20 and < 23) yield return (Doing.Smoke, 0); break;
        }
    }
    // along the wall from the door: away from the end the door is at. (The door's a bit short of one end: RoomFront.cs)
    (double x, double y, double face) Place_(Spot s, Doing d, int k)
    {
        var w = walls_[s.Id]; double door = DoorAt(w.L), room = Math.Max(20, door + Math.Min(w.L, 84) * .5 - 8), z, o, f;
        switch (d)
        {
            case Doing.Queue: z = door - 15 - k * 13.5; o = 13; f = w.A + Math.PI / 2; break;
            case Doing.Chat: z = door - room * .8 + (k == 0 ? -8 : 8); o = 21; f = w.A + (k == 0 ? Math.PI / 2 : -Math.PI / 2) + (k == 0 ? -.2 : .2); break;
            case Doing.Lean: z = door - room * .45; o = 7.5; f = w.A; break;
            case Doing.Phone: z = door - room * .75; o = 15; f = w.A + .8; break;
            default: z = door - (k == 0 ? .32 : .66) * room; o = 9; f = w.A + (k == 0 ? -.45 : .5); break;
        }
        double ca = Math.Cos(w.A), sa = Math.Sin(w.A); return (w.X + ca * o - sa * z, w.Y + sa * o + ca * z, f);
    }
    static double Patience(Doing d, Random r) => d switch { Doing.Smoke => 45, Doing.Phone => 35, Doing.Lean => 80, Doing.Chat => 90, _ => 1e6 } * (.7 + .8 * r.NextDouble());
    void Unidle(Walker w) { if (w.Idle == null) return; w.Idle = null; w.Pose = null; w.Ga = -2; if (w.Act == Act.None && w.Prop != null) w.Prop.Visible = false; }
    // can he be put there, or taken from there, without it being noticed?
    bool Unseen(double x, double y) => !Seen(x, y) || Far(x, y, cam.GlobalPosition.X * U, cam.GlobalPosition.Z * U) > 420 && !Shows(x, y);
    bool Willing(Walker w) => Comes(w) && Plain(w) && w.Idle == null && w.Mood == Mood.Calm && w.Rag == null && !Busy(w) && w.Life > 60 && w.Wait < 1e5 && !(yarn is { } q && (q.A == w || q.B == w)) && !leaving.Contains(w);

    void IdleOn(double dt)
    {
        if (args.ContainsKey("idlers")) IdleTest(dt); if (guest || idleOff || natureOff || inRoom != null || liftT >= 0 || goreN > 0) return; if ((idleTick -= dt) > 0) return; idleTick = .4; var h = Him(); int n = 0;
        foreach (var w in folk) if (w.Idle is { } i)
        {
            if (w.In != null || w.X > 9e6 || !Comes(w)) { Unidle(w); continue; } n++;
            // inside: out he comes when he's got what he went in for
            if (i.In > 0 && (i.In -= .4) <= 0) { w.B.Root.Visible = true; w.Face = i.Face; w.Speed = 0; Unidle(w); w.Wait = .5; idleOut++; }
        }
        // the queues: whoever's first goes in when it's his turn, and the rest move up
        foreach (var s in spots)
        {
            if (!walls_.ContainsKey(s.Id)) continue; double far = Far(s.X, s.Y, h.x, h.y); if (far > 1700) continue; List<Walker> line = null; foreach (var w in folk) if (w.Idle is { Do: Doing.Queue, Enters: false } i && i.At == s.Id) (line ??= new()).Add(w);
            if (line != null)
            {
                line.Sort((a, b) => a.Idle.Slot.CompareTo(b.Idle.Slot)); for (int k = 0; k < line.Count; k++) { var i = line[k].Idle; if (i.Slot != k) { i.Slot = k; (i.X, i.Y, i.Face) = Place_(s, Doing.Queue, k); i.There = false; i.Going = -idleDice.NextDouble() * .7; } }
                double at = served.GetValueOrDefault(s.Id, -1); if (at < 0) served[s.Id] = t + 5 + idleDice.NextDouble() * 10; else if (t > at && line[0].Idle.There) { served[s.Id] = t + 9 + idleDice.NextDouble() * 12; var i = line[0].Idle; i.Enters = true; i.There = false; i.Going = 0; i.X = s.X; i.Y = s.Y; i.Face = s.Face; }
            }
            // somebody for a place with nobody in it: one a go
            if (n >= MostIdle) continue; foreach (var (d, k) in Wanted(s, hour))
            {
                if (folk.Exists(w => w.Idle is { Enters: false } i && i.At == s.Id && i.Do == d && i.Slot == k)) continue; var (x, y, f) = Place_(s, d, k); if (!Clear(x, y, 5) || feel.OnTar(x, y, -4)) continue; Walker one = null; bool put = far > 120 && Unseen(x, y); double bd = 1e18;
                foreach (var w in folk) { if (!Willing(w) || d == Doing.Smoke && w.B.Name is "priest" or "child") continue; double q = Far(w.X, w.Y, x, y); if (put) { if (w.B.Root.Visible && !(Unseen(w.X, w.Y) && Far(w.X, w.Y, h.x, h.y) > 200)) continue; q += idleDice.NextDouble() * 900; } else if (!w.B.Root.Visible || q > 420) continue; if (q < bd) { bd = q; one = w; } }
                if (one == null || !put && idleDice.NextDouble() < .8 || put && !one.B.Root.Visible && FolkOut() > Math.Round(folk.FindAll(Comes).Count * Busy(hour).folk) + 3) continue;
                if (put && !one.B.Root.Visible) Reborn(one, x, y); one.Idle = new Idle { Do = d, Slot = k, At = s.Id, X = x, Y = y, Face = f, T = Patience(d, idleDice), C = idleDice.NextDouble() * 9 }; one.Wait = 0; n++; if (put) { one.B.Root.Visible = true; one.X = x; one.Y = y; one.Face = f; one.Speed = 0; one.Idle.There = true; one.Idle.K = 1; Settle(one); } break;
            }
        }
        // and one of those walking by takes a call, or stops to light up
        if ((haltT -= .4) > 0 || n >= MostIdle) return; haltT = 7 + idleDice.NextDouble() * 12; Walker him = null; int c = 0; foreach (var w in folk) if (w.B.Root.Visible && Willing(w) && w.Speed > 10 && Far(w.X, w.Y, h.x, h.y) < 900 && !feel.OnTar(w.X, w.Y, 6) && Clear(w.X, w.Y, 6) && idleDice.Next(++c) == 0) him = w; if (him == null) return;
        var what = him.B.Name is "priest" or "granny" || idleDice.NextDouble() < .6 ? Doing.Phone : Doing.Smoke; him.Idle = new Idle { Do = what, X = him.X, Y = him.Y, Face = him.Face + (idleDice.NextDouble() - .5) * 1.4, T = 12 + idleDice.NextDouble() * 16, There = true, C = 0 }; idleHalts++;
    }

    /// one frame of it, called among the folk. False: he has nothing on, and can go for his walk
    bool Idles(Walker w, double dt)
    {
        if (w.Idle is not { } i) return false; double d = Far(w.X, w.Y, i.X, i.Y); if (!i.There && !i.Done)
        {
            if (i.Going < 0) { i.Going = Math.Min(0, i.Going + dt); w.Speed = 0; }
            else
            {
                i.Going += dt; if (i.Going > 25) { Unidle(w); return false; } bool line = i.Do == Doing.Queue; if (d < (i.Enters ? 5 : 3)) { if (i.Enters) { w.B.Root.Visible = false; w.Pose = null; i.In = 7 + idleDice.NextDouble() * 14; i.Face = i.Face + Math.PI; idleIn++; At("latch", w.X, w.Y, .5f); return true; } i.There = true; }
                else { w.Legs.Kerb = true; Run(w, d < 26 ? Math.Atan2(i.Y - w.Y, i.X - w.X) : Way(w.Legs, w.X, w.Y, i.X, i.Y, 6, dt), Math.Min(w.Want, 9 + d * 1.6), dt); }
            }
        }
        if (i.There) { w.Speed *= Math.Max(0, 1 - dt * 9); w.Face += CarSim.WrapA(i.Face + Math.Sin(t * .23 + w.Off * 5) * (i.Do == Doing.Lean ? .05 : .16) - w.Face) * Math.Min(1, dt * 4); if (d > 24) { i.There = false; i.Going = 0; } if ((i.T -= dt) <= 0) i.Done = true; if (yarn is { } y && (y.A == w || y.B == w)) i.Done = i.T < -30; }
        if (i.Done && i.K <= 0) { Unidle(w); return false; } w.Wait = Math.Max(0, w.Wait - dt); w.B.Show(w.X, w.Y, feel.Ground(w.X, w.Y), w.Face, w.Speed, dt); IdlePose(w, i, dt); return true;
    }

    // ---------------------------------------------------------------- how it looks
    static Mesh fagMesh; static readonly Color cReek = new(.75f, .76f, .78f, .3f), cTip = new(3.2f, .9f, .15f);
    static Mesh Fag() { if (fagMesh != null) return fagMesh; var a = new Kit(); a.Box(-.18f, 0, 0, .5f, .2f, .2f, Kit.Of(Stuff.Metal, "b9824a", .9f)); a.Box(.5f, 0, 0, .9f, .19f, .19f, Kit.Of(Stuff.Metal, "f2efe6", .9f)); a.Box(1.0f, 0, 0, .14f, .2f, .2f, Kit.Of(Stuff.Metal, "d8501c", .9f)); return fagMesh = a.Mesh(); }
    void IdlePose(Walker w, Idle i, double dt)
    {
        i.C += dt; if (args.ContainsKey("idlepic") && args.TryGetValue("hold", out var hc)) i.C = double.Parse(hc, System.Globalization.CultureInfo.InvariantCulture); i.K = Mathf.MoveToward(i.K, i.There && !i.Done ? 1 : 0, dt / .5); if (w.Prop != null) w.Prop.Visible = false; double far = Far(w.X, w.Y, cam.GlobalPosition.X * U, cam.GlobalPosition.Z * U);
        if (i.K <= 0 || people.Free < 10 || far > 1500) { w.Pose = null; return; }
        var m = w.B.Take(w.Kept ??= new Transform3D[34]); Array.Copy(m, poseM, 34); var p = poseM; var f = new Vector3((float)Math.Cos(w.Face), 0, (float)Math.Sin(w.Face)); var r = new Vector3(-f.Z, 0, f.X); var up = Vector3.Up; int hs = w.B.Bag ? -1 : 1; bool rt = hs > 0; var hr = r * hs; float slow = (float)Math.Sin(t * 1.1 + w.Off * 7), tall = m[Rag.Head].Basis.Column1.Length() / 15f; bool ends = i.K > .7;
        Vector3 J(int b, int q) => Rag.Joint(p, b, q); float ease(double v) { v = Math.Clamp(v, 0, 1); return (float)(v * v * (3 - 2 * v)); }
        switch (i.Do)
        {
            case Doing.Smoke:
            {
                // up to the mouth, a pull at it, and down again; every nine seconds or so. The other hand's in the pocket
                double c = i.C % 9; float k = ease(c / .8) * (1 - ease((c - 2.3) / .9)); var head = J(Rag.Head, Rag.HD); var hip = J(Rag.Pel, rt ? Rag.HR : Rag.HL);
                var low = hip + f * 3.6f + up * (3.4f + slow * .15f) + hr * 2.4f; var lips = head + f * 3.5f - up * 3.3f + hr * .9f; Rag.Reach(p, rt, low.Lerp(lips, k) + f * (float)(Math.Sin(k * Math.PI) * 1.6), Vector3.Down + hr * .55f); Rag.Fist(p, rt, .45f); if (rt) Rag.Reach(p, false, J(Rag.Pel, Rag.HL) + f * 1.1f - r * 1.5f + up * .6f, -r - f * .8f);
                if (ends) { var q = Holds(w); q.Mesh = Fag(); var at = p[rt ? 23 : 22] * new Vector3(.02f, .735f, .2f * hs); var way = (f * 1f + up * (.35f - .2f * k) - hr * .25f).Normalized(); q.Transform = new Transform3D(new Basis(way, way.Cross(r).Normalized(), way.Cross(way.Cross(r)).Normalized()), at); q.Visible = true; if (far < 420) { var b = w.B.Root.Position + at + way * 1.1f; if (c is > .9 and < 2.2) reek.Glow(b, default, .55f, .05f, cTip); if (idleDice.NextDouble() < dt * 5) reek.Smoke(b, new Vector3(Rn(-1, 1), 5, Rn(-1, 1)), .25f, 1.5f, 1.5f, new Color(.8f, .8f, .82f, .13f), -2, .6f); if (c is > 2.9 and < 3.7 && idleDice.NextDouble() < dt * 22) reek.Smoke(w.B.Root.Position + head + f * 2.6f, f * 13 + new Vector3(Rn(-2, 2), Rn(0, 3), Rn(-2, 2)), .5f, 4.2f, 1.7f, cReek, -3, 1.6f); } }
                break;
            }
            case Doing.Phone:
            {
                var head = J(Rag.Head, Rag.HD); var ear = head + hr * 2.7f - up * 1.9f + f * .5f; Rag.Reach(p, rt, ear - up * 1.7f + f * .8f + hr * .7f, Vector3.Down + hr * .9f); Rag.Fist(p, rt, .55f); float wave = (float)Math.Max(0, Math.Sin(t * .9 + w.Off * 3)); if (rt) Rag.Reach(p, false, J(Rag.Pel, Rag.HL) + f * (2.4f + 3 * wave) - r * (1.8f + wave) + up * (1.5f + 4 * wave + wave * (float)Math.Sin(t * 7) * .6f), Vector3.Down - r * .8f);
                if (ends) { var q = Holds(w); q.Mesh = phoneMesh; var tip = (up + f * .35f).Normalized(); q.Transform = new Transform3D(new Basis(r, tip, r.Cross(tip)), ear - up * .3f); q.Visible = true; } break;
            }
            case Doing.Lean:
            {
                // his back to the wall and a foot up behind him, and his arms folded
                var ank = J(Rag.ShR, Rag.FR); Rag.Leg(p, true, J(Rag.Pel, Rag.HR) - up * 8.6f - f * 1.8f, f); Folded(p, f, r, slow, w.B.Bag); break;
            }
            case Doing.Chat:
            {
                // now the one talks with his hands and now the other
                double c = (t * .23 + (i.Slot == 0 ? 0 : .5)) % 1; float k = ease(c / .08) * (1 - ease((c - .42) / .08)); if (w.Off > 7.5 && k < .02) { Folded(p, f, r, slow, w.B.Bag); break; } foreach (int s in new[] { -1, 1 }) { if (s > 0 && w.B.Bag) continue; var hip = J(Rag.Pel, s > 0 ? Rag.HR : Rag.HL); float a = (float)Math.Sin(t * 5.3 + s), b = (float)Math.Sin(t * 3.7 + s * 2); Rag.Reach(p, s > 0, hip + f * 1.4f + r * s * 2.2f + up * .4f + (f * (4 + b) + up * (4.6f + a * 1.1f) + r * s * (b * .9f)) * k, Vector3.Down * .4f + r * s - f * .4f); } break;
            }
            case Doing.Queue:
            {
                // hands in front of him, or in the pockets; and a look at what's keeping them
                if (w.Off > 8.5) Folded(p, f, r, slow, w.B.Bag); else foreach (int s in new[] { -1, 1 }) { if (s > 0 && w.B.Bag) continue; var hip = J(Rag.Pel, s > 0 ? Rag.HR : Rag.HL); if (w.Off > 5.5) Rag.Reach(p, s > 0, hip + f * 3.4f - r * s * 1.2f + up * (1.6f + slow * .1f), Vector3.Down * .3f + r * s); else Rag.Reach(p, s > 0, hip + f * 1.1f + r * s * 1.5f + up * .6f, r * s - f * .8f); } double c = (i.C + w.Off) % 13; if (c < 2.4) { float k = ease(c / .5) * (1 - ease((c - 1.8) / .6)); var hd = J(Rag.Head, Rag.HD); var B = new Basis(up, k * .7f * (w.Off > 6 ? 1 : -1)); p[Rag.Head] = new Transform3D(B, hd - B * hd) * p[Rag.Head]; } break;
            }
        }
        float all = (float)(i.K * i.K * (3 - 2 * i.K)); Melded(m, p, all); w.Pose = m; if (!w.B.Lay(m, w.X, feel.Ground(w.X, w.Y), w.Y)) w.Pose = null;
    }
    static void Folded(Transform3D[] p, Vector3 f, Vector3 r, float slow, bool bag) { var top = (Rag.Joint(p, Rag.ArR, Rag.SR) + Rag.Joint(p, Rag.ArL, Rag.SL)) / 2; if (!bag) Rag.Reach(p, true, top + f * 3.9f - r * 1.3f - Vector3.Up * (4.5f + slow * .1f), Vector3.Down + r * .8f); Rag.Reach(p, false, top + f * 3.1f + r * 1.3f - Vector3.Up * (3.7f + slow * .1f), Vector3.Down - r * .8f); }

    // ---------------------------------------------------------------- --idlepic=FILE.png --at=pub_stjohnston [--from=1]: the front of a place and who's at it. Smokes, a phone, a lean, a chat and a queue all in a row: --at=row
    int ipN; async void IdleShot() { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(args["idlepic"]); GetTree().Quit(); }
    double[] ipCam; void IdlePic()
    {
        if (!args.ContainsKey("idlepic") || !ready || t < 1) return; hud.Visible = false; var s = SpotOf(args.GetValueOrDefault("place", "pub_stjohnston")); var w = walls_[s.Id]; double ca = Math.Cos(w.A), sa = Math.Sin(w.A), back = double.Parse(args.GetValueOrDefault("back", "95")), side = double.Parse(args.GetValueOrDefault("side", "30"));
        if (ipN++ == 0) { double z = DoorAt(w.L); px = w.X + ca * 500 - sa * z; py = w.Y + sa * 500 + ca * z; px = w.X - ca * 160; py = w.Y - sa * 160; me.Root.Visible = false; foreach (var c in cars) if (Far(c.Sim.X, c.Sim.Y, w.X, w.Y) < 300) c.Sim.X += 1e6; }
        double g = feel.Ground(w.X + ca * 15, w.Y + sa * 15), X = w.X + ca * back - sa * side, Y = w.Y + sa * back + ca * side; if (ipN > 200) { cam.Position = P(X, feel.Ground(X, Y) + 30, Y); cam.LookAt(P(w.X + ca * 8, g + 14, w.Y + sa * 8)); cam.Fov = float.Parse(args.GetValueOrDefault("fov", "42")); } if (ipN == int.Parse(args.GetValueOrDefault("frames", "420"))) { foreach (var o in folk) if (o.Idle is { } i && Far(o.X, o.Y, w.X, w.Y) < 250) GD.Print($"{o.B.Name} {i.Do} {i.Slot} there {i.There} at {o.X:0},{o.Y:0} {i.K:0.0}"); CallDeferred(nameof(IdleShot)); }
    }
}
