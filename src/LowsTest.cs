using Godot;
using System;
using System.Collections.Generic;

/// Tests of walls that stop things and hedges that don't (Lows.cs). --walls=stop: cars driven at them, and whether any stand where they shouldn't. --over, with --headless --fixed-fps 60: him, a guard and somebody out for a walk
public partial class Main
{
    static readonly string[] LowNames = { "wall", "hedge", "fence", "gate", "garden wall" };
    // a good clear length of that sort, with nothing else round it: its middle, and the way across it
    bool LowSpot(Random rn, int sort, double room, out int no, out double x, out double y, out double nx, out double ny)
    {
        for (int go = 0; go < 60000; go++)
        {
            no = rn.Next(feel.Lows); ref readonly var l = ref feel.LowNo(no); if (l.T != sort) continue; double dx = l.Bx - l.Ax, dy = l.By - l.Ay, len = Math.Sqrt(dx * dx + dy * dy); if (len < (sort == 4 ? 28 : 60)) continue; x = (l.Ax + l.Bx) / 2; y = (l.Ay + l.By) / 2; nx = -dy / len; ny = dx / len; if (rn.Next(2) == 0) { nx = -nx; ny = -ny; }
            bool ok = true; for (double u = -room; u <= (sort == 4 ? 14 : 60) && ok; u += 8) { double X = x + nx * u, Y = y + ny * u; if (!Bare(X, Y, sort == 4 ? 9 : 26) || feel.Wet(X, Y, 30) || feel.Deck(X, Y) > -1e8) ok = false; foreach (int i in feel.LowsBy(X, Y)) if (i != no && feel.LowNo(i).Far(X, Y, out _, out _) < 26 && Math.Abs(u) > 30) ok = false; } if (ok) return true;
        }
        no = -1; x = y = nx = ny = 0; return false;
    }
    void LowsStop(Action<string> say)
    {
        int bad = 0; void Is(string what, bool ok) { say($"  {what}: {(ok ? "yes" : "NO")}"); if (!ok) bad++; } say($"{feel.Lows} of them, {feel.LowMs:0} ms to read"); Is("they're there", feel.Lows > 100000); var rn = new Random(4);
        for (int sort = 0; sort < 5; sort++) foreach (var (what, len, wid, v) in new[] { ("a car at 60 km/h", 68.0, 34.0, 315.0), ("one flat out", 68, 34, 620), ("a lorry", 150, 46, 300), ("one with everything done to it, at 30 frames a second", 68, 34, 1050) })
        {
            int n = 0, through = 0; double left = 0; string eg = ""; for (int k = 0; k < (sort == 4 ? 10 : 30); k++)
            {
                if (!LowSpot(rn, sort, sort == 4 ? 70 : 130, out int no, out double x, out double y, out double nx, out double ny)) break; double turn = (k % 3 - 1) * .5, back = (sort == 4 ? 55 : 100) - (v > 1000 ? k * 1.1 : 0), a = Math.Atan2(ny, nx) + turn; var c = new CarSim { F = feel, Player = true, Len = len, Wid = wid, X = x - Math.Cos(a) * back, Y = y - Math.Sin(a) * back, Angle = a, Speed = v, Vx = Math.Cos(a) * v, Vy = Math.Sin(a) * v }; n++;
                bool past = false; double least = 1e9; for (int f = 0; f < (sort == 1 ? 90 : 50) && !past; f++) { c.Step(new Pedals { Up = true, UpAmt = 1 }, v > 1000 ? .033 : 1 / 60.0); double on = (c.X - x) * nx + (c.Y - y) * ny, al = Math.Abs(-(c.X - x) * ny + (c.Y - y) * nx); least = Math.Min(least, c.Speed); if (al < (sort == 1 ? 90 : 20) && on > (sort == 1 ? 45 : 0)) past = true; if (al > (sort == 1 ? 90 : 30)) break; } if (past != (sort == 1)) eg += $" {x:0},{y:0}"; if (past) through++; left += least;
            }
            if (sort == 1) Is($"{what} into a hedge, {n} times: out the far side {through}, slowed to {left / Math.Max(1, n) * .19:0} km/h{(eg == "" ? "" : "; not at" + eg)}", n > 3 && through >= n - 1 && left / n > v * .45 && left / n < v * (len > 90 ? .98 : .93)); else Is($"{what} into a {LowNames[sort]}, {n} times: through it {through}, slowed to {left / Math.Max(1, n) * .19:0} km/h{eg}", n > 3 && through == 0);
        }
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); double sum = 0; for (int i = 0; i < 400000; i++) { ref readonly var l = ref feel.LowNo(rn.Next(feel.Lows)); sum += feel.LowNear(l.Ax + rn.Next(-60, 60), l.Ay + rn.Next(-60, 60)); } double ns = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1e9 / System.Diagnostics.Stopwatch.Frequency / 400000; Is($"asking is quick: {ns:0} ns each", ns < 1500 && sum != 0); say(bad == 0 ? "all as it should be" : $"{bad} WRONG");
    }
    void LowsClear()
    {
        // the road is clear, and so is everywhere there's somebody or something to get to
        int bits = 0, shut = 0; string where = ""; var ND = traffic.ND; for (int i = 0; i < ND.Count; i++) foreach (int j in ND[i].To) { if (ND[i].Code > 3) continue; var p = ND[i]; var q = ND[j]; double dx = q.X - p.X, dy = q.Y - p.Y, d = Math.Sqrt(dx * dx + dy * dy), o = Traffic.Lane(Math.Min(p.Hw, q.Hw)); if (d < 1) continue; for (double u = 0; u <= d; u += 30) { double x = p.X + dx * u / d - dy / d * -o * -1, y = p.Y + dy * u / d - dx / d * o; bits++; if (feel.LowNear(x, y) < 20) { shut++; if (where.Length < 300 && shut % 7 == 1) where += $" {x:0},{y:0}"; } } }
        OverIs($"the roads are clear of them: {shut} places of {bits} where a car keeping to its side would touch one{where}", shut < bits / 2000);
        int door = 0; where = ""; foreach (var s in spots) if (feel.LowNear(s.X, s.Y) < 6) { door++; where += $" {s.Id} {s.X:0},{s.Y:0}"; } foreach (var (id, w) in givers) if (w.StayX < 1e6 && feel.LowNear(w.StayX, w.StayY) < 4) { door++; where += $" {id} {w.StayX:0},{w.StayY:0}"; } OverIs($"nobody and no door is stuck in one: {door} of {spots.Count + givers.Count}{where}", door == 0);
    }

    int ovN = -1, ovCase, ovBad, ovLow, ovTold; double ovX, ovY, ovNx, ovNy, ovTop; readonly Random ovDice = new(11); Walker ovW;
    void OverIs(string what, bool ok) { GD.Print($"  {what}: {(ok ? "yes" : "NO")}"); if (!ok) ovBad++; }
    double OvSide(double x, double y) => (x - ovX) * ovNx + (y - ovY) * ovNy;
    void OverTest(double dt)
    {
        int f = ++ovN, sort = ovCase % 5; bool run = ovCase is >= 5 and < 10; gardaOff = true;
        if (f == 0)
        {
            if (ovCase == 0) LowsClear(); if (ovW != null) { folk.Add(ovW); ovW = null; }
            if (ovCase == 13) { GD.Print(ovBad == 0 ? "all as it should be" : $"{ovBad} WRONG"); GetTree().Quit(); return; } if (!LowSpot(ovDice, ovCase >= 10 ? ovCase is 10 or 12 ? 0 : 1 : sort, 70, out ovLow, out ovX, out ovY, out ovNx, out ovNy)) { OverIs($"somewhere with a {LowNames[sort]}", false); ovN = -1; ovCase++; return; }
            px = ovX - ovNx * 40; py = ovY - ovNy * 40; pvx = pvy = 0; yaw = pface = Math.Atan2(ovNy, ovNx); cinit = false; ovTop = 0; ovTold = 0; weapon = run ? GunNo("shotgun") : 0; life = 100; wind = 1; StandBy(px, py); foreach (var o in folk) if (Far(o.X, o.Y, px, py) < 300) o.X = 1e7;
            if (ovCase < 10) { px = ovX - ovNx * 40; py = ovY - ovNy * 40; HoldKey(Key.W, true); if (run) HoldKey(Key.Shift, true); } else { ovW = folk[0]; folk.RemoveAt(0); Mended(ovW); ovW.B.Root.Visible = true; ovW.Stays = false; ovW.X = ovX - ovNx * 40; ovW.Y = ovY - ovNy * 40; ovW.Face = yaw; ovW.Speed = 0; px = ovX - ovNx * 90; py = ovY - ovNy * 90; if (ovCase == 12) { px = ovX + ovNx * 12.5; py = ovY + ovNy * 12.5; ovW.Foe = new Foe { Arm = "fist" }; ovW.Mood = Mood.Fight; } if (ovCase == 11) { px = ovX + ovNx * 90; py = ovY + ovNy * 90; } }
            return;
        }
        if (ovCase < 10)
        {
            yaw = Math.Atan2(ovNy, ovNx); ovTop = Math.Max(ovTop, me.Root.Position.Y - feel.Ground(me.Root.Position.X, me.Root.Position.Z)); if (ovTold == 0 && OvSide(px, py) > 8 && meOver == null) { ovTold = f; OverIs($"{(run ? "running with a gun" : "walking")} into a {LowNames[sort]}: over it in {f / 60.0:0.0} s, his feet {ovTop:0} up", ovTop > 7 && f > 20); } if (ovTold > 0 && f == ovTold + 5) { HoldKey(Key.W, false); HoldKey(Key.Shift, false); } if (f == 20 && !run) OverIs("  and not through it", OvSide(px, py) < 0);
            if (f == 150) { if (ovTold == 0) OverIs($"over the {LowNames[sort]} ({px:0},{py:0}, {OvSide(px, py):0} from it)", false); HoldKey(Key.W, false); HoldKey(Key.Shift, false); OverIs("  back on the ground", overUp == 0 && meRag == null); ovN = -1; ovCase++; }
        }
        else if (ovCase == 10) { Run(ovW, Math.Atan2(ovNy, ovNx), 104, dt); ovTop = Math.Max(ovTop, ovW.B.Lift); ovW.B.Show(ovW.X, ovW.Y, feel.Ground(ovW.X, ovW.Y), ovW.Face, ovW.Speed, dt); if (f == 120) { OverIs($"somebody running for his life goes over a wall ({OvSide(ovW.X, ovW.Y):0} past it, {ovTop:0} up)", OvSide(ovW.X, ovW.Y) > 10 && ovTop > 7); ovN = -1; ovCase++; } }
        else if (ovCase == 12) { var w = ovW; life = 100; px = ovX + ovNx * 12.5; py = ovY + ovNy * 12.5; FoeOn(w, dt); ovTop = Math.Max(ovTop, w.B.Root.Position.Y - feel.Ground(w.B.Root.Position.X, w.B.Root.Position.Z)); if (f == 240) { OverIs($"somebody fighting him gets over when he stands right behind it ({OvSide(w.X, w.Y):0} past it, {ovTop:0} up)", OvSide(w.X, w.Y) > 0 && ovTop > 7); w.Foe = null; w.Mood = Mood.Calm; ovN = -1; ovCase++; } }
        else { var w = ovW; w.Legs.Kerb = true; double tx = ovX + ovNx * 60, ty = ovY + ovNy * 60; double a = Way(w.Legs, w.X, w.Y, tx, ty, 6, dt); if (f == 30) { bool round = w.Legs.By.Count > 1 || w.Legs.Lost; OverIs($"somebody out for a walk looks for a way round a hedge ({w.Legs.By.Count} corners{(w.Legs.Lost ? ", and there isn't one near" : "")})", round); ovN = -1; ovCase++; } }
    }

    /// --overpic=FILE.png (in a window): him going over a wall, a hedge and a gate, seen from the side, a row each. --lowpic: every one near him drawn as the game feels it, in red, to see that it's where the wall is (with --at and --shot)
    Image ovSheet; int ovRow, ovAt = -1;
    async void OverPic()
    {
        const int W = 400, Ht = 225, N = 8; int f = ++ovAt, sort = new[] { 0, 1, 3 }[ovRow]; if (f == 0) { if (!LowSpot(ovDice, sort, 70, out ovLow, out ovX, out ovY, out ovNx, out ovNy)) { GetTree().Quit(); return; } px = ovX - ovNx * 26; py = ovY - ovNy * 26; StandBy(px, py); px = ovX - ovNx * 26; py = ovY - ovNy * 26; pvx = pvy = 0; pface = Math.Atan2(ovNy, ovNx); cinit = false; pitch = .12; wind = 1; ovSheet ??= Image.CreateEmpty(W * N, Ht * 3, false, Image.Format.Rgb8); }
        yaw = Math.Atan2(ovNy, ovNx) + Math.PI / 2; lookT = t; hud.Visible = false; if (f == 100) HoldKey(Key.A, true); if (f < 114) return; int k = (f - 114) / 7; if (k >= N) { HoldKey(Key.A, false); ovAt = -1; ovSheet.SavePng(args["overpic"]); if (++ovRow == 3) GetTree().Quit(); return; }
        if ((f - 114) % 7 == 0) { int row = ovRow; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var i = GetViewport().GetTexture().GetImage(); i.Convert(Image.Format.Rgb8); int w = i.GetWidth(), h = i.GetHeight(), cw = w / 2, ch = cw * Ht / W; i = i.GetRegion(new Rect2I((w - cw) / 2, (h - ch) / 2, cw, ch)); i.Resize(W, Ht); ovSheet.BlitRect(i, new Rect2I(0, 0, W, Ht), new Vector2I(k * W, row * Ht)); }
    }
    /// (--lowsort=0 to 4: goes to one of that sort first, with his car run into it)
    void LowPic()
    {
        if (int.TryParse(args.GetValueOrDefault("lowsort"), out int so) && LowSpot(ovDice, so, 200, out _, out double sx, out double sy, out double nx, out double ny)) { StandBy(sx - nx * 60, sy - ny * 60); px = sx - nx * 60 - ny * 60; py = sy - ny * 60 + nx * 60; var s = mine.Sim; s.X = sx - nx * 110; s.Y = sy - ny * 110; s.Angle = Math.Atan2(ny, nx); s.Speed = 260; s.Vx = nx * 260; s.Vy = ny * 260; double cx = sx - nx * 60 - ny * 130, cy = sy - ny * 60 + nx * 130; if (args.ContainsKey("lowfar")) { cx = sx + nx * 170 - ny * 40; cy = sy + ny * 170 + nx * 40; } args["cam"] = FormattableString.Invariant($"{cx},75,{cy},{sx},8,{sy},50"); args["above"] = ""; GD.Print($"at {sx:0},{sy:0}"); }
        if (args.ContainsKey("nored")) return; // (--nored: without them, to see the car go through)
        var had = new HashSet<int>(); var m = new StandardMaterial3D { AlbedoColor = new Color(1, .05f, .05f, .55f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }; for (int a = -7; a <= 7; a++) for (int b = -7; b <= 7; b++) foreach (int i in feel.LowsBy(px + a * 150, py + b * 150)) if (had.Add(i)) { var l = feel.LowNo(i); var q = l.AsBox; double g = feel.Ground(q.X, q.Y); var n = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3((float)q.W, (float)l.H, (float)q.H) / U, Material = m } }; double ga = feel.Ground(l.Ax, l.Ay), gb = feel.Ground(l.Bx, l.By); n.Position = P(q.X, (ga + gb) / 2 + l.H / 2, q.Y); n.Rotation = new Vector3(0, (float)-q.A, (float)Math.Atan2(gb - ga, Math.Max(1, q.W))); AddChild(n); }
        GD.Print($"{had.Count} walls and hedges drawn as they're felt");
    }
}
