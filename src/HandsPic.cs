using Godot;
using System;

/// --firstsheet=FILE[,HOW,HOW...]: everything he can carry, seen through his own eyes, four across, one sheet for each HOW (--firstonly=pistol,rifle: only those, and bigger; --firstzoom=FOV,RIGHT,UP: closer): rest, aim, fire, load, swing, down (looking down), up, run. It writes FILE-HOW.png, and quits
public partial class Main
{
    Image firstSheet; int fsN, fsHow; double fsYaw;
    void FirstSheet(string how)
    {
        if (!ready || t < 1) return; var f = how.Split(','); var hows = f.Length > 1 ? f[1..] : new[] { "rest", "aim" }; string h = hows[fsHow]; int step = fsN / 8, at = fsN % 8; fsN++; int[] only = args.TryGetValue("firstonly", out var fo) ? Array.ConvertAll(fo.Split(","), GunNo) : RoundThem; int W = only.Length > 4 ? 480 : 960, H = W * 9 / 16, across = 1920 / W, last = only.Length - 1; hud.Visible = false; foreach (var w in folk) if (Far(w.X, w.Y, px, py) < 60) w.X = w.Y = 1e7;
        if (!first) { FirstOn(true); fsYaw = yaw; foreach (var a in arms) if (a.Id != "fists") GiveGun(a.Id, 60); } int i = only[Math.Min(step, last)]; stars = 0; life = 100; yaw = pface = fsYaw; gaze = h == "down" ? .75 : h == "up" ? -.6 : .06;
        if (at == 0) { weapon = i; loaded[i] = Now.Clip; spare[i] = Now.Most; loadT = 0; throwT = -1; fireT = -9; swingT = 9; hot = 0; aimK = 0; } rmb = h is "aim" or "fire"; pvx = pvy = 0; if (h == "load" && Now.Clip > 0) loadT = Now.Load * .5; if (h == "fire" && Ranged) fireT = t - .02; if ((h == "swing" || h == "fire") && !Ranged) { swung = true; swingSide = 1; swingT = Now.Grip == Grip.Fists ? .11 : .4 * Math.Min(.62, Now.Rate); }
        aimK = fpAim = rmb && Ranged ? 1 : 0; fpUp = 1; fpRun = h == "run" ? 1 : 0; ffov = 66 - 14 * fpAim; fpGuard = h is "swing" or "fire" ? 1 : 0; if (args.TryGetValue("firstzoom", out var fz)) { var z = Array.ConvertAll(fz.Split(","), v => float.Parse(v, Inv)); cam.Fov = z[0]; cam.RotateObjectLocal(Vector3.Up, -z[1]); cam.RotateObjectLocal(Vector3.Right, z[2]); } if (at < 6) return; if (at == 6) { var im = GetViewport().GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); im.Resize(W, H, Image.Interpolation.Lanczos); firstSheet ??= Image.CreateEmpty(1920, H * (last / across + 1), false, Image.Format.Rgb8); firstSheet.BlitRect(im, new Rect2I(0, 0, W, H), new Vector2I(step % across * W, step / across * H)); return; }
        if (step < last) return; firstSheet.SavePng($"{f[0]}-{h}.png"); GD.Print($"sheet {h}, at {t:0.0} s, {Engine.GetFramesPerSecond()} a second"); firstSheet = null; fsN = 0; if (++fsHow >= hows.Length) { rmb = false; GetTree().Quit(); fsHow = 0; }
    }

    // --hands: each thing he can carry, aimed, let off once, and loaded, all through his own eyes
    int haStep, haN, haBad, haFired; double haLife; Walker haW;
    void HandsTest()
    {
        if (!ready) return; int f = haN++; void Is(string what, bool ok, string more = "") { GD.Print($"  {what}: {(ok ? "yes" : "NO")} {more}"); if (!ok) haBad++; }
        if (haStep == 0 && f == 0) { hour = 13; foreach (var a in arms) if (a.Id != "fists") GiveGun(a.Id, 60); FirstOn(true); haW = folk.Find(w => w.Law == null && !w.Stays && w.Foe == null); for (int i = 0; i < 72; i++, yaw += Math.Tau / 72) { bool clear = true; for (int q = -3; q <= 3; q++) clear &= Open(px, py, px + Math.Cos(yaw + q * .1) * 160, py + Math.Sin(yaw + q * .1) * 160, true, 8); if (clear) break; } }
        if (haStep >= RoundThem.Length) { if (f == 0) { rmb = false; FirstOn(false); weapon = Gid.Rifle; aimK = 0; } if (f < 20) return; Is("and from behind him again, it's held as it was", gun.Visible && !first && double.IsFinite(gun.Transform.Origin.X)); GD.Print(haBad == 0 ? "hands: all as it should be" : $"hands: {haBad} WRONG"); GetTree().Quit(); return; }
        int k = RoundThem[haStep]; var me1 = arms[k]; stars = 0; life = 100; folk.RemoveAll(w => w != haW); bool near = me1.Grip is Grip.Fists or Grip.Swing;
        if (f == 0) { Mended(haW); weapon = k; loadT = 0; throwT = -1; fireT = -9; swingT = 9; if (me1.Clip > 0) { loaded[k] = me1.Clip; spare[k] = me1.Most; } gaze = 0; rmb = true; haFired = fired; }
        if (f <= 50) { haW.B.Root.Visible = true; double far = near ? 15 : 1e7; haW.X = px + Math.Cos(yaw) * far; haW.Y = py + Math.Sin(yaw) * far; haW.Mood = Mood.Calm; haLife = haW.Life; }
        if (f == 48 && Ranged && k != Gid.Bomb && k != Gid.Hunting) { var (a, h) = OffAim(((gun.Transform * new Vector3(me1.End.X, sights[k], 0)))); Is($"{me1.Id}: the sights are in the middle", Math.Abs(a) < .012 && Math.Abs(h) < .012, $"{a:0.0000}, {h:0.0000}"); }
        if (f == 48 && k == Gid.Hunting) Is("hunting: the scope's up", scopeK > .5); if (f == 48 && near) Is($"{me1.Id}: he hits nobody till he is told", haW.Life == 100, $"{haW.Life:0}"); if (f == 50) lmb = true;
        if (f == 110) { if (near) Is($"{me1.Id}: it hits who's in front of him", haW.Life < haLife || haW.Mood == Mood.Dead, $"{haLife:0} to {haW.Life:0}"); else Is($"{me1.Id}: once, for the one pull", fired == haFired + 1, $"{fired - haFired}"); if (near || k == Gid.Bomb) { rmb = false; haStep++; haN = 0; return; } rmb = false; loaded[k] = 0; loadT = 0; Load(true); }
        if (f == 110 + (int)((me1.Single ? me1.Load * me1.Clip : me1.Load) * 60) + 30) { Is($"{me1.Id}: loaded again", loaded[k] == me1.Clip && gun.Visible && double.IsFinite(gun.Transform.Origin.X), $"{loaded[k]} of {me1.Clip}"); haStep++; haN = 0; }
    }
}
