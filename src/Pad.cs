using Godot;
using System;

/// The controller: whichever one was touched last, what its buttons are called, and stopping the game with it. Buttons go by where they are, so Y is the top one: X on a Nintendo pad, triangle on a PlayStation one
public partial class Main
{
    static int pad = -1; static bool byPad; bool paused; string top = "Y", left = "X", bottom = "A", right = "B", view = "Back", start = "Start", rt = "RT", lt = "LT", rb = "RB";
    static double Axis(JoyAxis a) => pad < 0 ? 0 : Input.GetJoyAxis(pad, a); static bool Btn(JoyButton b) => pad >= 0 && Input.IsJoyButtonPressed(pad, b);

    void PadsOn()
    {
        var l = Input.GetConnectedJoypads(); foreach (int d in l) GD.Print($"controller {d}: {Input.GetJoyName(d)}, {(Input.IsJoyKnown(d) ? "known" : "NOT KNOWN to Godot")}"); if (l.Count == 0) GD.Print("no controller"); GC.KeepAlive(l);
        Input.JoyConnectionChanged += (d, on) => { GD.Print($"controller {d} {(on ? "on: " + Input.GetJoyName((int)d) + (Input.IsJoyKnown((int)d) ? ", known" : ", NOT KNOWN to Godot") : "gone")}"); if (!on && d == pad) { pad = -1; if (byPad) paused = true; } };
    }
    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey or InputEventMouseButton) { byPad = false; return; } bool hit = e is InputEventJoypadButton { Pressed: true } || e is InputEventJoypadMotion m && Math.Abs(m.AxisValue) > .4; if (!hit) return; byPad = true; if (e.Device == pad) return; pad = e.Device;
        string n = Input.GetJoyName(pad).ToLowerInvariant(); bool nin = n.Contains("nintendo") || n.Contains("switch") || n.Contains("pro controller") || n.Contains("joy-con"), ps = n.Contains("ps4") || n.Contains("ps5") || n.Contains("dualsense") || n.Contains("dualshock") || n.Contains("playstation");
        (top, left, bottom, right, view, start, rt, lt, rb) = nin ? ("X", "Y", "B", "A", "Minus", "Plus", "ZR", "ZL", "R") : ps ? ("Triangle", "Square", "Cross", "Circle", "Share", "Options", "R2", "L2", "R1") : ("Y", "X", "A", "B", "Back", "Start", "RT", "LT", "RB"); GD.Print($"playing with controller {pad}: {n}");
    }
    void PadDown(JoyButton b)
    {
        if (b == JoyButton.Start) { paused = !paused; return; } if (paused) { if (b == JoyButton.Back) GetTree().Quit(); return; }
        if (b == JoyButton.Y) InOut(); if (b == JoyButton.RightShoulder && car == null) Change(); if (b == JoyButton.X) { if (car == null) lmb = true; else Horn(car); } if (b == JoyButton.B && car == null && weapon == 1 && shells < 2 && loadT <= 0) loadT = 1.5; if (b == JoyButton.RightStick) FirstOn(!first); if (b == JoyButton.Back) hour = nightTo > 0.5 ? 13 : 23; if (b == JoyButton.DpadUp) Tier((tier + 1) % 4); if (b == JoyButton.DpadDown) Mute();
    }
    string Hint() => !byPad ? car != null ? "W A S D: drive     Space: handbrake     Shift: boost     F: get out     H: horn     V: view     N: day / night     G: graphics     M: sound" : "F: get in a car     Shift: run     Click: hit     Q: the gun     Right click: aim     V: view     G: graphics"
        : car != null ? $"{rt}: go     {lt}: brake, back     {bottom}: handbrake     {right}: boost     {left}: horn     {top}: get out     {start}: stop, controls" : $"{top}: get in a car     {bottom}: run     {rt} or {left}: hit, fire     {rb}: the gun     {lt}: aim     {start}: stop, controls";
    string Stopped() => $"STOPPED\n\n{start}: carry on\n{view}: quit the game\n\nLeft stick: walk, steer\nRight stick: look about; press it for his own eyes\n{top}: in and out of a car (slow down first)\n{rt}: drive; on foot, hit or fire\n{lt}: brake and reverse; on foot, aim\n{bottom}: handbrake; on foot, run\n{right}: boost; on foot, load the gun\n{rb}: fists or shotgun\n{view}: day or night\n{left}: horn; on foot, hit or fire\nUp on the cross: graphics, {Tiers[tier]} now\nDown on the cross: sound, {(soundOff ? "off" : "on")} now";

    // --pad: every stick and button, sent the way the engine sends them, from a second controller so that finding the right one is tried too
    int padN, padBad; double padA, padB; void PadTest()
    {
        void A(JoyAxis a, float v) => Input.ParseInputEvent(new InputEventJoypadMotion { Device = 3, Axis = a, AxisValue = v }); void D(JoyButton b, bool on) => Input.ParseInputEvent(new InputEventJoypadButton { Device = 3, ButtonIndex = b, Pressed = on }); void Tap(JoyButton b) { D(b, true); D(b, false); } void Is(string what, bool ok) { GD.Print($"  {what}: {(ok ? "yes" : "NO")}"); if (!ok) padBad++; } double V() => Math.Sqrt(pvx * pvx + pvy * pvy);
        switch (padN++)
        {
            case 10: padA = px; padB = py; A(JoyAxis.LeftY, -1); break;
            case 60: Is("left stick walks", V() is > 40 and < 70 && pad == 3); D(JoyButton.A, true); break;
            case 110: Is("bottom button runs", V() > 90); D(JoyButton.A, false); A(JoyAxis.LeftY, 0); break;
            case 150: Is("let go, he stops", V() < 2); padA = yaw; A(JoyAxis.RightX, 1); break;
            case 180: Is("right stick turns", yaw - padA > .8); A(JoyAxis.RightX, 0); Tap(JoyButton.X); break;
            case 184: Is("left button hits", swingT < .2); Tap(JoyButton.RightShoulder); break;
            case 188: Is("right shoulder brings out the gun", weapon == 1); A(JoyAxis.TriggerLeft, 1); break;
            case 210: Is("left trigger aims", aiming && aimK > .8); A(JoyAxis.TriggerRight, 1); break;
            case 214: Is("right trigger fires, once", shells == 1); break;
            case 244: Is("and not again till it's let go", shells == 1); A(JoyAxis.TriggerRight, 0); Tap(JoyButton.B); break;
            case 248: Is("right button loads", loadT > 0); break;
            case 350: Is("loaded", shells == 2); A(JoyAxis.TriggerLeft, 0); Tap(JoyButton.RightShoulder); break;
            case 356: Is("lowered and put away", weapon == 0 && !aiming); Tap(JoyButton.RightStick); break;
            case 360: Is("right stick pressed is his own eyes", first); Tap(JoyButton.RightStick); break;
            case 364: Is("and back", !first); padA = tier; Tap(JoyButton.DpadUp); break;
            case 368: Is("up on the cross changes the graphics", tier == ((int)padA + 1) % 4); Tier((int)padA); padA = nightTo; Tap(JoyButton.Back); break;
            case 374: Is("back is day or night", nightTo != padA); Tap(JoyButton.Start); break;
            case 380: Is("start stops the game", paused); padA = t; break;
            case 400: if (args.TryGetValue("card", out var f)) GetViewport().GetTexture().GetImage().SavePng(f); Is("and nothing moves", t == padA); Tap(JoyButton.Start); break;
            case 404: Is("start again carries on", !paused && t > padA); px = mine.Sim.X + Math.Sin(mine.Sim.Angle) * 30; py = mine.Sim.Y - Math.Cos(mine.Sim.Angle) * 30; Tap(JoyButton.Y); break;
            case 408: Is("top button gets in", car != null); A(JoyAxis.TriggerRight, .5f); break;
            case 438: padA = car?.Sim.Speed ?? 0; Is("right trigger half way drives", padA > 10); A(JoyAxis.TriggerRight, 1); D(JoyButton.B, true); break;
            case 444: Is("right button boosts", car?.Sim.Boosting ?? false); D(JoyButton.B, false); padB = car?.Sim.Angle ?? 0; A(JoyAxis.LeftX, .9f); break;
            case 474: Is("left stick steers right", CarSim.WrapA((car?.Sim.Angle ?? 0) - padB) > .05); A(JoyAxis.LeftX, 0); A(JoyAxis.TriggerRight, 0); padA = Math.Abs(car?.Sim.Speed ?? 0); D(JoyButton.A, true); break;
            case 500: Is("bottom button is the handbrake", Math.Abs(car?.Sim.Speed ?? 999) < padA * .8); D(JoyButton.A, false); A(JoyAxis.TriggerLeft, 1); break;
            case 680: Is("left trigger brakes, then goes back", (car?.Sim.Speed ?? 0) < -5); A(JoyAxis.TriggerLeft, 0); D(JoyButton.A, true); break;
            case 860: D(JoyButton.A, false); Tap(JoyButton.Y); break;
            case 866: Is("top button gets out", car == null); GD.Print(padBad == 0 ? "pad: all as it should be" : $"pad: {padBad} WRONG"); GetTree().Quit(); break;
        }
    }
}
