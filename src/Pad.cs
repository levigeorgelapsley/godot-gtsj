using Godot;
using System;

/// The controller: whichever one was touched last, what its buttons are called, and stopping the game with it. Buttons go by where they are, so Y is the top one: X on a Nintendo pad, triangle on a PlayStation one
public partial class Main
{
    static int pad = -1; static bool byPad; bool paused; string top = "Y", left = "X", bottom = "A", right = "B", view = "Back", start = "Start", rt = "RT", lt = "LT", rb = "RB";
    static double Axis(JoyAxis a) => pad < 0 || deaf ? 0 : Input.GetJoyAxis(pad, a); static bool Btn(JoyButton b) => pad >= 0 && !deaf && Input.IsJoyButtonPressed(pad, b);

    void PadsOn()
    {
        var l = Input.GetConnectedJoypads(); foreach (int d in l) GD.Print($"controller {d}: {Input.GetJoyName(d)}, {(Input.IsJoyKnown(d) ? "known" : "NOT KNOWN to Godot")}"); if (l.Count == 0) GD.Print("no controller"); GC.KeepAlive(l);
        Input.JoyConnectionChanged += (d, on) => { GD.Print($"controller {d} {(on ? "on: " + Input.GetJoyName((int)d) + (Input.IsJoyKnown((int)d) ? ", known" : ", NOT KNOWN to Godot") : "gone")}"); if (!on && d == pad) { pad = -1; if (byPad) paused = true; } };
    }
    public override void _Input(InputEvent e)
    {
        if (PalHears(e)) { GetViewport().SetInputAsHandled(); return; }   // (player 2's: Halves.cs)
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false }) rmb = false;   // (heard here, before anything on the screen can keep it to itself: he'd go on aiming till the next click)
        if (e is InputEventKey or InputEventMouseButton) { byPad = false; return; } bool hit = e is InputEventJoypadButton { Pressed: true } || e is InputEventJoypadMotion m && Math.Abs(m.AxisValue) > .4; if (!hit) return; byPad = true; if (e.Device == pad) return; pad = e.Device; PadNames(pad); GD.Print($"playing with controller {pad}: {Input.GetJoyName(pad)}");
    }
    /// what's written on the buttons of that one
    void PadNames(int d)
    {
        string n = Input.GetJoyName(d).ToLowerInvariant(); bool nin = n.Contains("nintendo") || n.Contains("switch") || n.Contains("pro controller") || n.Contains("joy-con"), ps = n.Contains("ps4") || n.Contains("ps5") || n.Contains("dualsense") || n.Contains("dualshock") || n.Contains("playstation");
        (top, left, bottom, right, view, start, rt, lt, rb, lb) = nin ? ("X", "Y", "B", "A", "Minus", "Plus", "ZR", "ZL", "R", "L") : ps ? ("Triangle", "Square", "Cross", "Circle", "Share", "Options", "R2", "L2", "R1", "L1") : ("Y", "X", "A", "B", "Back", "Start", "RT", "LT", "RB", "LB");
    }
    void PadDown(JoyButton b)
    {
        if (menuOpen) { MenuPad(b); return; } if (LinkPad(b)) return; if (BigPad(b)) return; if (b == JoyButton.Start) { paused = !paused; if (!paused) Input.MouseMode = Input.MouseModeEnum.Captured; return; } if (b == JoyButton.DpadLeft && !noKeys && (paused || car == null)) { TalkWay(); return; } if (paused) { if (CheatPad(b)) return; if (b == JoyButton.DpadRight) { AimWay(); return; } if (!jobBook && UpdatePad(b)) return; if (!jobsOff && BookPad(b)) return; if (b == JoyButton.Back) GetTree().Quit(); return; }
        if (PartsPad(b)) return; if (noKeys && b is not (JoyButton.Y or JoyButton.X or JoyButton.RightStick or JoyButton.LeftStick)) return;   // (the clock, the graphics and the sound are player 1's to change)
        if (b == JoyButton.Y) Climb(); if (b == JoyButton.X) { if (car == null) lmb = true; else Horn(car); } if (b == JoyButton.RightStick) FirstOn(!first); if (b == JoyButton.LeftStick) Summon(); if (b == JoyButton.Back) hour = nightTo > 0.5 ? 13 : 23; if (b == JoyButton.DpadUp) Tier((tier + 1) % 4); if (b == JoyButton.DpadDown) Mute();
    }

    // --pad: every stick and button, sent the way the engine sends them, from a second controller so that finding the right one is tried too
    int padWait, padN, padBad; double padA, padB; void PadTest()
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
            case 402: Is("start again carries on", !paused); Tap(JoyButton.LeftShoulder); padA = t; padB = bigMap.Px; A(JoyAxis.LeftX, 1); break;
            case 412: Is("left shoulder opens the big map, and the game waits", bigOpen && t - padA < .04); Is("left stick moves it", bigMap.Px > padB + 100); A(JoyAxis.LeftX, 0); Tap(JoyButton.A); break;
            case 414: Is("bottom button puts a pin in it", wayOn); Tap(JoyButton.X); break;
            case 416: Is("left button takes it out", !wayOn); Tap(JoyButton.LeftShoulder); break;
            case 420: Is("left shoulder folds it up", !bigOpen && t > padA); px = mine.Sim.X + Math.Sin(mine.Sim.Angle) * 30; py = mine.Sim.Y - Math.Cos(mine.Sim.Angle) * 30; Tap(JoyButton.Y); break;
            // (he goes to the door and climbs in now, Jack.cs: given three seconds to do it)
            case 424: if (car == null && ++padWait < 180) { padN--; break; } Is("top button gets in", car != null); A(JoyAxis.TriggerRight, .5f); break;
            case 438: padA = car?.Sim.Speed ?? 0; Is("right trigger half way drives", padA > 10); A(JoyAxis.TriggerRight, 1); D(JoyButton.B, true); break;
            case 444: Is("right button boosts", car?.Sim.Boosting ?? false); D(JoyButton.B, false); padB = car?.Sim.Angle ?? 0; A(JoyAxis.LeftX, .9f); break;
            case 474: Is("left stick steers right", CarSim.WrapA((car?.Sim.Angle ?? 0) - padB) > .05); A(JoyAxis.LeftX, 0); A(JoyAxis.TriggerRight, 0); padA = Math.Abs(car?.Sim.Speed ?? 0); D(JoyButton.A, true); break;
            case 500: Is("bottom button is the handbrake", Math.Abs(car?.Sim.Speed ?? 999) < padA * .8); D(JoyButton.A, false); A(JoyAxis.TriggerLeft, 1); break;
            case 680: Is("left trigger brakes, then goes back", (car?.Sim.Speed ?? 0) < -5); A(JoyAxis.TriggerLeft, 0); D(JoyButton.A, true); break;
            case 860: D(JoyButton.A, false); Tap(JoyButton.Y); break;
            case 866: Is("top button gets out", car == null && jack is { Step: Go.Out }); GD.Print(padBad == 0 ? "pad: all as it should be" : $"pad: {padBad} WRONG"); GetTree().Quit(); break;
        }
    }
}
