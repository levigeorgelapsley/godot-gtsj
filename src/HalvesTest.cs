using Godot;
using System;
using System.Collections.Generic;

/// --halves (with --headless --fixed-fps 60): the screen split the way a player would, with a pretend second controller, and then that each of them only does what his own hands say, that player 2 can walk, drive, ride along and is kept near, and that it's all put back after.
/// It says nothing about how it looks, or how fast it goes: that has to be played
public partial class Main
{
    IEnumerator<int> haT; int haWait, haBad;
    void HalvesTest()
    {
        if (!ready || t < .5) return; haT ??= HalvesGo(); if (haWait-- > 0) return; if (haT.MoveNext()) { haWait = haT.Current; return; } GD.Print(haBad == 0 ? "split screen: all as it should be" : $"split screen: {haBad} WRONG"); args.Remove("halves"); GetTree().Quit(haBad == 0 ? 0 : 1);
    }
    void HaIs(string s, bool ok, string more = "") { GD.Print($"  {s}: {(ok ? "yes" : "NO")}{(more == "" ? "" : $" ({more})")}"); if (!ok) haBad++; }
    IEnumerator<int> HalvesGo()
    {
        const int his = 3, other = 5; gardaOff = true;
        void Press(Key k, bool on) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on }); void Hit(Key k) { Press(k, true); Press(k, false); } void Pull(int d, JoyAxis a, float v) => Input.ParseInputEvent(new InputEventJoypadMotion { Device = d, Axis = a, AxisValue = v }); void Tap(int d, JoyButton b) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventJoypadButton { Device = d, ButtonIndex = b, Pressed = on }); }
        var meWas = me; var camWas = cam; var levWas = myLev;
        // --halves=NAME, in a window: pictures as it goes (NAME-1.png...), and how long a frame takes with it whole and split
        string pic = args["halves"] ?? ""; var watch = new System.Diagnostics.Stopwatch(); void Shot(string n) { if (pic != "") GetViewport().GetTexture().GetImage().SavePng($"{pic}-{n}.png"); }
        if (pic != "") { yield return 300; watch.Restart(); yield return 299; GD.Print($"    whole: {watch.Elapsed.TotalMilliseconds / 300:0.0} ms a frame"); }

        // ---- asked for, thought better of, and asked for again
        paused = true; yield return 3; Hit(Key.K); yield return 3; HaIs("K asks for player 2", palIs == PalIs.Asking && paused); Hit(Key.K); yield return 3; HaIs("and K again and it doesn't", palIs == PalIs.Off && pal == null); Hit(Key.K); yield return 3; Tap(his, JoyButton.A); yield return 5;
        HaIs("the bottom button on another controller, and he's in", palIs == PalIs.On && pal != null && !paused); if (pal == null) yield break; HaIs("that controller's his, and not player 1's", pal.Pad == his && pad != his); HaIs("two views, a camera in each, and none behind them", GetViewport().Disable3D && cam.GetViewport() == pal.ViewA && pal.Cam.GetViewport() == pal.ViewB && cam.Current && pal.Cam.Current);
        HaIs("both of them look at the one world", pal.ViewA.FindWorld3D().GetInstanceId() == GetViewport().FindWorld3D().GetInstanceId() && pal.ViewB.FindWorld3D().GetInstanceId() == GetViewport().FindWorld3D().GetInstanceId()); HaIs("he's beside player 1", Far(pal.Px, pal.Py, px, py) < 120, $"{Far(pal.Px, pal.Py, px, py):0}");
        if (pic != "") { yield return 200; Shot("1-beside"); watch.Restart(); yield return 299; GD.Print($"    split: {watch.Elapsed.TotalMilliseconds / 300:0.0} ms a frame"); BigOpen(true); yield return 20; Shot("2-map"); BigOpen(false); paused = true; yield return 10; Shot("3-stopped"); paused = false; yield return 5; }

        // ---- each does what his own hands say
        double ax = px, ay = py, bx = pal.Px, by = pal.Py; Pull(his, JoyAxis.LeftY, -1); yield return 60; Pull(his, JoyAxis.LeftY, 0); HaIs("his stick walks him", Far(pal.Px, pal.Py, bx, by) > 15, $"{Far(pal.Px, pal.Py, bx, by):0}"); HaIs("and not player 1", Far(px, py, ax, ay) < 2 && pad != his); yield return 30;
        ax = px; ay = py; bx = pal.Px; by = pal.Py; Press(Key.W, true); yield return 60; Press(Key.W, false); HaIs("the keyboard walks player 1", Far(px, py, ax, ay) > 15, $"{Far(px, py, ax, ay):0}"); HaIs("and not him", Far(pal.Px, pal.Py, bx, by) < 2); yield return 30;
        { double y0 = yaw, y1 = pal.Yaw; Pull(his, JoyAxis.RightX, 1); yield return 20; Pull(his, JoyAxis.RightX, 0); HaIs("his right stick turns his own view, and no other", Math.Abs(CarSim.WrapA(pal.Yaw - y1)) > .3 && Math.Abs(CarSim.WrapA(yaw - y0)) < .1); }
        HaIs("everything's changed back after his turn", me == meWas && cam == camWas && myLev == levWas && !noKeys);

        // ---- a car
        var (kx, ky, ka) = KerbCar(px, py); SetCar(mine, kx, ky, ka); PalSwap(); PalStep(mine, 1); PalSwap(); yield return 5; Tap(his, JoyButton.Y); yield return 5;
        HaIs("the top button puts him in a car", pal.Car == mine && car == null && !pal.Me.Root.Visible); if (pal.Car == null) yield break; HaIs("he's seen in it", mine.SeatOf(0) is { Me: true }); HaIs("and it isn't there for player 1 to take", JobDriven(mine) && !Empty(mine)); bx = mine.Sim.X; by = mine.Sim.Y; ax = px; ay = py;
        Pull(his, JoyAxis.TriggerRight, 1); yield return 90; Pull(his, JoyAxis.TriggerRight, 0); Shot("4-drives"); HaIs("his trigger drives it", Far(mine.Sim.X, mine.Sim.Y, bx, by) > 40, $"{Far(mine.Sim.X, mine.Sim.Y, bx, by):0}"); HaIs("and player 1 stays where he is", car == null && Far(px, py, ax, ay) < 30); mine.Sim.Speed = mine.Sim.Vx = mine.Sim.Vy = 0; yield return 3; Tap(his, JoyButton.Y); yield return 5; HaIs("and out he gets", pal.Car == null && pal.Me.Root.Visible && mine.SeatOf(0) == null);

        // ---- along with player 1
        SetCar(mine, kx, ky, ka); PalSwap(); PalStep(mine, -1); PalSwap(); GetIn(mine); yield return 5; Tap(his, JoyButton.Y); yield return 5; HaIs("in beside player 1", pal.Ride == mine && pal.Car == null && car == mine && mine.In.Contains(pal.Sat)); Press(Key.W, true); yield return 60; Press(Key.W, false); HaIs("and goes where he goes", Far(pal.Px, pal.Py, mine.Sim.X, mine.Sim.Y) < 30);
        Shot("5-together");
        mine.Sim.Speed = mine.Sim.Vx = mine.Sim.Vy = 0; yield return 3; InOut(); yield return 5; HaIs("player 1 gets out, and so does he", car == null && pal.Ride == null && pal.Me.Root.Visible && !mine.In.Exists(r => r.Put));

        // ---- kept near, and kept dry
        pal.Px = px + PalMost + 300; pal.BackT = 0; pal.Said = ""; yield return 5; HaIs("too far, and he's brought back", Far(pal.Px, pal.Py, px, py) < 900, $"{Far(pal.Px, pal.Py, px, py):0}");
        HaIs("for that, and not for the water", pal.Said == "Back with player 1", pal.Said);
        {
            var j = jetties[0]; double ca = Math.Cos(j.a), sa = Math.Sin(j.a), far = 100; for (double q = 100; q < 600; q += 10) if (Depth(j.x + ca * q, j.y + sa * q, out _) > Depth(j.x + ca * far, j.y + sa * far, out _)) far = q; double wx = j.x + ca * far, wy = j.y + sa * far, x0 = px, y0 = py; HaIs("there's deep water by the first jetty", Depth(wx, wy, out _) > Afoot);
            StandBy(j.x, j.y); cinit = false; double mx = px, my = py; PalSwap(); PalBeside(mx, my, pface, 26); PalSwap(); yield return 150; pal.Said = ""; pal.Px = wx; pal.Py = wy; yield return 5; HaIs("in the river, and he's back where he was dry", Depth(pal.Px, pal.Py, out _) <= 0 && Far(pal.Px, pal.Py, mx, my) < 300 && pal.Said == "Ye can't swim yet", $"{Far(pal.Px, pal.Py, mx, my):0}, {pal.Said}");
            SetCar(mine, pal.Px + 20, pal.Py, 0); yield return 3; Tap(his, JoyButton.Y); yield return 5; HaIs("in player 1's car by the river", pal.Car == mine); SetCar(mine, wx, wy, 0); yield return 5; HaIs("in it with that, and the both of them are out", pal.Car == null && !feel.Wet(mine.Sim.X, mine.Sim.Y, 0) && Depth(pal.Px, pal.Py, out _) <= 0); px = x0; py = y0; cinit = false; PalSwap(); PalBeside(x0, y0, pface, 26); PalSwap(); yield return 30;
        }

        // ---- stopped, and what can't be done with it split
        Tap(his, JoyButton.Start); yield return 3; HaIs("he can stop the game", paused); Hit(Key.O); yield return 3; HaIs("nobody plays online while it's split", link == null && linkSaid != "", linkSaid); { double t0 = t; yield return 10; HaIs("and it's stopped for the both of them", t == t0); } Tap(his, JoyButton.Start); yield return 3; HaIs("and start it again", !paused);
        { int was = pal.Pad; pal.Pad = -1; Tap(other, JoyButton.A); yield return 3; HaIs("his controller goes dead, and another does him", pal.Pad == other && pad != other); pal.Pad = was; }

        // ---- and put back
        var gone = pal; paused = true; yield return 3; Hit(Key.K); yield return 5; HaIs("K again ends it", palIs == PalIs.Off && pal == null); HaIs("the one camera's where it was", cam == camWas && cam.GetParent() == this && cam.Current && !GetViewport().Disable3D); HaIs("and so is the rest", me == meWas && myLev == levWas && !noKeys && black.AnchorRight == 1 && !face.ClipContents && GetWindow() != null); paused = false; yield return 10; HaIs("his half's away", !GodotObject.IsInstanceValid(gone.ViewB));
        ax = px; ay = py; Press(Key.W, true); yield return 60; Press(Key.W, false); HaIs("and player 1 walks on", Far(px, py, ax, ay) > 15);
    }
}
