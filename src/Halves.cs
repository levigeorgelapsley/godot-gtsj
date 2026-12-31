using Godot;
using System;

/// Split screen, two on the one PC in the one copy of the game. This is the first stage of it: a second player who can walk, drive, and ride along with the first, with his own half of the screen.
/// With the game stopped: K, or the right button of a controller, and then player 2 presses the bottom button on his. Player 1 keeps the keyboard and mouse, or the controller he had.
/// How: everything in Main that belongs to whoever's playing (px, car, cam, yaw, pad...) is one man's. Player 2's are kept in Pal, and put in there in place of player 1's while his own walking, driving and camera are done, and then taken out again (PalSwap). So it's the one code for the both of them, and with nobody split none of it runs.
/// Not yet: guns, fists, being hurt, police, money, jobs, doors, boats and swimming for player 2; and he has to stay about player 1, for the map, the crowd and the traffic are all put round one place. Test: --halves (with --headless --fixed-fps 60)
public partial class Main
{
    enum PalIs { Off, Asking, On }
    /// what's player 2's. While PalSwap has them changed over, it's player 1's that are in here
    sealed class Pal
    {
        public double Px, Py, Pvx, Pvy, Pface, Wind = 1, Yaw, Pitch = .28, LookT = -99, Gx, Gy, Gz, Cd = 86, Cyaw, CyawV, Cgy, Cay, Ccy, Crush, Cfov = 57, Clean, AimK, ScopeK, SwingT = 9, FireT = -99, OverUp, OverU, OverTo; public bool Cinit, Chase, First, Aiming, HelpWas, WheelOpen;
        public int Pad = -1, LowHit = -1; public People.Body Me; public Car Car; public Camera3D Cam; public Feel.Hold Lev = new(); public Hop Over; public Walker HelpOn; public Vector3? AimAt; public Room In; public Craft Boat;
        // these are never changed over
        public Car Ride; public Rider Sat; public bool Wants; public double DryT, BackT, Since, SaidT = -99; public string Said = ""; public (double x, double y, double a) Dry0, Dry1;
        public SubViewport ViewA, ViewB; public TextureRect PicA, PicB; public ColorRect Back, Line; public CanvasLayer Under, Over_; public Control Page; public Piece Card; public Look Look; public int Tier = -1; public Vector2I Size;
    }
    PalIs palIs; Pal pal; int askPad = -1, palSoon = -1; bool palStop; static bool noKeys; const double PalWarn = 1500, PalMost = 2100;   // (200 m, and 280)

    /// has the other one got it; has either of them
    bool PalHas(Car c) => pal != null && c != null && (c == pal.Car || c == pal.Ride && c != car); bool AtWheel(Car c) => c == car || pal != null && c != null && c == pal.Car;
    bool PalAfoot => pal is { Car: null, Ride: null };
    /// can the other one see it. (in metres)
    bool PalSees(Vector3 p) => pal != null && (p - pal.Cam.GlobalPosition).Length() < 440 && pal.Cam.IsPositionInFrustum(p);

    // ---- one for the other. Twice, and it's as it was
    void PalSwap()
    {
        var o = pal; (px, o.Px) = (o.Px, px); (py, o.Py) = (o.Py, py); (pvx, o.Pvx) = (o.Pvx, pvx); (pvy, o.Pvy) = (o.Pvy, pvy); (pface, o.Pface) = (o.Pface, pface); (wind, o.Wind) = (o.Wind, wind); (me, o.Me) = (o.Me, me); (car, o.Car) = (o.Car, car);
        (yaw, o.Yaw) = (o.Yaw, yaw); (pitch, o.Pitch) = (o.Pitch, pitch); (lookT, o.LookT) = (o.LookT, lookT); (gx, o.Gx) = (o.Gx, gx); (gy, o.Gy) = (o.Gy, gy); (gz, o.Gz) = (o.Gz, gz); (cd, o.Cd) = (o.Cd, cd); (cinit, o.Cinit) = (o.Cinit, cinit); (cam, o.Cam) = (o.Cam, cam);
        (cyaw, o.Cyaw) = (o.Cyaw, cyaw); (cyawV, o.CyawV) = (o.CyawV, cyawV); (cgy, o.Cgy) = (o.Cgy, cgy); (cay, o.Cay) = (o.Cay, cay); (ccy, o.Ccy) = (o.Ccy, ccy); (crush, o.Crush) = (o.Crush, crush); (cfov, o.Cfov) = (o.Cfov, cfov); (clean, o.Clean) = (o.Clean, clean); (chase, o.Chase) = (o.Chase, chase);
        (first, o.First) = (o.First, first); (aiming, o.Aiming) = (o.Aiming, aiming); (aimK, o.AimK) = (o.AimK, aimK); (aimAt, o.AimAt) = (o.AimAt, aimAt); (scopeK, o.ScopeK) = (o.ScopeK, scopeK); (helpOn, o.HelpOn) = (o.HelpOn, helpOn); (helpWas, o.HelpWas) = (o.HelpWas, helpWas); (wheelOpen, o.WheelOpen) = (o.WheelOpen, wheelOpen); (swingT, o.SwingT) = (o.SwingT, swingT); (fireT, o.FireT) = (o.FireT, fireT);
        (lowHit, o.LowHit) = (o.LowHit, lowHit); (meOver, o.Over) = (o.Over, meOver); (overUp, o.OverUp) = (o.OverUp, overUp); (overU, o.OverU) = (o.OverU, overU); (overTo, o.OverTo) = (o.OverTo, overTo); (inRoom, o.In) = (o.In, inRoom); (boat, o.Boat) = (o.Boat, boat); (myLev, o.Lev) = (o.Lev, myLev);
        (pad, o.Pad) = (o.Pad, pad); noKeys = !noKeys;   // (the keyboard's player 1's)
    }

    // ---- who's pressing what
    /// before anything else hears of it. True: it was player 2's, or somebody's that wants to be
    bool PalHears(InputEvent e)
    {
        if (palIs == PalIs.Off || e is not (InputEventJoypadButton or InputEventJoypadMotion)) return false; var b = e as InputEventJoypadButton; bool a = b is { Pressed: true, ButtonIndex: JoyButton.A };
        if (palIs == PalIs.Asking) { if (e.Device == askPad) return false; if (a) palSoon = e.Device; return true; }
        if (pal.Pad < 0 && e.Device != pad) { if (a) { pal.Pad = e.Device; linkSaid = ""; } return true; }   // (his went dead: this is it back, or another one)
        if (e.Device != pal.Pad) return false; if (b is not { Pressed: true }) return true;
        if (b.ButtonIndex == JoyButton.Start && !menuOpen && !bigOpen) { paused = !paused; if (!paused) Input.MouseMode = Input.MouseModeEnum.Captured; } if (b.ButtonIndex == JoyButton.Y && !paused && !bigOpen && !menuOpen && inRoom == null) pal.Wants = true; return true;
    }
    /// with the game stopped, from the keyboard and from player 1's controller. True: it's been dealt with
    bool PalKey(Key c)
    {
        if (palIs == PalIs.Asking) { if (c is Key.Escape or Key.K) palIs = PalIs.Off; return true; } if (c == Key.K && link == null) { PalAsk(-1); return true; } return palIs == PalIs.On && c is Key.O or Key.I && PalNo();
    }
    bool PalButton(JoyButton b)
    {
        if (palIs == PalIs.Asking) { if (b is JoyButton.B or JoyButton.Start) palIs = PalIs.Off; return b != JoyButton.Start; } if (b == JoyButton.B && link == null) { PalAsk(pad); return true; } return palIs == PalIs.On && b is JoyButton.Y or JoyButton.A && PalNo();
    }
    bool PalNo() { if (palIs != PalIs.On) return false; linkSaid = "Not with the screen split. End that first"; return true; }
    void PalAsk(int from)
    {
        if (palIs == PalIs.On) { palStop = true; return; } if (inRoom != null || dimT >= 0) { linkSaid = "Go outside first, and then split the screen"; return; } askPad = from; palSoon = -1; linkSaid = ""; palIs = PalIs.Asking;
    }

    // ---- begun and ended
    void PalStart(int device)
    {
        var o = pal = new Pal { Pad = device, Me = people.Make(root, 0, .6), Since = ui }; if (pad == device) { pad = -1; byPad = false; } palIs = PalIs.On; if (!palHeard) { palHeard = true; Input.JoyConnectionChanged += (d, on) => { if (pal == null || on || d != pal.Pad) return; pal.Pad = -1; paused = true; linkSaid = "Player 2's controller is away. The bottom button on it, or on another, and he's back"; }; }
        SubViewport View() { var v = new SubViewport { RenderTargetUpdateMode = SubViewport.UpdateMode.Always, GuiDisableInput = true, HandleInputLocally = false, Size = new(960, 1080) }; AddChild(v); return v; } o.ViewA = View(); o.ViewB = View();
        // the same light and weather, from the world; but the last touches to the picture are each camera's own, for they keep things the size of it
        o.Look = new Look(); var looks = new Godot.Collections.Array<CompositorEffect> { o.Look }; o.Cam = new Camera3D { Near = .25f, Far = 12000, Compositor = new Compositor { CompositorEffects = looks } }; GC.KeepAlive(looks); o.ViewB.AddChild(o.Cam); o.Cam.Current = true;
        RemoveChild(cam); o.ViewA.AddChild(cam); cam.Current = true; GetViewport().Disable3D = true;
        o.Under = new CanvasLayer { Layer = -20 }; AddChild(o.Under); o.Back = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore }; o.Under.AddChild(o.Back); TextureRect Pic(SubViewport v) { var p = new TextureRect { Texture = v.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore }; o.Under.AddChild(p); return p; } o.PicA = Pic(o.ViewA); o.PicB = Pic(o.ViewB);
        o.Over_ = new CanvasLayer { Layer = 4 }; AddChild(o.Over_); o.Page = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, ClipContents = true }; o.Over_.AddChild(o.Page); o.Card = new Piece { On = PalCard }; o.Page.AddChild(o.Card); o.Line = new ColorRect { Color = Stamp.Ink, MouseFilter = Control.MouseFilterEnum.Ignore }; o.Over_.AddChild(o.Line);
        PalHalf(true); PalSwap(); try { PalBeside(o.Car?.Sim.X ?? o.Px, o.Car?.Sim.Y ?? o.Py, o.Car?.Sim.Angle ?? o.Pface, o.Car == null ? 26 : o.Car.Sim.Wid / 2 + 12); me.Show(px, py, feel.Ground(px, py), pface, 0, 0); Behind(0); } finally { PalSwap(); }
        PalFit(); paused = false; Input.MouseMode = Input.MouseModeEnum.Captured;
    }
    bool palHeard;
    void PalEnd()
    {
        if (pal == null) return; var o = pal; PalSwap(); try { if (o.Ride != null) PalOff(); if (car != null) PalOut(); } finally { PalSwap(); }
        o.ViewA.RemoveChild(cam); AddChild(cam); cam.Current = true; GetViewport().Disable3D = false; o.Me.Free(); pal = null; palIs = PalIs.Off; PalHalf(false); foreach (Node n in new Node[] { o.Under, o.Over_, o.ViewA, o.ViewB }) n.QueueFree();
    }
    // what lies over the whole of the picture lies over player 1's half of it, and what he's shown doesn't run over into the other
    void PalHalf(bool on) { foreach (var c in new Control[] { black, dim, veil, drain, hurtP, scopeP }) c?.SetAnchor(Side.Right, on ? .5f : 1, true); face.ClipContents = front.ClipContents = on; }

    // ---- every frame, whether the game's stopped or not
    void PalShow()
    {
        if (palIs == PalIs.Off) return; if (palIs == PalIs.Asking) { if (!paused || link != null) palIs = PalIs.Off; else if (palSoon >= 0) { int d = palSoon; palSoon = -1; PalStart(d); } return; }
        if (palStop) { palStop = false; PalEnd(); return; } PalFit();
    }
    void PalFit()
    {
        var o = pal; var w = GetWindow().Size; var half = new Vector2I(Math.Max(16, w.X / 2), Math.Max(16, w.Y)); if (half != o.Size) { o.Size = half; o.ViewA.Size = o.ViewB.Size = half; }
        if (o.Tier != tier) { o.Tier = tier; var r = GetViewport(); foreach (var v in new[] { o.ViewA, o.ViewB }) { v.Msaa3D = r.Msaa3D; v.Scaling3DMode = r.Scaling3DMode; v.Scaling3DScale = r.Scaling3DScale; v.ScreenSpaceAA = r.ScreenSpaceAA; v.UseDebanding = r.UseDebanding; v.PositionalShadowAtlasSize = r.PositionalShadowAtlasSize; v.PositionalShadowAtlas16Bits = r.PositionalShadowAtlas16Bits; } }
        o.Look.Now = look.Now; o.Look.Corners = look.Corners; o.Look.Glow = look.Glow;
        var z = GetViewport().GetVisibleRect().Size; float h = z.X / 2; o.Back.Size = z; o.PicA.Position = Vector2.Zero; o.PicB.Position = new(h, 0); o.PicA.Size = o.PicB.Size = new(h, z.Y); o.Line.Position = new(h - 2, 0); o.Line.Size = new(4, z.Y); o.Page.Position = new(h, 0); o.Page.Scale = Vector2.One * scale; o.Page.Size = page;
        o.Page.Visible = hud.Visible; o.Card.Say(HashCode.Combine(PalSays(), inRoom != null, ui - o.Since < 12, page));
    }
    /// where something in the world comes on player 1's page. (His picture is as big as the window has dots while it's split, and the page isn't)
    Vector2 OnPage(Vector3 at) { var q = cam.UnprojectPosition(at); if (palIs == PalIs.On && pal != null) { Vector2 v = cam.GetViewport().GetVisibleRect().Size, z = GetViewport().GetVisibleRect().Size; q *= new Vector2(z.X / 2 / v.X, z.Y / v.Y); } return q / scale; }
    string PalSays() => pal.Pad < 0 ? "Yer controller's away" : inRoom == null && palFar ? "Too far. Ye'll be brought back to player 1" : ui - pal.SaidT < 3 ? pal.Said : ""; bool palFar;
    void PalTell(string s) { pal.Said = s; pal.SaidT = ui; }
    void PalCard(Piece p)
    {
        if (pal == null) return; float x = page.X / 2; void Words(string s, float y, int size, Color ink, float wide) { p.Plate(new Rect2(x - wide / 2, y - size - 14, wide, size + 34), Stamp.Paper, 11, 3, Stamp.Ink); p.Text(Piece.Bold, s, x, y, size, ink, .5f); }
        if (inRoom != null) { p.DrawRect(new Rect2(0, 0, page.X, page.Y), new Color(0, 0, 0, .82f)); Words("Player 1's inside. Ye're waitin' at the door", page.Y / 2, 34, Stamp.Ink, 860); return; }
        if (ui - pal.Since < 12) { Words("PLAYER 2", 90, 40, Stamp.Red, 300); Words("Top button: in and out of a car, or in with player 1", 164, 28, Stamp.Ink, 860); Words("Bottom button: run, or the handbrake", 234, 28, Stamp.Ink, 860); } if (PalSays() is { Length: > 0 } s) Words(s, page.Y - 90, 30, Stamp.Ink, 860);
    }

    // ---- his turn
    /// his car, along with everybody else's, before they're seen to hit each other
    void PalDrive(double dt)
    {
        if (palIs != PalIs.On || pal.Car == null || Burnt(pal.Car)) return; if (inRoom != null) { var s = pal.Car.Sim; s.Speed = s.Vx = s.Vy = 0; return; }   // (stopped where he is till player 1 is out again)
        PalSwap(); try { using var lev = Feel.From(MyLevel()); car.Sim.Step(Hands(), dt); } finally { PalSwap(); }
    }
    /// the rest of him, once player 1's are done
    void PalOn(double dt)
    {
        if (palIs != PalIs.On || inRoom != null) return; double hx = car?.Sim.X ?? px, hy = car?.Sim.Y ?? py; var his = car; PalSwap(); try { using var lev = Feel.From(MyLevel()); PalTurn(dt, hx, hy, his); } finally { PalSwap(); }
    }
    // (changed over: px and car and the rest are player 2's here, and pal has player 1's)
    void PalTurn(double dt, double hx, double hy, Car his)
    {
        var o = pal; bool wants = o.Wants; o.Wants = false; palFar = false;
        if (o.Ride != null)
        {
            if (o.Ride != his || Burnt(his) || !his.In.Contains(o.Sat) || wants && Math.Abs(his.Sim.Speed) <= 60) { PalOff(); wants = false; }
            else { px = his.Sim.X; py = his.Sim.Y; pface = yaw = his.Sim.Angle; car = his; try { MyLevel(); Chase(dt); } finally { car = null; } return; }
        }
        if (car != null && (car == his || Burnt(car) || !cars.Contains(car))) PalOut(); if (wants) { if (car == null) PalIn(his); else if (Math.Abs(car.Sim.Speed) <= 60) PalOut(); }
        if (car != null) { px = car.Sim.X; py = car.Sim.Y; if (Alight(car)) PalTell("She's on fire! GET OUT!"); } PalDry(dt); double d = Far(px, py, hx, hy); palFar = d > PalWarn; o.BackT -= dt;
        if (d > PalMost && o.BackT < 0) { o.BackT = 3; if (car != null) { var s = car.Sim; s.Speed = s.Vx = s.Vy = 0; PalOut(); } PalBeside(hx, hy, his?.Sim.Angle ?? o.Pface, his == null ? 26 : his.Sim.Wid / 2 + 12); PalTell("Back with player 1"); palFar = false; }
        if (car != null) Chase(dt); else { OnFoot(dt); Behind(dt); }
    }
    // into the water he can't go yet: back to where he was dry a second ago. A car he put in stays in, unless it's player 1's own
    void PalDry(double dt)
    {
        var o = pal; bool wet = car != null ? feel.Wet(px, py, -10) || feel.Under(px, py, 8) : Depth(px, py, out _) > Afoot;
        if (!wet) { if ((o.DryT -= dt) < 0 && !feel.Wet(px, py, 25) && !feel.Inside(px, py, 7)) { o.DryT = .7; o.Dry0 = o.Dry1; o.Dry1 = (px, py, car?.Sim.Angle ?? pface); } return; }
        At("splash", px, py); var c = car; var (x, y, a) = o.Dry0; if (c != null) { c.Sim.Speed = c.Sim.Vx = c.Sim.Vy = 0; PalOut(); if (c == mine) { SetCar(c, x, y, a); x += Math.Sin(a) * (c.Sim.Wid / 2 + 9); y -= Math.Cos(a) * (c.Sim.Wid / 2 + 9); } }
        px = x; py = y; Push(ref px, ref py, 7, true); pface = yaw = a; pvx = pvy = 0; cinit = false; PalTell("Ye can't swim yet");
    }
    /// beside player 1, or if there's nowhere to stand there, on the nearest footpath
    void PalBeside(double hx, double hy, double face_, double wide)
    {
        // (to his right, or his left, behind him or before him: whichever has room)
        pface = yaw = face_; bool room = false; foreach (double turn in new[] { 0, Math.PI, Math.PI / 2, -Math.PI / 2 })
        {
            px = hx + Math.Sin(face_ + turn) * wide; py = hy - Math.Cos(face_ + turn) * wide; myLev.Set(px, py, pal.Lev.Z); Push(ref px, ref py, 7, true); room = !feel.Inside(px, py, 4) && Depth(px, py, out _) <= Afoot && Far(px, py, hx, hy) < wide * 2 + 14; if (room) break;
        }
        if (!room) StandBy(hx, hy); pvx = pvy = 0; cinit = false; me.Root.Visible = true; pal.Dry0 = pal.Dry1 = (px, py, pface); pal.DryT = .7;
    }
    void PalIn(Car his)
    {
        if (his != null && !Over_(his) && Far(his.Sim.X, his.Sim.Y, px, py) < 62 && Math.Abs(his.Sim.Speed) <= 60)
        {
            for (int i = 1; i < Room(his).Seats; i++) if (his.SeatOf(i) == null) { pal.Ride = his; pal.Sat = Seat(his, i, 0); pal.Sat.Put = true; me.Root.Visible = false; chase = false; At("bump", px, py, .35f, 1.4f); return; } PalTell("There's no room in it"); return;
        }
        Car best = null; double bd = 62; foreach (var c in cars) { if (JobDriven(c) || Burnt(c) || Alight(c) || Over_(c) || Sunk(c) || CopOf(c) != null || JobOf(c) != null || c.Remote != null || jack?.C == c || !c.Root.Visible || Math.Abs(c.Sim.Speed) > 90) continue; double d = Far(c.Sim.X, c.Sim.Y, px, py); if (d < bd) { bd = d; best = c; } }
        if (best == null) return; Evict(best); best.Sim.Speed *= .3; best.Sim.Player = true; drivers.RemoveAll(d => d.C == best); car = best; me.Root.Visible = false; chase = false; At("bump", px, py, .35f, 1.3f);
    }
    void PalOut() { var c = car; car = null; if (c.SeatOf(0) is { Me: true } r) Leave(c, r); PalStep(c, 1); }
    void PalOff() { var c = pal.Ride; pal.Ride = null; if (c.In.Contains(pal.Sat)) Leave(c, pal.Sat); pal.Sat = null; PalStep(c, -1); }
    // out on that side of it: the driver's is 1
    void PalStep(Car c, double side) { var s = c.Sim; double o = side * (s.Wid / 2 + 9); px = s.X + Math.Sin(s.Angle) * o; py = s.Y - Math.Cos(s.Angle) * o; myLev.Set(px, py, s.High); Push(ref px, ref py, 7, true); pvx = pvy = 0; pface = yaw = s.Angle; cinit = false; me.Root.Visible = true; At("bump", px, py, .3f, 1.4f); }
}
