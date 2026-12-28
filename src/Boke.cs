using Godot;
using System;

/// Too much drink: his legs go from under him when he walks, and past that it all comes back up. Three pints for the first, eight for the second; a mug o' tay or time puts it right.
/// --boke, with --headless --fixed-fps 60: tries both, and that he leaves neither behind him sober. Under a minute. --boke=look with --shot: a picture of him at it
public partial class Main
{
    const double Legless = .8, Sick = 2.45, Topped = 3, BokeLong = 3.1; double bokeT = -1, queasyT = 5, tripT = 3; int bokes, tumbles; Blood mess; Gush gush; double gushMs; int gushN; readonly Random drinkDice = new(73);
    double Drinks(double a, double b) => a + (b - a) * drinkDice.NextDouble();
    /// on his own two feet, with nobody else moving him about and nothing open in front of him
    bool OnHisFeet => car == null && !MeDown && liftT < 0 && jack == null && play == null && dimT < 0 && life > 0 && !menuOpen && !bigOpen && !paused;
    static readonly string[] TripSay = { "The ground came up and hit ye", "Who moved the road?", "Ye're grand. Ye're lyin' down, but ye're grand", "Them's not your legs" }, BokeSay = { "There's the curry chip back", "Better out than in", "Ye'll feel the better o' that", "That was a good pint, too" };
    void Reeling(double dt)
    {
        if (bokeT >= 0 && !OnHisFeet) { bokeT = -1; gush.Cut(); } if (drunk < Legless) { tripT = Math.Max(tripT, 3); queasyT = Math.Max(queasyT, 4); return; } Gush.Ready(); if (!OnHisFeet || bokeT >= 0) return;
        if (drunk >= Sick && (queasyT -= dt) < 0) { bokeT = 0; bokes++; queasyT = Drinks(9, 16); Grunt(); return; }
        // (the faster he goes and the more he has in him, the sooner he's over)
        double v = Math.Sqrt(pvx * pvx + pvy * pvy); if (v < 15) return; tripT -= dt * (v > 80 ? 2 : 1) * (drunk >= 1.15 ? 1.5 : 1); if (tripT > 0) return; tripT = Drinks(6, 13); tumbles++; Floor(new Vector3((float)(pvx * .9 + Drinks(-35, 35)), 25, (float)(pvy * .9 + Drinks(-35, 35))), false); Grunt(); Say(One(TripSay, drinkDice));
    }
    /// true while he's bent over at it
    bool Boking(double dt)
    {
        if (bokeT < 0) return false; double was = bokeT; bokeT += dt; if (!OnHisFeet || bokeT >= BokeLong) { bokeT = -1; gush.Cut(); return false; }
        pvx = pvy = 0; aiming = lmb = false; gun.Visible = dot.Visible = false; PadLook(dt); double g = feel.Ground(px, py); me.Show(px, py, g, pface, 0, dt); bool up = Heave(bokeT); float k = Mathf.SmoothStep(0, 1, (float)Math.Clamp(Math.Min(bokeT / .55, (BokeLong - bokeT) / .7), 0, 1)); var f = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); var m = me.Take(); Limbs.Stoop(m, f, k * (up ? 1.2f : 1), k * 2.2f, k * 2); me.Lay(m, px, g, py);
        if (up)
        {
            var at = m[Rag.Head] * new Vector3(.085f, 1.562f, 0) - f * 1.3f;   /* (his mouth, as he was made: Rag.HD is up at his cap) */ if (!Heave(was)) gush.Start(); gush.Pour(px + at.X, g + at.Y, py + at.Z, f + Vector3.Down * .28f, 74, (float)dt);
            if (!Heave(was)) { Synth(Sound.Wave.Band, 420, 130, .5f, .3f, px, py); Synth(Sound.Wave.Saw, 105, 62, .4f, .09f, px, py); mess.Ground(Blood.Pool, px + f.X * 15, py + f.Z * 15, 1.3f, Drinks(0, 6), 1, 200, 3.5f, 3, big: true); if (bokeT < 1.2) Say(One(BokeSay, drinkDice)); else { drunk = Math.Max(0, drunk - .4); life = Math.Max(Math.Min(life, 10), life - 4); } }
        }
        return true;
    }
    // twice, with a breath between
    static bool Heave(double q) => q is > .75 and < 1.2 or > 1.75 and < 2.2;

    void BokeLook() { double a = pface + 1.2; var at = new Vector3((float)px, (float)feel.Ground(px, py) + 13, (float)py); cam.LookAtFromPosition((at + new Vector3((float)Math.Cos(a) * 36, 3, (float)Math.Sin(a) * 36)) / U, at / U, Vector3.Up); cam.Fov = 45; if (flash == null) { flash = new SpotLight3D { SpotRange = 60, SpotAngle = 50, LightEnergy = 9, SpotAttenuation = .6f, ShadowEnabled = true }; cam.AddChild(flash); flash.Position = new Vector3(.12f, .1f, 0); } } SpotLight3D flash;
    int dkN, dkBad; double dkFrom; void DkIs(string what, bool ok, string how) { GD.Print($"  {what}: {(ok ? "yes" : "NO")} ({how})"); if (!ok) dkBad++; }
    void DrunkTest()
    {
        if (args["boke"] == "look") { if (dkN++ == 0) { (px, py) = Open(); drunk = 1.5; bokeT = 0; } return; }
        int f = dkN++; life = Math.Max(life, 60); if (f == 0) foreach (var c in cars) c.Sim.X += 3000;   // (nobody's to run him over while he's at it)
        void Walk() { if (OnHisFeet && bokeT < 0) { pvx = Math.Cos(pface) * 58; pvy = Math.Sin(pface) * 58; } }
        if (f < 900) { drunk = .6; Walk(); } if (f == 899) DkIs("two pints: on his feet, and it stays down", tumbles == 0 && bokes == 0, $"{tumbles} falls, {bokes} times sick in 15 s");
        if (f is >= 900 and < 2100) { drunk = f < 1500 ? 1 : 2.3; Walk(); } if (f == 2099) DkIs("three, and then seven: he falls, and isn't sick", tumbles is > 0 and < 6 && bokes == 0, $"{tumbles} falls, {bokes} times sick in 20 s");
        if (f == 2100) { drunk = 0; tumbles = 0; } if (f == 2400) { drunk = 0; for (int i = 0; i < 7; i++) Sup(0, .34, ""); double seven = drunk; Sup(0, .34, ""); DkIs("seven pints stay down and the eighth doesn't", seven < Sick && drunk > Sick + .2, $"{seven:0.00} and {drunk:0.00}, sick from {Sick:0.00}"); drunk = 0; } if (f == 2500) { DkIs("up again after it", !MeDown, $"down {MeDown}"); drunk = dkFrom = 2.7; queasyT = .5; }
        if (f == 2590) DkIs("eight: bent over, and there's some of it in the air", bokeT > 0 && mess.Flying > 0 && gush.Flying > 5 && gush.Corners > 3000, $"{bokeT:0.0} s into it, {gush.Corners / 3} faces of stream, {gush.Flying} bits in it, {mess.Flying} drops"); if (f == 2760) DkIs("done, some on the ground, and the soberer for it", bokeT < 0 && bokes == 1 && mess.Live > 1 && gush.Flying == 0 && drunk < dkFrom - .35, $"{mess.Live} splashes, drunk {drunk:0.00}");
        if (f == 2761) { drunk = 1.5; bokeT = .2; GetIn(mine); } if (f == 2765) { DkIs("into the car half way through: it stops", car != null && bokeT < 0, $"{bokeT:0.0}"); InOut(); drunk = tumbles = bokes = 0; }
        if (f is > 2765 and < 3400) Walk(); if (f == 3400) { DkIs("sober: neither", tumbles == 0 && bokes == 0 && !float.IsNaN((float)px), $"{tumbles} falls, {bokes} times sick"); GD.Print($"  the stream takes {gushMs / Math.Max(1, gushN):0.00} ms a frame while it's in the air"); GD.Print(dkBad == 0 ? "boke: all as it should be" : $"boke: {dkBad} WRONG"); GetTree().Quit(); }
    }
}
