using Godot;
using System;
using System.Linq;

/// Help with aiming for a thumb on a stick, and the word that gets him every gun there is.
/// Left trigger: the aim swings onto the nearest one he can see, whoever's at him before anybody else, then stays with them a wee bit and the stick goes slower over them. A mouse gets none of it. Right on the cross while the game's stopped turns it off, and that's kept
public partial class Main
{
    bool aimHelp = true, helpWas; Walker helpOn; double helpPull, helpSee, helpA; string AimIs => aimHelp ? "Aim help: on" : "Aim help: off";
    void AimMake() => keeps["aim"] = (() => aimHelp ? "on" : "off", s => aimHelp = s != "off");
    void AimWay() { aimHelp = !aimHelp; At("tick", Him().x, Him().y, .5f, 1.3f); stopCard.QueueRedraw(); }

    Vector3 Chest(Walker w) => Base(w) + (w.Rag?.Mid ?? Vector3.Up * 16);
    /// how far round and how far up from the middle of the screen that is, in radians
    (double a, double h) OffAim(Vector3 at) { var d = at - cam.GlobalPosition * U; var z = -cam.GlobalTransform.Basis.Z; return (CarSim.WrapA(Math.Atan2(d.Z, d.X) - Math.Atan2(z.Z, z.X)), Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) - Math.Atan2(z.Y, Math.Sqrt(z.X * z.X + z.Z * z.Z))); }
    bool AtHim(Walker w) => w.Mood == Mood.Fight || w.Foe != null || w.Law != null && stars > 0;
    /// can he see them from where he's standing? (Houses, walls, trees and cars are in the way; other people aren't)
    bool Sees(Walker w) { var from = new Vector3((float)px, (float)feel.Ground(px, py) + 24, (float)py); var d = Chest(w) - from; float l = d.Length(); return l < 1 || Cast(from, d / l, l, null, false).Far > l - 8; }
    /// the best one to aim at, no further than that from the middle
    Walker ToAimAt(double wide)
    {
        double reach = Math.Min(Now.Reach, 900); return folk.Where(w => w.B.Root.Visible && w.Mood != Mood.Dead && Far(w.X, w.Y, px, py) is var d && d > 14 && d < reach).Select(w => { var (a, h) = OffAim(Chest(w)); return (w, off: Math.Sqrt(a * a + h * h)); }).Where(q => q.off < wide).OrderBy(q => q.off * (AtHim(q.w) ? .4 : q.w.Stays ? 2 : 1)).Select(q => q.w).Take(6).FirstOrDefault(Sees);
    }
    /// before the stick turns him: lx, ly, how far it's pushed
    void HelpAim(ref double lx, ref double ly, double dt)
    {
        if (!aimHelp || !byPad || !aiming || scopeK > .5 || inRoom != null || aimAt != null || wheelOpen) { helpOn = null; helpWas = false; return; }
        var was = helpOn; helpSee -= dt; helpPull -= dt; double push = Math.Sqrt(lx * lx + ly * ly);
        if (!helpWas) { helpWas = true; helpOn = ToAimAt(.34); helpPull = .45; helpSee = .2; } else if (helpOn != null && (helpOn.Mood == Mood.Dead || !helpOn.B.Root.Visible)) helpOn = null; else if (helpSee < 0 && helpPull < 0) { helpSee = .2; helpOn = ToAimAt(.1); }
        if (helpOn == null) return; var c = Chest(helpOn); var (a, h) = OffAim(c); double off = Math.Sqrt(a * a + h * h), round = Math.Atan2(c.Z - py, c.X - px), went = was == helpOn ? CarSim.WrapA(round - helpA) : 0; helpA = round; double k = 0;
        if (push > .6) helpPull = 0; if (helpPull > 0) k = 1 - Math.Exp(-12 * dt); else if (off < .1) { if (push < .15) k = 1 - Math.Exp(-2.5 * dt); else { lx *= .55; ly *= .55; } if (push < .9) yaw += went * .8; } else return;
        yaw += a * k; if (first) gaze = Math.Clamp(gaze - h * k, -1.4, 1.35); else pitch = Math.Clamp(pitch - h * k, -.5, .9);
    }

    // ---------------------------------------------------------------- the word
    /// typed while the game's stopped; or up, up, down, down, left shoulder, right shoulder
    static readonly Key[] spuds = { Key.S, Key.P, Key.U, Key.D, Key.S }; static readonly JoyButton[] spudsPad = { JoyButton.DpadUp, JoyButton.DpadUp, JoyButton.DpadDown, JoyButton.DpadDown, JoyButton.LeftShoulder, JoyButton.RightShoulder };
    readonly System.Collections.Generic.List<Key> typed = new(); readonly System.Collections.Generic.List<JoyButton> pressed = new();
    bool CheatKey(Key k) { typed.Add(k); if (typed.Count > spuds.Length) typed.RemoveAt(0); if (!typed.SequenceEqual(spuds)) return false; AllGuns(); return true; }
    bool CheatPad(JoyButton b) { pressed.Add(b); if (pressed.Count > spudsPad.Length) pressed.RemoveAt(0); if (!pressed.SequenceEqual(spudsPad)) return false; AllGuns(); return true; }
    /// what he has in his pockets never runs down: he still has to load
    bool endless; void Endless() { if (endless) for (int i = 1; i < Gid.All; i++) if (has[i] && arms[i].Clip > 0) spare[i] = arms[i].Most; }
    void AllGuns()
    {
        typed.Clear(); pressed.Clear(); endless = true; foreach (int i in RoundThem) if (i != Gid.Fists) { var a = arms[i]; GiveGun(a.Id, 0); loaded[i] = a.Clip; spare[i] = a.Most; } loadT = 0;
        paused = jobBook = false; if (!args.ContainsKey("aim")) Input.MouseMode = Input.MouseModeEnum.Captured; Click(700, .03, .2f); Click(1100, .12, .2f); Say("Every gun in the county. Ye never got them from me");
    }

    // ---------------------------------------------------------------- --aim: all of it tried, with a made-up controller
    int amN, amStep, amBad; double amA, amB; Walker amW, amO, amP; Vector3 amAt, amBt;
    void AimTest()
    {
        if (!ready) return; int f = amN++; void Is(string what, bool ok, string more = "") { GD.Print($"  {what}: {(ok ? "yes" : "NO")} {more}"); if (!ok) amBad++; } void Next() { amN = 0; amStep++; }
        void A(JoyAxis a, float v) => Input.ParseInputEvent(new InputEventJoypadMotion { Device = 3, Axis = a, AxisValue = v }); void Tap(JoyButton b) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventJoypadButton { Device = 3, ButtonIndex = b, Pressed = on }); } void Type(Key k) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on }); }
        void Bare() { endless = false; for (int i = 1; i < Gid.All; i++) { has[i] = false; loaded[i] = spare[i] = 0; } weapon = 0; } bool Full() => RoundThem.All(i => i == Gid.Fists || has[i] && loaded[i] == arms[i].Clip && spare[i] == arms[i].Most);
        Vector3 Spot(double turn, double far) => new((float)(px + Math.Cos(yaw + turn) * far), 0, (float)(py + Math.Sin(yaw + turn) * far)); double Off(Walker w) { var (a, h) = OffAim(Chest(w)); return Math.Sqrt(a * a + h * h); }
        void Stand(Walker w, Vector3 at, Mood m = Mood.Calm) { if (w.Rag != null || w.Mood == Mood.Dead) Mended(w); w.B.Root.Visible = true; w.X = at.X; w.Y = at.Z; w.Mood = m; w.T = 9; w.Life = 100; }
        void Clear() { folk.RemoveAll(w => w != amW && w != amP); if (amO == null && amP != null) amP.X = amP.Y = 1e7; stars = 0; life = 100; if (amW != null && amStep < 13) Stand(amW, amAt); if (amO != null) Stand(amO, amBt, Mood.Fight); }
        if (amStep > 4) { Clear(); weapon = Gid.Pistol; shells = Now.Clip; loadT = 0; }
        switch (amStep)
        {
            case 0: if (f == 5) { Bare(); paused = true; } if (f is >= 10 and < 15) Type(new[] { Key.S, Key.P, Key.U, Key.S, Key.D }[f - 10]); if (f == 20) { Is("the wrong word does nothing", paused && !has[Gid.Pistol]); Next(); } break;
            case 1: if (f < 5) Type(spuds[f]); if (f == 12) { Is("the right one gets him every gun, and full", Full() && !paused, saying); Bare(); Next(); } break;
            case 2: if (f < 5) Type(spuds[f]); if (f == 12) { Is("and not while he's playing", !has[Gid.Pistol]); paused = true; Next(); } break;
            case 3: if (f < 6) Tap(spudsPad[f]); if (f == 14) { Is("the same off a controller", Full() && endless && !paused); weapon = Gid.Pistol; shells = 0; Load(true); } if (f == 20) Is("he still has to load", loadT > 0 && shells == 0); if (f == 110) { Is("and what he has never runs down", shells == Now.Clip && spare[weapon] == Now.Most, $"{shells} in it, {spare[weapon]} more"); var (get, set) = keeps["endless"]; string s = get(); endless = false; string no = get(); set(s); Is("and that's kept", s == "yes" && no == "no" && endless); endless = false; paused = true; Next(); } break;
            case 4: if (f == 3) Tap(JoyButton.DpadRight); if (f == 8) { Is("right on the cross turns the help off, and it's kept", !aimHelp && keeps["aim"].get() == "off" && paused); Tap(JoyButton.DpadRight); } if (f == 14) { Is("and on again", aimHelp); paused = false; hour = 13; amW = folk.First(w => w.Law == null && !w.Stays && w.Foe == null); amO = null; amP = folk.First(w => w != amW && w.Law == null && !w.Stays && w.Foe == null); amP.X = amP.Y = 1e7; for (int i = 0; i < 72; i++) { bool clear = Enumerable.Range(-6, 13).All(q => { var p = Spot(q * .06, 170); var o = new Vector3((float)px, (float)feel.Ground(px, py) + 24, (float)py); var to = new Vector3(p.X, (float)feel.Ground(p.X, p.Z) + 16, p.Z) - o; return Cast(o, to.Normalized(), to.Length(), null, false).Far > to.Length() - 8; }); if (clear) { Is("  (somewhere open to stand)", true); break; } yaw += Math.Tau / 72; } amA = yaw; amAt = Spot(.2, 150); Next(); } break;
            case 5: if (f == 40) amB = Off(amW); if (f == 41) A(JoyAxis.TriggerLeft, 1); if (f == 100) { Is("the left trigger swings onto somebody", aiming && Off(amW) < .02, $"{amB:0.000} to {Off(amW):0.000}, seen {Sees(amW)}, on {(helpOn == amW ? "him" : helpOn == null ? "nobody" : "another")}, off {OffAim(Chest(amW))}, {Far(amW.X, amW.Y, amAt.X, amAt.Z):0.0} from his spot"); Next(); } break;
            case 6: { double w = f * 40 / 60.0; amAt += new Vector3((float)-Math.Sin(amA), 0, (float)Math.Cos(amA)) * (f < 60 ? -.66f : .0f); if (f == 60) { Is("and goes along wi' him when he walks", Off(amW) < .06, $"{Off(amW):0.000}"); amB = yaw; A(JoyAxis.RightX, 1); } if (f == 100) { Is("the stick can still leave him", yaw - amB > .6, $"{yaw - amB:0.00}"); A(JoyAxis.RightX, 0); A(JoyAxis.TriggerLeft, 0); Next(); } break; }
            case 7: if (f == 1) { yaw = amA; amAt = Spot(.14, 150); amO = amP; amBt = Spot(-.10, 150); } if (f == 40) A(JoyAxis.TriggerLeft, 1); if (f == 70) { Is("whoever's at him comes first", helpOn == amO && Off(amO) < .03, $"{Off(amO):0.000}, the other {Off(amW):0.000}, on {(helpOn == amO ? "him" : helpOn == amW ? "the other" : "nobody")}, aiming {aiming}, down {MeDown}, seen {Sees(amO)}, {amO.Mood}, {Far(px, py, amO.X, amO.Y):0} away"); A(JoyAxis.TriggerLeft, 0); amO.X = amO.Y = 1e7; amO.Mood = Mood.Calm; amO = null; Next(); } break;
            case 8: if (f == 1) { yaw = amA; amAt = Spot(.2, 150); aimHelp = false; } if (f == 40) { amB = yaw; A(JoyAxis.TriggerLeft, 1); } if (f == 80) { Is("turned off, it leaves him be", aiming && Math.Abs(yaw - amB) < 1e-6); aimHelp = true; A(JoyAxis.TriggerLeft, 0); Next(); } break;
            case 9: if (f == 40) { amB = yaw; Type(Key.F12); rmb = true; } if (f == 80) { Is("a mouse gets none of it", aiming && !byPad && Math.Abs(yaw - amB) < 1e-6); rmb = false; Next(); } break;
            case 10: if (f == 1) { bool got = false; for (int r = 120; r < 700 && !got; r += 30) for (int i = 0; i < 72 && !got; i++) { yaw = i * Math.Tau / 72; amAt = Spot(.1, r); amW.X = amAt.X; amW.Y = amAt.Z; got = !Open(px, py, amAt.X, amAt.Z) && !feel.Inside(amAt.X, amAt.Z, 9) && !Sees(amW); } Is("  (there's a house to stand behind)", got); } if (f == 40) { amB = yaw; A(JoyAxis.TriggerLeft, 1); } if (f == 80) { Is("nor does it find anybody behind a house", aiming && helpOn == null && Math.Abs(yaw - amB) < 1e-6); A(JoyAxis.TriggerLeft, 0); FirstOn(true); yaw = amA; gaze = .1; amAt = Spot(.2, 150); Next(); } break;
            case 11: if (f == 40) A(JoyAxis.TriggerLeft, 1); if (f == 100) { Is("the same through his own eyes", Off(amW) < .02, $"{Off(amW):0.000}"); Next(); } break;
            case 12: if (f == 1) { FirstOn(false); A(JoyAxis.TriggerLeft, 0); yaw = amA; pitch = .2; amAt = Spot(.12, 150); } if (f == 40) A(JoyAxis.TriggerLeft, 1); if (f == 80) { amStep = 13; amN = 0; amB = amW.Life; A(JoyAxis.TriggerRight, 1); } break;
            case 13: if (f == 20) { Is("and a shot from it hits him", amW.Life < amB || amW.Mood == Mood.Dead, $"{amB:0} to {amW.Life:0}"); A(JoyAxis.TriggerRight, 0); A(JoyAxis.TriggerLeft, 0); Next(); } break;
            default: GD.Print(amBad == 0 ? "aim: all as it should be" : $"aim: {amBad} WRONG"); GetTree().Quit(); break;
        }
    }
}
