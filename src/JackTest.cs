using Godot;
using System;
using System.Collections.Generic;

/// --jack, with --headless --fixed-fps 60: in and out of cars, on foot to the door and over the seat. About a minute.
/// --jack=empty, out, haul or dead: only that one, looked at from close by (--round=2 which side, --far=70, --up=30), for a picture with --shot and --after. It begins at frame 60
public partial class Main
{
    int jkN = -1, jkCase, jkBad, jkCrimes, jkOut; double jkT, jkMost, jkHeat, jkX, jkY, jkDone; Car jkC; string jkWhy = ""; bool jkIn; Vector3? jkBody; float jkBodyMost;
    void JackIs(string what, bool ok, string more = "") { GD.Print($"  {what}: {(ok ? "yes" : "NO")}{(more == "" ? "" : " (" + more + ")")}"); if (!ok) jkBad++; }
    static void PressF() { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.F, Keycode = Key.F, Pressed = on }); }
    static void HoldKey(Key k, bool on) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on });
    // an empty car of that sort on open ground by him, and nothing else about
    Car JackCar(string sort) { if (car != null) { car.Sim.Speed = 0; InOut(); } JackStop(); foreach (var o in cars) if (Far(o.Sim.X, o.Sim.Y, px, py) < 700) { o.Sim.X += 1500; } var c = kinds[sort].Make(root, feel, new Color(.35f, .02f, .03f)); c.Kept = true; Add(c); var (x, y) = JackField(); c.Sim.X = x; c.Sim.Y = y; c.Sim.Angle = .4; c.Show(.016, night); return c; }
    (double x, double y)? jkField; (double x, double y) JackField() => jkField ??= Open();
    void JackAt(Car c, double lx, double ly) { (px, py) = OnCar(c.Sim, lx, ly); pface = yaw = Math.Atan2(c.Sim.Y - py, c.Sim.X - px); pvx = pvy = 0; cinit = false; jkX = px; jkY = py; jkMost = 0; jkIn = false; jkDone = -1; jkT = 0; }
    void JackNext() { if (jkC != null && jkC != mine && jkC.Kept) { if (car == jkC) { car.Sim.Speed = 0; InOut(); JackStop(); } Clear(jkC, true); jkC.Root.Visible = false; cars.Remove(jkC); sims.Remove(jkC.Sim); } HoldKey(Key.W, false); HoldKey(Key.S, false); jkN = -1; jkCase++; life = 100; }
    void JackTest(double dt)
    {
        string how = args["jack"]; if (how is not ("" or "1" or "true")) { JackShow(how); return; } int f = ++jkN; jkT += dt; if (f > 1 && jkCase < 90) { double d = Far(px, py, jkX, jkY); if (car == null && d > jkMost) jkMost = d; } jkX = px; jkY = py; if (jkDone < 0 && car != null && car == jkC) jkDone = jkT;
        string[] sorts = { "polo", "van", "tractor", "subaru" };
        switch (jkCase)
        {
            case 0: case 1: case 2: case 3:   // each sort, from the wrong side of it, from behind it and from right beside it; and out
                if (f == 0) { gardaOff = true; jkC = JackCar(sorts[jkCase]); var at = jkCase switch { 0 => (4, -46), 1 => (-58, 6), 2 => (0, 40), _ => (-10, 30) }; JackAt(jkC, at.Item1, at.Item2); }
                if (f == 2) PressF(); if (f == 5) JackIs($"{sorts[jkCase]}: he goes to it, and isn't in it yet", jack != null && car == null); if (car == jkC && !jkIn) { jkIn = true; JackIs("  he's in it", true, $"after {jkT - 2 / 60.0:0.00} s, the most he moved in a frame {jkMost:0.0}"); JackIs("  not too long, and no jumping", jkT < 2.9 && jkMost < 8); jkN = 200; f = 200; } if (f == 190) { JackIs("  he's in it", false, jack == null ? "stopped" : jack.Step + ""); JackNext(); return; }
                if (f == 204) JackIs("  he can be seen at the wheel, and nowhere else", jkC.SeatOf(0) is { Me: true, At: not null } && !me.Root.Visible && jack == null); if (f == 230) { PressF(); } if (f == 233) { JackIs("  out: his own man from the start", car == null && jack != null && me.Root.Visible); jkMost = 0; } if (f == 275) { var (lx, ly) = OffCar(jkC.Sim, px, py); JackIs("  out, on his feet beside it", jack == null && Math.Abs(ly) > jkC.Sim.Wid / 2 + 3 && jkMost < 8 && jkC.SeatOf(0) == null, $"{Math.Abs(ly) - jkC.Sim.Wid / 2:0.0} from it"); JackNext(); } break;
            case 4:   // thinks better of it: the button, then the stick
                if (f == 0) { jkC = JackCar("micra"); JackAt(jkC, 0, -50); } if (f == 2) PressF(); if (f == 10) { JackIs("on his way", jack != null); PressF(); } if (f == 13) JackIs("F again: he stops", jack == null && car == null && me.Root.Visible); if (f == 20) { JackAt(jkC, -32, -50); PressF(); } if (f == 23) HoldKey(Key.S, true); if (f == 57) { JackIs("pulled away with the stick: he stops", jack == null && car == null && Far(px, py, jkC.Sim.X, jkC.Sim.Y) > 40, $"{jack?.Step} {Far(px, py, jkC.Sim.X, jkC.Sim.Y):0}"); HoldKey(Key.S, false); }
                if (f == 60) { JackAt(jkC, -6, 34); PressF(); } if (f == 80) HoldKey(Key.S, true); if (f == 170) { JackIs("but with his hand on the door already, he goes on in", car == jkC); HoldKey(Key.S, false); JackNext(); } break;
            case 5:   // floored half way in; lifted at the door; the car goes up in flames
                if (f == 0) { jkC = JackCar("polo"); JackAt(jkC, -8, 30); } if (f == 2) PressF(); if (f > 4 && f < 100 && jack?.Step == Go.In && jack.T > .25) { Floor(new Vector3(0, 40, 0)); JackIs("floored half way in: he's lying outside it", jack == null && car == null && meRag != null && me.Root.Visible); jkN = 100; } if (f == 99) JackIs("floored half way in", false); if (f == 320) { JackIs("and up again, and not in it", meRag == null && car == null && me.Root.Visible); JackAt(jkC, -8, 30); PressF(); }
                if (f == 330) { JackIs("at the door", jack != null); Lift(); JackIs("lifted at the door", jack == null && liftT >= 0 && me.Root.Visible); liftT = -1; black.Visible = false; bannerAt = -99; } if (f == 340) { JackAt(jkC, -8, 30); PressF(); } if (f == 350) { JackIs("at it again", jack != null); CarShot(jkC, jkC.Root.Position, 200, false); } if (f == 354) { JackIs("it goes on fire: he leaves go of it", jack == null && car == null && me.Root.Visible); JackNext(); } break;
            default: JackIs("he's left standing", car == null && jack == null && jackM == null && me.Root.Visible); GD.Print(jkBad == 0 ? "jack: all as it should be" : $"jack: {jkBad} WRONG"); GetTree().Quit(); jkCase = 99; break;
        }
    }
    void JackShow(string how)
    {
        if (how == "sides") { if (jkN++ > 20) { jkClock += Math.Min(.033, GetProcessDeltaTime()); var all = new[] { "polo", "micra", "subaru", "van", "tractor" }; int i = jkShot; if (i < 5 && jkOut == i) { gardaOff = true; if (i == 0) { var n = traffic.ND[Road(px, py)]; jkField = (n.X, n.Y); } if (jkC != null) { jkC.Root.Visible = false; cars.Remove(jkC); sims.Remove(jkC.Sim); } jkC = JackCar(all[i]); jkOut++; JackAt(jkC, 0, 300); jkClock = 0; } } return; }
        int f = ++jkN; if (f == 0) { gardaOff = true; { var n = traffic.ND[Road(px, py)]; var m = traffic.ND[n.To[0]]; jkField = ((n.X + m.X) / 2, (n.Y + m.Y) / 2); } jkC = JackCar(args.GetValueOrDefault("sort", "polo")); JackAt(jkC, -12, args.ContainsKey("left") ? -34 : 34); if (how is "haul" or "dead") { Seat(jkC, 0, args.TryGetValue("who", out var w) ? NamedKind(w) : NamedKind("man")).Dead = how == "dead"; } } if (f == 60) { if (how == "out") { GetIn(jkC); } else Climb(); } if (f == 66 && how == "out") Climb(); if (f > 60 && args.ContainsKey("say")) GD.Print($"{f}: {(jack == null ? "-" : jack.Step + $" {jack.T:0.00}")}{(car != null ? " in it" : "")}");
    }
    // --strip=.2,.5,1.1: those moments of it (seconds after it begins), three across on the one sheet
    int jkShot; double jkClock; Image jkSheet;
    void Strip(double clock, double[] at)
    {
        shotAt = 9999; if (jkShot >= at.Length || clock < at[jkShot]) return; var im = GetViewport().GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); int w = im.GetWidth(), h = im.GetHeight(); im = im.GetRegion(new Rect2I(w / 6, h / 6, w * 2 / 3, h * 2 / 3)); im.Resize(640, 360, Image.Interpolation.Lanczos); jkSheet ??= Image.CreateEmpty(1920, 360 * ((at.Length + 2) / 3), false, Image.Format.Rgb8); jkSheet.BlitRect(im, new Rect2I(0, 0, 640, 360), new Vector2I(jkShot % 3 * 640, jkShot / 3 * 360)); if (++jkShot == at.Length) { jkSheet.SavePng(args["shot"]); GetTree().Quit(); }
    }
    double[] StripAt() => Array.ConvertAll(args["strip"].Split(','), v => double.Parse(v, System.Globalization.CultureInfo.InvariantCulture));
    void JackLook()
    {
        if (jkC == null || !args.TryGetValue("jack", out var how) || how is "" or "1" or "true") return; double N(string k, double d) => args.TryGetValue(k, out var v) ? double.Parse(v, System.Globalization.CultureInfo.InvariantCulture) : d; double a = jkC.Sim.Angle + N("round", 1.9), far = N("far", 75); var (x, y) = OnCar(jkC.Sim, N("on", -4), N("side", 14)); var at = new Vector3((float)x, (float)feel.Ground(x, y) + 13, (float)y); cam.LookAtFromPosition((at + new Vector3((float)(Math.Cos(a) * far), (float)N("up", 16), (float)(Math.Sin(a) * far))) / U, at / U, Vector3.Up); cam.Fov = (float)N("fov", 45); grass.Visible = false; if (args.ContainsKey("strip")) shotAt = 9999; if (args.ContainsKey("strip") && jkN >= 60) { Strip(jkClock, how == "sides" ? new[] { .2, .2, .2, .2, .2 } : StripAt()); jkClock += Math.Min(.033, GetProcessDeltaTime()); }
    }
}
