using Godot;
using System;
using System.Collections.Generic;

/// --lou (with --headless --fixed-fps 60): Loucifer, what he does and what can't be done to him. The job itself is --jobs=kindness
/// --lou=face, full or shadow (with --shot): how he looks
public partial class Main
{
    IEnumerator<double> louRun; double louWait; int louBad; void LouIs(string what, bool ok) { GD.Print($"  {what}: {(ok ? "yes" : "NO")}"); if (!ok) louBad++; }
    void LouTest(double dt) { if (!ready || t < .6 || noKeys) return;   /* (not in player 2's turn as well) */  if (args["lou"] is "face" or "full" or "shadow") return; Forgiven(null); louRun ??= LouPlay(); if ((louWait -= dt) > 0) return; if (!louRun.MoveNext()) { GD.Print(louBad == 0 ? "lou: all as it should be" : $"lou: {louBad} WRONG"); GetTree().Quit(); louWait = 1e9; return; } louWait = louRun.Current; }
    void LouLook()
    {
        var g = givers[Lou]; string how = args["lou"]; double a = g.StayFace; if (t < 1) { double b = a + (how == "shadow" ? 1.3 : 0); px = g.StayX + Math.Cos(b) * 34; py = g.StayY + Math.Sin(b) * 34; yaw = pface = b + Math.PI; talk.Clear(); } var w = LouNow(); if (w == null) return; w.Face = a; var f = new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a)); var r = new Vector3(-f.Z, 0, f.X); var head = w.B.Root.Position + w.B.Take()[Rag.Head] * new Vector3(0, 1.63f, 0);
        var (from, at, fov) = how == "face" ? (head + f * 11 + r * 2.5f, head, 32f) : how == "full" ? (head + f * 46 + r * 8 + Vector3.Down * 9, head + Vector3.Down * 13, 42f) : (head + f * 20 + r * 50 + Vector3.Up * 60, head + Vector3.Down * 25 + f * 14, 66f); cam.LookAtFromPosition(from / U, at / U, Vector3.Up); cam.Fov = fov; me.Root.Visible = how != "face" && how != "full";
    }
    IEnumerator<double> LouPlay()
    {
        var g = givers[Lou]; done["pension"] = 1; hour = 13; LouIs("he's made, and he's the only one of him", people.Named(Lou) >= people.Kinds && g.B.Kind == people.Named(Lou)); LouIs($"he's across from the cathedral ({g.StayX:0},{g.StayY:0})", Far(g.StayX, g.StayY, -141378, -8919) < 900 && !feel.Inside(g.StayX, g.StayY, 4) && !feel.Wet(g.StayX, g.StayY, 0));
        void Before(double off, double turn = 0) { double a = g.StayFace + turn; px = g.StayX + Math.Cos(a) * off; py = g.StayY + Math.Sin(a) * off; pvx = pvy = 0; yaw = pface = a + Math.PI; cinit = false; }
        Before(34); yield return 2; LouIs($"he can be talked to (\"{offerNow}\")", offerNow == "Talk to Loucifer"); LouIs($"the street is quiet by him ({louQuiet:0.00})", louQuiet < .3); LouIs("his shadow has horns", louHorns.Visible && louHorns.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly); LouIs("no light in his eyes by day", !louEyes[0].Visible);
        { var was = (Transform3D[])g.B.Take().Clone(); yield return 1.5; var now = g.B.Take(); float most = 0; for (int i = 0; i < 20; i++) most = Math.Max(most, (now[i].Origin - was[i].Origin).Length()); LouIs($"he doesn't stir ({most:0.000})", most < .02f); }
        // round behind him, looking at him, and he's as he was; then looking away
        { yaw += .0; double f0 = g.Face; Before(200, 1.4); yaw = pface + Math.PI; yield return .8; yaw = pface + Math.PI; cinit = false; yield return .2; double off = Math.Abs(CarSim.WrapA(Math.Atan2(py - g.Y, px - g.X) - g.Face)); LouIs($"look away and back, and he's facing ye (turned {Math.Abs(CarSim.WrapA(g.Face - f0)):0.0}, out by {off:0.00})", off < .25); }
        { float l = (float)g.Life; double x = g.X, y = g.Y; Torch(g, 4, true); Fright(px, py, 950, 1); Startle(g, px, py, "gun", 25, 200); Harm(g, 400, Vector3.Right, 200, new(), 0, true); yield return 1; LouIs("nothing hurts him, and nothing frightens him", g.Lit <= 0 && g.Mood == Mood.Calm && g.Rag == null && g.Act == Act.None && Far(g.X, g.Y, x, y) < 2); }
        { Before(300); GetIn(mine); SetCar(mine, px, py, Math.Atan2(g.Y - py, g.X - px)); int n = louSeen; bool hit = false, gone = false; double cx = Math.Cos(mine.Sim.Angle), cy = Math.Sin(mine.Sim.Angle); for (int i = 0; i < 90 && !gone; i++) { mine.Sim.Vx = cx * 330; mine.Sim.Vy = cy * 330; mine.Sim.Speed = 330; hit |= g.Rag != null; gone = !g.B.Root.Visible; yield return .016; } LouIs("drive at him and he isn't there", gone && !hit && louSeen > n); mine.Sim.Speed = mine.Sim.Vx = mine.Sim.Vy = 0; yield return .2; InOut(); Before(900); yield return 8; LouIs("and he's back after", g.B.Root.Visible && Far(g.X, g.Y, g.StayX, g.StayY) < 3 && !louAway); }
        hour = 23; Before(34); yield return 1.5; LouIs("there is after dark", louEyes[0].Visible && Far(louEyes[0].Position.X, louEyes[0].Position.Z, g.X, g.Y) < 6);
        // the pillow, by player 1 and then by player 2. (--lou=NAME in a window: pictures of it)
        {
            string pic = args["lou"] is { Length: > 6 } q_ ? q_ : ""; void Shot(string n) { if (pic != "") GetViewport().GetTexture().GetImage().SavePng($"{pic}-{n}.png"); } hour = 22; done.Remove("kindness"); gardaOff = true;
            foreach (bool two in new[] { false, true })
            {
                string who = two ? "player 2" : "player 1"; VeilDead = false; if (two) { PalStart(3); yield return .5; } Begin(JobOf("kindness")); StepNext(); GoIn("veils", true); yield return .3; StepNext(); talk.Clear(); yield return .3; LouIs($"{who}: at the step with the pillow", run?.Now.Kind == Do.Wait && inRoom?.Id == "veils" && !VeilDead);
                var m = RoomSpot("veils", 0); var off = RoomSpot("veils", 2); void Stand() { if (two) { pal.Px = m.x; pal.Py = m.y; px = off.x; py = off.y; } else { px = m.x; py = m.y; } cinit = false; }
                void Hold(bool on) { if (two) Input.ParseInputEvent(new InputEventJoypadButton { Device = 3, ButtonIndex = JoyButton.DpadRight, Pressed = on }); else Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.E, Keycode = Key.E, Pressed = on }); }
                Stand(); yield return 1; Shot(who + "-before"); LouIs($"{who}: not held, nothing happens", pwK <= 0 && run?.Now.Kind == Do.Wait); Hold(true); yield return 5; Shot(who + "-held"); double k = pwK; LouIs($"{who}: held down, he goes ({k:0.00})", k is > .25 and < .5 && veilDown > .9f); Hold(false); yield return 1.5; LouIs($"{who}: let go, and he comes round ({pwK:0.00})", pwK < k && veilDown < .2f && !VeilDead);
                Hold(true); double w = 0; while (w < 25 && !VeilDead) { yield return .25; w += .25; if (w is 7) Shot(who + "-late"); } Hold(false); LouIs($"{who}: held till he stops ({w:0} s), he's dead", VeilDead && run?.Now.Mark == 1); yield return 2.5; var b = run != null && run.Men.TryGetValue("loucifer", out var l_) ? l_ : null; LouIs("and Loucifer's in the room", b != null && b.B.Root.Visible && Far(b.X, b.Y, px, py) < 90);
                if (pic != "" && b != null) { yaw = pface = Math.Atan2(b.Y - py, b.X - px); pitch = .1; cinit = false; yield return .6; Shot(who + "-after"); }
                if (!two && b != null) { LouIs("facing him", Math.Abs(CarSim.WrapA(Math.Atan2(py - b.Y, px - b.X) - b.Face)) < .3); yaw = pface = Math.Atan2(b.Y - py, b.X - px); cinit = false; yield return .4; } double lx = b?.X ?? 0, ly = b?.Y ?? 0; talk.Clear(); StepNext(); yield return 1; LouIs($"{who}: done and paid", run == null && Did("kindness"));
                if (!two && b != null) { yield return 3; bool still = b.B.Root.Visible && Far(b.X, b.Y, lx, ly) < 1 && b.Mood == Mood.Calm; yaw += Math.PI; pface = yaw; cinit = false; yield return 1; LouIs("looked at, he stays as he was; looked away from, he's gone", still && !folk.Exists(q => q.Who == Lou && q.B.Root.Visible && IsIndoors(q.X, q.Y))); }
                 GoOut(true); if (two) PalEnd(); yield return 1; done.Remove("kindness"); title = null;
            }
            LouIs("and nobody's left holding anything", !pwStep && !pwHands); VeilDead = false;
        }
        // after it's done
        done["kindness"] = 1; LouIs("he's nothing more to ask", Has(Lou) == null); var p = JobPlace("shop"); px = p.x; py = p.y; cinit = false; louNextT = 1; double wait = 0; while (!louAway && wait < 60) { yield return .5; wait += .5; yaw += .15; } LouIs($"he's seen down the road, in St Johnston ({Far(g.X, g.Y, px, py):0} off, after {wait:0} s)", louAway && g.B.Root.Visible && Far(g.X, g.Y, px, py) is > 200 and < 720);
        if (louAway) { var (x, y) = (g.X, g.Y); px = x + 100; py = y; cinit = false; yield return .3; LouIs("and gone when he's gone to", !louAway && !g.B.Root.Visible); } hour = 13; yield return 5; px = givers["nuala"].StayX; LouIs("back by the cathedral", Far(g.StayX, g.StayY, -141120, -8700) < 900);
    }
}
