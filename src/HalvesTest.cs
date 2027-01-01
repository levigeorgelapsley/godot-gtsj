using Godot;
using System;
using System.Collections.Generic;

/// --halves (with --headless --fixed-fps 60): the screen split the way a player would, with a pretend second controller, and then that each of them only does what his own hands say, that player 2 can walk, drive, ride along and is kept near, and that it's all put back after.
/// It says nothing about how it looks, or how fast it goes: that has to be played
public partial class Main
{
    IEnumerator<int> haT; int haWait, haBad; double haUi;
    void HalvesTest()
    {
        if (!ready || t < .5) return; haT ??= HalvesGo(); if (haWait-- > 0 || ui < haUi) return; if (haT.MoveNext()) { haWait = haT.Current; haUi = ui + (haWait + .5) / 60; return;   /* (and in a window, where the frames are shorter, as long as so many of them would be) */ } GD.Print(haBad == 0 ? "split screen: all as it should be" : $"split screen: {haBad} WRONG"); args.Remove("halves"); GetTree().Quit(haBad == 0 ? 0 : 1);
    }
    void HaIs(string s, bool ok, string more = "") { GD.Print($"  {s}: {(ok ? "yes" : "NO")}{(more == "" ? "" : $" ({more})")}"); if (!ok) haBad++; }
    IEnumerator<int> HalvesGo()
    {
        const int his = 3, other = 5; gardaOff = true;
        void Press(Key k, bool on) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on }); void Hit(Key k) { Press(k, true); Press(k, false); } void Pull(int d, JoyAxis a, float v) => Input.ParseInputEvent(new InputEventJoypadMotion { Device = d, Axis = a, AxisValue = v }); void Tap(int d, JoyButton b) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventJoypadButton { Device = d, ButtonIndex = b, Pressed = on }); }
        var meWas = me; var camWas = cam; var levWas = myLev;
        // --halves=NAME, in a window: pictures as it goes (NAME-1.png...), and how long a frame takes with it whole and split
        string pic = args["halves"] ?? ""; var watch = new System.Diagnostics.Stopwatch(); void Shot(string n) { if (pic != "") GetViewport().GetTexture().GetImage().SavePng($"{pic}-{n}.png"); }
        if (pic != "") { yield return 300; watch.Restart(); ulong f0 = Engine.GetProcessFrames(); yield return 299; GD.Print($"    whole: {watch.Elapsed.TotalMilliseconds / (Engine.GetProcessFrames() - f0):0.0} ms a frame"); }

        // ---- asked for, thought better of, and asked for again
        paused = true; yield return 3; Hit(Key.K); yield return 3; HaIs("K asks for player 2", palIs == PalIs.Asking && paused); Hit(Key.K); yield return 3; HaIs("and K again and it doesn't", palIs == PalIs.Off && pal == null); Hit(Key.K); yield return 3; Tap(his, JoyButton.A); yield return 5;
        HaIs("the bottom button on another controller, and he's in", palIs == PalIs.On && pal != null && !paused); if (pal == null) yield break; HaIs("that controller's his, and not player 1's", pal.Pad == his && pad != his); HaIs("two views, a camera in each, and none behind them", GetViewport().Disable3D && cam.GetViewport() == pal.ViewA && pal.Cam.GetViewport() == pal.ViewB && cam.Current && pal.Cam.Current);
        HaIs("both of them look at the one world", pal.ViewA.FindWorld3D().GetInstanceId() == GetViewport().FindWorld3D().GetInstanceId() && pal.ViewB.FindWorld3D().GetInstanceId() == GetViewport().FindWorld3D().GetInstanceId()); HaIs("he's beside player 1", Far(pal.Px, pal.Py, px, py) < 120, $"{Far(pal.Px, pal.Py, px, py):0}");
        if (pic != "") { yield return 200; Shot("1-beside"); watch.Restart(); ulong f0 = Engine.GetProcessFrames(); yield return 299; GD.Print($"    split: {watch.Elapsed.TotalMilliseconds / (Engine.GetProcessFrames() - f0):0.0} ms a frame"); BigOpen(true); yield return 20; Shot("2-map"); BigOpen(false); paused = true; yield return 10; Shot("3-stopped"); paused = false; yield return 5; }

        // ---- each does what his own hands say
        double ax = px, ay = py, bx = pal.Px, by = pal.Py; Pull(his, JoyAxis.LeftY, -1); yield return 60; Pull(his, JoyAxis.LeftY, 0); HaIs("his stick walks him", Far(pal.Px, pal.Py, bx, by) > 15, $"{Far(pal.Px, pal.Py, bx, by):0}"); HaIs("and not player 1", Far(px, py, ax, ay) < 2 && pad != his); yield return 30;
        ax = px; ay = py; bx = pal.Px; by = pal.Py; Press(Key.W, true); yield return 60; Press(Key.W, false); HaIs("the keyboard walks player 1", Far(px, py, ax, ay) > 15, $"{Far(px, py, ax, ay):0}"); HaIs("and not him", Far(pal.Px, pal.Py, bx, by) < 2); yield return 30;
        { double y0 = yaw, y1 = pal.Yaw; Pull(his, JoyAxis.RightX, 1); yield return 20; Pull(his, JoyAxis.RightX, 0); HaIs("his right stick turns his own view, and no other", Math.Abs(CarSim.WrapA(pal.Yaw - y1)) > .3 && Math.Abs(CarSim.WrapA(yaw - y0)) < .1); }
        HaIs("everything's changed back after his turn", me == meWas && cam == camWas && myLev == levWas && !noKeys);

        // ---- a car: over to the door, a hand on it, and in, the way player 1 does it
        var him = pal.His; var (kx, ky, ka) = KerbCar(px, py); SetCar(mine, kx, ky, ka); PalSwap(); PalStep(mine, 1); PalSwap(); px = mine.Sim.X + Math.Sin(ka) * 160; py = mine.Sim.Y - Math.Cos(ka) * 160; Push(ref px, ref py, 7, true); yield return 5; Tap(his, JoyButton.Y); yield return 5;
        HaIs("the top button, and he's going to a car", him.jack is { C: { } } j0 && j0.C == mine && pal.Car == null && jack == null); { bool open = false, sat = false; int f = 0; for (; f < 240 && pal.Car == null; f++) { open |= mine.DoorK(1) > .3 || him.jack?.Step == Go.Open; if (him.jack?.Step == Go.In && !sat && him.jack.T > .2) { sat = true; Shot("4-in"); } yield return 0; } HaIs("he opens the door and climbs in", pal.Car == mine && open && sat, $"{f / 60.0:0.0} s"); } if (pal.Car == null) yield break; yield return 10;
        HaIs("he's seen in it", mine.SeatOf(0) is { Me: true } && !pal.Me.Root.Visible); HaIs("and it isn't there for player 1 to take", JobDriven(mine) && !Empty(mine) && car == null); bx = mine.Sim.X; by = mine.Sim.Y; ax = px; ay = py;
        Pull(his, JoyAxis.TriggerRight, 1); yield return 90; Pull(his, JoyAxis.TriggerRight, 0); Shot("4-drives"); HaIs("his trigger drives it", Far(mine.Sim.X, mine.Sim.Y, bx, by) > 40, $"{Far(mine.Sim.X, mine.Sim.Y, bx, by):0}"); HaIs("and player 1 stays where he is", car == null && Far(px, py, ax, ay) < 30);
        // along with him, this time it's player 1 that's the passenger
        mine.Sim.Speed = mine.Sim.Vx = mine.Sim.Vy = 0; SetCar(mine, kx, ky, ka); (px, py) = OnCar(mine.Sim, 0, -(Stood(mine) + 8)); yield return 3; Hit(Key.F); { int f = 0; for (; f < 240 && ride == null; f++) yield return 0; HaIs("player 1 gets in beside him", ride == mine && car == null && mine.In.Contains(rideSat) && rideSat.Seat == 1, $"{f / 60.0:0.0} s"); } Shot("4-along"); bx = mine.Sim.X; by = mine.Sim.Y; Pull(his, JoyAxis.TriggerRight, 1); yield return 60; Pull(his, JoyAxis.TriggerRight, 0); HaIs("and goes where he goes", Far(px, py, mine.Sim.X, mine.Sim.Y) < 5 && Far(px, py, bx, by) > 15);
        mine.Sim.Speed = mine.Sim.Vx = mine.Sim.Vy = 0; yield return 3; Hit(Key.F); yield return 60; HaIs("and out the other side", ride == null && jack == null && me.Root.Visible && !mine.In.Exists(r => r.Put)); Tap(his, JoyButton.Y); yield return 4; HaIs("player 2 climbs out of it too", pal.Car == null && him.jack is { Step: Go.Out }); yield return 60; HaIs("and there he is", him.jack == null && pal.Me.Root.Visible && mine.SeatOf(0) == null);

        // ---- along with player 1
        SetCar(mine, kx, ky, ka); PalSwap(); PalStep(mine, -1); PalSwap(); GetIn(mine); yield return 5; Tap(his, JoyButton.Y); { int f = 0; for (; f < 240 && him.ride == null; f++) yield return 0; HaIs("in beside player 1, by the other door", him.ride == mine && pal.Car == null && car == mine && mine.In.Contains(him.rideSat), $"{f / 60.0:0.0} s"); } Press(Key.W, true); yield return 60; Press(Key.W, false); HaIs("and goes where he goes", Far(pal.Px, pal.Py, mine.Sim.X, mine.Sim.Y) < 30); Shot("5-together");
        gardaOff = true; PalSwap(); GiveGun("pistol", 24); PalSwap(); { int mineWas = loaded[Gid.Pistol], n = him.loaded[Gid.Pistol]; Tap(his, JoyButton.RightShoulder); yield return 30; Shot("5-window"); Tap(his, JoyButton.RightShoulder); yield return 30; HaIs("he fires out of his own window", him.loaded[Gid.Pistol] < n && loaded[Gid.Pistol] == mineWas, $"{n} to {him.loaded[Gid.Pistol]}"); }
        mine.Sim.Speed = mine.Sim.Vx = mine.Sim.Vy = 0; yield return 3; InOut(); yield return 5; HaIs("player 1 gets out, and he sits on", car == null && him.ride == mine); Tap(his, JoyButton.Y); yield return 60; HaIs("till he gets out himself", him.ride == null && pal.Me.Root.Visible && !mine.In.Exists(r => r.Put));

        // ---- his own fists and his own guns
        {
            Walker w = folk.Find(q => q.Law == null && !q.Stays && !Young(q) && q.In == null); Mended(w); w.B.Root.Visible = true; w.Hard = true; w.Wits = 400; pal.Yaw = pal.Pface; void By() { w.X = pal.Px + Math.Cos(pal.Pface) * 15; w.Y = pal.Py + Math.Sin(pal.Pface) * 15; w.Speed = 0; } By(); him.weapon = 0; yield return 3; By(); double was = w.Life; Tap(his, JoyButton.X); yield return 20; Shot("6-fists"); HaIs("he can hit a man", w.Life < was && swingT > 5, $"{was:0} to {w.Life:0}"); HaIs("and it's him the man goes for", w.Mood == Mood.Fight && w.AtPal, w.Mood.ToString());
            double l0 = life, l1 = him.life; w.T = 40; px += 300; for (int f = 0; f < 400 && him.life >= l1; f++) { w.T = 40; yield return 0; } HaIs("and gets one back, and player 1 doesn't", him.life < l1 && life >= l0, $"{him.life:0}, {life:0}"); px -= 300; Mended(w);
            him.weapon = Gid.Shotgun; him.loaded[Gid.Shotgun] = 2; int mineWas = loaded[Gid.Shotgun]; weapon = 0; Pull(his, JoyAxis.TriggerLeft, 1); yield return 40; Shot("6-aims"); HaIs("his left trigger aims it", pal.Aiming && !aiming && him.gun.Visible); Pull(his, JoyAxis.TriggerRight, 1); yield return 3; Shot("6-fires"); HaIs("and his right one fires it", him.loaded[Gid.Shotgun] == 1 && loaded[Gid.Shotgun] == mineWas && pal.FireT > t - .2 && fireT < t - .5, $"{him.loaded[Gid.Shotgun]}, {loaded[Gid.Shotgun]} of {mineWas}, {t - pal.FireT:0.00}, {t - fireT:0.00}, {him.loadT:0.0}"); Pull(his, JoyAxis.TriggerRight, 0); Pull(his, JoyAxis.TriggerLeft, 0); yield return 20; Tap(his, JoyButton.B); yield return 130; HaIs("and his right button loads it", him.loaded[Gid.Shotgun] == 2);
        }

        // ---- and he can be hurt
        { double l0 = life; PalSwap(); Hurt(500, new Vector3(1, 0, 0), 30); PalSwap(); yield return 20; Shot("7-down"); HaIs("bate, he's down, and player 1's not", him.meRag != null && him.life <= 0 && meRag == null && life == l0); for (int f = 0; f < 1200 && (him.meRag != null || him.meUp != null); f++) yield return 0; HaIs("and he's on his feet again after it", him.meRag == null && him.life > 50 && Far(pal.Px, pal.Py, px, py) < PalMost); }
        { PalSwap(); PalBeside(px, py, pface, 1); PalSwap(); double l0 = life, l1 = him.life; PalSwap(); double bxx = px + 20, byy = py; PalSwap(); px += 600; Boom(bxx, feel.Ground(bxx, byy) + 8, byy, 120, 90); yield return 2; px -= 600; HaIs("a bang beside him hurts him, and only him", him.life < l1 && life == l0, $"{l1:0} to {him.life:0}"); for (int f = 0; f < 1200 && (him.meRag != null || him.meUp != null); f++) yield return 0; him.life = 100; }

        // ---- the guards
        { gardaOff = false; hush = false; PalSwap(); PalBeside(pal.Px, pal.Py, pface, 30); Crime(px, py, 4); PalSwap(); yield return 5; HaIs("he does something, and it's him they want", stars > 0 && palSus, $"{stars} stars"); px += 250; PalSwap(); Lift(); PalSwap(); yield return 60; Shot("8-lifted"); HaIs("lifted, and player 1 goes free", him.liftT >= 0 && liftT < 0 && him.black.Visible); for (int f = 0; f < 1500 && him.liftT >= 0; f++) yield return 0; HaIs("and he's let out again beside him", him.liftT < 0 && stars == 0 && Far(pal.Px, pal.Py, px, py) < PalMost, $"{Far(pal.Px, pal.Py, px, py):0}"); Crime(px, py, 4); HaIs("and when it's player 1 that does it, it's him", !palSus); Forgiven(null); gardaOff = true; yield return 10; }

        // ---- kept near
        pal.Px = px + PalMost + 300; pal.BackT = 0; pal.Said = ""; yield return 5; HaIs("too far, and he's brought back", Far(pal.Px, pal.Py, px, py) < 900, $"{Far(pal.Px, pal.Py, px, py):0}"); HaIs("and told why", pal.Said == "Back with player 1", pal.Said);

        // ---- the river: he can swim it, and go out on it
        {
            var j = jetties[0]; double ca = Math.Cos(j.a), sa = Math.Sin(j.a), far = 100, x0 = px, y0 = py; for (double q = 100; q < 600; q += 10) if (Depth(j.x + ca * q, j.y + sa * q, out _) > Depth(j.x + ca * far, j.y + sa * far, out _)) far = q; double wx = j.x + ca * far, wy = j.y + sa * far; HaIs("there's deep water by the first jetty", Depth(wx, wy, out _) > Afoot);
            px = j.x; py = j.y; cinit = false; PalSwap(); PalBeside(j.x, j.y, 0, 20); PalSwap(); yield return 150; pal.Px = wx; pal.Py = wy; yield return 10; HaIs("in the river, he swims", him.swims && !swims); bx = pal.Px; by = pal.Py; Pull(his, JoyAxis.LeftY, -1); yield return 60; Pull(his, JoyAxis.LeftY, 0); Shot("9-swims"); HaIs("and gets somewhere", Far(pal.Px, pal.Py, bx, by) > 8, $"{Far(pal.Px, pal.Py, bx, by):0}");
            Craft c = null; foreach (var q in craft) if (q.Row == null && (c == null || Far(q.X, q.Y, pal.Px, pal.Py) < Far(c.X, c.Y, pal.Px, pal.Py))) c = q; px = c.X; py = c.Y; PalSwap(); px = c.X + 10; py = c.Y + 10; cinit = false; PalSwap(); yield return 60; Tap(his, JoyButton.Y); yield return 10; HaIs("he can take a boat", pal.Boat == c && boat == null); Board(c); HaIs("and player 1 can't have it off him", CraftBy(60) != c); boat = null; bx = c.X; by = c.Y; Pull(his, JoyAxis.TriggerRight, 1); yield return 120; Pull(his, JoyAxis.TriggerRight, 0); Shot("9-boat"); HaIs("and away with it", Far(c.X, c.Y, bx, by) > 20 && pal.Boat == c, $"{Far(c.X, c.Y, bx, by):0}"); pal.Boat = null; him.swims = false;
            px = x0; py = y0; cinit = false; PalSwap(); PalBeside(x0, y0, pface, 26); PalSwap(); yield return 60;
        }

        // ---- his own display, and his own map
        {
            HaIs("he has a display of his own, on his half", him.face != null && him.face != face && him.face.Visible && him.face.Position.X > 100 && face.Position.X == 0, $"{him.face?.Position.X:0}"); PalSwap(); StandBy(px, py); var (cx, cy, ca) = KerbCar(px, py); SetCar(mine, cx, cy, ca); PalStep(mine, 1); PalSwap(); yield return 10; HaIs("it says what's there for him, by his own buttons", him.prompt.Visible && him.askKey == him.top && him.ask.Contains("car"), him.askKey + ": " + him.ask);
            Tap(his, JoyButton.LeftShoulder); yield return 5; double t0 = t; HaIs("his shoulder button opens his map, and not player 1's", him.bigOpen && !bigOpen && him.bigWell.Visible && !bigWell.Visible); bx = pal.Px; by = pal.Py; double mx = him.bigMap.Px, my = him.bigMap.Py; ax = px; ay = py; Pull(his, JoyAxis.LeftX, 1); Press(Key.W, true); yield return 40; Shot("10-map"); Pull(his, JoyAxis.LeftX, 0); Press(Key.W, false); HaIs("the world goes on, and player 1 with it", t > t0 + .4 && Far(px, py, ax, ay) > 15); HaIs("his stick moves the map, and not him", Math.Abs(him.bigMap.Px - mx) > 50 && Far(pal.Px, pal.Py, bx, by) < 6);
            Tap(his, JoyButton.B); yield return 3; Hit(Key.Tab); yield return 5; HaIs("player 1's map", bigOpen && !him.bigOpen); bx = pal.Px; by = pal.Py; Pull(his, JoyAxis.LeftY, -1); yield return 30; Pull(his, JoyAxis.LeftY, 0); HaIs("and player 2 walks on", Far(pal.Px, pal.Py, bx, by) > 10); Hit(Key.Tab); yield return 5; HaIs("and it's shut", !bigOpen);
        }

        // ---- indoors, the two of them
        {
            var s = spots.Find(q => q.Inside && q.Kind == "pub"); px = s.X + Math.Cos(s.Face) * 60; py = s.Y + Math.Sin(s.Face) * 60; cinit = false; PalSwap(); px = s.X; py = s.Y; PalSwap(); yield return 90; PalSwap(); px = s.X; py = s.Y; PalSwap(); yield return 5; HaIs("the door's there for him", him.offerNow.StartsWith("Go intil"), him.offerNow); HaIs("and not for player 1", offerNow == "", offerNow);
            Tap(his, JoyButton.DpadRight); yield return 60; HaIs("he goes in, and player 1 with him", inRoom != null && IsIndoors(px, py) && IsIndoors(pal.Px, pal.Py) && Far(px, py, pal.Px, pal.Py) is > 8 and < 90, $"{Far(px, py, pal.Px, pal.Py):0}"); if (inRoom == null) yield break; Shot("11-in"); bx = pal.Px; by = pal.Py; ax = px; ay = py; pal.Yaw = 0; Pull(his, JoyAxis.LeftX, 1); yield return 20; Pull(his, JoyAxis.LeftX, -1); yield return 8; Pull(his, JoyAxis.LeftX, 0); HaIs("he walks about in there", Far(pal.Px, pal.Py, bx, by) > 4 && Far(px, py, ax, ay) < 3, $"{Far(pal.Px, pal.Py, bx, by):0}");
            var bar = inRoom.Things.Find(o => o.Do == "bar"); void At_() { pal.Px = inRoom.X + bar.X; pal.Py = inRoom.Y + bar.Z; } At_(); yield return 2; HaIs("he's offered the bar", him.offerNow != "" && him.offerDo != null, him.offerNow); money = Math.Max(money, 200); Tap(his, JoyButton.DpadRight); yield return 5; HaIs("and it's his list that comes up", him.menuOpen && !menuOpen && him.menuP.Visible && !menuP.Visible); Shot("11-list"); double t0 = t; yield return 20; HaIs("nobody's stopped by it", t > t0 + .2); int i0 = him.menuI; Tap(his, JoyButton.DpadDown); yield return 3; HaIs("he goes down it", him.menuI == i0 + 1); Tap(his, JoyButton.DpadUp); yield return 3; int m0 = money; double d0 = him.drunk, d1 = drunk; Tap(his, JoyButton.A); yield return 5; HaIs("and buys something off it", money < m0, $"{m0} to {money}"); HaIs("and it's him it goes to", him.drunk != d0 && drunk <= d1, $"{him.drunk:0.00}, {drunk:0.00}");
            At_(); yield return 2; Tap(his, JoyButton.DpadRight); yield return 4; GoOut(); HaIs("player 1 can't pull him away from it", him.menuOpen && dimT < 0); Tap(his, JoyButton.B); yield return 3; PalSwap(); px = inRoom.X + inRoom.DoorX; py = inRoom.Y + inRoom.D / 2 - 12; PalSwap(); yield return 3; Tap(his, JoyButton.DpadRight); yield return 70; HaIs("and out again, the both of them", inRoom == null && !IsIndoors(px, py) && !IsIndoors(pal.Px, pal.Py) && Far(px, py, pal.Px, pal.Py) < 200); him.drunk = 0;
        }

        // ---- a car each
        {
            var s = spots.Find(q => q.Kind == "garage") ?? spots[0]; var (cx, cy, ca) = KerbCar(px, py); SetCar(mine, cx, cy, ca); Car two = null; double bd = 1e18; foreach (var c in cars) if (c != mine && c.Kind.Name is not ("asu" or "lorry" or "tractor") && !Burnt(c) && CopOf(c) == null && !c.Kept && Far(c.Sim.X, c.Sim.Y, px, py) < bd) { bd = Far(c.Sim.X, c.Sim.Y, px, py); two = c; } Evict(two); int i = Road(cx, cy); SetCar(two, traffic.ND[i].X, traffic.ND[i].Y, ca); if (Far(two.Sim.X, two.Sim.Y, cx, cy) < 60) SetCar(two, cx + Math.Cos(ca) * 110, cy + Math.Sin(ca) * 110, ca);
            PalSwap(); PalStep(two, 1); GetIn(two); PalSwap(); GetIn(mine); yield return 5; HaIs("a car each", car == mine && pal.Car == two && mine.SeatOf(0) is { Me: true } && two.SeatOf(0) is { Me: true }); double t0 = t; bx = two.Sim.X; by = two.Sim.Y; ax = mine.Sim.X; ay = mine.Sim.Y; Pull(his, JoyAxis.TriggerRight, 1); Press(Key.W, true); while (t < t0 + 2.2) yield return 0; Shot("12-each"); HaIs("and the both of them drive", Far(two.Sim.X, two.Sim.Y, bx, by) > 60 && Far(mine.Sim.X, mine.Sim.Y, ax, ay) > 60, $"{Far(two.Sim.X, two.Sim.Y, bx, by):0}, {Far(mine.Sim.X, mine.Sim.Y, ax, ay):0}"); HaIs("each with his own dial", speedo.Visible && him.speedo.Visible && him.speedo != speedo); Pull(his, JoyAxis.TriggerRight, 0); Press(Key.W, false); mine.Sim.Speed = mine.Sim.Vx = mine.Sim.Vy = two.Sim.Speed = two.Sim.Vx = two.Sim.Vy = 0; yield return 2; InOut(); PalSwap(); InOut(); PalSwap(); yield return 60;
        }

        // ---- a job: either of them can take one on, and it's for the both of them
        if (!jobsOff)
        {
            Walker w = null; string who = null; foreach (var (id, q) in givers) if (w == null && Has(id) != null) { w = q; who = id; } HaIs("somebody has a job", w != null); if (w != null)
            {
                px = w.StayX + 300; py = w.StayY; Push(ref px, ref py, 7, true); yield return 60; PalSwap(); px = w.X + Math.Cos(w.Face) * 20; py = w.Y + Math.Sin(w.Face) * 20; PalSwap(); yield return 4; HaIs("player 2 is asked", him.offerNow.Contains("Talk to") || him.offerNow.Contains("Ask"), him.offerNow); Tap(his, JoyButton.DpadRight); yield return 5; HaIs("and the job's on", run != null, run?.J.Name); yield return 20; HaIs("it's said on the both halves", goalP.Visible && him.goalP.Visible && him.words == words && talkP.Visible && him.talkP.Visible, him.words); Shot("13-job"); if (run != null) { Fail("That's enough o' that"); again = null; } yield return 5;
            }
        }

        // ---- stopped, and what can't be done with it split
        Tap(his, JoyButton.Start); yield return 3; HaIs("he can stop the game", paused); Hit(Key.O); yield return 3; HaIs("nobody plays online while it's split", link == null && linkSaid != "", linkSaid); { double t0 = t; yield return 10; HaIs("and it's stopped for the both of them", t == t0); } Tap(his, JoyButton.Start); yield return 3; HaIs("and start it again", !paused);
        { int was = pal.Pad; pal.Pad = -1; Tap(other, JoyButton.A); yield return 3; HaIs("his controller goes dead, and another does him", pal.Pad == other && pad != other); pal.Pad = was; }

        // ---- and put back
        var gone = pal; paused = true; yield return 3; Hit(Key.K); yield return 5; HaIs("K again ends it", palIs == PalIs.Off && pal == null); HaIs("the one camera's where it was", cam == camWas && cam.GetParent() == this && cam.Current && !GetViewport().Disable3D); HaIs("and so is the rest", me == meWas && myLev == levWas && !noKeys && black.AnchorRight == 1 && !face.ClipContents && GetWindow() != null); paused = false; yield return 10; HaIs("his half's away", !GodotObject.IsInstanceValid(gone.ViewB));
        ax = px; ay = py; Press(Key.W, true); yield return 60; Press(Key.W, false); HaIs("and player 1 walks on", Far(px, py, ax, ay) > 15);
    }
}
