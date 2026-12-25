using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

/// The test street. Keys as in the browser game (W A S D, shift, space, F in and out of a car), N for night, and a controller.
/// After "--" on the command line: --play (presses the keys itself: into a wall, into the car, off down the road, out again), --check (what the map holds, and the ten-second drive), --shot=file --cam=x,y,z,tx,ty,tz,fov --hour=23 (a picture), --cars=70 --people=87 (a bigger crowd), --bench=300 (drives itself that many seconds, and says how long the frames took)
public partial class Main : Node3D
{
    // the parish's own light, seen from above: data/air.gz
    JsonElement air; Look look; float landK; readonly List<Texture2D> kept = new();
    void Air()
    {
        var p = Pack.Open("air.gz"); air = p.J.GetProperty("hours"); void T(string k, string g, Image.Format f, int size, int w, int h, bool mips) { var i = Image.CreateFromData(w, h, false, f, p.Bytes(p.J.GetProperty(k), size)); if (mips) i.GenerateMipmaps(); var t = ImageTexture.CreateFromImage(i); kept.Add(t); RenderingServer.GlobalShaderParameterSet(g, t); }
        var l = p.J.GetProperty("land"); int w = Pack.I(l, "w"), h = Pack.I(l, "h"); T("map", "g_map", Image.Format.Rgba8, 1, 2048, 2048, false); T("top", "g_top", Image.Format.Rg8, 1, 2048, 2048, false); T("land", "g_land", Image.Format.Rh, 2, w, h, false); T("noise", "g_noise", Image.Format.Rgba8, 1, 256, 256, true);
        var b = Pack.Fs(l.GetProperty("box")); var at = Pack.Fs(p.J.GetProperty("at")); landK = b[2]; if (w != h) GD.PushError("the picture of the land has to be square"); RenderingServer.GlobalShaderParameterSet("g_land_box", new Vector4(b[0], b[1], at[0], at[1]));
    }
    const float U = World.U; readonly World world = new(); Feel feel; Node3D root; Camera3D cam; DirectionalLight3D sun; Godot.Environment env; Traffic traffic; Dictionary<string, CarKind> kinds; People people; Label hud; readonly List<Car> cars = new(); readonly List<CarSim> sims = new(); readonly List<Traffic.Driver> drivers = new(); readonly List<(double x, double y)> bodies = new();
    class Walker { public People.Body B; public double X, Y, Face, Speed, Want, Wait, Side, Off; public int A, To; } readonly List<Walker> folk = new(); readonly Random rnd = new(11);
    double px, py, pvx, pvy, pface, wind = 1; People.Body me; Car car; Car mine; double yaw, pitch = 0.28, lookT, t; double gx, gy, gz, cd = 86; bool cinit; double cyaw, cyawV, cgy, cay, ccy, crush, cfov = 57, clean; bool chase; double hour = 13; float night = -1, nightTo; bool auto; readonly Dictionary<string, string> args = new(); int shotAt = -1;

    public override void _Ready()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); foreach (var a in OS.GetCmdlineUserArgs()) { var s = a.TrimStart('-').Split('=', 2); args[s[0]] = s.Length > 1 ? s[1] : ""; } if (args.TryGetValue("pack", out var pk)) { Packer.Run(pk, ProjectSettings.GlobalizePath("res://data"), s => GD.Print(s)); GetTree().Quit(); return; } feel = new Feel(); if (args.ContainsKey("check")) { Check(); GetTree().Quit(); return; }
        root = new Node3D { Scale = Vector3.One / U }; AddChild(root); Air(); world.Build(root);
        env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = world.Sky, ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size32 }, AmbientLightSource = Godot.Environment.AmbientSource.Disabled, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled, TonemapMode = Godot.Environment.ToneMapper.Linear }; look = new Look(); AddChild(new WorldEnvironment { Environment = env, Compositor = new Compositor { CompositorEffects = new Godot.Collections.Array<CompositorEffect> { look } } });
        sun = new DirectionalLight3D { ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits, DirectionalShadowMaxDistance = 150, DirectionalShadowSplit1 = 0.2f, ShadowBias = 0.05f, ShadowNormalBias = 1.2f, LightAngularDistance = 0 }; AddChild(sun); cam = new Camera3D { Near = 0.25f, Far = 12000, Current = true }; AddChild(cam);
        traffic = new Traffic(); kinds = CarKind.Load(world); people = new People(world); px = feel.At[0]; py = feel.At[1]; yaw = pface = feel.At[2]; if (args.TryGetValue("at", out var stand)) { var f = Array.ConvertAll(stand.Split(","), v => double.Parse(v, System.Globalization.CultureInfo.InvariantCulture)); px = f[0]; py = f[1]; yaw = pface = f[2]; } Tier(Math.Max(0, Array.IndexOf(Tiers, args.GetValueOrDefault("q", "high")))); toldAt = -9; me = people.Make(root, 0, 0.1); Fill(); if (args.TryGetValue("hour", out var hh)) hour = double.Parse(hh, System.Globalization.CultureInfo.InvariantCulture);
        hud = new Label { Position = new Vector2(24, 18), Text = "" }; hud.AddThemeFontSizeOverride("font_size", 22); hud.AddThemeColorOverride("font_outline_color", Colors.Black); hud.AddThemeConstantOverride("outline_size", 6); AddChild(hud); SetNight(true); GD.Print($"built in {clock.ElapsedMilliseconds} ms: {world.Tris} triangles, {world.Draws} things to draw, {world.Lamps.Count} lamps, {folk.Count} people, {drivers.Count} cars in the traffic"); clean = 0;
        if (args.ContainsKey("shot")) { shotAt =  int.Parse(args.GetValueOrDefault("after", "40")); if (args.ContainsKey("auto")) { auto = true; GetIn(mine); traffic.Put(autoD = new Traffic.Driver { C = mine, V0 = 420 }, Near(px, py)); } hud.Visible = false; } else if (args.ContainsKey("bench")) { auto = true; bench = new Bench(double.Parse(args["bench"])); DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); GetIn(mine); traffic.Put(autoD = new Traffic.Driver { C = mine, V0 = 330 }, Near(px, py)); } else Input.MouseMode = Input.MouseModeEnum.Captured;
    }
    int Near(double x, double y, int maxCode = 0) { int b = 0; double bd = 1e18; for (int i = 0; i < traffic.ND.Count; i++) { var n = traffic.ND[i]; double d = (n.X - x) * (n.X - x) + (n.Y - y) * (n.Y - y); if (n.Code <= maxCode && d < bd) { bd = d; b = i; } } return b; }
    void Add(Car c) { cars.Add(c); sims.Add(c.Sim); }
    void Fill()
    {
        // his car, at the kerb outside
        int k = Near(px, py); var n = traffic.ND[k]; var m = traffic.ND[n.To[0]]; double a = Math.Atan2(m.Y - n.Y, m.X - n.X), s = Math.Sign((px - n.X) * Math.Sin(a) - (py - n.Y) * Math.Cos(a)); mine = kinds["polo"].Make(root, feel); mine.Sim.Player = true; mine.Sim.X = n.X + Math.Sin(a) * s * (n.Hw - 24); mine.Sim.Y = n.Y - Math.Cos(a) * s * (n.Hw - 24); if (args.ContainsKey("empty")) mine.Sim.X += 400; mine.Sim.Angle = s > 0 ? a : a + Math.PI; Add(mine);
        // fifteen in the traffic, all of them within sight of the street or coming to it
        string[] sorts = { "micra", "micra", "van", "micra", "subaru", "micra", "micra", "van", "tractor", "micra", "subaru", "micra", "van", "micra", "micra" }; uint[] paint = { 0xb3202c, 0x1d56a8, 0xe8e6de, 0x33373c, 0x2c5a40, 0x8a8f96, 0x6d1f2a, 0x24406b, 0xc9b98a }; var on = new List<int>(); for (int i = 0; i < traffic.ND.Count; i++) { var q = traffic.ND[i]; double d = Math.Sqrt((q.X - px) * (q.X - px) + (q.Y - py) * (q.Y - py)); if (q.Code <= 2 && d > 200 && d < 2600 && q.To.Length > 1) on.Add(i); }
        int nc = int.Parse(args.GetValueOrDefault("cars", "15")), np = int.Parse(args.GetValueOrDefault("people", "30")); for (int i = 0; i < nc; i++) { string sort = sorts[i % sorts.Length]; uint p = paint[i % paint.Length]; var c = kinds[sort].Make(root, feel, sort == "micra" ? new Color((p << 8) | 255).SrgbToLinear() : null); var d = new Traffic.Driver { C = c, V0 = sort == "tractor" ? 110 : 165 + rnd.NextDouble() * 80 }; traffic.Put(d, on[(int)((i + 0.5) / nc * on.Count)]); drivers.Add(d); Add(c); }
        // thirty on the footpaths
        var by = new List<int>(); for (int i = 0; i < traffic.ND.Count; i++) { var q = traffic.ND[i]; if (q.Code <= 2 && Math.Abs(q.X - px) < 1500 && Math.Abs(q.Y - py) < 1500 && q.To.Length > 1) by.Add(i); }
        for (int i = 0; i < np; i++) { var w = new Walker { B = people.Make(root, 1 + i % (people.Kinds - 1), rnd.NextDouble()), A = by[(i * 37 + 5) % by.Count], Side = i % 2 == 0 ? 1 : -1, Off = 3 + rnd.NextDouble() * 9, Want = 26 + rnd.NextDouble() * 14, Wait = i % 5 == 0 ? 20 : 0 }; w.To = traffic.ND[w.A].To[rnd.Next(traffic.ND[w.A].To.Length)]; (w.X, w.Y) = Path(w, traffic.ND[w.A]); folk.Add(w); }
    }
    // a place on the footpath beside a bit of road
    (double, double) Path(Walker w, in Traffic.Node at) { var n = traffic.ND[w.A]; var m = traffic.ND[w.To]; double a = Math.Atan2(m.Y - n.Y, m.X - n.X), o = (at.Hw + w.Off) * w.Side; return (at.X + Math.Sin(a) * o, at.Y - Math.Cos(a) * o); }
    void Folk(double dt)
    {
        foreach (var w in folk)
        {
            double speed = 0; if (w.Wait > 0) w.Wait -= dt; else { var (tx, ty) = Path(w, traffic.ND[w.To]); double dx = tx - w.X, dy = ty - w.Y, d = Math.Sqrt(dx * dx + dy * dy); if (d < 14) { int o = w.A; w.A = w.To; w.To = traffic.Onward(o, w.A); var q = traffic.ND[w.To]; if (Math.Abs(q.X - feel.At[0]) > 1700 || Math.Abs(q.Y - feel.At[1]) > 1700) { w.To = o; w.Side = -w.Side; } if (rnd.NextDouble() < 0.05) w.Wait = 2 + rnd.NextDouble() * 6; } else { double turn = CarSim.WrapA(Math.Atan2(dy, dx) - w.Face); w.Face += turn * Math.Min(1, dt * 5); speed = w.Want * Math.Max(0.2, Math.Cos(turn)); } }
            w.Speed += (speed - w.Speed) * Math.Min(1, dt * 5); w.X += Math.Cos(w.Face) * w.Speed * dt; w.Y += Math.Sin(w.Face) * w.Speed * dt; Push(ref w.X, ref w.Y, 6, true); w.B.Show(w.X, w.Y, feel.Ground(w.X, w.Y), w.Face, w.Speed, dt);
        }
    }
    void Push(ref double x, ref double y, double r, bool all)
    {
        foreach (var b in feel.BoxesBy(x, y)) Feel.PushOut(ref x, ref y, b.X, b.Y, b.W / 2, b.H / 2, b.A, r); foreach (var q in feel.TreesBy(x, y)) { double dx = x - q.X, dy = y - q.Y, d = Math.Sqrt(dx * dx + dy * dy), m = q.R * 0.3 + r; if (d < m && d > 0.01) { x = q.X + dx / d * m; y = q.Y + dy / d * m; } }
        if (all) foreach (var c in sims) if (Math.Abs(c.X - x) < 90 && Math.Abs(c.Y - y) < 90) Feel.PushOut(ref x, ref y, c.X, c.Y, c.Len / 2, c.Wid / 2, c.Angle, r * 0.6);
    }

    // ---- what's pressed. The stick: nothing under 0.18, then a soft curve; the triggers from 0.06. As the browser game has it
    static bool K(Key k) => Input.IsPhysicalKeyPressed(k); static int Pad => Input.GetConnectedJoypads().Count > 0 ? Input.GetConnectedJoypads()[0] : -1; static double Axis(JoyAxis a) => Pad < 0 ? 0 : Input.GetJoyAxis(Pad, a); static bool Btn(JoyButton b) => Pad >= 0 && Input.IsJoyButtonPressed(Pad, b);
    static double Curve(double v, double dz, double p) { double a = Math.Abs(v); return a < dz ? 0 : Math.Sign(v) * Math.Pow(Math.Min(1, (a - dz) / (1 - dz)), p); }
    static Pedals Hands()
    {
        double up = Axis(JoyAxis.TriggerRight), dn = Axis(JoyAxis.TriggerLeft); up = up < 0.06 ? 0 : (up - 0.06) / 0.94; dn = dn < 0.06 ? 0 : (dn - 0.06) / 0.94; bool ku = K(Key.W) || K(Key.Up), kd = K(Key.S) || K(Key.Down);
        return new Pedals { Up = ku || up > 0, Down = kd || dn > 0, UpAmt = ku ? 1 : up, DownAmt = kd ? 1 : dn, Hand = K(Key.Space) || Btn(JoyButton.A), Boost = K(Key.Shift) || Btn(JoyButton.B), Steer = Math.Clamp((K(Key.D) || K(Key.Right) ? 1 : 0) - (K(Key.A) || K(Key.Left) ? 1 : 0) + Curve(Axis(JoyAxis.LeftX), 0.18, 1.7) + (Btn(JoyButton.DpadRight) ? 1 : 0) - (Btn(JoyButton.DpadLeft) ? 1 : 0), -1, 1) };
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (args.ContainsKey("shot") || auto) return; if (e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured && car == null) { yaw += m.Relative.X * 0.0026; pitch = Math.Clamp(pitch + m.Relative.Y * 0.002, -0.05, 0.9); lookT = t; }
        if (e is InputEventMouseButton { Pressed: true }) Input.MouseMode = Input.MouseModeEnum.Captured; if (e is InputEventKey { Pressed: true, Echo: false } k) { if (k.PhysicalKeycode == Key.F) InOut(); if (k.PhysicalKeycode == Key.G) Tier((tier + 1) % 4); if (k.PhysicalKeycode == Key.N) hour = nightTo > 0.5 ? 13 : 23; if (k.PhysicalKeycode == Key.Escape) { if (Input.MouseMode == Input.MouseModeEnum.Captured) Input.MouseMode = Input.MouseModeEnum.Visible; else GetTree().Quit(); } if (k.PhysicalKeycode == Key.F11) DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen); }
        if (e is InputEventJoypadButton { Pressed: true } j) { if (j.ButtonIndex == JoyButton.Y) InOut(); if (j.ButtonIndex == JoyButton.Back) hour = nightTo > 0.5 ? 13 : 23; }
    }
    void GetIn(Car c) { car = c; c.Sim.Player = true; drivers.RemoveAll(d => d.C == c); me.Root.Visible = false; chase = false; }
    void InOut()
    {
        if (car != null) { if (Math.Abs(car.Sim.Speed) > 60) return; var c = car.Sim; double s = Math.Sin(c.Angle), k = Math.Cos(c.Angle); px = c.X + s * (c.Wid / 2 + 9); py = c.Y - k * (c.Wid / 2 + 9); Push(ref px, ref py, 7, true); pvx = pvy = 0; pface = yaw = c.Angle; car = null; cinit = false; me.Root.Visible = true; return; }
        Car best = null; double bd = 62; foreach (var c in cars) { double d = Math.Sqrt((c.Sim.X - px) * (c.Sim.X - px) + (c.Sim.Y - py) * (c.Sim.Y - py)); if (d < bd) { bd = d; best = c; } } if (best != null) GetIn(best);
    }
    void OnFoot(double dt)
    {
        double f = (K(Key.W) || K(Key.Up) ? 1 : 0) - (K(Key.S) || K(Key.Down) ? 1 : 0) - Curve(Axis(JoyAxis.LeftY), 0.2, 1), r = (K(Key.D) || K(Key.Right) ? 1 : 0) - (K(Key.A) || K(Key.Left) ? 1 : 0) + Curve(Axis(JoyAxis.LeftX), 0.18, 1.7), lx = Curve(Axis(JoyAxis.RightX), 0.2, 1), ly = Curve(Axis(JoyAxis.RightY), 0.2, 1), l = Math.Sqrt(f * f + r * r); if (l > 1) { f /= l; r /= l; l = 1; } bool run = (K(Key.Shift) || Axis(JoyAxis.TriggerRight) > 0.3) && wind > 0.02;
        if (lx != 0 || ly != 0) { yaw += lx * 2.6 * dt; pitch = Math.Clamp(pitch + ly * 1.4 * dt, -0.05, 0.9); lookT = t; } wind = Math.Clamp(wind + (run && l > 0.08 ? -dt / 9 : dt / (l > 0.08 ? 7 : 4)), 0, 1);
        double top = (run ? 122 : 58) * l, a = yaw + Math.Atan2(r, f), tx = l > 0.08 ? Math.Cos(a) * top : 0, ty = l > 0.08 ? Math.Sin(a) * top : 0, ax = tx - pvx, ay = ty - pvy, d = Math.Sqrt(ax * ax + ay * ay), most = (l > 0.08 ? run ? 430 : 400 : 560) * dt; if (d > most) { pvx += ax / d * most; pvy += ay / d * most; } else { pvx = tx; pvy = ty; }
        double ox = px, oy = py; px += pvx * dt; py += pvy * dt; Push(ref px, ref py, 7, true); double sp = Math.Sqrt(pvx * pvx + pvy * pvy), went = dt > 0 ? Math.Sqrt((px - ox) * (px - ox) + (py - oy) * (py - oy)) / dt : 0; if (sp > 4) pface += CarSim.WrapA(Math.Atan2(pvy, pvx) - pface) * Math.Min(1, dt * 12);
        me.Show(px, py, feel.Ground(px, py), pface, Math.Min(sp, went + 6), dt); if (l > 0.08 && t - lookT > 1.2 && f > -0.3) yaw += CarSim.WrapA(Math.Atan2(r, f)) * Math.Min(1, dt * (Math.Abs(r) > 0.05 ? 1.5 : 1));
    }

    // ---- the two cameras: behind him, and behind the car
    static Vector3 P(double x, double h, double y) => new((float)(x / U), (float)(h / U), (float)(y / U));
    void Behind(double dt)
    {
        double g = feel.Ground(px, py); if (!cinit) { cinit = true; gx = px; gy = g; gz = py; cd = 86; } double k = Math.Min(1, dt * 14), cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch), d = 86; gx += (px - gx) * k; gz += (py - gz) * k; gy += (g - gy) * Math.Min(1, dt * 9);
        for (double q = 14; q <= 86; q += 8) if (feel.Inside(gx - cy * cp * q, gz - sy * cp * q, 7)) { d = Math.Max(12, q - 10); break; } cd += (d - cd) * Math.Min(1, dt * (d < cd ? 18 : 4)); double X = gx - cy * cp * cd - sy * 9, Z = gz - sy * cp * cd + cy * 9, Y = Math.Max(gy + 31 + sp * cd, feel.Ground(X, Z) + 9);
        cam.Position = P(X, Y, Z); cam.LookAt(P(gx + cy * 60 - sy * 9, gy + 31 - sp * 40, gz + sy * 60 + cy * 9)); cam.Fov = 62;
    }
    void Chase(double dt)
    {
        var c = car.Sim; if (!chase) { chase = true; cyaw = c.Angle; cyawV = 0; cgy = feel.Ground(c.X, c.Y); cay = cgy; ccy = double.NaN; clean = 0; } double err = CarSim.WrapA(c.Angle - cyaw); cyawV += (4.2 * 4.2 * err - 8.4 * cyawV) * dt; cyaw += cyawV * dt; double e2 = CarSim.WrapA(c.Angle - cyaw); if (Math.Abs(e2) > 1.2) cyaw = c.Angle - Math.Sign(e2) * 1.2;
        double sp = Math.Sqrt(c.Vx * c.Vx + c.Vy * c.Vy), s01 = Math.Min(1.4, sp / 625), rush = c.Boosting || c.Turbo > 0 ? 1 : 0; crush += (rush - crush) * Math.Min(1, (rush > 0 ? 7 : 2.2) * dt); double dist = 150 + sp * 0.04 + crush * 10, hgt = 66 + sp * 0.012 + (car.Kind.Name == "van" ? 8 : 0), fx = Math.Cos(cyaw), fy = Math.Sin(cyaw), sh = c.Shake * 0.35 + crush * s01 * 0.5, cx = c.X - fx * dist, cz = c.Y - fy * dist, h = feel.Ground(c.X, c.Y);
        cgy += (h - cgy) * Math.Min(1, 8 * dt); cay += (feel.Ground(c.X + fx * 140, c.Y + fy * 140) - cay) * Math.Min(1, 4 * dt); double top = cgy + 24, Y = Math.Max(cgy + hgt, feel.Ground(cx, cz) + 30); foreach (double q in new[] { 0.25, 0.5, 0.75 }) { double g = feel.Ground(cx + (c.X - cx) * q, cz + (c.Y - cz) * q) + 12; if ((1 - q) * Y + q * top < g) Y = (g - q * top) / (1 - q); } if (double.IsNaN(ccy)) ccy = Y; ccy += (Y - ccy) * Math.Min(1, (Y > ccy ? 10 : 4) * dt); double J() => (rnd.NextDouble() * 2 - 1) * sh;
        cam.Position = P(cx + J(), Math.Max(ccy, feel.Ground(cx, cz) + 18) + J(), cz + J()); cam.LookAt(P(c.X + fx * 140, (cgy + cay) / 2 + 20, c.Y + fy * 140)); clean += (Math.Clamp(cyawV * s01 * 0.1, -0.055, 0.055) - clean) * Math.Min(1, 5 * dt); cam.RotateObjectLocal(Vector3.Back, (float)-clean); double fov = 57 + 12 * Math.Pow(Math.Min(1.1, s01), 1.6) + crush * 11; cfov += (fov - cfov) * Math.Min(1, (fov > cfov ? 5 : 2.5) * dt); cam.Fov = (float)cfov;
    }

    // ---- how good it looks. G goes round them
    static readonly string[] Tiers = { "low", "medium", "high", "ultra" }; int tier = 2; double toldAt = -9;
    void Tier(int q)
    {
        tier = q; var v = GetViewport(); v.Msaa3D = q == 0 ? Viewport.Msaa.Disabled : q == 1 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Msaa4X; v.Scaling3DScale = q == 0 ? 0.75f : q == 3 ? 1.25f : 1; RenderingServer.DirectionalShadowAtlasSetSize(q < 2 ? 2048 : q == 2 ? 4096 : 8192, true); RenderingServer.DirectionalSoftShadowFilterSetQuality(q == 0 ? RenderingServer.ShadowQuality.Hard : q < 3 ? RenderingServer.ShadowQuality.SoftLow : RenderingServer.ShadowQuality.SoftHigh);
        sun.DirectionalShadowMode = q < 2 ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Parallel4Splits; sun.DirectionalShadowMaxDistance = q == 0 ? 90 : q == 1 ? 150 : q == 2 ? 260 : 420; sun.DirectionalShadowSplit1 = q < 2 ? 0.2f : 0.07f; sun.DirectionalShadowSplit2 = 0.2f; sun.DirectionalShadowSplit3 = 0.45f; sun.LightAngularDistance = q == 3 ? 0.5f : 0; look.Corners = q >= 2; look.Glow = q == 3; toldAt = t;
    }

    // ---- day and night: two sets of numbers out of the browser game, and somewhere between them
    void SetNight(bool now = false)
    {
        nightTo = hour > 20.5 || hour < 6.5 ? 1 : 0; float n = now ? nightTo : Mathf.MoveToward(night, nightTo, (float)GetProcessDeltaTime() / 3); if (n == night) return; night = n; var d = world.Light.GetProperty("13"); var e = world.Light.GetProperty("23"); Vector3 V(JsonElement a) { var f = Pack.Fs(a); return new(f[0], f[1], f[2]); } float Mix(float a, float b) => a + (b - a) * n;
        void G(string k, Variant v) => RenderingServer.GlobalShaderParameterSet(k, v); var hd = d.GetProperty("hemi"); var he = e.GetProperty("hemi"); G("g_sky", (V(hd[0]) * hd[2].GetSingle()).Lerp(V(he[0]) * he[2].GetSingle(), n) / Mathf.Pi); G("g_ground", (V(hd[1]) * hd[2].GetSingle()).Lerp(V(he[1]) * he[2].GetSingle(), n) / Mathf.Pi); var fd = Pack.Fs(d.GetProperty("fog")); var fe = Pack.Fs(e.GetProperty("fog")); G("g_fog", new Vector4(Mix(fd[0], fe[0]), Mix(fd[1], fe[1]), Mix(fd[2], fe[2]), 1)); G("g_night", n);
        var sd = d.GetProperty("sun"); var se = e.GetProperty("sun"); var c = V(sd[0]).Lerp(V(se[0]), n); sun.LightColor = new Color(c.X, c.Y, c.Z).LinearToSrgb(); sun.LightEnergy = Mix(sd[1].GetSingle(), se[1].GetSingle()) / Mathf.Pi; var to = V(sd[2]).Lerp(V(se[2]), n).Normalized(); sun.LookAtFromPosition(to, Vector3.Zero, Vector3.Right); G("g_sun", to); float ex = Mix(d.GetProperty("exposure").GetSingle(), e.GetProperty("exposure").GetSingle());
        float[] Two(string k) { var a = Pack.Fs(air.GetProperty("13").GetProperty(k)); var b = Pack.Fs(air.GetProperty("23").GetProperty(k)); for (int i = 0; i < a.Length; i++) a[i] = Mix(a[i], b[i]); return a; } var A = Two("G"); var R = Two("air"); Vector4 Q(float[] v, int i) => new(v[i], v[i + 1], v[i + 2], v[i + 3]);
        G("g_k", new Vector4(A[4], A[5], A[6], landK)); G("g_cloud", Q(A, 8)); G("g_win", Q(A, 12)); look.Now = new Look.Hour { Fog = new(Mix(fd[0], fe[0]), Mix(fd[1], fe[1]), Mix(fd[2], fe[2]), 0), FogAt = new(Mix(fd[3], fe[3]), Mix(fd[4], fe[4]), A[12], A[13]), Sun = Q(R, 0), Haze = Q(R, 4), Darks = Q(A, 32), Lights = Q(A, 36), Exposure = ex, Night = n };
        foreach (var q in world.Shut) q.Visible = hour < 9 || hour >= 17.5;
    }

    // the soft dark under everybody and every car, lying the way the ground does
    MultiMeshInstance3D under;
    void Under()
    {
        if (under == null) { under = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new PlaneMesh { Size = Vector2.One }, InstanceCount = folk.Count + cars.Count + 1 }, MaterialOverride = new ShaderMaterial { Shader = world.Sh("under"), RenderPriority = 1 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-1e5f, -1e4f, -1e5f), new Vector3(2e5f, 2e4f, 2e5f)) }; root.AddChild(under); } int i = 0;
        void Put(double x, double y, double a, double l, double w) { double e = Math.Min(w, 20) * 0.5, c = feel.Ground(x, y); var X = new Vector3((float)(2 * e), (float)(feel.Ground(x + e, y) - feel.Ground(x - e, y)), 0); var Z = new Vector3(0, (float)(feel.Ground(x, y + e) - feel.Ground(x, y - e)), (float)(2 * e)); X /= X.X; Z /= Z.Z; float s = (float)Math.Sin(a), k = (float)Math.Cos(a); under.Multimesh.SetInstanceTransform(i++, new Transform3D((X * k + Z * s) * (float)l, Vector3.Up, (Z * k - X * s) * (float)w, new Vector3((float)x, (float)c + 1.2f, (float)y))); }
        foreach (var w in folk) Put(w.X, w.Y, w.Face, 14, 17); foreach (var c in cars) Put(c.Sim.X, c.Sim.Y, c.Sim.Angle, c.Sim.Len * 1.12, c.Sim.Wid * 1.25); if (car == null) Put(px, py, pface, 14, 17); under.Multimesh.VisibleInstanceCount = i;
    }

    // headlights: real ones for his car and the four cars nearest the eye
    readonly List<SpotLight3D> beams = new(); readonly List<Car> near = new();
    void Beams()
    {
        if (beams.Count == 0) for (int i = 0; i < 5; i++) { var s = new SpotLight3D { LightColor = new Color(1, 0.95f, 0.84f), SpotRange = 55, SpotAngle = 34, SpotAngleAttenuation = 1.6f, SpotAttenuation = 0.3f, Visible = false }; AddChild(s); beams.Add(s); }
        bool on = night > 0.4f; if (!on) { if (beams[0].Visible) foreach (var b in beams) b.Visible = false; return; } var e = cam.GlobalPosition * U; near.Clear(); near.AddRange(cars); near.RemoveAll(c => c == mine && car != mine); near.Sort((a, b) => D(a).CompareTo(D(b))); double D(Car c) => c == car ? -1 : (c.Sim.X - e.X) * (c.Sim.X - e.X) + (c.Sim.Y - e.Z) * (c.Sim.Y - e.Z);
        for (int i = 0; i < beams.Count; i++) { bool y = i < near.Count; beams[i].Visible = y; if (!y) continue; var g = near[i].Root.GlobalTransform; var f = g.Basis.X.Normalized(); var at = g.Origin + f * (near[i].Kind.Len * 0.5f / U) + Vector3.Up * (13 / U); beams[i].LookAtFromPosition(at, at + f - Vector3.Up * 0.13f); beams[i].LightEnergy = 40; }
    }

    Traffic.Driver autoD; Bench bench;
    // steps 5 and 6 of STATUS.md with real key presses: [second, key, down or up]
    int playAt; double playT, deep, far; static readonly (double t, Key k, bool down)[] Play = { (0.5, Key.W, true), (2.5, Key.Shift, true), (5, Key.W, false), (5, Key.Shift, false), (5.2, Key.A, true), (8, Key.A, false), (9, Key.F, true), (9.1, Key.F, false), (9.5, Key.W, true), (13, Key.W, false), (13, Key.S, true), (15.5, Key.S, false), (17, Key.F, true), (17.1, Key.F, false), (18, Key.D, true), (20, Key.D, false), (21, Key.Escape, false) };
    void PlayOn(double dt)
    {
        playT += dt; if (playAt == 0 && playT < 0.1) { px = feel.At[0]; py = feel.At[1]; GD.Print($"stood at {px:0},{py:0}"); } if (car == null) { if (feel.Inside(px, py, 0)) deep++; far = Math.Max(far, Math.Sqrt(pvx * pvx + pvy * pvy)); }
        while (playAt < Play.Length && playT > Play[playAt].t) { var q = Play[playAt++]; if (q.k == Key.F && q.down && car == null) { px = mine.Sim.X + Math.Sin(mine.Sim.Angle) * 40; py = mine.Sim.Y - Math.Cos(mine.Sim.Angle) * 40; } Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = q.k, Keycode = q.k, Pressed = q.down }); GD.Print($"{playT:0.0}s {(car == null ? "on foot" : "driving")} at {(car == null ? px : car.Sim.X):0},{(car == null ? py : car.Sim.Y):0} going {(car == null ? Math.Sqrt(pvx * pvx + pvy * pvy) : car.Sim.Speed):0}, then {q.k} {(q.down ? "down" : "up")}"); }
        if (playAt == Play.Length) { GD.Print($"fastest on foot {far:0} (the browser game: walk 58, run 122); frames spent inside a wall: {deep}"); GetTree().Quit(); }
    }

    public override void _Process(double raw)
    {
        Watch.Beat(); Watch.At = "start of the frame";
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); double dt = Math.Min(0.033, raw); t += dt; if (args.ContainsKey("play")) PlayOn(dt); if (args.ContainsKey("check")) return; hour += dt / 60; if (hour >= 24) hour -= 24; SetNight();
        Watch.At = "traffic"; bodies.Clear(); foreach (var w in folk) bodies.Add((w.X, w.Y)); if (car == null) bodies.Add((px, py)); foreach (var c in cars) { if (c == car) continue; var d = drivers.Find(q => q.C == c); c.Sim.Step(d == null ? default : traffic.Drive(d, dt, sims, bodies), dt); if (d != null && d.Jam > 14) { d.Way.Reverse(0, 2); d.Jam = 0; d.Back = 1; } }
        Watch.At = "his car"; if (car != null) car.Sim.Step(auto ? traffic.Drive(autoD, dt, sims, bodies) : Hands(), dt); Watch.At = "cars hitting cars"; for (int i = 0; i < sims.Count; i++) for (int j = i + 1; j < sims.Count; j++) CarSim.Collide(sims[i], sims[j]); Watch.At = "showing the cars"; foreach (var c in cars) { c.Parked = c != car && c == mine; c.Show(dt, night); } Watch.At = "people"; Folk(dt);
        Watch.At = "headlights"; Beams(); Under(); Watch.At = "him and the camera";

        if (args.TryGetValue("cam", out var cs)) { var f = Array.ConvertAll(cs.Split(','), v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)); me.Show(px, py, feel.Ground(px, py), pface, 0, dt); cam.Position = new Vector3(f[0], f[1], f[2]) / U; cam.LookAt(new Vector3(f[3], f[4], f[5]) / U); cam.Fov = f[6]; } else if (car != null) Chase(dt); else { OnFoot(dt); Behind(dt); }
        Watch.At = "after"; RenderingServer.GlobalShaderParameterSet("g_time", (float)t); RenderingServer.GlobalShaderParameterSet("g_eye", cam.GlobalPosition * U);
        if (hud.Visible) hud.Text = car != null ? $"{Math.Abs(car.Sim.Speed) * 0.19:0} km/h     F or Y: get out     N: day / night     G: graphics" : "F or Y: get in a car     Shift: run     N: day / night     G: graphics"; if (hud.Visible && t < toldAt + 2.5) hud.Text = "Graphics: " + Tiers[tier].ToUpper();
        if (shotAt > 0 && --shotAt == 0) { GetViewport().GetTexture().GetImage().SavePng(args["shot"]); GetTree().Quit(); } double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; if (bench != null) bench.Metres += Math.Abs(mine.Sim.Speed) * dt / U; if (bench != null && bench.Frame(raw, ms, this)) GetTree().Quit(); Watch.At = "drawing (not our code)";
    }

    // ---- steps 2 and 6 of STATUS.md
    void Check()
    {
        var m = Pack.Open("map.gz").J; GD.Print($"map: {m.GetProperty("ROADS").GetArrayLength()} roads, {m.GetProperty("BUILDINGS").GetArrayLength()} buildings; walls to bump into near the street: {feel.Boxes}");
        foreach (var d in feel.Drives.EnumerateArray())
        {
            var q = d.GetProperty("spec"); var s = d.GetProperty("s0"); double D(JsonElement e, string k) => e.GetProperty(k).GetDouble(); var c = new CarSim { F = feel, Player = true, X = D(s, "x"), Y = D(s, "y"), Angle = D(s, "a"), MaxSpeed = D(q, "maxSpeed"), Accel = D(q, "accel"), Turn = D(q, "turn"), Mass = D(q, "mass"), R = D(q, "r"), Len = D(q, "len"), Wid = D(q, "wid"), Off = D(q, "off"), Hold = D(q, "hold") }; double worst = 0; string w = ""; var log = d.GetProperty("log");
            for (int i = 0; i < 600; i++) { double t = i / 60.0; c.Step(new Pedals { Up = t < 7, Down = t >= 8.2, UpAmt = 1, DownAmt = 1, Steer = t > 2 && t < 3 ? 0.35 : t > 3.4 && t < 4.4 ? -0.35 : t > 5.5 && t < 6 ? 1 : 0, Hand = t > 5.6 && t < 6 }, 1 / 60.0); if (i % 30 == 29) { var l = log[i / 30]; double e = Math.Sqrt(Math.Pow(c.X - l[0].GetDouble(), 2) + Math.Pow(c.Y - l[1].GetDouble(), 2)) / U; w += args.ContainsKey("angles") ? $"\n  t {t:0.00} here a {c.Angle:0.0000} v {c.Speed:0.0} steer {c.Steer:0.000}, there a {l[2].GetDouble():0.0000} v {l[3].GetDouble():0.0}" : $" {e:0.00}"; worst = Math.Max(worst, e); } }
            GD.Print($"{Pack.S(d, "kind")}: ten seconds of the same keys, metres apart each half second:{w}  (worst {worst:0.00})");
        }
    }
}
