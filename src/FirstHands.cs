using Godot;
using System;

/// His hands and what's in them, seen through his own eyes. Everything is put where it's wanted in the picture (ahead, up, to the right, from his eyes) and the arms come up to it from the bottom corners, wherever his shoulders really are. Guns.cs does the same for when he's seen from behind
public partial class Main
{
    double fpAim, fpUp, fpRun, fpYaw, fpGaze, fpDx, fpDy, fpGuard; int fpHas = -1; Vector3 fE, fF, fU, fR;
    /// how high the sights are over the hand: put on the middle of the screen when he aims
    static readonly float[] sights = { 0, 2.0f, 0, 0, 2.55f, 2.9f, 2.0f, 2.7f, 3.02f, 2.95f, 2.14f, 0, 0 };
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
    /// a shot while he's running: the gun's up before it goes off, so the flash is where the barrel is
    void UpNow() { if (!first || fpRun < .05 || weapon == 0) return; fpRun = 0; var T = cam.GlobalTransform; Vector3 f = -T.Basis.Z.Normalized(), u = T.Basis.Y.Normalized(), r = T.Basis.X.Normalized(); bool big = Now.Grip == Grip.Long || weapon == Gid.Smg; var way = (f + u * .05f - r * (big ? .085f : .07f)).Normalized(); var side = way.Cross(u).Normalized(); gun.Transform = new Transform3D(new Basis(way, side.Cross(way).Normalized(), side), T.Origin * U + (big ? f * 8 - u * 3.9f + r * 3 : f * 9.4f - u * 3.7f + r * 2.9f)); }

    void HeldFirst(Transform3D[] m, Tool a, Vector3 b, double dt)
    {
        FirstFrame(b, dt); float k = Ease(fpAim), run = (float)fpRun, kick = fireT < 0 ? 0 : (float)Math.Exp(-(t - fireT) * (a.Auto ? 24 : 11)) * a.Kick; double lo = loadT > 0 ? Math.Sin(Math.Min(1, loadT / a.Load) * Math.PI) : 0; float ld = Ease(lo * 1.4); float sight = sights[weapon]; Vector3 at, way, n, side; Vector3 armR = Facing(.9, .38, -.22); 
        void Square(Vector3 up) { side = way.Cross(up).Normalized(); n = side.Cross(way).Normalized(); }
        if (a.Grip == Grip.Long || weapon == Gid.Smg)
        {
            bool smg = weapon == Gid.Smg; at = See(smg ? 8.6 : 8, smg ? -4 : -3.9, 3).Lerp(See(smg ? 9.4 : 8.8, -sight, 0), k); way = Facing(1, .05 * (1 - k), -.085 * (1 - k)); at += (fU * -.9f - fR * .6f) * run; way = Along(way, Facing(.62, -.12, -.78), run * .8f); at -= way * (kick * (1.1f - .4f * k)); way = (way + fU * (kick * .035f)).Normalized();
            if (lo > 0) { at += fU * (-.8f * ld) - fR * (.5f * ld); way = Along(way, Facing(1, a.Single ? .3 : a.Hinge != default && weapon == Gid.Shotgun ? -.18 : .34, -.42), ld * .8f); } Square(fU + fR * (.35f * ld));
            var off = a.Off; if (weapon == Gid.Pump) off.X += Math.Clamp(PartX(), -2.6f, 0); var left = at + way * off.X + n * (off.Y - .25f); if (lo > 0) left = left.Lerp(weapon == Gid.Shotgun ? at + way * (1.2f - 1.2f * (float)Math.Abs(Math.Sin(loadT * 5))) + n * 1.6f - side * .9f : at + way * (a.Single ? 1.4f : 2.8f) - n * (.9f + 1.3f * (float)Math.Abs(Math.Sin(loadT * 5))) - side * .5f, ld); Arm(m, false, left, Facing(.55, .5, .72), way, .78f, null, .8f, .85f);
        }
        else if (a.Grip == Grip.Short)
        {
            at = See(9.4, -3.7, 2.9).Lerp(See(weapon == Gid.Sawn ? 9.4 : 10.6, -sight, 0), k); way = Facing(1, .05 * (1 - k), -.07 * (1 - k)); at -= fU * (1.1f * run); way = Along(way, Facing(.75, .55, -.35), run * .7f); at -= way * (kick * .7f); at += fU * (kick * .15f); way = (way + fU * (kick * .11f)).Normalized(); if (lo > 0) { at = at.Lerp(See(8.4, -3, 1.4), ld); way = Along(way, Facing(.8, .42, -.45), ld); } Square(fU + fR * (.3f * ld));
            float j = Math.Max(Ease((k - .3) * 1.8), ld); if (j > .01f) { var hold = weapon == Gid.Sawn && lo <= 0 ? at + way * 2.6f - n * 1.1f - side * .4f : at + side * .75f - way * .1f - n * (.75f + 1.6f * ld * (float)Math.Abs(Math.Sin(loadT * 5))) - side * 1.1f; Arm(m, false, See(6, -9, -4).Lerp(hold, j), Facing(.75, .4, .55), weapon == Gid.Sawn && lo <= 0 ? way : n, .8f, null, .95f, weapon == Gid.Sawn && lo <= 0 ? .85f : .8f); }
        }
        else if (a.Grip == Grip.Throw)
        {
            float go = throwT >= 0 ? Ease(throwT / .2) : 0; if (throwT >= 0) { throwT += dt; if (!threw && throwT > .16) { threw = true; ThrowIt(LetGo(b)); } if (throwT > .42) throwT = -1; }
            at = See(9.4, -3.3, 3.4).Lerp(See(7.6, -1.4, 4.3), Math.Max(k, throwT >= 0 ? 1 : 0)); if (throwT >= 0) at = at.Lerp(See(12.5, -1.2, 1), go); at -= fU * (.8f * run); way = Facing(1, 0, -.15); Square(fU); way = side.Cross(-n).Normalized(); var tip = Along(fU, Facing(-.45, .85, .2), k); n = Along(tip, Facing(.8, .6, 0), go); way = n.Cross(-side).Normalized(); way = side.Cross(-n).Normalized(); arms[weapon].Shown.Visible = shells > 0 && !(throwT >= 0 && threw); armR = Facing(.72, .66, -.2);
            if (shells > 0 && (k > .3f || throwT >= 0) && !threwNow) { var neck = b + at + n * 3.6f + way * .5f; reek.Flame(neck, 2.6f, 4.2f, 1, .3f); if (rnd2.NextDouble() < dt * 14) reek.Smoke(neck + Vector3.Up * 3, Vector3.Up * 22, .8f, 4, .7f, cGrey); }
        }
        else
        {
            // stood up in front of him till it's wanted; then back, across, and round
            double u = swingT / Math.Min(.62, a.Rate); int s = swingSide == 1 ? 1 : -1; var c = Facing(.62, .76, -.2); var rest = See(9, -4.3, 3.4) - fU * (.6f * run); at = rest; way = c; if (u < 1.25)
            {
                var w0 = Facing(-.25, .95, .62 * s); var w1 = Facing(.95, .1, .4 * s); var w2 = Facing(.35, -.3, -.95 * s); var a0 = See(8, -2.4, 2.4 * s + .5); var a1 = See(10.4, -3, .8 * s); var a2 = See(8.6, -4.2, -3 * s);
                if (u < .28) { float q = Ease(u / .28); way = Along(c, w0, q); at = rest.Lerp(a0, q); } else if (u < .5) { float q = (float)((u - .28) / .22); way = Along(w0, w1, q); at = a0.Lerp(a1, q); } else if (u < .72) { float q = (float)((u - .5) / .22); way = Along(w1, w2, q); at = a1.Lerp(a2, q); } else { float q = Ease((u - .72) / .53); way = Along(w2, c, q); at = a2.Lerp(rest, q); } if (!swung && u > .46) { swung = true; Land(); }
            }
            side = fR.Lerp(-fU * s, u < .28 ? Ease(u / .28) : u < .72 ? 1 : u < 1.25 ? 1 - Ease((u - .72) / .53) : 0); n = side.Cross(way).Normalized(); if (n.LengthSquared() < .5f) n = fF; side = way.Cross(n).Normalized(); Arm(m, false, at + way * a.Off.X, Facing(.72, .5, .5), way, .92f); armR = Facing(.62, .2, -.76);
        }
        side = way.Cross(n).Normalized(); n = side.Cross(way).Normalized(); Arm(m, true, a.Grip == Grip.Swing ? at : a.Grip == Grip.Throw ? at - n * .4f : at - way * .55f - n * .45f, armR, a.Grip == Grip.Swing ? way : n, a.Grip == Grip.Swing ? .92f : a.Grip == Grip.Throw ? .62f : .85f, null, a.Grip == Grip.Swing ? 1.1f : a.Grip == Grip.Throw ? 1 : .7f, a.Grip == Grip.Throw ? 1.15f : .5f); gun.Transform = new Transform3D(new Basis(way, n, side), b + at); Works(weapon);
    }
}
