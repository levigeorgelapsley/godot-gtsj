using System;
using System.Collections.Generic;

/// The guards, when he has gone in somewhere. One star, and they stand about the door till he comes out. Two or more, and if they saw him go in, or he's at it in there, a few of them come in after him.
/// If nobody saw which door it was, he's lost to them, and it blows over while he has his pint
public partial class Main
{
    double raidT; int raidN; bool raidOn; double heatIn;
    /// where he is as far as that guard's concerned: behind a door, unless he's in there with him
    (double x, double y, double vx, double vy, double v) HimFor(Walker w) => w.In != null && inRoom != null ? (px, py, pvx, pvy, Math.Sqrt(pvx * pvx + pvy * pvy)) : Him();
    bool LawInside() { bool any = false; foreach (var w in law) if (w.In != null && w.B.Root.Visible && w.Mood != Mood.Dead) { any = true; if (Open(w.X, w.Y, px, py) || Far(w.X, w.Y, px, py) < 60) w.Law.Sees = true; } return any || raidOn && stars > 0; }   // (or none in yet, but they know which door it is)
    void RaidThink() { heatIn = heat; raidN = 0; raidOn = stars >= 2 && hunted || stars > 0 && inRoom.Kind == "garda"; raidT = inRoom.Kind == "garda" ? 2.5 : 8 + rnd2.NextDouble() * 4; if (stars > 0) Note(raidOn ? "They seen ye goin' in" : hunted ? "They're waitin' outside for ye" : "Nobody seen ye. Sup up"); }
    void Raid(double dt)
    {
        if (stars == 0 || gardaOff) { heatIn = heat; raidOn = false; return; } if (!raidOn && stars >= 2 && heat > heatIn + .6) { raidOn = true; raidT = 10 + rnd2.NextDouble() * 5; } if (!raidOn || liftT >= 0 || meRag != null) return; if ((raidT -= dt) > 0) return; int most = Math.Min(stars, 4); if (raidN >= most) { foreach (var w in law) if (w.In != null && w.B.Root.Visible && w.Mood != Mood.Dead) return; raidN = 0; raidT = 9 + rnd2.NextDouble() * 6; Note("That's them down. There's more on the road"); return; }   // (all that came in are dead: the next lot)
        // one that's outside already, or one off the bench
        var s = SpotOf(inRoom.Id); Walker b = null; double bd = 700; foreach (var w in law) if (w.Law.F == Here && w.In == null && w.B.Root.Visible && w.Mood == Mood.Duty && w.Rag == null) { double d = Far(w.X, w.Y, s.X, s.Y); if (d < bd) { bd = d; b = w; } } if (b == null) { bool about = false; foreach (var q in cops) about |= q.Do is Beat.Chase or Beat.Block && Far(q.C.Sim.X, q.C.Sim.Y, s.X, s.Y) < 900; if (!about && raidT > -14) return; foreach (var w in law) if (w.Law.F == Here && !w.B.Root.Visible) { b = w; break; } if (b == null) { raidOn = false; heatIn = heat; Note("That's the whole barracks. There's nobody left to send"); return; } Home(b); b.B.Root.Visible = true; }
        var o = inRoom.Spots["door"]; b.In = inRoom.Id; b.X = inRoom.X + o.X; b.Y = inRoom.Y + o.Y; b.Face = -Math.PI / 2; b.Speed = 40; b.Law.Armed = stars >= Here.Guns && b.B.Kind != people.Blitman; b.Law.Aim = 0; b.Law.Rest = .8; b.Law.Cd = .7; b.Law.Puff = b.Law.Ran = 0; b.Legs.By.Clear(); b.Law.Go.By.Clear(); b.Mood = Mood.Duty; raidN++; raidT = .9; At("bump", b.X, b.Y, .7f, .9f); hunted = true; if (raidN == 1) { Chat(b, Here.Raid, 3.4); foreach (var w in crowd) if (w.Mood == Mood.Calm && !w.Staff && rnd2.NextDouble() < .6) { w.Mood = Mood.Flee; w.T = 9; } }
    }
    /// what a guard does that's got to do with a door. True: that's all he does this frame
    bool RoomDuty(Walker w, double dt)
    {
        var g = w.Law; if (w.In != null)
        {
            if (inRoom == null || inRoom.Id != w.In) { Home(w); return true; } if (stars > 0) return false;
            var q = inRoom.Spots["door"]; double tx = inRoom.X + q.X, ty = inRoom.Y + q.Y; if (Far(w.X, w.Y, tx, ty) < 14) { Home(w); return true; } Run(w, Way(g.Go, w.X, w.Y, tx, ty, 6, dt), 60, dt); g.Reach = false; w.B.Show(w.X, w.Y, Feel.RoomZ, w.Face, w.Speed, dt); g.Stick.Visible = g.Gun.Visible = g.Flash.Visible = false; return true;
        }
        if (inRoom == null || stars == 0 || g.F != Here) return false; var s = SpotOf(inRoom.Id); int i = law.IndexOf(w); double a = s.Face + Math.PI + (i % 5 - 2) * .5, x = s.X + Math.Cos(a) * (38 + i % 3 * 9), y = s.Y + Math.Sin(a) * (38 + i % 3 * 9), d = Far(w.X, w.Y, x, y); g.Reach = false; g.Aim = 0; g.Post = false; if (d > 560) return false;
        if (d > 9) Run(w, Way(g.Go, w.X, w.Y, x, y, 6, dt), d > 60 ? 95 : 45, dt); else { w.Speed = 0; w.Face += CarSim.WrapA(s.Face - w.Face) * Math.Min(1, dt * 6); } w.B.Show(w.X, w.Y, feel.Ground(w.X, w.Y), w.Face, w.Speed, dt); g.Stick.Visible = g.Gun.Visible = g.Flash.Visible = false; return true;
    }
    // he's away out: whoever was in after him comes out after him
    void LawOut(Room r) { var s = SpotOf(r.Id); int n = 0; foreach (var w in law) if (w.In == r.Id) { bool up = w.Mood == Mood.Duty && w.Rag == null && stars > 0 && liftT < 0; if (!up) { Home(w); continue; } w.In = null; w.X = s.X - Math.Cos(s.Face) * (16 + n * 8) + Math.Sin(s.Face) * (n % 2 == 0 ? 26 : -26); w.Y = s.Y - Math.Sin(s.Face) * (16 + n * 8) - Math.Cos(s.Face) * (n % 2 == 0 ? 26 : -26); Push(ref w.X, ref w.Y, 6, true); w.Law.Go.By.Clear(); w.Law.Cd = 1.5; n++; } }
}
