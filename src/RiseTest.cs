using Godot;
using System;
using System.Collections.Generic;

/// --rise, with --headless --fixed-fps 60: two dozen fallen every way, on the flat and on a hill, got up again, and measured all the way; then Dezzie himself, and some walkers put down in the street. Under a minute.
/// --rise=face or back, with --shot: eight moments of it side by side (--who=granny, --far=100)
public partial class Main
{
    int riN = -1, riBad; readonly Random riDice = new(5); double riX, riY, riMost, riT, riUp; Walker[] riW; float riHead;
    void RiIs(string what, bool ok, string how) { GD.Print($"  {what}: {(ok ? "yes" : "NO")} ({how})"); if (!ok) riBad++; }
    // somebody let fall there: on his back or not, whatever way he's facing
    Rag Fallen(Walker w, double x, double y, double face, bool back, float hard) { double g = feel.Ground(x, y); w.B.Show(x, y, g, face, 0, 0); var f = new Vector3((float)Math.Cos(face), 0, (float)Math.Sin(face)); var r = new Rag(feel, w.B.Take(), x, g, y, f * (back ? -90 : 90) * hard + new Vector3(riDice.NextSingle() - .5f, 0, riDice.NextSingle() - .5f) * 60, .6f, .3f); r.Alive(.55f); var none = new List<CarSim>(); for (int f2 = 0; f2 < 420 && r.Awake; f2++) r.Update(1 / 60f, none); return r; }
    (double x, double y) Hilly() { double best = 9, bx = px, by = py; for (int i = 0; i < 6000; i++) { double a = i * 2.4, q = 60 + i * 1.1, x = px + Math.Cos(a) * q, y = py + Math.Sin(a) * q, s = Math.Sqrt(Math.Pow(feel.Ground(x + 8, y) - feel.Ground(x - 8, y), 2) + Math.Pow(feel.Ground(x, y + 8) - feel.Ground(x, y - 8), 2)) / 16; if (Math.Abs(s - .3) < best && Bare(x, y, 45) && !feel.Wet(x, y, 0)) { best = Math.Abs(s - .3); bx = x; by = y; if (best < .01) break; } } return (bx, by); }
    void RiseTest(double dt)
    {
        if (args["rise"] is "face" or "back") return; int f = ++riN; if (f == 5)
        {
            var (x0, y0) = Open(); var (hx, hy) = Hilly(); double slow = 0; float jump = 0, deep = 0, high = 0, drop = 0; int backs = 0, n = 0, bad = 0; string worst = "", dropAt = ""; var was = new Vector3[Rag.NP]; var now = new Vector3[Rag.NP];
            for (int i = 0; i < 27; i++)
            {
                var w = folk[i % 9]; bool hill = i >= 24; double x = hill ? hx : x0, y = hill ? hy : y0; var r = Fallen(w, x, y, i * 1.37, i % 2 == 0, .6f + i % 5 * .3f); if (r.Awake) bad++; var u = RiseFrom(r, w.B.Kind, 1, out double ux, out double uy, out double face); if (u.Back) backs++; double g = feel.Ground(ux, uy), t0 = 0; Rag.Points(u.M, was); float top = -99, here = 0; bool done = false; n++;
                for (int k = 0; k < 400 && !done; k++) { w.B.Show(ux, uy, g, face, 0, 1 / 60.0); done = RiseOn(u, w.B.Take(u.Tmp), 1 / 60.0); t0 += 1 / 60.0; Rag.Points(u.M, now); for (int p = 0; p < Rag.NP; p++) { float d = now[p].DistanceTo(was[p]); here = Math.Max(here, d); if (d > jump) { jump = d; worst = $"point {p} of {w.B.Name}, {(u.Back ? "off his back" : "off his face")}, {t0:0.00} s"; } if (float.IsNaN(now[p].X)) bad++; } if (k > 0) { float low = Low(u.M, ux, uy, g); deep = Math.Min(deep, low); high = Math.Max(high, low); } if (now[Rag.HD].Y < top - drop) { drop = top - now[Rag.HD].Y; dropAt = $"{i}, {w.B.Name}, {(u.Back ? "off his back" : "off his face")}, {t0:0.00} s"; } top = Math.Max(top, now[Rag.HD].Y); (was, now) = (now, was); }
                slow = Math.Max(slow, t0); if (args.ContainsKey("each")) GD.Print($"    {i} {w.B.Name} {(u.Back ? "back" : "face")}{(hill ? " hill" : "")}: {t0:0.00} s, most in a frame {here:0.0}"); w.X = x; w.Y = y; w.B.Show(x, y, g, 0, 0, 0);
            }
            RiIs("all of them get up", bad == 0 && n == 27 && slow < 3.5, $"{n}, the slowest {slow:0.0} s"); RiIs("some off their backs and some off their faces", backs is > 6 and < 21, $"{backs} of {n} off their backs"); RiIs("nothing jumps", jump < 3.5f, $"{jump:0.0} in a frame, {worst}"); RiIs("none of them in the ground, or off it", deep > -1.5f && high < 1.5f, $"{-deep:0.0} deep, {high:0.0} up"); RiIs("up, and not down again on the way", drop < 3, $"{drop:0.0}, {dropAt}");
        }
        if (f == 20) { life = 60; Floor(new Vector3(120, 60, 40)); riMost = 0; riUp = -1; } if (f > 21 && f < 400) { double d = Far(px, py, riX, riY); if (meUp != null || meRag == null) riMost = Math.Max(riMost, d); if (meUp != null && riUp < 0) riUp = f; if (riUp > 0 && meUp == null) { RiIs("Dezzie's up, and has his legs under him again", !MeDown && life > 50, $"{(f - 20) / 60.0:0.0} s after he was floored, {(f - riUp) / 60.0:0.0} of it getting up"); RiIs("  soon enough, and without a hop", (f - riUp) / 60.0 < 2 && riMost < 5, $"{riMost:0.0} in a frame"); riN = f = 400; } } riX = px; riY = py; if (f == 399) RiIs("Dezzie's up", false, "still down");   // (the one hit half way up lies his seconds out again before he tries it, hence the twelve seconds)
        if (f == 410) { foreach (var c in cars) c.Sim.X += 1500;   // (a car coming along the street and knocking one of them down again isn't what's being tried)
            riW = folk.GetRange(0, 6).ToArray(); for (int i = 0; i < 6; i++) { var w = riW[i]; Mended(w); w.B.Root.Visible = true; w.X = px + 60 + i * 26; w.Y = py + 30; Push(ref w.X, ref w.Y, 7, true); w.Hard = i == 5; w.B.Show(w.X, w.Y, feel.Ground(w.X, w.Y), i, 0, 0); Fell(w, new Vector3(i % 2 * 160 - 80, 30, 40), .6f, .3f); w.Mood = Mood.Down; w.T = .5; } riT = 0; }
        if (f > 410 && f < 1130) { riT += dt; if (riT < 9 && riW[1].Mood == Mood.Rise && riW[1].T > .4 && riHead == 0) { riHead = 1; Harm(riW[1], 60, new Vector3(1, 0, 0), 90, new(), -1, false); RiIs("hit half way up, he's down again from there", riW[1].Rag != null && riW[1].Mood == Mood.Down, riW[1].Mood + ""); } if (Array.TrueForAll(riW, w => w.Mood is Mood.Flee or Mood.Fight or Mood.Calm)) { RiIs("six in the street down and up again, and away", riHead == 1, $"in {riT:0.0} s; rows left {people.Free}"); riN = f = 1130; } } if (f == 1129) RiIs("six in the street down and up again", false, string.Join(", ", Array.ConvertAll(riW, w => $"{w.Mood} T {w.T:0.0} life {w.Life:0} {(w.Rag != null ? $"{(w.Rag.Awake ? "awake" : "asleep")} at {w.Rag.Speed:0}" : "")}")));
        // seeing out of his own eyes, and taken off somewhere half way up: he's himself again, and his head's out of his way
        if (f == 1132) { life = 100; FirstOn(true); Floor(new Vector3(60, 40, 0)); } if (f > 1133 && f < 1500 && meUp is { T: > .2 }) { px += 300; riN = 1500; } if (f == 1499) RiIs("up in first person", false, "still down"); if (f == 1503) { RiIs("taken away half way up: not stuck, and nothing in front of his eyes", !MeDown && meUp == null && (float)me.M[0].GetInstanceShaderParameter("headless") > .5f, $"{MeDown}"); FirstOn(false); }
        if (f == 1505) { GD.Print(riBad == 0 ? "rise: all as it should be" : $"rise: {riBad} WRONG"); GetTree().Quit(); }
    }
    Rag riRag; void RiseStrip(bool back)
    {
        gardaOff = true; grass.Visible = false; var none = new List<CarSim>(); if (strip == null) { strip = Open(); foreach (var c in cars) c.Sim.X += 1500; } var (x0, y0) = strip.Value; (px, py) = (x0, y0 + 200); me.Root.Visible = false; double a0 = args.TryGetValue("round", out var rz) ? float.Parse(rz) : 0; int kind = args.TryGetValue("who", out var who) ? NamedKind(who) : folk[1].B.Kind; float near = args.TryGetValue("far", out var fz) ? float.Parse(fz) : 105;
        var man = folk[0]; man.B.Become(kind); riRag ??= Fallen(man, x0, y0, a0 + Math.PI / 2 * .4, back, 1); var ends = back ? new[] { 0, .25, .5, .78, 1.06, 1.25, 1.45, 1.6 } : new[] { 0, .2, .36, .6, .84, 1.06, 1.28, 1.6 };
        for (int i = 0; i < 8; i++) { var w = folk[i + 1]; w.B.Become(kind); var u = RiseFrom(riRag, kind, 1, out double x, out double y, out double face); double g = feel.Ground(x, y); for (double q = 0; q < ends[i]; q += 1 / 60.0) { w.B.Show(x, y, g, face, 0, 0); RiseOn(u, w.B.Take(u.Tmp), 1 / 60.0); } double sx = Math.Cos(a0) * (i - 3.5) * 24, sy = Math.Sin(a0) * (i - 3.5) * 24; w.B.Root.Visible = true; w.B.Lay(u.M, x + sx, feel.Ground(x + sx, y + sy), y + sy); }
        for (int i = 9; i < folk.Count; i++) folk[i].B.Root.Visible = false; man.B.Root.Visible = false; var at = new Vector3((float)x0, (float)feel.Ground(x0, y0) + 12, (float)y0); cam.LookAtFromPosition((at + new Vector3((float)-Math.Sin(a0) * near, near * .35f, (float)Math.Cos(a0) * near)) / U, at / U, Vector3.Up);
    }
}
