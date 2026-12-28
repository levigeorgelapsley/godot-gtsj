using Godot;
using System;
using System.Collections.Generic;

/// --film=FOLDER --firstonly=shotgun (with --fixed-fps 60 --resolution 1280x720): one weapon played through before his eyes, taken out, stood, walked, run, aimed, fired, loaded, looked down and up, with a picture at every moment that matters, each a file of its own. --side=TURN,UP,FAR,FOV looks at it from outside, its real self and not a copy
public partial class Main
{
    int fmN = -1, fmStep, fmI; double fmX, fmY, fmA; List<(int at, string name)> fmShots; void FmKey(Key k, bool on) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on });
    void Film()
    {
        if (!ready || t < .6) return; var ids = args.GetValueOrDefault("firstonly", "shotgun").Split(","); int i = GunNo(ids[fmI]); if (fmN < 0) { fmN = 0; fmStep = 0; if (fmI == 0) { fmX = px; fmY = py; fmA = yaw; } px = fmX; py = fmY; yaw = pface = fmA; pvx = pvy = 0; hud.Visible = false; FirstOn(true); foreach (var a in arms) if (a.Id != "fists") GiveGun(a.Id, 60); weapon = 0; swingT = 9; Out(0); if (args.TryGetValue("at", out _)) { } }
        var q = arms[i]; bool swing = q.Grip is Grip.Swing or Grip.Fists, gunny = q.Grip is Grip.Long or Grip.Short; fmN++; stars = 0; heat = 0; life = 100; hunted = false; foreach (var w in folk) if (Far(w.X, w.Y, px, py) < 200) w.X = w.Y = 1e7; int L = (int)(q.Load * 60);
        if (fmShots == null)
        {
            fmShots = new(); void S(int at, string n) => fmShots.Add((at, n)); foreach (int k in new[] { 4, 8, 13, 20 }) S(k, "a-out"); S(45, "b-rest"); foreach (int k in new[] { 80, 90, 100, 110 }) S(k, "c-walk"); foreach (int k in new[] { 128, 134, 142, 150, 158, 166, 174 }) S(k, "d-run"); S(188, "e-stop"); S(200, "e-stop");
            if (gunny) { foreach (int k in new[] { 213, 217, 221, 235 }) S(k, "f-aim"); foreach (int k in new[] { 241, 243, 246, 252, 260 }) S(k, "g-fire"); S(284, "h-lower"); foreach (int k in new[] { 301, 304, 310, 320, 330 }) S(k, "i-hip"); for (int k = 3; k < L + 30; k += k < 18 || k > L - 18 ? 3 : 12) S(360 + k, "j-load"); } else if (swing) for (int k = 2; k < 44; k += 3) { S(210 + k, "g-swing1"); S(270 + k, "h-swing2"); } else { foreach (int k in new[] { 213, 218, 235 }) S(k, "f-aim"); for (int k = 1; k < 60; k += 3) S(240 + k, "g-throw"); }
            if (args.ContainsKey("few")) fmShots.RemoveAll(q => q.at is not (45 or 100 or 134 or 158 or 217 or 235 or 243 or 310 or 218 or 224 or 230 or 242 or 279)); fmShots.Sort((a, b) => a.at.CompareTo(b.at)); int z = 360 + (gunny ? L + 40 : 0); S(z + 20, "y-down"); S(z + 40, "y-down2"); S(z + 70, "z-up"); S(z + 71, "end");
        }
        switch (fmN) { case 1: weapon = i; if (q.Clip > 0) { loaded[i] = q.Clip; spare[i] = q.Most; } loadT = 0; if (i == 0) swingT = 0; break; case 60: FmKey(Key.W, true); break; case 120: FmKey(Key.Shift, true); break; case 180: FmKey(Key.W, false); FmKey(Key.Shift, false); break; case 210: if (swing) lmb = true; else rmb = true; break; case 240: if (!swing) lmb = true; break; case 265: rmb = false; break; case 270: if (swing) lmb = true; break; case 300: if (gunny) lmb = true; break; case 360: if (gunny) { shells = q.Single ? q.Clip - 1 : 0; loadT = 0; Load(true); } break; }
        int zz = 360 + (gunny ? L + 40 : 0); if (fmN >= zz && fmN < zz + 45) gaze = fmN < zz + 25 ? .7 : 1.25; if (fmN > zz + 45) gaze = -.8; if (fmN is > 0 and < 60 or > 180 and < 356) gaze = .02; if (fmN is > 60 and < 180 && args.TryGetValue("rungaze", out var rg)) gaze = double.Parse(rg, System.Globalization.CultureInfo.InvariantCulture);
        if (args.TryGetValue("side", out var sd)) { var f = Array.ConvertAll(sd.Split(','), v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)); if (SeenOn) { var e = cam.GlobalTransform; var mid = e.Origin + (seen.Transform * V(9, -14, -38) / U - e.Origin); var d = e.Basis.X * MathF.Sin(f[0]) + e.Basis.Z * MathF.Cos(f[0]); cam.Position = mid + (d * f[2] + e.Basis.Y * f[1]) / U; cam.LookAt(mid, e.Basis.Y); cam.Fov = f.Length > 3 ? f[3] : 50; } }
        CallDeferred(nameof(FilmShot)); if (fmStep < fmShots.Count && fmShots[fmStep].name == "end" && fmN >= fmShots[fmStep].at) { if (++fmI >= ids.Length) { GetTree().Quit(); fmI = 0; fmN = 0; args.Remove("film"); return; } fmN = -1; fmShots = null; FirstOn(false); }
    }
    async void FilmShot() { if (fmShots == null || fmStep >= fmShots.Count || fmN != fmShots[fmStep].at) return; string n = fmShots[fmStep].name; int at = fmN; fmStep++; if (n == "end") return; string to = args["film"] + args.GetValueOrDefault("firstonly", "shotgun").Split(",")[fmI]; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{to}/{n}-{at:000}.png"); }
}
/// --griplook=FILE.png --firstonly=shotgun: that gun and the hands on it from six sides, and from close by
public partial class Main
{
    int glN, glI; Image glSheet; static readonly (float turn, float up)[] GlFrom = { (0, .25f), (1.57f, .1f), (3.14f, .25f), (4.71f, .1f), (.8f, 1.1f), (3.9f, -.9f) };
    void GripLook()
    {
        if (!ready || t < .6) return; var ids = args.GetValueOrDefault("firstonly", "shotgun").Split(","); int i = GunNo(ids[glI]); hud.Visible = false; if (!first) FirstOn(true); weapon = i; loaded[i] = 1; spare[i] = 1; loadT = 0; swingT = i == 0 ? .1 : 9; aimK = sightK = 0; gaze = 0; seenUp = 1; foreach (var w in folk) w.X = w.Y = 1e7; if (!SeenOn) return; glN++; int k = glN / 3; if (k >= 6) { glSheet.SavePng($"{args["griplook"]}/grip-{ids[glI]}.png"); glN = 0; if (++glI >= ids.Length) { GetTree().Quit(); glI = 0; } return; }
        float far = i is Gid.Shotgun or Gid.Rifle or Gid.Pump or Gid.Hunting or Gid.Hurl or Gid.Hook ? 58 : 38; if (args.TryGetValue("near", out var nr)) far = float.Parse(nr, System.Globalization.CultureInfo.InvariantCulture); if (i > 0) { var o = inHand[i].All; o.Transform = new Transform3D(Ahead_, V(0, 0, -60)); } var h = InHands.Find(q => q.Id == arms[i].Id); var mid = i == 0 ? V(0, -15, -50) : V(0, 0, -60) + Ahead_ * ((h.R.At + (h.L?.At ?? h.R.At)) / 2 * h.Cm); if (args.TryGetValue("on", out var on)) mid = V(0, 0, -60) + Ahead_ * ((on == "L" ? h.L.At : h.R.At) * h.Cm);
        var (a, up) = GlFrom[k]; seen.Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * CmU), V(px, 600, py)); var m = seen.Transform * mid; var d = new Vector3(MathF.Cos(a) * MathF.Cos(up), MathF.Sin(up), MathF.Sin(a) * MathF.Cos(up)); cam.Position = (m + d * far * CmU) / U; cam.LookAt(m / U); cam.Fov = 40; CallDeferred(nameof(GlShot), k, glN % 3);
    }
    async void GlShot(int k, int s) { if (s != 1) return; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var im = GetViewport().GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); im.Resize(640, 360, Image.Interpolation.Lanczos); glSheet ??= Image.CreateEmpty(1920, 720, false, Image.Format.Rgb8); glSheet.BlitRect(im, new Rect2I(0, 0, 640, 360), new Vector2I(k % 3 * 640, k / 3 * 360)); }
}
/// --carlook=FOLDER: him at the wheel, through his own eyes, with each thing that goes out of a window
public partial class Main
{
    int clN = -1; void CarLook()
    {
        if (!ready || t < .6) return; int[] l = { Gid.Pistol, Gid.Revolver, Gid.Sawn, Gid.Smg, Gid.Bomb }; if (clN < 0) { hud.Visible = false; FirstOn(true); foreach (var a in arms) if (a.Id != "fists") GiveGun(a.Id, 60); GetIn(mine); FirstOn(true); } clN++; int k = clN / 60, f = clN % 60; if (k >= l.Length) { GetTree().Quit(); return; } if (f == 0) { weapon = l[k]; loaded[weapon] = Now.Clip; spare[weapon] = 9; loadT = 0; outK = 0; fireT = -9; } rmb = true; stars = 0; car.Sim.Steer = k == 1 ? 1 : k == 2 ? -1 : 0; if (f is 10 or 50) CallDeferred(nameof(ClShot), $"{arms[l[k]].Id}-{f}");
    }
    async void ClShot(string n) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{args["carlook"]}/{n}.png"); }
}
/// --cast=FILE.png: one of each sort of person there is, in rows, for looking at (--from=N: beginning there)
public partial class Main
{
    int csN; readonly List<Walker> castP = new(); void CastPic()
    {
        if (!ready || t < 1) return; if (csN++ == 0) { hud.Visible = false; int from = int.Parse(args.GetValueOrDefault("from", "0")); foreach (var w in folk) { w.X = w.Y = 1e7; w.Stays = true; w.StayX = w.StayY = 1e7; } var n = traffic.ND[Near(px, py)]; var m = traffic.ND[n.To[0]]; double a = Math.Atan2(m.Y - n.Y, m.X - n.X); for (int i = 0; i < 24 && from + i < people.All; i++) { double u = (i % 12 - 5.5) * 15, v = 110 + i / 12 * 34; double x = n.X + Math.Cos(a) * v - Math.Sin(a) * u, y = n.Y + Math.Sin(a) * v + Math.Cos(a) * u; var w = Stand(from + i, x, y, a + Math.PI + .25); castP.Add(w); GD.Print($"cast {from + i}: {people.NameOf(from + i)}"); } csX = n.X; csY = n.Y; csA = a; foreach (var c in cars) { c.Sim.X += 1e6; } drivers.Clear(); if (car == null) { px = n.X - Math.Cos(a) * 200; py = n.Y - Math.Sin(a) * 200; } }
        double g = feel.Ground(csX + Math.Cos(csA) * 130, csY + Math.Sin(csA) * 130); cam.Position = P(csX, g + 42, csY); cam.LookAt(P(csX + Math.Cos(csA) * 130, g + 11, csY + Math.Sin(csA) * 130)); cam.Fov = 44; if (csN == 40) CallDeferred(nameof(CastShot));
    }
    double csX, csY, csA; async void CastShot() { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(args["cast"]); GetTree().Quit(); }
}
