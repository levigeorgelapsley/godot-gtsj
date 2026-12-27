using Godot;
using System;

/// His hands and what's in them, seen through his own eyes. Everything is put where it's wanted in the picture (ahead, up, to the right, from his eyes) and the arms come up to it from the bottom corners, wherever his shoulders really are. Guns.cs does the same for when he's seen from behind
public partial class Main
{
    double fpAim, fpUp, fpRun, fpYaw, fpGaze, fpDx, fpDy, fpGuard; int fpHas = -1; Vector3 fE, fF, fU, fR;
    /// how high the sights are over the hand: put on the middle of the screen when he aims
    static readonly float[] sights = { 0, 2.0f, 0, 0, 2.55f, 2.9f, 2.0f, 2.7f, 3.02f, 2.95f, 2.14f, 0, 0 };
    /// the guns are made half as big again as they ought to be, or twice, so they can be seen from behind him: in his own hands they're their right size, or no hand would go round them
    static readonly float[] trueSize = { 1, .72f, .62f, .62f, .47f, .47f, .62f, .55f, .58f, .62f, .66f, .55f, 1 }; float Size => trueSize[weapon]; float Nearer => MathF.Sqrt(trueSize[weapon]);
    /// a place on a gun to take a hold of. At: the middle of it; Up: the way it runs, towards his thumb; On: the way his fingers point before they shut. Fit: how far along On, along Up and off the middle the palm is, then the four bends. The fits are worked out by --handfit=solve
    record struct Hold(Vector3 At, Vector3 Up, Vector3 On, float[] Fit);
    static Hold Upright(float x, float y, float ux, float uy, float[] fit) { var u = new Vector3(ux, uy, 0).Normalized(); return new(new(x, y, 0), u, new(u.Y, -u.X, 0), fit); } static Hold Under(float x, float y, float[] fit) => new(new(x, y, 0), Vector3.Right, Vector3.Back, fit);
    static readonly float[] loose = { 0, 0, .5f, 1.2f, 1.2f, .5f, .4f };
    static readonly System.Collections.Generic.Dictionary<int, Hold> grips = new()
    {
        [Gid.Pistol] = Upright(-.6f, -.4f, .18f, .98f, new[] { 0.52f, -0.02f, 0.68f, 1.23f, 0.63f, 0.24f, 1.01f }), [Gid.Revolver] = Upright(-.95f, -.6f, .2f, .98f, new[] { 0.58f, 0.12f, 0.65f, 0.83f, 0.94f, 0.74f, 1.29f }), [Gid.Smg] = Upright(-.35f, -.5f, .18f, .98f, new[] { 0.55f, -0.02f, 0.76f, 1.32f, 1.53f, 0.43f, 0.28f }), [Gid.Rifle] = Upright(-.55f, -.5f, .18f, .98f, new[] { 0.72f, 0.05f, 0.83f, 0.62f, 1.59f, 0.65f, 0.50f }), [Gid.Sawn] = Upright(-2.1f, -.6f, .55f, .83f, new[] { 0.43f, 0.00f, 0.75f, 0.64f, 1.29f, 0.10f, 0.08f }),
        [Gid.Shotgun] = Upright(-2.3f, .25f, .42f, .91f, new[] { 0.31f, -0.13f, 0.95f, 0.43f, 0.87f, 0.03f, 0.05f }), [Gid.Pump] = Upright(-1.7f, -.6f, .35f, .94f, new[] { 0.42f, 0.02f, 0.89f, 0.61f, 0.81f, 0.82f, 0.24f }), [Gid.Hunting] = Upright(-1.7f, -.6f, .6f, .8f, new[] { 0.25f, -0.00f, 0.91f, 0.35f, 0.69f, 0.02f, 0.07f }), [Gid.Bomb] = Upright(0, -.6f, 0, 1, new[] { -0.12f, 0.05f, 0.80f, 0.66f, 0.36f, 0.63f, -0.16f }), [Gid.Hurl] = Under(0, 0, new[] { 0.52f, 0.00f, 0.72f, 1.08f, 1.49f, 0.00f, -0.20f }), [Gid.Hook] = Under(0, 0, new[] { 0.20f, -0.00f, 0.47f, 1.49f, 0.47f, 0.55f, 0.82f }),
    };
    static readonly System.Collections.Generic.Dictionary<int, Hold> others = new()
    {
        [Gid.Shotgun] = Under(4.6f, .5f, new[] { 0.45f, -0.03f, 0.75f, 0.98f, 0.73f, 0.80f, 0.13f }), [Gid.Sawn] = Under(4.4f, .5f, new[] { 0.55f, 0.00f, 0.70f, 1.00f, 1.24f, 0.32f, -0.14f }), [Gid.Pump] = Under(6.7f, .62f, new[] { 0.85f, 0.16f, 0.74f, 1.38f, 1.23f, 0.61f, -0.04f }), [Gid.Rifle] = Under(6.4f, 1.15f, new[] { 0.28f, 0.00f, 0.71f, 1.46f, 1.80f, 0.05f, -0.10f }), [Gid.Hunting] = Under(5.6f, .3f, new[] { 0.00f, -0.00f, 0.71f, 0.95f, 0.40f, 0.03f, -0.18f }), [Gid.Smg] = Upright(3.75f, -1.6f, -.08f, 1, new[] { 0.25f, 0.00f, 0.54f, 0.90f, 1.26f, 0.23f, -0.07f }), [Gid.Hurl] = Under(-2.3f, 0, new[] { 0.47f, 0.01f, 0.72f, 0.99f, 1.77f, 0.00f, -0.20f }), [Gid.Hook] = Under(-3.4f, 0, new[] { -0.23f, 0.00f, 0.58f, 0.55f, 0.87f, 0.49f, -0.20f }),
        [Gid.Pistol] = Upright(-.6f, -.8f, .18f, .98f, new[] { 0.49f, 0.04f, 1.04f, 0.52f, 1.21f, 0.40f, 0.06f }), [Gid.Revolver] = Upright(-.95f, -1f, .2f, .98f, new[] { 0.48f, 0.01f, 1.05f, 0.53f, 0.97f, 0.37f, 0.08f }),
    };
    /// where that puts the hand. size: how many of the world's units there are to a metre of him
    static Transform3D Placed(bool right, Vector3 at, Vector3 up, Vector3 on, float[] fit, float size)
    {
        var palm = right ? up.Cross(on) : on.Cross(up); var b = new Basis(up, -on, right ? -palm : palm).Scaled(Vector3.One * size); return new Transform3D(b, at + on * fit[0] + up * fit[1] - palm * fit[2] - b * new Vector3(.01f, .815f, right ? .2f : -.2f));
    }
    /// the way his forearm comes, but never so far off the line of his hand that the wrist would break
    static Vector3 Wrist(Vector3 from, Vector3 on) { from = from.Normalized(); float a = from.AngleTo(on), most = .75f; return a <= most ? from : on.Slerp(from, most / a).Normalized(); }
    /// a hand of his shut on that, and the arm brought up to it from that way
    void Grasp(Transform3D[] m, bool right, Transform3D g, Hold h, Vector3 from, float shut = 1)
    {
        var B = g.Basis.Orthonormalized(); var up = (B * h.Up).Normalized(); var on = (B * h.On).Normalized(); float size = m[right ? Rag.HaR : Rag.HaL].Basis.Column1.Length(); var f = h.Fit; var hand = Placed(right, g * h.At, up, on, f, size); Rag.Lend(m, right, hand * new Vector3(.004f, .86f, right ? .2f : -.2f), Wrist(from, on), -fU + fR * (right ? .7f : -.7f), right ? up.Cross(on) : on.Cross(up)); Rag.Hand(m, right, hand, f[3] * shut, f[4] * shut, f[5] * shut, f[6] * shut);
    }
    /// something wee between his finger and thumb: its near end there, running that way
    void Pinch(Transform3D[] m, bool right, Vector3 at, Vector3 along, Vector3 palm, Vector3 from)
    {
        along = along.Normalized(); palm = (palm - along * palm.Dot(along)).Normalized(); var up = right ? along.Cross(palm) : palm.Cross(along); float size = m[right ? Rag.HaR : Rag.HaL].Basis.Column1.Length(), z = right ? .2f : -.2f; var b = new Basis(up, -along, right ? -palm : palm).Scaled(Vector3.One * size); var hand = new Transform3D(b, Vector3.Zero); Rag.Hand(m, right, hand, .75f, .55f, .15f, .75f); int r = right ? 1 : 0;
        var tip = (m[22 + r] * new Vector3(.03f, .715f, z) + m[24 + r] * new Vector3(.04f, .782f, z)) / 2; hand.Origin = at - tip; Rag.Lend(m, right, hand * new Vector3(.004f, .86f, z), Wrist(from, along), -fU + fR * (right ? .7f : -.7f), palm); Rag.Hand(m, right, hand, .75f, .55f, .15f, .75f);
    }
    // what the other hand is bringing to it: a cartridge, a round, a magazine
    readonly System.Collections.Generic.Dictionary<int, MeshInstance3D> brought = new(); int broughtNow; double broughtT = -9;
    void Bring(int kind, Vector3 b, Vector3 at, Vector3 along, Vector3 up)
    {
        if (!brought.TryGetValue(kind, out var n)) { var f = new Forge(); if (kind == 1) f.Of("#b3251f", .3f).Tube(new(.25f, 0, 0), new(1.05f, 0, 0), .16f).Of(Brass, .9f).Tube(new(0, 0, 0), new(.3f, 0, 0), .17f); else if (kind == 2) f.Of(Brass, .9f).Tube(new(0, 0, 0), new(.45f, 0, 0), .1f).Of(Bright, .7f).Tube(new(.42f, 0, 0), new(.66f, 0, 0), .08f, .03f); else f.Of(Black, .5f).Box(0, -.3f, 1.05f, .3f, .15f, .04f).Of(Brass, .9f).Tube(new(1.03f, -.12f, 0), new(1.09f, .22f, 0), .08f); brought[kind] = n = new MeshInstance3D { Mesh = f.Mesh(), MaterialOverride = gunMat, Visible = false }; gun.GetParent().AddChild(n); }
        if (broughtNow != kind && brought.TryGetValue(broughtNow, out var o)) o.Visible = false; broughtNow = kind; broughtT = t; n.Visible = true; along = along.Normalized(); var side = along.Cross(up).Normalized(); n.Transform = new Transform3D(new Basis(along, side.Cross(along), side), b + at);
    }
    /// put away again when his hand's not at it, whatever stopped him
    void BringOff() { if (broughtNow > 0 && broughtT < t - 1e-6) { brought[broughtNow].Visible = false; broughtNow = 0; } }
    /// his left hand going from his pocket to the gun and back. to: where it goes in, and which way in. from: the way his forearm comes. lift: how far over the middle of it he has it
    void Feed(Transform3D[] m, Vector3 b, Transform3D g, double done, int times, int kind, Vector3 to, Vector3 into, Vector3 fingers, Vector3 palm, Vector3? from = null, float lift = 0)
    {
        double c = done * times % 1; float q = c < .5 ? Ease(c / .42) : 1 - Ease((c - .62) / .38); var B = g.Basis.Orthonormalized(); var along = (B * into).Normalized(); float len = kind == 1 ? 1.05f : kind == 2 ? .66f : 1.05f; float push = Ease((c - .4) / .18); var end = g * to - along * (len * (1.3f - (kind == 1 ? .68f : .95f) * push)); var pocket = See(4.6, -6.6, -2.6); var at = pocket.Lerp(end, q) - fU * (1.2f * q * (1 - q)); Pinch(m, false, at + along * (kind == 1 ? -.04f - .45f * push : .12f) + (B * Vector3.Up) * lift, B * fingers, B * palm, from ?? Facing(.62, .55, .56)); if (c < .56) Bring(kind, b, at, along, B * Vector3.Up);
    }

    Vector3 See(double on, double up, double right) => fE + fF * (float)on + fU * (float)up + fR * (float)right; Vector3 Facing(double on, double up, double right) => (fF * (float)on + fU * (float)up + fR * (float)right).Normalized();
    /// once a frame: where his eyes are, and how far everything is swinging behind them
    void FirstFrame(Vector3 b, double dt)
    {
        var T = cam.GlobalTransform; fE = T.Origin * U - b; fF = -T.Basis.Z.Normalized(); fU = T.Basis.Y.Normalized(); fR = T.Basis.X.Normalized(); if (fpHas != weapon) { fpHas = weapon; fpUp = 0; fpDx = fpDy = 0; fpYaw = yaw; fpGaze = gaze; }
        fpUp = Math.Min(1, fpUp + dt * 4.2); double v = Math.Sqrt(pvx * pvx + pvy * pvy); bool run = v > 80 && !aiming && t - fireT > .7 && swingT > .7 && loadT <= 0; fpRun += ((run ? 1 : 0) - fpRun) * Math.Min(1, dt * 7);
        double back = Math.Exp(-dt * 11); fpDx = Math.Clamp((fpDx + CarSim.WrapA(yaw - fpYaw)) * back, -.11, .11); fpDy = Math.Clamp((fpDy + gaze - fpGaze) * back, -.09, .09); fpYaw = yaw; fpGaze = gaze;
        // the lag, the walk in it, and it coming up from below when it's taken out
        double free = 1 - .8 * fpAim, k = Math.Min(1, v / 122) * free, a = me.Step * Math.Tau, low = 1 - Ease(fpUp); fE += fR * (float)(-fpDx * 7 * free + Math.Sin(a) * .55 * k) + fU * (float)(fpDy * 6 * free - Math.Abs(Math.Cos(a)) * .5 * k - low * 6);
    }
    /// an arm of his up to there, shut round it. from: the way the forearm comes; round: the way the thing in his hand runs (up the grip of a gun, along the shaft of a hurl), or palm: where his palm looks
    void Arm(Transform3D[] m, bool right, Vector3 held, Vector3 from, Vector3 round, float shut, Vector3? palm = null, float on = 1.1f, float off = .55f) { var p = (palm ?? (right ? round.Cross(from) : from.Cross(round))).Normalized(); Rag.Lend(m, right, held - from * on - p * off, from, -fU + fR * (right ? .7f : -.7f), p); Rag.Fist(m, right, shut); }

    /// nothing in them: up when he's fighting, going like pistons when he runs. False: they're down
    bool FistsFirst(Transform3D[] m, Vector3 b, double dt)
    {
        FirstFrame(b, dt); bool want = swingT < 2.4; if (!want) foreach (var w in folk) if (w.Mood == Mood.Fight && Far(w.X, w.Y, px, py) < 160) { want = true; break; }
        fpGuard += ((want ? 1 : 0) - fpGuard) * Math.Min(1, dt * 9); double g = fpGuard, r = fpRun * (1 - g); if (g < .02 && r < .02) return false; double u = swingT / .34, k = u >= 1 ? 0 : Math.Sin(Math.PI * Math.Pow(u, .7)), a = me.Step * Math.Tau;
        foreach (int s in new[] { -1, 1 }) { double hit = s > 0 == (swingSide == 1) ? k : 0, p = Math.Sin(a) * s; var guard = See(8.4 + Math.Sin(t * 2.1 + s) * .12, -3.1 - (s > 0 ? .25 : 0) + Math.Sin(t * 1.7 + s) * .1 - (1 - g) * 5, s * 2.9); var go = See(8 + p * 1.6, -4.6 + p * 1.5 - (1 - r) * 4, s * 3.6); var at = g > r ? guard : go; at = at.Lerp(See(13.2, -1.1, s * .5), (float)hit); Arm(m, s > 0, at, Facing(.8 + hit * .6, .62 - hit * .3, -s * .28), fU, 1, fR * (-s * .55f * (1 - (float)hit)) - fU * (.3f + (float)hit) + fF * (.8f * (1 - (float)hit))); } return true;
    }

    /// where a bottle leaves his hand: out in front of him, but never through what he's stood up against
    Vector3 LetGo(Vector3 b) { var o = new Vector3((float)px, fE.Y + b.Y, (float)py); var to = b + See(10, 0, 1.6) - o; float l = to.Length(); to /= l; var h = Cast(o, to, l + 2); return o + to * (h.Is == What.Air ? l : Math.Clamp(h.Far - 2, 0, l)); }

    double fpLoad; static readonly Hold magazine = Upright(3.5f, -1.75f, -.33f, .94f, new[] { 0.32f, 0.17f, 0.57f, 0.30f, 0.36f, 0.68f, -0.08f });
    /// where a gun is from the hip, and brought up to his eye (k: 0 to 1), and which way it points
    (Vector3 at, Vector3 way) Hip(float k, bool big) { float N = Nearer, s = sights[weapon] * Size; return big ? (See(8 * N, -3.9 * N, 3 * N).Lerp(See(8.8 * N, -s, 0), k), Facing(1, .05 * (1 - k), -.085 * (1 - k))) : (See(9.4 * N, -3.5 * N, 2.9 * N).Lerp(See(10.4 * N, -s, 0), k), Facing(1, .05 * (1 - k), -.07 * (1 - k))); }
    /// a shot while he's running: the gun's up before it goes off, so the flash is where the barrel is
    void UpNow()
    {
        if (!first || fpRun < .05 || weapon == 0) return; fpRun = 0; var T = cam.GlobalTransform; (fE, fF, fU, fR) = (T.Origin * U, -T.Basis.Z.Normalized(), T.Basis.Y.Normalized(), T.Basis.X.Normalized()); var (at, way) = Hip(0, Now.Grip == Grip.Long || weapon == Gid.Smg); var side = way.Cross(fU).Normalized(); gun.Transform = new Transform3D(new Basis(way, side.Cross(way).Normalized(), side).Scaled(Vector3.One * Size), at);
    }
    static readonly int[] leftArm = { Rag.ArL, Rag.FoL, 18, 20, 22, 24 }; readonly Transform3D[] keepArm = new Transform3D[6];

    void HeldFirst(Transform3D[] m, Tool a, Vector3 b, double dt)
    {
        FirstFrame(b, dt); float k = Ease(fpAim), run = (float)fpRun, N = Nearer, S = Size, kick = fireT < 0 ? 0 : (float)Math.Exp(-(t - fireT) * (a.Auto ? 24 : 11)) * a.Kick; bool big = a.Grip == Grip.Long || weapon == Gid.Smg, load = loadT > 0 && a.Grip != Grip.Throw; fpLoad += ((load ? 1 : 0) - fpLoad) * Math.Min(1, dt * 14); if (!load && fpLoad < .01) fpLoad = 0; float ld = Ease(fpLoad); Vector3 at, way, n, side; var armR = Facing(.9, .38, -.22); var hold = grips[weapon];
        void Square(Vector3 up) { side = way.Cross(up).Normalized(); n = side.Cross(way).Normalized(); }
        if (big || a.Grip == Grip.Short)
        {
            bool broke = weapon is Gid.Shotgun or Gid.Sawn; (at, way) = Hip(k, big); at -= big ? (fU * .9f + fR * .6f) * (run * N) : fU * (1.1f * run * N); way = big ? Along(way, Facing(.62, -.12, -.78), run * .8f) : Along(way, Facing(.75, .55, -.35), run * .7f);
            if (ld > 0) { at = at.Lerp(big ? See(8.2, broke ? -4.1 : -3.8, 2.3) : See(8.4, broke ? -3.7 : -2.6, 1.7), ld); way = Along(way, broke ? Facing(1, .06, -.42) : big ? Facing(1, a.Single ? .3 : .34, -.42) : Facing(.8, .42, -.45), ld * .85f); }
            at -= way * (kick * (big ? 1.1f - .4f * k : .7f) * N); if (!big) at += fU * (kick * .15f * N); way = (way + fU * (kick * (big ? .035f : .11f))).Normalized(); Square(fU + fR * (.33f * ld));
        }
        else if (a.Grip == Grip.Throw)
        {
            float go = throwT >= 0 ? Ease(throwT / .2) : 0; if (throwT >= 0) { throwT += dt; if (!threw && throwT > .16) { threw = true; ThrowIt(LetGo(b)); } if (throwT > .42) throwT = -1; }
            at = See(9.4 * N, -3.1 * N, 3.4 * N).Lerp(See(7.8 * N, -1.4 * N, 4.3 * N), Math.Max(k, throwT >= 0 ? 1 : 0)); if (throwT >= 0) at = at.Lerp(See(12.5 * N, -1.2 * N, N), go); at -= fU * (.8f * run * N); way = Facing(1, 0, -.15); Square(fU); way = side.Cross(-n).Normalized(); var tip = Along(fU, Facing(-.45, .85, .2), k); n = Along(tip, Facing(.8, .6, 0), go); way = n.Cross(-side).Normalized(); way = side.Cross(-n).Normalized(); arms[weapon].Shown.Visible = shells > 0 && !(throwT >= 0 && threw); armR = Facing(.8, .5, -.3);
            if (shells > 0 && (k > .3f || throwT >= 0) && !threwNow) { var neck = b + at + (n * 3.6f + way * .5f) * S; reek.Flame(neck, 1.7f, 2.8f, 1, .3f); if (rnd2.NextDouble() < dt * 14) reek.Smoke(neck + Vector3.Up * 2, Vector3.Up * 22, .6f, 3, .7f, cGrey); }
        }
        else
        {
            // stood up in front of him till it's wanted; then back, across, and round
            double u = swingT / Math.Min(.62, a.Rate); int s = swingSide == 1 ? 1 : -1; var c = Facing(.62, .76, -.2); var rest = See(9 * N, -3.9 * N, 3.4 * N) - fU * (.6f * run * N); at = rest; way = c; if (u < 1.25)
            {
                var w0 = Facing(-.25, .95, .62 * s); var w1 = Facing(.95, .1, .4 * s); var w2 = Facing(.35, -.3, -.95 * s); var a0 = See(8 * N, -2.4 * N, (2.4 * s + .5) * N); var a1 = See(10.4 * N, -3 * N, .8 * s * N); var a2 = See(8.6 * N, -4.2 * N, -3 * s * N);
                if (u < .28) { float q = Ease(u / .28); way = Along(c, w0, q); at = rest.Lerp(a0, q); } else if (u < .5) { float q = (float)((u - .28) / .22); way = Along(w0, w1, q); at = a0.Lerp(a1, q); } else if (u < .72) { float q = (float)((u - .5) / .22); way = Along(w1, w2, q); at = a1.Lerp(a2, q); } else { float q = Ease((u - .72) / .53); way = Along(w2, c, q); at = a2.Lerp(rest, q); } if (!swung && u > .46) { swung = true; Land(); }
            }
            side = fR.Lerp(-fU * s, u < .28 ? Ease(u / .28) : u < .72 ? 1 : u < 1.25 ? 1 - Ease((u - .72) / .53) : 0); n = side.Cross(way).Normalized(); if (n.LengthSquared() < .5f) n = fF; side = way.Cross(n).Normalized(); armR = Facing(.7, .3, -.62);
        }
        side = way.Cross(n).Normalized(); n = side.Cross(way).Normalized(); var B = new Basis(way, n, side); var g = new Transform3D(B.Scaled(Vector3.One * S), at); Works(weapon);
        // round a shaft, a hand goes whichever way the arm comes from
        Hold Round(Hold h, Vector3 from) { var l = B.Inverse() * from; l -= h.Up * l.Dot(h.Up); return h with { On = l.LengthSquared() < .01f ? h.On : l.Normalized() }; }
        if (a.Grip == Grip.Swing) { hold = Round(hold, armR); var armL = Facing(.72, .5, .5); Grasp(m, false, g, Round(others[weapon], armL), armL); }
        else if (big || a.Grip == Grip.Short)
        {
            var two = others[weapon]; if (weapon == Gid.Pump) two = two with { At = two.At + new Vector3(Math.Clamp(PartX(), -2.6f, 0), 0, 0) }; float j = big ? 1 : Math.Max(Ease((k - .3) * 1.8), 0); var low = g; if (j < 1) low.Origin += (See(6, -9, -4) - at) * (1 - j); if (big || j > .01f || ld > 0) Grasp(m, false, low, two, big ? Facing(.62, .5, .6) : Facing(.75, .4, .55));
            if (ld > 0)
            {
                for (int i = 0; i < 6; i++) keepArm[i] = m[leftArm[i]]; double done = load ? Math.Clamp((1 - loadT / a.Load - .12) / (a.Single ? .88 : .74), 0, .999) : 0; var up = Vector3.Up;
                switch (weapon)
                {
                    case Gid.Rifle: Grasp(m, false, g, magazine with { At = magazine.At + magazine.Up * (-.5f * (float)Math.Sin(Math.PI * done)) }, Facing(.62, .6, .5)); break;
                    case Gid.Smg: Grasp(m, false, g, two with { At = two.At - two.Up * (.7f * (float)Math.Sin(Math.PI * done)) }, Facing(.62, .5, .6)); break;
                    case Gid.Shotgun or Gid.Sawn: { var part = a.ShownPart.Transform; Feed(m, b, g, done, 2, 1, part * (new Vector3(1.6f, 1.25f, done < .5 ? .44f : -.44f) - a.Hinge), part.Basis * Vector3.Right, B.Inverse() * Facing(.42, .15, .89), B.Inverse() * Facing(.55, -.8, 0), Facing(.5, .78, .38), .2f); break; }
                    case Gid.Pump: Feed(m, b, g, done, 1, 1, new(2.2f, .3f, 0), new(.55f, .83f, 0), new(.5f, .3f, .8f), up); break;
                    case Gid.Hunting: Feed(m, b, g, done, 3, 2, new(2.3f, -.85f, 0), up, new(.5f, .3f, .8f), up); break;
                    case Gid.Revolver: Feed(m, b, g, done, 3, 2, new(-.1f, 1.75f, -1f), new(.8f, 0, .6f), B.Inverse() * Facing(.42, .4, .8), B.Inverse() * Facing(.8, -.6, -.1), Facing(.5, .78, .38)); break;
                    default: Feed(m, b, g, done, 1, 3, new(-.85f, -2.02f, 0), hold.Up, new(.45f, .3f, .8f), up); break;
                }
                if (ld < 1) for (int i = 0; i < 6; i++) m[leftArm[i]] = keepArm[i].InterpolateWith(m[leftArm[i]], ld);
            }
        }
        Grasp(m, true, g, hold, armR); gun.Transform = new Transform3D(g.Basis, b + at); fpM = m; fpB = b;
    }
}
