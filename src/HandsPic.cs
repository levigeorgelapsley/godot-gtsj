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
        if (at == 0) { weapon = i; loaded[i] = Now.Clip; spare[i] = Now.Most; loadT = 0; throwT = -1; fireT = -9; swingT = 9; hot = 0; aimK = 0; } rmb = h is "aim" or "fire"; pvx = pvy = 0; if (h.StartsWith("load") && Now.Clip > 0) loadT = Now.Load * (h == "load" ? .5 : 1 - double.Parse(h[4..], Inv) / 100); if (h == "fire" && Ranged) fireT = t - .02; if ((h == "swing" || h == "fire") && !Ranged) { swung = true; swingSide = 1; swingT = Now.Grip == Grip.Fists ? .11 : .4 * Math.Min(.62, Now.Rate); }
        aimK = fpAim = rmb && Ranged ? 1 : 0; fpUp = 1; if (h.StartsWith("load")) fpLoad = 1; fpRun = h == "run" ? 1 : 0; ffov = 66 - 14 * fpAim; fpGuard = h is "swing" or "fire" ? 1 : 0; if (args.TryGetValue("firstzoom", out var fz)) { var z = Array.ConvertAll(fz.Split(","), v => float.Parse(v, Inv)); cam.Fov = z[0]; cam.RotateObjectLocal(Vector3.Up, -z[1]); cam.RotateObjectLocal(Vector3.Right, z[2]); } if (at < 6) return; if (at == 6) { var im = GetViewport().GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); im.Resize(W, H, Image.Interpolation.Lanczos); firstSheet ??= Image.CreateEmpty(1920, H * (last / across + 1), false, Image.Format.Rgb8); firstSheet.BlitRect(im, new Rect2I(0, 0, W, H), new Vector2I(step % across * W, step / across * H)); return; }
        if (step < last) return; firstSheet.SavePng($"{f[0]}-{h}.png"); GD.Print($"sheet {h}, at {t:0.0} s, {Engine.GetFramesPerSecond()} a second"); firstSheet = null; fsN = 0; if (++fsHow >= hows.Length) { rmb = false; GetTree().Quit(); fsHow = 0; }
    }

    // --hands: each thing he can carry, aimed, let off once, and loaded, all through his own eyes
    int haStep, haN, haBad, haFired; double haLife; Walker haW;
    void HandsTest()
    {
        if (!ready) return; int f = haN++; void Is(string what, bool ok, string more = "") { GD.Print($"  {what}: {(ok ? "yes" : "NO")} {more}"); if (!ok) haBad++; }
        if (haStep == 0 && f == 0) { hour = 13; foreach (var a in arms) if (a.Id != "fists") GiveGun(a.Id, 60); FirstOn(true); haW = folk.Find(w => w.Law == null && !w.Stays && w.Foe == null); for (int i = 0; i < 72; i++, yaw += Math.Tau / 72) { bool clear = true; for (int q = -3; q <= 3; q++) clear &= Open(px, py, px + Math.Cos(yaw + q * .1) * 160, py + Math.Sin(yaw + q * .1) * 160, true, 8); if (clear) break; } }
        if (haStep >= RoundThem.Length && exS < 7) { Extras(Is); haN = 0; return; } if (haStep >= RoundThem.Length) { if (f == 0) { rmb = false; FirstOn(false); weapon = Gid.Rifle; aimK = 0; } if (f < 20) return; Is("and from behind him again, it's held as it was", gun.Visible && !first && double.IsFinite(gun.Transform.Origin.X)); GD.Print(haBad == 0 ? "hands: all as it should be" : $"hands: {haBad} WRONG"); GetTree().Quit(); return; }
        int k = RoundThem[haStep]; var me1 = arms[k]; stars = 0; life = 100; folk.RemoveAll(w => w != haW); bool near = me1.Grip is Grip.Fists or Grip.Swing;
        if (f == 0) { Mended(haW); weapon = k; loadT = 0; throwT = -1; fireT = -9; swingT = 9; if (me1.Clip > 0) { loaded[k] = me1.Clip; spare[k] = me1.Most; } gaze = 0; rmb = true; haFired = fired; }
        if (f <= 50) { haW.B.Root.Visible = true; double far = near ? 15 : 1e7; haW.X = px + Math.Cos(yaw) * far; haW.Y = py + Math.Sin(yaw) * far; haW.Mood = Mood.Calm; haLife = haW.Life; }
        if (f == 48 && Ranged && k != Gid.Bomb && k != Gid.Hunting) { var (a, h) = OffAim(((gun.Transform * new Vector3(me1.End.X, sights[k], 0)))); Is($"{me1.Id}: the sights are in the middle", Math.Abs(a) < .012 && Math.Abs(h) < .012, $"{a:0.0000}, {h:0.0000}"); }
        if (f == 48 && k == Gid.Hunting) Is("hunting: the scope's up", scopeK > .5); if (f == 48 && near) Is($"{me1.Id}: he hits nobody till he is told", haW.Life == 100, $"{haW.Life:0}"); if (f == 50) lmb = true;
        if (f == 110) { if (near) Is($"{me1.Id}: it hits who's in front of him", haW.Life < haLife || haW.Mood == Mood.Dead, $"{haLife:0} to {haW.Life:0}"); else Is($"{me1.Id}: once, for the one pull", fired == haFired + 1, $"{fired - haFired}"); if (near || k == Gid.Bomb) { rmb = false; haStep++; haN = 0; return; } rmb = false; loaded[k] = 0; loadT = 0; Load(true); }
        if (!near && k != Gid.Bomb) { if (f <= 111) (eyeOff, eyeHigh) = (99, -9); else SleeveOut(); }
        if (f == 110 + (int)((me1.Single ? me1.Load * me1.Clip : me1.Load) * 60) + 30) { Is($"{me1.Id}: his sleeves keep out of his eyes the whole time he loads it", eyeOff > 2.2f && eyeHigh < -.12f, $"{eyeOff:0.0} off at the nearest, {eyeHigh:0.00} up at the highest");
 Is($"{me1.Id}: loaded again", loaded[k] == me1.Clip && gun.Visible && double.IsFinite(gun.Transform.Origin.X), $"{loaded[k]} of {me1.Clip}"); haStep++; haN = 0; }
    }

    /// how near a sleeve has come to his eyes, and how high up the middle of the picture (0 is straight ahead, -.65 the bottom edge)
    float eyeOff, eyeHigh;
    void SleeveOut()
    {
        foreach (bool right in new[] { false, true })
        {
            int ar = right ? Rag.ArR : Rag.ArL, fo = right ? Rag.FoR : Rag.FoL; var S = Rag.Joint(fpM, ar, right ? Rag.SR : Rag.SL); var E = Rag.Joint(fpM, ar, right ? Rag.ER : Rag.EL); var W = Rag.Joint(fpM, fo, right ? Rag.WR : Rag.WL);
            for (int i = 0; i <= 24; i++) { var p = (i < 12 ? S.Lerp(E, i / 12f) : E.Lerp(W, (i - 12) / 12f)) - fE; float on = p.Dot(fF); if (on < .5f) continue; eyeOff = Math.Min(eyeOff, p.Length()); if (Math.Abs(p.Dot(fR)) < on * .35f) eyeHigh = Math.Max(eyeHigh, p.Dot(fU) / on); }
        }
    }

    // and what went wrong once: up against a wall or a van with a bottle, a shot off the run, the hurl turning over in his hand, the narrow view staying on
    int exS, exN; float exTurn; Vector3 exZ; Car exC; double exD, exX, exY;
    void Extras(Action<string, bool, string> Is)
    {
        int f = exN++; stars = 0; life = 100; folk.Clear(); void Next() { exS++; exN = 0; rmb = false; } float Wide() => Mathf.RadToDeg(gun.Transform.Basis.X.Normalized().AngleTo(-cam.GlobalTransform.Basis.Z.Normalized()));
        void Bottle() { weapon = Gid.Bomb; loaded[Gid.Bomb] = 1; spare[Gid.Bomb] = 5; loadT = 0; throwT = -1; fireT = -9; gaze = 0; }
        if (exS == 0 && f == 0) { bool got = false; for (int r = 20; r < 900 && !got; r += 40) for (int i = 0; i < 24 && !got; i++) { double x = px + Math.Cos(i * .2618) * r, y = py + Math.Sin(i * .2618) * r; if (feel.Inside(x, y, 8)) continue; for (int j = 0; j < 16 && !got; j++) { var d = new Vector3((float)Math.Cos(j * .3927), 0, (float)Math.Sin(j * .3927)); var h = Cast(new Vector3((float)x, (float)feel.Ground(x, y) + 24, (float)y), d, 120); if (h.Is != What.Wall || h.N.Dot(d) > -.95f || !feel.Inside(h.At.X + d.X * 12, h.At.Z + d.Z * 12, 0)) continue; px = h.At.X + h.N.X * 7.2; py = h.At.Z + h.N.Z * 7.2; yaw = Math.Atan2(-h.N.Z, -h.N.X); exX = px; exY = py; got = true; } } if (!got) { Is("found a wall", false, ""); exS = 6; return; } }
        int k = new[] { 6, 2, 3, 4, 5, 0, 1 }[exS]; if (k != 1) { px = exX; py = exY; }   // (in by the wall, out of the road; and the bottles last, for the car goes up)
        switch (k)
        {
            case 0: // a wall
                if (f == 0) Bottle();
                if (f == 20) { var at = LetGo(new Vector3((float)px, (float)feel.Ground(px, py), (float)py)); Is("a bottle at a wall he's up against leaves his hand this side of it", !feel.Inside(at.X, at.Z, 0), $"{Far(at.X, at.Z, px, py):0.0} out"); lmb = true; } if (f == 80) { Is("and it bursts there", fired > 0 && Array.TrueForAll(bottles, b => !b.On), ""); Next(); } break;
            case 1: // a van, or whatever's there
                if (f == 0) { exC = cars.Find(c => c.Root.Visible && c != car && Math.Abs(c.Sim.Speed) < 1) ?? cars[0]; } { var s = exC.Sim; s.Speed = s.Vx = s.Vy = 0; if (f < 45) { double sx = -Math.Sin(s.Angle), sy = Math.Cos(s.Angle), o = exC.Kind.Wid / 2 + 4.3; px = s.X + sx * o; py = s.Y + sy * o; yaw = Math.Atan2(-sy, -sx); } } if (f == 0) Bottle(); gaze = .35; if (f == 20) { lmb = true; var q = LetGo(new Vector3((float)px, (float)feel.Ground(px, py), (float)py)); double s1 = Math.Sin(exC.Sim.Angle), c1 = Math.Cos(exC.Sim.Angle), off = Math.Abs(-(q.X - exC.Sim.X) * s1 + (q.Z - exC.Sim.Y) * c1); double half = (exC.Kind.Wid / 2 - 1.5) * (q.Y - feel.Ground(exC.Sim.X, exC.Sim.Y) > 15 && exC.Sim.Len <= 78 ? .86 : 1); Is($"a bottle at a {exC.Kind.Name} he's up against starts outside of it", off > half, $"{off:0.0} from its middle, and it's {half:0.0} to the side at that height"); }
                if (f == 80) Next(); break;
            case 6: // out of his eyes with a cartridge in his hand
                if (f == 0) { weapon = Gid.Shotgun; loaded[weapon] = 0; spare[weapon] = 9; loadT = 0; Load(); exTurn = 0; } if (f < 60 && broughtNow > 0 && brought[broughtNow].Visible) { exTurn++; FirstOn(false); } if (f == 60) { Is("the cartridge in his hand goes when the view does", exTurn == 1 && broughtNow == 0 && brought.Count > 0 && !brought[1].Visible, ""); FirstOn(true); } if (f == 130) Next(); break;
            case 2: // off the run
                if (f == 0) { weapon = Gid.Rifle; loaded[weapon] = 30; loadT = 0; fireT = -9; gaze = 0; } if (f < 40) { fpRun = 1; pvx = Math.Cos(yaw) * 120; pvy = Math.Sin(yaw) * 120; } if (f == 39) { exTurn = Wide(); fireT = -9; Trigger(); Is("a shot off the run: the gun's up when it goes off", Wide() < 12 && exTurn > 20, $"{exTurn:0} degrees off, then {Wide():0}"); } if (f == 60) Next(); break;
            case 3: // the hurl
                if (f == 0) { weapon = Gid.Hurl; swingT = 9; exTurn = 0; } if (f == 30 || f == 120) lmb = true; if (f > 25) { var z = gun.Transform.Basis.Z.Normalized(); if (f > 26) exTurn = Math.Max(exTurn, Mathf.RadToDeg(z.AngleTo(exZ))); exZ = z; } if (f == 210) { Is("the hurl never turns over between one picture and the next", exTurn < 45, $"{exTurn:0} degrees at most"); Next(); } break;
            case 4: // out of his eyes and back while aiming
                if (f == 0) { weapon = Gid.Pistol; loadT = 0; } if (f < 60) rmb = true; if (f == 50) exD = ffov; if (f == 60) { FirstOn(false); } if (f == 70) rmb = false; if (f == 90) { FirstOn(true); } if (f == 91) { Is("back in his own eyes, he's not still aiming", exD < 54 && ffov > 64 && fpAim < .1, $"{exD:0}, then {ffov:0}"); Next(); } break;
            case 5: // sick
                if (f < 60) rmb = true; if (f == 60) { exD = ffov; bokeT = 0; } if (f == 150) { Is("he's not still aiming while he's sick", exD < 54 && ffov > 64 && bokeT >= 0, $"{exD:0}, then {ffov:0}"); rmb = false; } if (f == 330) Next(); break;
        }
    }
}
