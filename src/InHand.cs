using Godot;
using System;
using System.Collections.Generic;

/// What he has in his hands, as he sees it himself. Each gun and the hands on it are one piece that never changes shape (HandMaker.cs closes the fingers on it, once, and they're kept in data/inhand.gz), and holding, walking, running, aiming, firing and loading only move the whole of it about before his eyes. So the hands can't slip on the gun, whatever he does.
/// To load, it all goes down out of the picture, is heard being loaded, and comes back up. It has its own width of view, and is drawn as if it was right at his eye, so it goes through no wall. His real body's arms aren't seen while this is; his shadow keeps them, and the view from behind is as it was
public partial class Main
{
    static Vector3 V(double x, double y, double z) => new((float)x, (float)y, (float)z);
    /// the palm and the fingers of each hand on each thing: see HandMaker. Gun units, but the elbows in centimetres
    static readonly List<HandMaker.Hold> InHands = new()
    {
        new() { Id = "shotgun", Cm = 4.1f, R = new() { At = V(-1.75, -.12, .5), Along = V(.42, .9, 0), Back = V(-.3, 0, .95), Trig = V(.3, -.2, .1), Tip = V(-1.5, .25, -.72), Elbow = V(-34, -19, 22), Press = .6f }, L = new() { Left = true, At = V(5, -.05, 0), Along = V(1, 0, .1), Back = V(0, -.93, .3), Tip = V(6.6, .75, -.95), Elbow = V(-9, -32, -22) } },
        new() { Id = "sawn", Cm = 3.8f, R = new() { At = V(-1.75, -.55, .4), Along = V(.42, .9, 0), Back = V(-.5, 0, .87), Trig = V(.3, -.2, .1), Tip = V(-1.3, .3, -.78), Elbow = V(-33, -19, 14) } },
        new() { Id = "pistol", Cm = 3.1f, R = new() { At = V(-.8, -.2, .5), Along = V(.3, .95, 0), Back = V(-.5, 0, .86), Trig = V(1.05, .15, .12), Tip = V(1.1, .95, -.62), Elbow = V(-33, -22, 11) }, L = new() { Left = true, At = V(-.1, -.65, -.75), Along = V(.3, .95, 0), Back = V(.25, -.1, -.96), Tip = V(1.5, .55, -.75), Elbow = V(-27, -26, -23), Spread = .7f } },
        new() { Id = "revolver", Cm = 3.1f, R = new() { At = V(-1.15, -.35, .5), Along = V(.3, .95, 0), Back = V(-.5, 0, .86), Trig = V(.75, .15, .12), Tip = V(.6, .75, -.68), Elbow = V(-33, -22, 11) }, L = new() { Left = true, At = V(-.4, -.95, -.75), Along = V(.3, .95, 0), Back = V(.25, -.1, -.96), Tip = V(1.1, .25, -.7), Elbow = V(-27, -26, -23), Spread = .7f } },
        new() { Id = "smg", Cm = 3.6f, R = new() { At = V(-.6, -.4, .45), Along = V(.22, .97, 0), Back = V(-.5, 0, .86), Trig = V(1.05, .15, .12), Tip = V(.9, .55, -.65), Elbow = V(-32, -23, 13) }, L = new() { Left = true, At = V(3.7, -1.1, -.35), Along = V(-.1, 1, 0), Back = V(-.55, 0, -.83), Tip = V(4.6, .5, -.75), Elbow = V(-16, -30, -22) } },
        new() { Id = "rifle", Cm = 3.7f, R = new() { At = V(-.8, -.45, .45), Along = V(.25, .97, 0), Back = V(-.5, 0, .86), Trig = V(1.05, .15, .12), Tip = V(.8, .6, -.7), Elbow = V(-32, -24, 15) }, L = new() { Left = true, At = V(6.6, .5, 0), Along = V(1, 0, .1), Back = V(0, -.93, .3), Tip = V(8, 1.3, -.95), Elbow = V(-2, -34, -22) } },
        new() { Id = "hunting", Cm = 4, R = new() { At = V(-2.05, -.8, .45), Along = V(.35, .94, 0), Back = V(-.4, 0, .92), Trig = V(.35, -.45, .1), Tip = V(-.7, -.1, .85), Elbow = V(-30, -22, 20) }, L = new() { Left = true, At = V(6, -.4, 0), Along = V(1, 0, .1), Back = V(0, -.93, .3), Tip = V(7.6, .4, -.8), Elbow = V(-4, -33, -22) } },
        new() { Id = "pump", Cm = 4, R = new() { At = V(-1.35, -.35, .45), Along = V(.35, .94, 0), Back = V(-.45, 0, .9), Trig = V(.8, -.1, .1), Tip = V(-.6, .8, -.72), Elbow = V(-31, -22, 28) }, L = new() { Left = true, OnPart = true, At = V(6.7, .1, 0), Along = V(1, 0, .1), Back = V(0, -.93, .3), Tip = V(8, .75, -.95), Elbow = V(-2, -34, -22) } },
        new() { Id = "hurl", Cm = 3.8f, R = new() { At = V(1.1, 0, .35), Along = V(1, 0, 0), Back = V(0, .3, .95), Elbow = V(-34, 2, 15), Tip = V(2.1, .4, -.6) }, L = new() { Left = true, At = V(-1.6, 0, -.35), Along = V(1, 0, 0), Back = V(0, .3, -.95), Elbow = V(-34, 4, -17), Tip = V(-.6, .4, .6) } },
        new() { Id = "hook", Cm = 3.6f, R = new() { At = V(1.1, 0, .4), Along = V(1, 0, 0), Back = V(0, .3, .95), Elbow = V(-34, 2, 15), Tip = V(2.1, .3, -.65) }, L = new() { Left = true, At = V(-2.4, 0, -.4), Along = V(1, 0, 0), Back = V(0, .3, -.95), Elbow = V(-34, 4, -17), Tip = V(-1.4, .3, .65) } },
        new() { Id = "bomb", Cm = 3.6f, R = new() { At = V(-.6, -.7, .75), Along = V(0, 1, 0), Back = V(-.6, 0, .8), Elbow = V(-32, -22, 11), Tip = V(.55, .5, -.95) } },
        // the rim of a steering wheel (Cabin, in First.cs): x up along it, y out from the middle of the wheel, and the driver behind him
        new() { Id = "wheel", Cm = 1 / CmU, R = new() { At = V(0, .2, 0), Along = V(1, 0, 0), Back = V(0, .8, -.6), Tip = V(.95, .05, -.42), Elbow = V(-19, 11, -31) }, L = new() { Left = true, At = V(0, .2, 0), Along = V(1, 0, 0), Back = V(0, .8, .6), Tip = V(.95, .05, .42), Elbow = V(-19, 11, 31) } },
        new() { Id = "fists", Cm = 4, R = new() { At = V(0, 0, 0), Along = V(0, .5, -.87), Back = V(0, .87, .5), Lift = float.NaN, Elbow = V(-30, -20, 8) }, L = new() { Left = true, At = V(0, 0, 0), Along = V(0, .5, .87), Back = V(0, .87, -.5), Lift = float.NaN, Elbow = V(-30, -20, -8) } },
    };

    // how each is held. In centimetres of him, from his eye: right, up, and away from him (less than nothing). Turn: yaw to his left, pitch up, roll to the right, in degrees
    record struct Hang(Vector3 At, Vector3 Turn); sealed class InHandOf { public Node3D All, Part, Left; public Hang Rest, Aim, Run; public float Cm; public bool TwoOnly; } readonly Dictionary<int, InHandOf> inHand = new(); Node3D seen; ShaderMaterial seenMat; int seenW = -1; double seenUp, seenDip, seenRun, seenSway, seenStepK; Vector2 seenLag; double seenYaw, seenGaze; float seenShade = 1; bool seenOff; double seenShadeT; ulong handsN = ulong.MaxValue; InHandOf fistR, fistL;
    const float CmU = .15f, SeenFov = 54;   // (he's twice life size: 15 units to a metre of him)
    static Hang H(double x, double y, double z, double yaw = 0, double pitch = 0, double roll = 0) => new(V(x, y, -z), V(yaw, pitch, roll));

    IEnumerable<(Mesh, Vector3)> SolidOf(string id)
    {
        if (id == "wheel") { yield return (new Forge().Ring(0, -Cabin.Rim, Cabin.Rim, .26f, 40, 140).Mesh(), Vector3.Zero); yield break; } int i = GunNo(id); if (i <= 0) yield break; var a = arms[i]; yield return (a.Mesh, Vector3.Zero); if (a.Part == null) yield break; yield return (a.Part, a.Hinge); if (i == Gid.Pistol) yield return (a.Part, a.Hinge + V(-1.2, 0, 0)); if (i == Gid.Hunting) { yield return (a.Part, a.Hinge + V(-.75, 0, 0)); yield return (a.Part, a.Hinge + V(-1.5, 0, 0)); }
    }
    bool GripsMake() { if (!args.TryGetValue("grips", out var g) || g != "make") return false; HandMaker.Run(InHands, SolidOf, ProjectSettings.GlobalizePath("res://data/inhand.gz"), s => GD.Print(s), args.GetValueOrDefault("only", "")); GetTree().Quit(); return true; }

    void SeenMake()
    {
        seenOff = args.ContainsKey("oldhands") || !FileAccess.FileExists("res://data/inhand.gz"); if (seenOff) return; var m = HandMaker.Meshes(FileAccess.GetFileAsBytes("res://data/inhand.gz")); seenMat = new ShaderMaterial { Shader = world.Sh("inhand") }; seen = new Node3D { Visible = false }; root.AddChild(seen);
        MeshInstance3D Put(Node3D on, Mesh q, float k, Vector3 at = default) { var i = new MeshInstance3D { Mesh = q, MaterialOverride = seenMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Scale = Vector3.One * k, Position = at, ExtraCullMargin = 200 }; on.AddChild(i); return i; }
        foreach (var h in InHands)
        {
            int i = GunNo(h.Id); if (h.Id == "wheel") { Cabin.Grips = (m.GetValueOrDefault("wheelL"), m.GetValueOrDefault("wheelR"), gunMat); continue; } if (h.Id == "fists") { InHandOf One(string k) { var o = new InHandOf { All = new Node3D { Visible = false }, Cm = 1 }; seen.AddChild(o.All); if (m.TryGetValue(k, out var q)) Put(o.All, q, 1); return o; } fistR = One("fistsR"); fistL = One("fistsL"); continue; }
            var a = arms[i]; var s = new InHandOf { All = new Node3D { Visible = false }, Part = new Node3D(), Left = new Node3D(), Cm = h.Cm }; seen.AddChild(s.All); s.All.AddChild(s.Left); Put(s.All, a.Mesh, h.Cm).Name = "gun"; if (a.Part != null) { s.All.AddChild(s.Part); s.Part.Position = a.Hinge * h.Cm; Put(s.Part, a.Part, h.Cm); } if (m.TryGetValue(h.Id + "R", out var r)) Put(s.All, r, 1); if (m.TryGetValue(h.Id + "L", out var l)) Put(s.Left, l, 1); inHand[i] = s;
            float sight = i switch { Gid.Shotgun => 1.93f, Gid.Sawn => 1.93f, Gid.Pistol => 2.5f, Gid.Revolver => 2.86f, Gid.Smg => 2.62f, Gid.Rifle => 2.95f, Gid.Hunting => 2.95f, Gid.Pump => 2.09f, _ => 0 } * h.Cm;
            // aiming, the front sight is dead in the middle, and his eye a hair above the gun so that he sees along the top of it
            float over = .32f * h.Cm; Hang Along(double z) => H(0, -sight - over, z, 0, MathF.Atan2(over, a.End.X * h.Cm) * 180 / MathF.PI);
            (s.Rest, s.Aim, s.Run) = i switch
            {
                Gid.Shotgun or Gid.Pump or Gid.Hunting => (H(10.5, -17, 37, 2.5, 3), Along(34), H(11, -19, 36, 40, 14, -8)),
                Gid.Rifle => (H(10.5, -17, 37, 2.5, 3), Along(34), H(11, -19, 36, 40, 14, -8)),
                Gid.Smg => (H(11, -17, 39, 3, 3), Along(38), H(12, -19, 36, 34, 16, -8)),
                Gid.Pistol or Gid.Revolver => (H(11, -17, 47, 4, 4), Along(50), H(13, -21, 42, 20, 26, -5)),
                Gid.Sawn => (H(12, -17, 42, 4, 4), Along(44), H(14, -21, 38, 22, 24, -5)),
                Gid.Hurl or Gid.Hook => (H(13, -24, 42, 24, 58, 0), H(13, -24, 42, 24, 58, 0), H(14, -28, 40, 30, 50, 0)),
                _ => (H(14, -17, 44, 0, 4, 6), H(16, -9, 40, 0, 22, 4), H(15, -21, 40, 0, 0, 8)),
            };
        }
    }
    /// is it these that are seen now, and not his body's own arms?
    bool SeenOn => seen is { Visible: true };
    /// where the end of the barrel is seen to be, and where it all is
    Transform3D GunAt => SeenOn && inHand.TryGetValue(seenW, out var s) ? seen.Transform * s.All.Transform * Transform3D.Identity.ScaledLocal(Vector3.One * s.Cm) : gun.Transform;
    static Basis Turned(Vector3 d) => new Basis(Vector3.Up, d.X * MathF.PI / 180) * new Basis(Vector3.Right, d.Y * MathF.PI / 180) * new Basis(Vector3.Forward, d.Z * MathF.PI / 180);
    static readonly Basis Ahead_ = new(new Vector3(0, 0, -1), new Vector3(0, 1, 0), new Vector3(1, 0, 0));   // (a gun points along its own x; he looks along -z)
    static void LieAt(InHandOf s, Vector3 at, Basis b) => s.All.Transform = new Transform3D(b * Ahead_, at);

    /// every frame he's on his own feet and sees through his own eyes. After Hands, which goes on posing his real body for his shadow
    void SeenHands(double dt)
    {
        if (seenOff) return; int w = weapon; bool box = w == 0 && swingT < .75, on = first && car == null && meRag == null && liftT < 0 && jack == null && scopeK < .5 && (box || inHand.ContainsKey(w)); if (!on) { SeenHide(); return; }
        if (!seen.Visible || seenW != w) { bool fresh = seenW != w || !box; SeenHide(); seen.Visible = true; seenW = w; if (fresh) seenUp = 0; if (w == 0) fistR.All.Visible = fistL.All.Visible = true; else inHand[w].All.Visible = true; seenYaw = yaw; seenGaze = gaze; seenRun = 0; seenDip = 0; } Armless(true);
        SeenAt();
        double v = Math.Sqrt(pvx * pvx + pvy * pvy); seenUp = Math.Min(1, seenUp + dt / .28); seenRun += ((v > 85 && sightK < .3 && loadT <= 0 && t - fireT > .5 && swingT > .7 ? 1 : 0) - seenRun) * Math.Min(1, dt * (fireT > 0 && t - fireT < .3 ? 24 : 7)); seenStepK += (Math.Min(1, v / 122) - seenStepK) * Math.Min(1, dt * 8);
        // the lag behind a turn of his head
        double ty = Math.Clamp(CarSim.WrapA(yaw - seenYaw) / Math.Max(dt, .001), -7, 7), tp = Math.Clamp((gaze - seenGaze) / Math.Max(dt, .001), -7, 7); seenYaw = yaw; seenGaze = gaze; seenLag = seenLag.Lerp(new Vector2((float)ty, (float)tp), (float)Math.Min(1, dt * 9)); Shaded(dt);
        double a = me.Step * Math.Tau, k = seenStepK * (1 - .85 * sightK); var sway = V(Math.Sin(a) * 1.1 * k - seenLag.X * .55 * (1 - .6 * sightK), -Math.Abs(Math.Cos(a)) * 1.3 * k + seenLag.Y * .4 * (1 - .6 * sightK) + Math.Sin(t * 1.5) * .16 * (1 - .8 * sightK), 0); double rise = 1 - Ease(seenUp); sway += V(0, -30 * rise, 4 * rise);
        if (w == 0) { Boxed(sway); return; } var s = inHand[w]; var now = Now;
        // loading: all of it down out of the picture in a fifth of a second, and back up in time for when it's loaded
        bool more = now.Single && loadT > 0 && shells + 1 < now.Clip && spare[w] > 1; double dip = loadT <= 0 || now.Grip == Grip.Throw ? 0 : more || loadT > .24 ? 1 : 0; seenDip = Mathf.MoveToward((float)seenDip, (float)dip, (float)(dt / (dip > 0 ? .2 : .24))); double d = Ease(seenDip);
        double kick = fireT < 0 ? 0 : Math.Exp(-(t - fireT) * (now.Auto ? 22 : 9.5)) * now.Kick * Math.Min(1, (t - fireT) * 60 + .3); float ak = Ease(sightK), rk = Ease(seenRun); Vector3 at, turn;
        if (now.Grip == Grip.Swing) { Swung(s, now, sway, rk); return; } if (now.Grip == Grip.Throw) { Thrown(s, sway, ak, rk); return; }
        at = s.Rest.At.Lerp(s.Run.At, rk).Lerp(s.Aim.At, ak); turn = s.Rest.Turn.Lerp(s.Run.Turn, rk).Lerp(s.Aim.Turn, ak); at += sway + V(0, -46 * d - kick * .25, kick * 2.6); turn += V(6 * d + seenLag.X * .5 * (1 - ak), kick * (now.Grip == Grip.Short ? 5.5 : 2.6) * (1 - .45 * ak) - 24 * d - seenLag.Y * .4 * (1 - ak), Math.Sin(a) * 1.1 * k); LieAt(s, at, Turned(turn)); SeenWorks(s, w);
    }
    // where his eyes are, and the width of the picture: squeezed across so that this always looks as wide as it does at one width of view
    void SeenAt() { var eye = cam.GlobalTransform; float sq = MathF.Tan(cam.Fov * MathF.PI / 360) / MathF.Tan(SeenFov * MathF.PI / 360); seen.Transform = new Transform3D(new Basis(eye.Basis.X * (sq * CmU), eye.Basis.Y * (sq * CmU), eye.Basis.Z * CmU), eye.Origin * U); }
    /// at the wheel with something out the window, through his own eyes: the one hand, and the other stays on the wheel
    ulong seenCar = ulong.MaxValue; bool SeenInCar(double dt)
    {
        if (seenOff || !first || !inHand.TryGetValue(weapon, out var s)) return false; seenCar = Engine.GetProcessFrames(); if (!seen.Visible || seenW != weapon) { SeenHide(); seen.Visible = true; seenW = weapon; s.All.Visible = true; } s.Left.Visible = false; SeenAt(); Shaded(dt); double kick = fireT < 0 ? 0 : Math.Exp(-(t - fireT) * (Now.Auto ? 22 : 9.5)) * Now.Kick; float k = Ease(outK); s.All.GetNode<Node3D>("gun").Visible = Now.Grip != Grip.Throw || shells > 0;
        LieAt(s, V(10, -12 - 34 * (1 - k) - kick * .25, -48 + kick * 2.6) + (Now.Grip == Grip.Throw ? V(3, 0, 0) : Vector3.Zero), Turned(V(5, 4 + kick * 5 - 24 * (1 - k), 0))); SeenWorks(s, weapon); foreach (var m in new[] { Now.Shown, Now.ShownPart }) if (m != null) m.CastShadow = pal == null ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.On; armless = true; return true;
    }
    // the slide, the pump (which takes the hand on it along) and the bolt. The barrels only break when it's down out of sight, so they're left alone here
    void SeenWorks(InHandOf s, int w) { double q = t - fireT, r = t - rackT; float x = w switch { Gid.Pistol => loaded[w] == 0 && loadT <= 0 ? -1.1f : -1.2f * (float)Math.Exp(-q * 26), Gid.Pump => PartX(), Gid.Hunting => r is > .1 and < .5 ? -1.5f * (float)Math.Sin(Math.PI * (r - .1) / .4) : 0, _ => 0 }; if (fireT < 0 && w == Gid.Pistol) x = loaded[w] == 0 ? -1.1f : 0; s.Part.Position = (arms[w].Hinge + new Vector3(x, 0, 0)) * s.Cm; s.Left.Position = w == Gid.Pump ? new Vector3(x * s.Cm, 0, 0) : Vector3.Zero; }
    // fists up before him, and the one that's hitting goes out and back
    void Boxed(Vector3 sway)
    {
        float show = Ease(Math.Clamp((.75 - swingT) / .2, 0, 1)); double u = Math.Clamp(swingT / .3, 0, 1), go = Math.Sin(Math.PI * Math.Pow(u, .7)); foreach (int side in new[] { 1, -1 }) { var s = side > 0 ? fistR : fistL; bool hits = swingSide == 1 == side > 0; var at = V(13 * side, -19, -44).Lerp(V(2.5 * side, -8, -66), hits ? (float)go : 0) + sway * (side > 0 ? 1 : .8f) + V(0, -30 * (1 - show), 0); LieAt(s, at, Turned(V(hits ? 10 * side * go : 6 * side, 10 - 8 * (hits ? go : 0), 0))); }
    }
    // round in front of him from one side to the other: the piece turns about his shoulders, so the arms go with it
    void Swung(InHandOf s, Tool a, Vector3 sway, float rk)
    {
        double u = swingT / Math.Min(.62, a.Rate); int side = swingSide == 1 ? 1 : -1; var at = s.Rest.At.Lerp(s.Run.At, rk); var turn = s.Rest.Turn.Lerp(s.Run.Turn, rk); if (u < 1.3)
        {
            var back = H(20 * side + 3, -17, 38, -52 * side, 52, 18 * side); var hit = H(3 * side + 2, -20, 48, -4 * side, 14, 60 * side); var past = H(-10 * side + 3, -33, 40, 50 * side, 6, 70 * side); if (u < .28) { float q = Ease(u / .28); at = at.Lerp(back.At, q); turn = turn.Lerp(back.Turn, q); } else if (u < .5) { float q = (float)((u - .28) / .22); at = back.At.Lerp(hit.At, q); turn = back.Turn.Lerp(hit.Turn, q); } else if (u < .74) { float q = (float)((u - .5) / .24); at = hit.At.Lerp(past.At, q); turn = hit.Turn.Lerp(past.Turn, q); } else { float q = Ease((u - .74) / .56); at = past.At.Lerp(at, q); turn = past.Turn.Lerp(turn, q); }
        } LieAt(s, at + sway, Turned(turn));
    }
    // a bottle: up beside his head when it's meant, over and away, and his empty hand down out of sight for another
    void Thrown(InHandOf s, Vector3 sway, float ak, float rk)
    {
        var at = s.Rest.At.Lerp(s.Run.At, rk).Lerp(s.Aim.At, ak); var turn = s.Rest.Turn.Lerp(s.Run.Turn, rk).Lerp(s.Aim.Turn, ak); bool gone = shells <= 0 || throwT >= 0 && threw; if (throwT >= 0) { float q = Ease(throwT / .16), r = Ease((throwT - .14) / .26); at = at.Lerp(V(5, -5, -66), q).Lerp(V(2, -44, -50), r); turn = turn.Lerp(V(6, -16, 0), q).Lerp(V(10, -22, 0), r); } else if (loadT > 0 || shells <= 0) { float q = shells <= 0 && loadT <= .22 && loadT > 0 ? Ease(1 - loadT / .22) : shells <= 0 ? 0 : 1; at += V(0, -34 * (1 - q), 0); }
        LieAt(s, at + sway, Turned(turn)); s.All.GetNode<Node3D>("gun").Visible = !gone; if (gone) return; var neck = GunAt * V(.2, 3.9, 0); if (ak > .3 && throwT < 0) reek.Flame(neck, 1.5f, 2.4f, 1, .3f);
    }
    void SeenHide() { foreach (var s in inHand.Values) s.Left.Visible = true; if (seen == null || !seen.Visible) { if (seen != null) Armless(false); return; } seen.Visible = false; foreach (var s in inHand.Values) s.All.Visible = false; if (fistR != null) fistR.All.Visible = fistL.All.Visible = false; Armless(false); }
    // his own arms and the gun in them left out of what he sees himself, but not out of his shadow
    bool armless; void Armless(bool on) { if (!on && !armless) return; armless = on; foreach (var m in me.M) m?.SetInstanceShaderParameter("headless", (on ? 2f : first ? 1f : 0f) + (me.Wine && (on || first) ? 4 : 0)); foreach (var a in arms) foreach (var m in new[] { a.Shown, a.ShownPart }) if (m != null) m.CastShadow = on && pal == null ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.On; }
    // is he in the sun? Asked of the houses and trees four times a second, as his own shadow would fall all over this if it took the ordinary ones
    void Shaded(double dt) { seenShadeT -= dt; if (seenShadeT < 0) { seenShadeT = .25; bool dark = inRoom == null && toSun.Y > 0 && Cast(cam.GlobalPosition * U + toSun * 12, toSun, 700, null, false).Is != What.Air; seenShadeTo = car != null ? .3f : dark ? .12f : 1; } seenShade = Mathf.MoveToward(seenShade, seenShadeTo, (float)dt * 4); seenMat.SetShaderParameter("lit", seenShade); } float seenShadeTo = 1;
}
