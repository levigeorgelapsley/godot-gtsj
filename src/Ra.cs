using Godot;
using System;
using System.Collections.Generic;

/// "The Ra": three knots of hard men on corners in Derry, who are nobody at all and ye never saw them. They stand about, they talk big, and if ye lift a hand to one ye have the three of them.
/// Everybody in it is made up, like everybody else in the game. What they say is under "ra" in TalkLines.cs. --ra, with --headless --fixed-fps 60: are they there, do they speak, do they stick together
public partial class Main
{
    /// not in Kins, so nobody out for a walk is ever one of them
    static readonly Kin RaKin = new("ra", "One of the Ra", "man", 0, 0, 95, .95, .3, 1, 40);
    static readonly (string name, double x, double y)[] RaCorners = { ("the west side", 57600, -44500), ("the pub", 58500, -46300), ("the quay", 60700, -47000) };
    class Knot { public string Name; public double X, Y, /* what they had between them, and how long they'll be ragin' about it */ Life = 300, Mad; public readonly List<Walker> Men = new(); } readonly List<Knot> knots = new();
    void RaMake()
    {
        if (natureOff) return; 
        foreach (var (name, cx, cy) in RaCorners)
        {
            var c = Kerb(cx, cy); var k = new Knot { Name = name, X = c.x, Y = c.y }; knots.Add(k); int n = 0;
            for (int i = 0; i < 40 && n < 3; i++)
            {
                double a = c.face + Math.PI + (i + 1) / 2 * (i % 2 == 0 ? .5 : -.5), r = i == 0 ? 0 : 15 + i / 8 * 6, x = c.x + Math.Cos(a) * r, y = c.y + Math.Sin(a) * r; if (!Bare(x, y, 7.5) || feel.OnTar(x, y, 0) || feel.Wet(x, y, 0) || k.Men.Exists(o => Far(o.X, o.Y, x, y) < 14)) continue;
                var w = Stand(people.Ra + n, x, y, c.face); w.Off = n; k.Men.Add(w); People.Masked(w.B, knots.Count - 1, knots.Count == RaCorners.Length && n == 0);   /* (one of the nine has the good balaclava on) */ RaSelf(w); n++;
            }
        }
    }
    void RaSelf(Walker w) { w.Hard = true; w.Kin = RaKin; w.KinBody = w.B.Kind; w.Grit = RaKin.Grit; w.Bile = RaKin.Bile; w.Pocket = 40; }
    void RaOn(double dt)
    {
        var h = Him(); foreach (var k in knots)
        {
            if (Far(k.X, k.Y, h.x, h.y) > 6000) continue; double life = 0; foreach (var w in k.Men) life += Math.Max(0, w.Life); if (life < k.Life - 1 && Far(k.X, k.Y, h.x, h.y) < 500) k.Mad = 25; k.Life = life; k.Mad = Math.Max(0, k.Mad - dt);
            foreach (var w in k.Men)
            {
                double home = Far(w.X, w.Y, w.StayX, w.StayY), d = Far(w.X, w.Y, h.x, h.y);
                // back at the corner once nobody can see them get there, whatever became of them
                if ((home > 20 || w.Mood != Mood.Calm || !w.B.Root.Visible) && Far(w.StayX, w.StayY, h.x, h.y) > 900 && !Seen(w.X, w.Y) && !Seen(w.StayX, w.StayY)) { Mended(w); w.B.Root.Visible = true; w.X = w.StayX; w.Y = w.StayY; w.Face = w.StayFace; w.Tv = 0; RaSelf(w); continue; }
                // one of them's all of them
                if (k.Mad > 0 && w.Rag == null && w.Mood is Mood.Calm or Mood.Flee && w.B.Root.Visible && d < 300 && inRoom == null) { Quip(w, "brave", .7); w.Mood = Mood.Fight; w.T = k.Mad; continue; }
                if (w.Mood != Mood.Calm) continue; if (home > 14 && w.Tv <= 0) w.Go(w.StayX, w.StayY, 60); if (w.Tv > 0) continue;
                double to = d < 130 && inRoom == null ? Math.Atan2(h.y - w.Y, h.x - w.X) : k.Men[0] == w ? w.StayFace : Math.Atan2(k.Men[0].Y - w.Y, k.Men[0].X - w.X); w.Face += CarSim.WrapA(to - w.Face) * Math.Min(1, dt * 4);
            }
        }
    }
    /// --ra=0, 1 or 2 with --shot: a look at that corner; 0c, 1c or 2c: close up
    void RaLook(string n) { bool close = n.EndsWith('c'); if (!int.TryParse(n.TrimEnd('c'), out int i) || i >= knots.Count) return; var k = knots[i]; var m = k.Men[0]; double a = m.StayFace, best = -1; for (double t = -.9; t < .95; t += .1) { double q = m.StayFace + t, gap = 1e9; foreach (var u in k.Men) foreach (var v in k.Men) if (u != v) gap = Math.Min(gap, Math.Abs((u.X - v.X) * -Math.Sin(q) + (u.Y - v.Y) * Math.Cos(q))); if (gap > best) { best = gap; a = q; } }   /* (from where none of them's behind another) */ (px, py) = (k.X + Math.Cos(a) * 60, k.Y + Math.Sin(a) * 60); pface = a + Math.PI; me.Root.Visible = false; var at = new Vector3((float)k.X, (float)feel.Ground(k.X, k.Y) + 14, (float)k.Y); cam.LookAtFromPosition((at + new Vector3((float)Math.Cos(a) * 52, 8, (float)Math.Sin(a) * 52)) / U, at / U, Vector3.Up); cam.Fov = close ? 21 : 45; if (close) cam.LookAtFromPosition(cam.Position, (at + new Vector3(0, 8, 0)) / U, Vector3.Up); }
    IEnumerator<double> raRun; double raWait; int raBad; void RaIs(string what, bool ok, string how) { GD.Print($"  {what}: {(ok ? "yes" : "NO")} ({how})"); if (!ok) raBad++; }
    void RaTest(double dt) { raRun ??= RaSteps(); if ((raWait -= dt) > 0) return; if (raRun.MoveNext()) raWait = raRun.Current; else { GD.Print(raBad == 0 ? "ra: all as it should be" : $"ra: {raBad} WRONG"); GetTree().Quit(); } }
    IEnumerator<double> RaSteps()
    {
        var de = feel.Towns.Find(v => v.Name == "DERRY"); foreach (var k in knots) { bool wall = k.Men.Exists(w => feel.Inside(w.X, w.Y, 5) || feel.OnTar(w.X, w.Y, 0)); RaIs($"three at {k.Name}, off the road and in no wall", k.Men.Count == 3 && !wall && North(k.X, k.Y) && Far(k.X, k.Y, de.X, de.Y) < 8000, $"{k.Men.Count} at {k.X:0},{k.Y:0}, {Far(k.X, k.Y, de.X, de.Y) / U:0} m from the middle"); }
        RaIs("and nobody else is one", folk.FindAll(w => w.Kin == RaKin).Count == 9, $"{folk.FindAll(w => w.Kin == RaKin).Count} in all");
        var q = knots[1]; foreach (var c in cars) c.Sim.X += 3000; var m = q.Men[0]; px = m.X + Math.Cos(m.Face) * 38; py = m.Y + Math.Sin(m.Face) * 38; pface = yaw = m.Face + Math.PI; cinit = false; yield return 2; bool said = false; for (int i = 0; i < 60 && !said; i++) { foreach (var w in q.Men) { w.HelloT = w.QuipT = -99; if (Array.IndexOf(Lines_["ra.hello"], LineFor(SortOf(w), BodyOf(w), "hello")) >= 0) said = true; } yield return .05; } RaIs("they've their own way of sayin' hello", said, q.Men[0].B.Name);
        life = 100; Harm(m, 6, new Vector3(1, 0, 0), 20, new(), -1, false); yield return 1.2; int up = q.Men.FindAll(w => w.Mood == Mood.Fight).Count; RaIs("lift a hand to one and ye have the three", up >= 2, $"{up} at him"); for (int i = 0; i < 20; i++) { life = 100; yield return .1; }
        px += 9000; cinit = false; life = 100; meRag = null; yield return 1; RaIs("back at their corner after", Far(px, py, q.X, q.Y) > 6000 || q.Men.TrueForAll(w => w.Mood == Mood.Calm), "out of sight"); px = q.X + 2500; py = q.Y; cinit = false; yield return 1.5; RaIs("all calm again and where they were", q.Men.TrueForAll(w => w.Mood == Mood.Calm && Far(w.X, w.Y, w.StayX, w.StayY) < 20 && w.Kin == RaKin), string.Join(", ", q.Men.ConvertAll(w => $"{w.Mood} {Far(w.X, w.Y, w.StayX, w.StayY):0}")));
    }
}
