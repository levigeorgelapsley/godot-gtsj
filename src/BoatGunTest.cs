using Godot;
using System;
using System.Collections.Generic;

/// --boatguns: a man on the bank, and Dezzie out on the water with one gun after another. --boatguns=FOLDER for pictures (in a window)
public partial class Main
{
    IEnumerator<int> bgRun; int bgWait, bgBad; void BoatGunTest() { if (!ready || t < 1) return; stars = 0; life = 100; if (bgWait-- > 0) return; bgRun ??= BoatGuns(); if (bgRun.MoveNext()) { bgWait = bgRun.Current; return; } GD.Print(bgBad == 0 ? "boatguns: all as it should be" : $"boatguns: {bgBad} WRONG"); GetTree().Quit(); }
    IEnumerator<int> BoatGuns()
    {
        string dir = args["boatguns"]; void Is(string s, bool ok) { GD.Print($"  {s}: {(ok ? "yes" : "NO")}"); if (!ok) bgBad++; } async void Pic(string n) { if (dir is "" or "1" or "true") return; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{dir}/{n}.png"); }
        gardaOff = true; foreach (int i in RoundThem) if (i != Gid.Fists) { GiveGun(arms[i].Id, 0); loaded[i] = arms[i].Clip; spare[i] = arms[i].Most; }
        var j = jetties[0]; double ca = Math.Cos(j.a), sa = Math.Sin(j.a); var w = folk.Find(q => q.Law == null && q.In == null && q.Ex == null && !Young(q)); var others = folk.FindAll(q => q != w && q.Law == null); foreach (var o in others) { o.B.Root.Visible = false; o.X = o.Y = 1e7; }
        void Stand() { if (w.Rag != null || w.Mood == Mood.Dead) Mended(w); w.B.Root.Visible = true; w.X = j.x - ca * 26; w.Y = j.y - sa * 26; w.Mood = Mood.Calm; w.Life = 100; w.Speed = 0; } void Aim() { var (a, h) = OffAim(Chest(w)); yaw += a; if (first) gaze = Math.Clamp(gaze - h, -1.4, 1.35); else pitch = Math.Clamp(pitch - h, -.5, .9); lookT = t; }
        void Put(Craft c, double turn) { c.X = j.x + ca * 260; c.Y = j.y + sa * 260; c.A = j.a + Math.PI + turn; c.V = c.Vx = c.Vy = 0; if (boat == c) { px = c.X; py = c.Y; } foreach (var o in craft) if (o != c && Far(o.X, o.Y, c.X, c.Y) < 90) { o.X = o.HomeX; o.Y = o.HomeY; } if (boat != c) { boat = null; swims = false; px = c.X; py = c.Y; Board(c); } }
        var B = craft.Find(c => c.Nets && Far(c.HomeX, c.HomeY, j.x, j.y) < 400) ?? craft[0]; var S = craft.Find(c => c.Ski && Far(c.HomeX, c.HomeY, j.x, j.y) < 400) ?? craft[1];
        foreach (var (c, gun_, turn) in new[] { (B, Gid.Pistol, 0.0), (B, Gid.Smg, 1.4), (B, Gid.Rifle, 2.6), (B, Gid.Pump, -.7), (S, Gid.Revolver, .5), (S, Gid.Smg, 2.8) })
        {
            Stand(); Put(c, turn); weapon = gun_; shells = Now.Clip; loadT = 0; fireT = -9; yield return 3; int f0 = fired; rmb = true; for (int i = 0; i < 40; i++) { Stand(); Aim(); yield return 0; } bool up = gun.Visible && aiming && gun.GlobalPosition.DistanceTo(c.Root.GlobalPosition) < 40f; Pic($"{(c.Ski ? "ski" : "boat")}-{arms[gun_].Id}"); yield return 1; double s0 = heat; int went = 0; Stand(); for (int i = 0; i < 150 && w.Life >= 100 && w.Mood != Mood.Dead; i++) { if (i > 0 && w.Mood != Mood.Dead && w.Rag == null) { double l = w.Life; Stand(); w.Life = l; } Aim(); if (i % 25 == 0) lmb = true; yield return 0; } went = fired - f0; Is($"{c.Said}, {arms[gun_].Name}, turned {turn:0.0}: it's up, and the man on the bank is hit ({went} fired, life {w.Life:0})", up && went > 0 && (w.Life < 100 || w.Mood == Mood.Dead)); rmb = false; yield return 20;
        }
        // on the go, and steering while he's at it
        Put(B, Math.PI); weapon = Gid.Smg; shells = 30; loadT = 0; FmKey(Key.W, true); yield return 60; double a0 = B.A; int f1 = fired; FmKey(Key.D, true); forced = true; lmb = true; yield return 90; Is($"he can drive it and fire at once ({fired - f1} gone, {B.V:0} going, {(B.A - a0) * 57.3:0} degrees round)", fired - f1 > 10 && B.V > 60 && Math.Abs(B.A - a0) > .2); FmKey(Key.W, false); FmKey(Key.D, false); forced = false; trigOn = false; for (int i = 0; i < 240 && gun.Visible; i++) yield return 0; yield return 30; Is("and puts it away again, with his hands on the wheel", !gun.Visible && boat == B && Math.Abs(boatTurn) < .1);
        // the scope
        Put(B, 0); Stand(); weapon = Gid.Hunting; shells = Now.Clip; loadT = 0; rmb = true; for (int i = 0; i < 60; i++) { Stand(); if (scopeK < .5) Aim(); yield return 0; } Is($"the deer rifle's scope works, from over the water ({cam.Position.Y * U - B.Z:0} up)", scopeK > .5 && cam.Position.Y * U > B.Z + 12); Pic("scope"); yield return 1; rmb = false; yield return 20; Is("and he comes out of it", scopeK < .5 && me.Root.Visible);
        // out of his own eyes
        FirstOn(true); weapon = Gid.Pistol; shells = Now.Clip; rmb = true; for (int i = 0; i < 40; i++) { Stand(); Aim(); yield return 0; } Pic("first"); yield return 1; w.Life = 100; int f2 = fired; lmb = true; yield return 20; Is("from his own eyes as well", fired > f2 && boat == B); rmb = false; yield return 120; Pic("first-wheel"); FirstOn(false); yield return 5;
        // a controller: RB fires, and doesn't get the wheel of guns up
        void D(JoyButton b, bool on) => Input.ParseInputEvent(new InputEventJoypadButton { Device = 3, ButtonIndex = b, Pressed = on }); weapon = Gid.Smg; shells = 30; int f3 = fired; D(JoyButton.RightShoulder, true); yield return 40; Is($"RB fires ({fired - f3})", fired - f3 > 3 && !wheelOpen); D(JoyButton.RightShoulder, false); byPad = false; yield return 10;
        // what he can't
        Put(S, 0); weapon = Gid.Rifle; shells = Now.Clip; lmb = true; yield return 3; Is($"on the jet ski he takes one for the one hand ({arms[weapon].Name})", Now.Window); yield return 200;
        var R = craft.Find(c => c.Row != null); boat = null; px = R.X; py = R.Y; Board(R); weapon = Gid.Pistol; shells = Now.Clip; int f4 = fired; rmb = true; yield return 5; lmb = true; yield return 40; Is("in the rowing boat he doesn't fire, nor have a gun out", fired == f4 && !gun.Visible); rmb = false;
        // off it, and it's as it was
        Put(B, 0); weapon = Gid.Pistol; rmb = true; yield return 20; Ashore(); yield return 40; int f5 = fired; rmb = true; lmb = true; yield return 30; Pic("swim"); yield return 1; GD.Print($"    in the water: swims {swims}, depth {Depth(px, py, out _):0}, fired {fired - f5}"); Is("and he can't fire in the water", fired == f5); Is("over the side with it out: it's away", swims && !gun.Visible && scopeK < .5); rmb = false; Put(B, 0); rmb = true; yield return 20; Lift(); yield return 30; Is("lifted with it out: it's away", !gun.Visible); rmb = false; for (int i = 0; i < 1200 && liftT >= 0; i++) yield return 0; yield return 60; Is("and he's off the boat", boat == null && !swims);
    }
}
