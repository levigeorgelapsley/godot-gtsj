using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// The big map (Tab, or the left shoulder): the game waits while it's open. A click puts a pin in it, and the way there by road is drawn on both maps
public partial class Main
{
    bool bigOpen, dragging; Piece bigBack, bigMarks, bigFrame; Control bigWell; double dragged, bigZoom = .03; string lb = "LB"; Vector2 mouseAt; bool wayOn, wayAsked; double wayX, wayY, wayOff; Task<List<int>> wayJob; Vector2[] wayP; float[] wayRun; int wayI; float wayDone = -1;
    const double BigMost = .3; double BigLeast => page.Y / map.All.Size.Y * .92;

    void BigMake(Func<Action<Piece>, Control, Piece> P)
    {
        north = P(p => { p.Pic("north", 0, 0, 15); }, face); bigWell = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false }; front.AddChild(bigWell); bigBack = P(p => p.DrawRect(new Rect2(-4, -4, page.X + 8, page.Y + 8), new Color("5a5139")), bigWell); bigMap = new MapView(map, world, true); bigWell.AddChild(bigMap); bigMarks = P(BigMarks, bigWell); bigFrame = P(BigFrame, bigWell);
    }
    void BigOpen(bool on)
    {
        if (on == bigOpen) return; bigOpen = on; bigWell.Visible = on; dragging = false; if (on) { BigHome(); bigZoom = Math.Clamp(bigZoom, BigLeast, BigMost); mouseAt = page / 2; } if (!noKeys && !args.ContainsKey("shot") && !args.ContainsKey("pad")) Input.MouseMode = on ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured; bigFrame.QueueRedraw(); bigBack.QueueRedraw(); bigMarks.QueueRedraw();
    }
    void BigZoom(double by, Vector2 at) { var (x, y) = bigMap.From(at); bigZoom = Math.Clamp(bigZoom * by, BigLeast, BigMost); bigMap.Zoom = bigZoom; var (u, v) = bigMap.From(at); bigMap.Px += x - u; bigMap.Py += y - v; }
    void BigKey(InputEvent e)
    {
        if (e is InputEventMouseMotion m) { mouseAt = m.Position / scale; if (dragging) { dragged += m.Relative.Length(); bigMap.Px -= m.Relative.X / scale / bigZoom; bigMap.Py -= m.Relative.Y / scale / bigZoom; } return; }
        if (e is InputEventMouseButton b) { mouseAt = b.Position / scale; if (b.ButtonIndex == MouseButton.WheelUp && b.Pressed) BigZoom(1.25, mouseAt); if (b.ButtonIndex == MouseButton.WheelDown && b.Pressed) BigZoom(.8, mouseAt); if (b.ButtonIndex == MouseButton.Left) { if (b.Pressed) { dragging = true; dragged = 0; } else { if (dragging && dragged < 8) { var (x, y) = bigMap.From(mouseAt); Mark(x, y); } dragging = false; } } if (b.ButtonIndex == MouseButton.Right && b.Pressed) Unmark(); return; }
        if (e is InputEventKey { Pressed: true, Echo: false } k) switch (k.PhysicalKeycode) { case Key.Tab: case Key.Escape: BigOpen(false); break; case Key.Enter: case Key.KpEnter: Mark(bigMap.Px, bigMap.Py); break; case Key.Delete: case Key.Backspace: Unmark(); break; case Key.Space: BigHome(); break; case Key.F: BigTaxi(); break; }
        if (e is InputEventJoypadButton { Pressed: true } j) PadDown(j.ButtonIndex);
    }
    void BigHome() => (bigMap.Px, bigMap.Py) = Street();
    /// the controller's buttons while it's open, and the one that opens it. True: that was for the map
    bool BigPad(JoyButton b)
    {
        if (!bigOpen) { if (b != JoyButton.LeftShoulder || paused || !ready) return false; BigOpen(true); return true; }
        if (b is JoyButton.LeftShoulder or JoyButton.B or JoyButton.Back or JoyButton.Start) BigOpen(false); if (b == JoyButton.A) Mark(bigMap.Px, bigMap.Py); if (b == JoyButton.X) Unmark(); if (b == JoyButton.Y) BigHome(); if (b == JoyButton.RightShoulder) { if (noKeys) { BigOpen(false); Say("It's player 1 that rings the taxis"); } else BigTaxi(); } return true;
    }
    bool padWas; void BigShow(double dt)
    {
        if (!bigOpen) return; double go = 900 * dt / bigZoom, x = (K(Key.D) || K(Key.Right) ? 1 : 0) - (K(Key.A) || K(Key.Left) ? 1 : 0) + Curve(Axis(JoyAxis.LeftX), .18, 1.5) + Curve(Axis(JoyAxis.RightX), .18, 1.5), y = (K(Key.S) || K(Key.Down) ? 1 : 0) - (K(Key.W) || K(Key.Up) ? 1 : 0) + Curve(Axis(JoyAxis.LeftY), .18, 1.5) + Curve(Axis(JoyAxis.RightY), .18, 1.5), z = (K(Key.Equal) || K(Key.KpAdd) ? 1 : 0) - (K(Key.Minus) || K(Key.KpSubtract) ? 1 : 0) + Axis(JoyAxis.TriggerRight) - Axis(JoyAxis.TriggerLeft);
        bigMap.Px += x * go; bigMap.Py += y * go; if (Math.Abs(z) > .06) BigZoom(Math.Exp(z * dt * 1.8), page / 2); double w = page.X / 2 / bigZoom, h = page.Y / 2 / bigZoom; var a = map.All; double Hold(double v, double lo, double hi, double half) => hi - lo < half * 2 ? (lo + hi) / 2 : Math.Clamp(v, lo + half * .7, hi - half * .7); bigMap.Px = Hold(bigMap.Px, a.Position.X, a.End.X, w); bigMap.Py = Hold(bigMap.Py, a.Position.Y, a.End.Y, h);
        bigMap.Middle = page / 2; bigMap.Zoom = bigZoom; bigMap.Show(page.Length() / 2, scale * dots, Vector3.Zero); bigMarks.Say(HashCode.Combine((long)(bigMap.Px * bigZoom * 4), (long)(bigMap.Py * bigZoom * 4), bigZoom, wayOn, wayX, wayY, blink, HashCode.Combine(byPad, jobMarks.Count, goalPin, mates.Count > 0 ? (int)(ui * 8) : 0))); if (byPad != padWas) { padWas = byPad; bigFrame.QueueRedraw(); } bigFrame.Say((long)(bigZoom * 1e6));
    }
    void BigMarks(Piece p)
    {
        // the river's own name, on the water; then the towns, the big ones bigger
        var blue = new Color("2b6d96"); if (bigZoom > .013) foreach (var (x, y, lie) in Foyle()) { p.DrawSetTransform(bigMap.On(x, y), lie); p.Text(Piece.Slim, "R i v e r   F o y l e", 0, 8, (int)Math.Clamp(500 * bigZoom + 10, 16, 40), blue, .5f); } p.DrawSetTransform(Vector2.Zero);
        var (hx, hy) = Street(); foreach (var n in feel.Towns) { var q = bigMap.On(n.X, n.Y); if (q.X < -300 || q.Y < -100 || q.X > page.X + 300 || q.Y > page.Y + 100) continue; int z = (int)Math.Clamp((n.R > 9000 ? 40 : n.R > 6000 ? 32 : 24) * (.75 + bigZoom * 5), 18, 56); q.Y -= (float)Math.Min(60, n.R * bigZoom * .5) + 6; p.Text(n.R > 6000 ? Piece.Bold : Piece.Bold, n.Name, q.X, q.Y, z, Stamp.Ink, .5f, Math.Max(6, z / 4), new Color(1, .98f, .9f, .92f)); if (bigZoom > .045) p.Text(Piece.Plain, n.Tag, q.X, q.Y + z * .85f, (int)(z * .62f), new Color("4b4332"), .5f, 6, new Color(1, .98f, .9f, .92f)); }
        BigBorder(p); foreach (var s in spots) { int i = Array.IndexOf(Stamp.Kinds, s.Kind); if (i < 0) continue; var q = bigMap.On(s.X, s.Y); if (q.X < 0 || q.Y < 0 || q.X > page.X || q.Y > page.Y) continue; p.Pic(PlacePic[i], q.X, q.Y, bigZoom > .02 ? 19 : 11); if (bigZoom > .1) p.Text(Piece.Bold, s.Name, q.X, q.Y + 38, 19, Stamp.Ink, .5f, 6, new Color(1, .98f, .9f, .92f)); }
        { var g = JobPlace("garage"); var q = bigMap.On(g.x, g.y); if (q.X > 0 && q.Y > 0 && q.X < page.X && q.Y < page.Y && bigZoom > .02) { p.Plate(new Rect2(q.X - 21, q.Y - 14, 42, 28), Stamp.Ink, 7, 2, Stamp.Whin); p.Text(Piece.Bold, "CARS", q.X, q.Y + 6, 16, Stamp.Whin, .5f); if (bigZoom > .1) p.Text(Piece.Bold, "HUGHIE'S", q.X, q.Y + 38, 19, Stamp.Ink, .5f, 6, new Color(1, .98f, .9f, .92f)); } }
        if (tuneOn) { var (gx, gy) = TuneAt(20, 0); var q = bigMap.On(gx, gy); if (q.X > 0 && q.Y > 0 && q.X < page.X && q.Y < page.Y && bigZoom > .02) { p.Plate(new Rect2(q.X - 24, q.Y - 14, 48, 28), new Color("a3161a"), 7, 2, Stamp.Whin); p.Text(Piece.Bold, "PARTS", q.X, q.Y + 6, 16, Stamp.Whin, .5f); if (bigZoom > .1) p.Text(Piece.Bold, TuneName, q.X, q.Y + 38, 19, Stamp.Ink, .5f, 6, new Color(1, .98f, .9f, .92f)); } }
        if (car != mine) { var q = bigMap.On(mine.Sim.X, mine.Sim.Y); p.Pic("car", q.X, q.Y, 19); } if (stars > 0) { int g = 0; foreach (var c in Chasers()) { var q = bigMap.On(c.x, c.y); p.Pic(blink ^ (g++ % 2 == 0) ? "blue" : "red", q.X, q.Y, c.car ? 14 : 11); } } var h = bigMap.On(hx, hy); p.DrawSetTransform(h, (float)((car?.Sim.Angle ?? pface) + Math.PI / 2)); p.Pic("him", 0, 0, 25); p.DrawSetTransform(Vector2.Zero);
        LinkBig(p); BigJobs(p); if (pal != null) { var q = bigMap.On(pal.Car?.Sim.X ?? pal.Px, pal.Car?.Sim.Y ?? pal.Py); p.Pic("mate", q.X, q.Y, 19); } if (wayOn) { var q = bigMap.On(wayX, wayY); p.Pic("pin", q.X, q.Y - 26, 31); if (wayP != null) { string s = $"{Math.Max(0, wayRun[^1] - Math.Max(0, wayDone)) / 7500:0.0} km"; float w = Piece.Wide(Piece.Bold, s, 22) + 22; p.Plate(new Rect2(q.X + 24, q.Y - 52, w, 34), Stamp.Ink, 7); p.Text(Piece.Bold, s, q.X + 35, q.Y - 27, 22, Stamp.Cream); } }
        if (byPad) { var c = page / 2; foreach (var (k, w) in new[] { (Stamp.Cream, 7f), (Stamp.Ink, 3f) }) foreach (var d in new Vector2[] { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) }) p.DrawLine(c + d * 9, c + d * 26, k, w, true); }
    }
    void BigFrame(Piece p)
    {
        float W = page.X, H = page.Y; foreach (var (r, c) in new[] { (new Rect2(0, 0, W, 26), Stamp.Ink), (new Rect2(0, 0, 26, H), Stamp.Ink), (new Rect2(W - 26, 0, 26, H), Stamp.Ink), (new Rect2(0, H - 78, W, 78), Stamp.Ink) }) p.DrawRect(r, c); p.DrawRect(new Rect2(26, 26, W - 52, H - 104), Stamp.Cream, false, 3);
        // the cover's corner, with its title
        float wide = Math.Max(430, Piece.Wide(Piece.Plain, "Letterkenny to Derry, and down to Lifford", 24) + 46); p.Plate(new Rect2(26, 26, wide, 112), Stamp.Green, 0); p.DrawRect(new Rect2(26, 26, wide, 112), Stamp.Cream, false, 3); p.Text(Piece.Tight, "THE FOYLE VALLEY", 48, 82, 54, Colors.White); p.Text(Piece.Plain, "Letterkenny to Derry, and down to Lifford", 49, 116, 24, Stamp.Whin);
        // so far to so long
        double km = 1; foreach (double k in new[] { .1, .2, .5, 1, 2, 5 }) if (k * 7500 * bigZoom < 260) km = k; float l = (float)(km * 7500 * bigZoom), x = W - 60 - l, y = H - 112; p.Plate(new Rect2(x - 20, y - 42, l + 40, 62), new Color(Stamp.Cream, .94f), 8, 2, Stamp.Ink); p.DrawRect(new Rect2(x, y, l, 8), Stamp.Ink); p.DrawRect(new Rect2(x + l / 2, y + 2, l / 2 - 2, 4), Stamp.Cream); p.Text(Piece.Bold, km < 1 ? $"{km * 1000:0} m" : $"{km:0} km", x + l / 2, y - 12, 22, Stamp.Ink, .5f);
        x = 48; y = H - 38; var row = new List<(string k, string s)>(); void K(string k, string s) => row.Add((k, s)); if (byPad) { K("L stick", "Move"); K($"{lt}  {rt}", "Out and in"); K(bottom, "Put a pin in it"); K(left, "Take it out"); K(top, "Where am I?"); K(rb, "Taxi"); K(lb, "Fold it up"); } else { K("Drag", "Move"); K("Wheel", "In and out"); K("Click", "Put a pin in it"); K("Right click", "Take it out"); K("Space", "Where am I?"); K("F", "Taxi"); K("Tab", "Fold it up"); }
        float all = 58; foreach (var (k, s) in row) all += Math.Max(38, Piece.Wide(Piece.Bold, k, 22) + 21) + 50 + Piece.Wide(Piece.Bold, s, 24); float q = Math.Min(1, W / all); foreach (var (k, s) in row) { x += p.Key(k, x, y, 38 * q) + 12 * q; x += p.Text(Piece.Bold, s, x, y + 9 * q, (int)(24 * q), Stamp.Cream) + 38 * q; }   // (all smaller, if it would go off the side)
    }
    List<(double, double, float)> foyle; List<(double, double, float)> Foyle()
    {
        if (foyle != null) return foyle; foyle = new(); (double at, double wide) Mid(double y) { double best = 0, at = 0, from = double.NaN; for (double x = Feel.X0; x < map.All.End.X; x += 100) { bool wet = feel.Water(x, y, out _) < 0; if (wet && double.IsNaN(from)) from = x; if (!wet && !double.IsNaN(from)) { if (x - from > best) { best = x - from; at = (x + from) / 2; } from = double.NaN; } } return (at, best); }
        foreach (double y in new[] { -44000.0, -30000, -16000, 0, 12000, 28000, 45000, 60000, 75000 }) { var m = Mid(y); var a = Mid(y - 1500); var b = Mid(y + 1500); if (m.wide < 900 || Math.Abs(a.at - b.at) > 9000) continue; double lie = Math.Atan2(3000, b.at - a.at); if (lie > Math.PI / 2) lie -= Math.PI; foyle.Add((m.at, y, (float)lie)); } return foyle;
    }

    // ---- the pin, and the way to it
    void Mark(double x, double y) { wayX = x; wayY = y; wayOn = true; wayP = null; bigMap.Way(null); mini.Way(null); wayAsked = true; wayI = 0; bigMarks.QueueRedraw(); }
    void Unmark() { wayOn = wayAsked = false; wayP = null; bigMap.Way(null); mini.Way(null); }
    double noX, noY;   // (where he was when there was no way to be had: asked again once he has gone a bit)
    void Guide(double x, double y, double dt)
    {
        if (!wayOn) return; if (!goalPin && Math.Abs(wayX - x) < 200 && Math.Abs(wayY - y) < 200 && !bigOpen) { Unmark(); Note("There ye are now"); return; }
        if (wayAsked && wayJob == null) { wayAsked = false; double tx = wayX, ty = wayY; wayJob = Task.Run(() => { var w0 = System.Diagnostics.Stopwatch.StartNew(); try { var w = traffic.Route(Near(x, y, 5), Near(tx, ty, 5)); return w.Count > 1 ? w : traffic.Route(Near(x, y, 2), Near(tx, ty, 2)); } finally { GD.Print($"a way to the pin, {w0.ElapsedMilliseconds} ms on another thread"); } }); }
        if (wayJob is { IsCompleted: true }) { var l = wayJob.IsCompletedSuccessfully ? wayJob.Result : new(); wayJob = null; if (wayAsked) return; if (l.Count < 2) { wayP = null; bigMap.Way(null); mini.Way(null); bigMarks.QueueRedraw(); noX = x; noY = y; return; } wayP = new Vector2[l.Count]; wayRun = new float[l.Count]; var pen = new MapData.Pen(); for (int i = 0; i < l.Count; i++) { var n = traffic.ND[l[i]]; wayP[i] = new((float)n.X, (float)n.Y); if (i == 0) continue; float d = wayP[i].DistanceTo(wayP[i - 1]); pen.Line(wayP[i - 1].X, wayP[i - 1].Y, wayP[i].X, wayP[i].Y, 12, Colors.White, false, wayRun[i - 1]); wayRun[i] = wayRun[i - 1] + d; } var m = pen.Mesh(); bigMap.Way(m); mini.Way(m); wayI = 0; wayDone = -1; wayOff = 0; bigMarks.QueueRedraw(); }
        if (wayP == null) { if (!wayAsked && wayJob == null && !bigOpen && Math.Abs(x - noX) + Math.Abs(y - noY) > 500) wayAsked = true; return; } var at = new Vector2((float)x, (float)y); float best = 1e18f, run = 0; int b = wayI; for (int i = Math.Max(0, wayI - 3); i < Math.Min(wayP.Length - 1, wayI + 40); i++) { var s = wayP[i + 1] - wayP[i]; float k = Math.Clamp((at - wayP[i]).Dot(s) / Math.Max(1, s.LengthSquared()), 0, 1), d = (at - wayP[i] - s * k).LengthSquared(); if (d < best) { best = d; b = i; run = wayRun[i] + s.Length() * k; } } wayI = b;
        if (Math.Abs(run - wayDone) > 6) { wayDone = run; mini.Passed(run); bigMap.Passed(run); } wayOff = best > 500 * 500 ? wayOff + dt : 0; if (wayOff > 2.5 && !bigOpen) { wayOff = -6; wayAsked = true; }
    }
}

/// --hudkeys, with --headless --fixed-fps 60: the keys and mouse of the display, pressed the way the engine presses them, and the way to a pin followed, left and come to the end of
public partial class Main
{
    bool? hkHeld; int hkN, hkBad; double hkA, hkB; void HudKeys()
    {
        void Is(string what, bool ok) { GD.Print($"  {what}: {(ok ? "yes" : "NO")}"); if (!ok) hkBad++; } void Press(Key k) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on }); } Vector2 z = GetViewport().GetFinalTransform().Scale; void Mouse(MouseButton b, Vector2 at, bool on) => Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = b, Position = at * scale * z, GlobalPosition = at * scale * z, Pressed = on }); void Move(Vector2 at, Vector2 by) => Input.ParseInputEvent(new InputEventMouseMotion { Position = at * scale * z, GlobalPosition = at * scale * z, Relative = by * scale * z, ButtonMask = MouseButtonMask.Left });
        void Go(int i) { px = wayP[i].X; py = wayP[i].Y; cinit = false; } switch (hkN++)
        {
            case 30: Is("the keys are shown at the start", keyCard.Visible); Press(Key.F1); break;
            case 33: Is("F1 hides them", !keyCard.Visible); Press(Key.F1); break;
            case 36: Is("and shows them", keyCard.Visible); Press(Key.F1); Press(Key.Tab); hkA = t; break;
            case 40: Is("Tab opens the map, and the game waits", bigOpen && t - hkA < .04); hkA = bigZoom; Mouse(MouseButton.WheelUp, page / 2, true); break;
            case 43: Is("the wheel brings it nearer", bigZoom > hkA * 1.2); hkA = bigMap.Px; Mouse(MouseButton.Left, page / 2, true); break;
            case 44: Move(page / 2 + new Vector2(100, 0), new(100, 0)); break;
            case 45: Mouse(MouseButton.Left, page / 2 + new Vector2(100, 0), false); break;
            case 48: Is("dragging moves it, as far as the mouse went", Math.Abs((hkA - bigMap.Px) * bigZoom - 100) < 3); Is("and leaves no pin", !wayOn); { var p = bigMap.On(-6350, 4545); Mouse(MouseButton.Left, p, true); Mouse(MouseButton.Left, p, false); } break;
            case 51: Is("a click puts a pin where it was clicked", wayOn && Math.Abs(wayX + 6350) < 30 && Math.Abs(wayY - 4545) < 30); hkA = Time.GetTicksMsec(); break;
            case 110: if (wayP == null) { hkN--; if (Time.GetTicksMsec() - hkA > 10000) { Is("a way there is found", false); GetTree().Quit(); } break; } Is($"a way there is found ({wayP.Length} points, {wayRun[^1] / 7500:0.0} km)", wayRun[^1] > 6000); Press(Key.Tab); break;
            case 114: Is("Tab folds it up", !bigOpen); Go(wayP.Length / 3); break;
            case 120: Is("the way behind him goes", wayDone > wayRun[wayP.Length / 3] - 700 && wayDone < wayRun[wayP.Length / 3] + 700); hkB = wayRun[^1]; StandBy(17077, -31507); cinit = false; break;
            case 419: if ((wayAsked || wayJob != null) && Time.GetTicksMsec() - hkA < 60000) hkN--; break;   // (worked out on another thread, in its own time)
            case 420: Is($"well off it, a new way is worked out (off {wayOff:0.0}, was {hkB:0}, now {wayRun?[^1]:0}, starts {(wayP == null ? -1 : wayP[0].DistanceTo(new Vector2((float)px, (float)py))):0} from him)", wayP != null && Math.Abs(wayRun[^1] - hkB) > 1 && wayP[0].DistanceTo(new Vector2((float)px, (float)py)) < 1500); px = wayX; py = wayY; break;
            case 426: Is("there, the pin comes out", !wayOn); hkHeld = true; Press(Key.Escape); hkA = t; break;
            case 429: Is("Escape stops the game and lets the mouse go", paused); hkHeld = false; Press(Key.F); break;
            case 432: Is("F does nothing while it is stopped", car == null && t - hkA < .06); Mouse(MouseButton.Left, page / 2, true); Mouse(MouseButton.Left, page / 2, false); break;
            case 435: Is("a click carries on, and hits nobody", !paused && swingT > 1); hkHeld = true; Press(Key.Escape); break;
            case 438: hkHeld = false; GD.Print(hkBad == 0 ? "hudkeys: all as it should be, if it now quits by Escape" : $"hudkeys: {hkBad} WRONG"); Press(Key.Escape); break;
            case 444: GD.Print("hudkeys: WRONG, Escape again did not quit"); GetTree().Quit(); break;
        }
    }
}
