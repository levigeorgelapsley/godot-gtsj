using Godot;
using System;
using System.Collections.Generic;

/// What the display shows of what he has in his hands: the yellow sign, the cross, the wheel they're picked from (and the slowness while it's open), and the scope
public partial class Main
{
    bool qHeld, qPad, wheelOpen; double qFor, slowK = 1; int wheelPick = -1; Vector2 wheelAt; Piece wheelP; ColorRect scopeP; ShaderMaterial scopeM; static readonly StringName kSeen = "seen", kShape = "shape", kPower = "power";

    void WheelMake(Func<Action<Piece>, Control, Piece> p, Func<ShaderMaterial, ColorRect> whole) { wheelP = p(WheelDraw, null); wheelP.Visible = false; scopeP = whole(scopeM = new ShaderMaterial { Shader = world.Sh("scope") }); }
    bool Fits(int i) => has[i] && (car == null && boat is not { Ski: true } || arms[i].Window || i == Gid.Fists && car == null);
    /// with the real time that has gone by: is Q or RB still down, and what's picked? Says how fast the world goes
    double WheelOn(double raw)
    {
        if (qHeld)
        {
            bool down = qPad ? Btn(JoyButton.RightShoulder) : K(Key.Q); qFor += raw; if (MeDown || liftT >= 0 || menuOpen) { qHeld = false; WheelShut(false); }
            else if (!down) { qHeld = false; if (wheelOpen) WheelShut(true); else Change(); } else if (!wheelOpen && qFor > .22) { wheelOpen = true; wheelPick = Array.IndexOf(RoundThem, weapon); wheelAt = Vector2.Zero; wheelP?.QueueRedraw(); At("tick", car?.Sim.X ?? px, car?.Sim.Y ?? py, .7f, .8f); }
        }
        if (wheelOpen) { var s = new Vector2((float)Axis(JoyAxis.RightX), (float)Axis(JoyAxis.RightY)); if (qPad && s.Length() > .5f) WheelPoint(s); } slowK += ((wheelOpen ? .13 : 1) - slowK) * Math.Min(1, raw * 14); if (!wheelOpen && slowK > .99) slowK = 1; return slowK;
    }
    void WheelShut(bool pick) { wheelOpen = false; if (pick && wheelPick >= 0 && Fits(RoundThem[wheelPick])) Take(RoundThem[wheelPick]); wheelPick = -1; }
    void WheelMove(Vector2 by) { wheelAt = (wheelAt + by).LimitLength(90); if (wheelAt.Length() > 34) WheelPoint(wheelAt); }
    void WheelPoint(Vector2 v) { int n = RoundThem.Length, i = (int)Math.Round((Math.Atan2(v.Y, v.X) + Math.PI / 2) / Math.Tau * n); i = (i % n + n) % n; if (i != wheelPick) { wheelPick = i; Click(1700, 0, .03f); } }
    void WheelStep(int by) { int n = RoundThem.Length; for (int k = 1; k <= n; k++) { int i = ((wheelPick + by * k) % n + n) % n; if (Fits(RoundThem[i])) { wheelPick = i; Click(1700, 0, .03f); return; } } }

    static readonly Color[] wedge = new Color[1]; void WheelDraw(Piece p)
    {
        const float r0 = 118, r1 = 318, rim = 330; p.Plate(new Rect2(-rim, -rim, rim * 2, rim * 2), new Color(Stamp.Ink, .72f), rim); int n = RoundThem.Length; for (int i = 0; i < n; i++)
        {
            int w = RoundThem[i]; bool on = i == wheelPick, can = Fits(w); float a = (i - .5f) * MathF.Tau / n - MathF.PI / 2 + .012f, b = a + MathF.Tau / n - .024f; var pts = new Vector2[18]; for (int k = 0; k < 9; k++) { float q = a + (b - a) * k / 8; pts[k] = new Vector2(MathF.Cos(q), MathF.Sin(q)) * (on && can ? r1 + 8 : r1); pts[17 - k] = new Vector2(MathF.Cos(q), MathF.Sin(q)) * r0; }
            p.DrawColoredPolygon(pts, on && can ? Stamp.Whin : can ? new Color(Stamp.Cream, .17f) : new Color(0, 0, 0, .16f)); float m = (a + b) / 2; var c = new Vector2(MathF.Cos(m), MathF.Sin(m)) * 228; var ink = on && can ? Stamp.Ink : new Color(Stamp.Cream, can ? 1 : .20f); if (w == 0 && !on) p.DrawCircle(c, 46, Stamp.Cream, true, -1, true); p.Pic(w == 0 ? "fists" : "g_" + arms[w].Id, c.X, c.Y - (can && arms[w].Clip > 0 ? 6 : 0), w == 0 ? 38 : 47, w == 0 ? Colors.White : ink);
            if (can && arms[w].Clip > 0) { int all = loaded[w] + spare[w]; p.Text(Piece.Bold, all.ToString(), c.X, c.Y + 45, 20, all == 0 ? Stamp.Red : ink, .5f); }
        }
        p.Plate(new Rect2(-r0 + 6, -r0 + 6, r0 * 2 - 12, r0 * 2 - 12), Stamp.Ink, r0 - 6, 3, Stamp.Cream); int s = wheelPick < 0 ? weapon : RoundThem[wheelPick]; var q2 = arms[s]; string name = q2.Name; int z = 30; var l = Split(name); while (z > 16 && Math.Max(Piece.Wide(Piece.Bold, l.a, z), Piece.Wide(Piece.Bold, l.b, z)) > 184) z--; float y = l.b == "" ? 4 : -12; p.Text(Piece.Bold, l.a, 0, y, z, Stamp.Cream, .5f); p.Text(Piece.Bold, l.b, 0, y + z + 3, z, Stamp.Cream, .5f);
        string u = !has[s] ? "Ye haven't got it" : !Fits(s) ? "Not out a window" : q2.Clip == 0 ? "" : $"{loaded[s]} in it, {spare[s]} more"; p.Text(Piece.Plain, u, 0, y + z * (l.b == "" ? 1.3f : 2.4f) + 8, 21, Stamp.Whin, .5f);
        static (string a, string b) Split(string s) { if (s.Length < 13) return (s, ""); int best = -1; for (int i = 0; i < s.Length; i++) if (s[i] == ' ' && (best < 0 || Math.Abs(i - s.Length / 2) < Math.Abs(best - s.Length / 2))) best = i; return best < 0 ? (s, "") : (s[..best], s[(best + 1)..]); }
    }

    // ---- the sign: what he has, what's in it, what's left
    void Sign(Piece p)
    {
        float r = 92, x = page.X - Edge - r + 10, y = page.Y - Edge - r + 10; p.Pic("sign", x, y, r); var a = Now; if (weapon == 0) { p.Pic("fists", x, y + 2, 50); return; } p.Pic("g_" + a.Id, x, y, a.Grip == Grip.Short ? 50 : a.Grip == Grip.Throw ? 54 : 60, Stamp.Ink); if (a.Clip == 0) return;
        if (a.Clip == 2) { int n = loadT > 0 ? Math.Max(shells, loadT < .5 ? 2 : loadT < 1 ? 1 : 0) : shells; for (int i = 0; i < 2; i++) p.Pic(i < n ? "shell" : "shell0", x - r - 8 - i * 34, y + 38, 38); p.Text(Piece.Bold, spare[weapon].ToString(), x - r - 62, y + 62, 30, spare[weapon] == 0 ? Stamp.Red : Stamp.Whin, 1, 8); }
        else { bool th = a.Grip == Grip.Throw; float e = x - r + 14; string s = spare[weapon].ToString(); if (!th) e -= p.Text(Piece.Bold, s, e, y + 70, 32, spare[weapon] == 0 ? Stamp.Red : Stamp.Whin, 1, 8) + 12; p.Text(Piece.Tight, (th ? shells + spare[weapon] : shells).ToString(), e, y + 70, 74, shells == 0 ? Stamp.Red : Stamp.Cream, 1, 10); }
        float ky = a.Clip == 2 ? y - 14 : y - 4; if (loadT > 0 && a.Grip != Grip.Throw) p.Text(Piece.Bold, "LOADIN'", x - r + 6, ky, 19, Stamp.Cream, 1, 6); else if (shells == 0 && spare[weapon] > 0 && a.Grip != Grip.Throw) { string k = byPad ? right : "R"; p.Text(Piece.Bold, "load", x - r + 6, ky, 19, Stamp.Cream, 1, 6); p.Key(k, x - r - 72, ky - 7, 30); } else if (shells == 0 && spare[weapon] == 0) p.Text(Piece.Bold, "EMPTY", x - r + 6, ky, 19, Stamp.Red, 1, 6);
    }
    // ---- the cross: opens up as a thing jumps about, and says when something was hit
    float crossR = 21; void Cross(Piece p)
    {
        float r = crossR, h = (float)Math.Clamp(1 - (t - hitT) / .28, 0, 1); foreach (var (k, w, a) in new[] { (Stamp.Ink, 6f, .75f), (Stamp.Cream, 2.6f, 1f) }) { var c = new Color(k, a); float o = w > 4 ? 1.7f : 0; for (int i = 0; i < 4; i++) { float m = i * MathF.PI / 2 + MathF.PI / 4; p.DrawArc(Vector2.Zero, r, m - .38f - o * .045f, m + .38f + o * .045f, 14, c, w, true); } p.DrawCircle(Vector2.Zero, 2.3f + o, c, true, -1, true); }
        if (h > 0) foreach (var (k, w) in new[] { (Stamp.Ink, 7f), (hitDead ? Stamp.Red : Stamp.Cream, 3.4f) }) for (int i = 0; i < 4; i++) { var d = Vector2.FromAngle(i * MathF.PI / 2 + MathF.PI / 4); p.DrawLine(d * (r - 9 + 6 * h), d * (r + 5 + 8 * h), new Color(k, h), w, true); }
    }
    /// once a frame, from Display
    void GunSigns(double dt)
    {
        bool on = hud.Visible && !bigOpen && !paused && !menuOpen; sign.Visible = car == null && ride == null || outT > 0 || wheelOpen; if (sign.Visible) sign.Say(((weapon * 100L + shells) * 1000 + spare[weapon]) * 200 + (loadT > 0 ? 10 + (int)(loadT * 4) % 90 : 0) + (byPad ? 100 : 0)); bool scoped = scopeK > .5 && car == null; cross.Visible = !scoped && !wheelOpen && !MeDown && liftT < 0 && jack == null && Ranged && ((car ?? ride) == null || outK > .4) && !swims && (boat == null || boat.Row == null && aimK > .4);
        if (cross.Visible) { var a = Now; double wide = a.N > 1 ? a.Spread * 1.1 : a.Spread * (aiming || car != null ? 1.1 : weapon == Gid.Hunting ? 26 : 2) * (1 + hot); double fov = cam.Fov * Math.PI / 180; float to = (float)Math.Clamp(wide / Math.Tan(fov / 2) * page.Y / 2 + 9, 14, 120); crossR += (to - crossR) * (float)Math.Min(1, dt * 18); cross.Position = page / 2; cross.Say((long)(crossR * 2) * 100 + (long)(Math.Clamp(1 - (t - hitT) / .28, 0, 1) * 20) * 2 + (hitDead ? 1 : 0)); }
        wheelP.Visible = wheelOpen; if (wheelOpen) { wheelP.Position = page / 2; wheelP.Say(wheelPick * 100 + weapon + (car != null ? 5000 : 0)); }
        bool sc = scoped && on || warmN is > 2 and < 6; if (scopeP.Visible != sc) scopeP.Visible = sc; if (sc) { scopeM.SetShaderParameter(kSeen, scoped ? 1f : 0f); scopeM.SetShaderParameter(kShape, page.X / page.Y); scopeM.SetShaderParameter(kPower, (float)zoom); }
    }

    // ---------------------------------------------------------------- looking at it all, for pictures
    int warmN; string picGun; float[] picAt; string picHow = "", scene;
    /// --gunpic=ID,TURN,UP,FAR,HOW: him with that in his hands, from close by. HOW: rest, aim, fire, load, swing (and swing.4, that far through one), hold (up to throw). --gunscene=fire, cars, boom, lying, wheel, scope, window, marks: a set piece to take a picture of
    void GunArgs()
    {
        if (args.TryGetValue("gunpic", out var s)) { var f = s.Split(','); picGun = f[0]; GiveGun(picGun, 60); weapon = Math.Max(0, GunNo(picGun)); picAt = f.Length > 3 && f[3] != "0" ? new[] { float.Parse(f[1], Inv), float.Parse(f[2], Inv), float.Parse(f[3], Inv) } : null; picHow = f.Length > 4 ? f[4] : "rest"; } args.TryGetValue("gunscene", out scene); if (scene != null) foreach (var a in arms) if (a.Id != "fists") GiveGun(a.Id, 60);
    }
    static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture; int sceneN; Car sceneCar; Vector3 SceneAt(double on, double side) { double x = px + Math.Cos(pface) * on - Math.Sin(pface) * side, y = py + Math.Sin(pface) * on + Math.Cos(pface) * side; return new((float)x, (float)feel.Ground(x, y), (float)y); }
    void Posed()
    {
        if (picGun != null) { if (picHow is "aim" or "fire" or "hold") aimAt = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); if (picHow == "fire") { if (shells == 0) shells = Now.Clip; loadT = 0; lmb = sceneN % 7 == 0; } if (picHow == "load") { loadT = Now.Load * .5 + .001; } if (picHow.StartsWith("swing")) { swung = true; swingSide = 1; swingT = float.Parse("0" + picHow[5..], Inv) * Math.Min(.62, Now.Rate); } }
        if (scene == null) return; int f = sceneN; if (f == 0) { Forgiven(null); if (args.TryGetValue("gunhour", out var h)) hour = double.Parse(h, Inv); }
        switch (scene)
        {
            case "fire": if (f == 40) { var p = SceneAt(70, 0); Splash(p, false); for (int i = 0; i < 3; i++) { var w = folk[i]; Mended(w); w.B.Root.Visible = true; var q = SceneAt(78 + i * 16, -30 + i * 30); w.X = q.X; w.Y = q.Z; } } if (f == 60) for (int i = 0; i < 3; i++) Torch(folk[i], 9, false); break;
            case "cars": case "boom": if (f == 45) { sceneCar = cars.Find(c => c != mine && c.Kind.Name != "tractor"); drivers.RemoveAll(d => d.C == sceneCar); var p = SceneAt(130, 10); sceneCar.Sim.X = p.X; sceneCar.Sim.Y = p.Z; sceneCar.Sim.Angle = pface + 2.3; sceneCar.Sim.Vx = sceneCar.Sim.Vy = sceneCar.Sim.Speed = 0; } if (f == 50) CarShot(sceneCar, sceneCar.Root.Position, scene == "boom" ? 101 : args.TryGetValue("gunhurt", out var hu) ? double.Parse(hu, Inv) : 60, false); if (scene == "boom" && f == 70 && wrecks.TryGetValue(sceneCar, out var wr)) wr.Lit = 9; break;
            case "marks": if (f is > 20 and < 300 && f % 6 == 0) { var to = SceneAt(60, 0); aimAt = new Vector3(Mathf.Cos((float)pface + Rn(-.2, .2)), Rn(-.12, .1), Mathf.Sin((float)pface + Rn(-.2, .2))).Normalized(); weapon = Gid.Rifle; shells = 30; loadT = 0; fireT = -9; Trigger(); } break;
            case "wheel": if (f == 10) { qHeld = true; } wheelOpen = true; qHeld = false; wheelPick = 5; break;
            case "scope": weapon = Gid.Hunting; rmb = true; break;
            case "window": if (f == 5) { GetIn(mine); weapon = Gid.Smg; roundY = args.TryGetValue("gunturn", out var gt) ? double.Parse(gt, Inv) : .5; } if (f > 5) { roundT = t; shells = 30; forced = true; if (f == 8) lmb = true; } break;
            case "lying": if (f == 5) { for (int i = 1; i < Gid.All; i++) { var p = SceneAt(50 + i / 6 * 26, -45 + i % 6 * 18); lies.Add(new Lie { Gun = i, X = p.X, Y = p.Z, Drops = 999 }); } { var p = SceneAt(50 + 2 * 26, 5); lies.Add(new Lie { Gun = Gid.Tin, X = p.X, Y = p.Z, Drops = 999 }); } lieT = 0; } break;
        }
    }
    // the last word on where it's looked at from
    void GunLook()
    {
        if (args.TryGetValue("gunsheet", out var dir)) { Sheet(dir); return; } if (picGun == null && scene == null) return; sceneN++; if (picAt == null || car != null) return; var at = new Vector3((float)px, (float)feel.Ground(px, py) + 19, (float)py); double a = pface + picAt[0]; cam.LookAtFromPosition((at + new Vector3((float)Math.Cos(a) * picAt[2], picAt[1], (float)Math.Sin(a) * picAt[2])) / U, at / U, Vector3.Up); cam.Fov = 40;
    }
    // --gunsheet=FILE,HOW,TURN,UP,FAR,WIDE: all eleven of them one after another on the one sheet, and quits
    Image sheet; void Sheet(string how)
    {
        var f = how.Split(','); if (!ready || t < 1) return; float N(int i, float d) => f.Length > i ? float.Parse(f[i], Inv) : d; int step = sceneN / 30, at = sceneN % 30; if (step >= 11) { sheet.SavePng(f[0]); GetTree().Quit(); return; } if (at == 0) { picGun = arms[step + 1].Id; picHow = f.Length > 1 ? f[1] : "rest"; aimAt = null; GiveGun(picGun, 60); weapon = step + 1; shells = Now.Clip; loadT = 0; fireT = -9; swingT = 9; throwT = -1; } sceneN++;
        var o = new Vector3((float)px, (float)feel.Ground(px, py) + N(6, 19), (float)py); double a = pface + N(2, .9f); float far = N(4, 60); cam.LookAtFromPosition((o + new Vector3((float)Math.Cos(a) * far, N(3, 8), (float)Math.Sin(a) * far)) / U, o / U, Vector3.Up); cam.Fov = N(5, 34); if (at < 28) return; var im = GetViewport().GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); int h = im.GetHeight(), w = h * 5 / 4; im = im.GetRegion(new Rect2I((im.GetWidth() - w) / 2, 0, w, h)); im.Resize(480, 384, Image.Interpolation.Lanczos); sheet ??= Image.CreateEmpty(1920, 1152, false, Image.Format.Rgb8); if (at == 28) sheet.BlitRect(im, new Rect2I(0, 0, 480, 384), new Vector2I(step % 4 * 480, step / 4 * 384));
    }
    // everything drawn once, small and near, while the loading card is still up: so the graphics card has met it all before it's wanted
    void Warm()
    {
        if (warmN > 12) return; warmN++; var c = cam.GlobalTransform; var at = c.Origin * U - c.Basis.Z.Normalized() * 40; var o = Vector3.Zero; reek.Smoke(at, o, .3f, .3f, .1f, cGrey); reek.Glow(at, o, .3f, .1f, cSpark); reek.Flame(at, .3f, .3f, 1, .2f); reek.Shine(at, .3f, cSpark); reek.Dent(Reek.Hole, at, c.Basis.Z.Normalized(), .2f, .1f); reek.Chunk(at, o, Vector3.One * .1f, Colors.White, .1f); var b = bottles[0]; if (b != null && !b.On) { b.M.Visible = warmN < 12; b.M.Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * .05f), at); }
        foreach (var l in glows) l.Visible = warmN < 12; if (warmN < 12) { flare.Visible = true; flareT = flareFor = .05; flareK = .01; }
    }
}
