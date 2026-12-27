using Godot;
using System;
using System.Collections.Generic;

/// --fall: bodies let fall on open ground, with nothing drawn and no cars: how long it takes, what bends, what lands first, and whether they lie still
public partial class Main
{
    // --fall=trip, back, car, blast or dead: one fall at eight moments, side by side, for a picture
    (double x, double y) Open() { double x0 = px, y0 = py; for (int r = 0; r < 900 && !Clear(x0, y0); r++) { x0 = px + Math.Cos(r * .7) * r * 12; y0 = py + Math.Sin(r * .7) * r * 12; } return (x0, y0); }
    bool Clear(double x, double y) { double g = feel.Ground(x, y); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; if (Math.Abs(feel.Ground(x + Math.Cos(a) * 45, y + Math.Sin(a) * 45) - g) > 1.2) return false; } foreach (var b in feel.BoxesBy(x, y)) if (Far(b.X, b.Y, x, y) < 90 + (b.W + b.H) / 2) return false; foreach (var q in feel.TreesBy(x, y)) if (Far(q.X, q.Y, x, y) < 90) return false; return !feel.Wet(x, y, 0); }
    (double x, double y)? strip; void FallStrip(string kind)
    {
        var (x0, y0) = strip ??= Open(); var none = new List<CarSim>(); double gap = kind is "car" or "blast" ? 0 : 26;
        for (int i = 0; i < 8; i++)
        {
            var w = folk[i + 1]; w.X = x0 + (i - 3.5) * gap; w.Y = y0; double g = feel.Ground(w.X, y0); var v = kind switch { "back" => new Vector3(0, 40, -150), "car" => new Vector3(300, 140, 0), "blast" => new Vector3(200, 330, 60), _ => new Vector3(0, 0, 110) }; w.Face = kind == "car" ? 1.2 : Math.PI / 2; w.B.Show(w.X, w.Y, g, w.Face, 0, 0); var r = new Rag(feel, w.B.Take(), w.X, g, w.Y, v, .6f, kind is "trip" or "car" ? 1 : 0); r.Alive(kind is "dead" ? 0 : .55f);
            for (int f = 0; f < (i + 1) * (kind is "car" or "blast" ? 12 : 7); f++) r.Update(1 / 60f, none); w.B.Root.Visible = true; w.B.Lay(r.M, r.Ax, r.Ah, r.Ay);
        }
        for (int i = 9; i < folk.Count; i++) folk[i].B.Root.Visible = false; var at = new Vector3((float)x0 + (gap == 0 ? 110 : -30), (float)feel.Ground(x0, y0) + 12, (float)y0); float near = args.TryGetValue("far", out var fz) ? float.Parse(fz) / 165 : 1; cam.LookAtFromPosition((at + new Vector3(0, 62, 165) * near) / U, at / U, Vector3.Up);
    }
    void Falls()
    {
        var none = new List<CarSim>(); int bad = 0; var man = folk[0]; void Is(string what, bool ok, string how) { GD.Print($"  {what}: {(ok ? "yes" : "NO")} ({how})"); if (!ok) bad++; }
        var (x0, y0) = Open();
        // one fall: thrown at v, spun, with so much life in him
        (double down, float stretch, float fore, float back, bool hands, double sleep, bool nan, float slid, int under, float reach) One(Vector3 v, float spin, float trip, float tone, Transform3D[] from = null)
        {
            var r = new Rag(feel, from ?? man.B.Take(), x0, feel.Ground(x0, y0), y0, v, spin, trip); r.Alive(tone); double down = -1, sleep = -1; float st = 0, fore = -99, back = 99, at = 0; int hand = 0, head = 0, under = 0; float reach = -99; var go = new Vector3(v.X, 0, v.Z).Normalized(); bool nan = false; var start = new Vector3((float)r.Ax, 0, (float)r.Ay);
            for (int f = 0; f < 720; f++)
            {
                bool moved = r.Update(1 / 60f, none); if (float.IsNaN(r.X[0].X + r.X[Rag.WA].Y + r.X[Rag.HD].Z)) { nan = true; break; } st = Math.Max(st, r.Stretch()); float b = r.Lean(); fore = Math.Max(fore, b); back = Math.Min(back, b);
                double Up(int k) => r.Ah + r.X[k].Y - feel.Ground(r.Ax + r.X[k].X, r.Ay + r.X[k].Z); if (down < 0 && Math.Min(Up(Rag.HL), Up(Rag.HR)) < 3.2) down = f / 60.0; if (hand == 0 && Math.Min(Up(Rag.WL), Up(Rag.WR)) < 1.6) hand = f + 1; if (hand == 0 || hand == f + 1) reach = Math.Max(Math.Max((r.X[Rag.WL] - r.X[Rag.SL]).Dot(go), (r.X[Rag.WR] - r.X[Rag.SR]).Dot(go)), hand == 0 ? -99 : reach); if (head == 0 && Up(Rag.HD) < 3.2) head = f + 1; if (r.Ah + r.Mid.Y - feel.Ground(r.Ax + r.Mid.X, r.Ay + r.Mid.Z) < -1) under++;
                if (!moved) { sleep = f / 60.0; break; }
            }
            at = new Vector3((float)r.Ax + r.Mid.X - start.X, 0, (float)r.Ay + r.Mid.Z - start.Z).Length(); return (down, st, fore, back, hand > 0 && (head == 0 || hand < head), sleep, nan, at, under, reach);
        }
        var fwd = new Vector3((float)Math.Cos(man.Face), 0, (float)Math.Sin(man.Face)); float most = 0, least = 0, stretch = 0; double longest = 0, slow = 0, quick = 9; bool wrong = false; int sunk = 0;
        void Tell(string n, (double down, float stretch, float fore, float back, bool hands, double sleep, bool nan, float slid, int under, float reach) q) { GD.Print($"  {n}: hips down in {q.down:0.00} s, bent {q.fore:0} forward and {-q.back:0} back, stretched {q.stretch * 100:0}%, {(q.hands ? "hands first" : "head first")}, went {q.slid:0}, still after {q.sleep:0.0} s"); most = Math.Max(most, q.fore); least = Math.Min(least, q.back); stretch = Math.Max(stretch, q.stretch); longest = Math.Max(longest, q.sleep < 0 ? 99 : q.sleep); wrong |= q.nan; sunk += q.under; }
        // straight down: what gravity alone does
        foreach (float t in new[] { 0f, .55f }) { var q = One(fwd * 30, .6f, 0, t); Tell(t == 0 ? "dead, keels over" : "alive, keels over", q); slow = Math.Max(slow, q.down); quick = Math.Min(quick, q.down); }
        Tell("alive, tripped at a run", One(fwd * 130, .5f, .8f, .55f)); Tell("dead, blown back", One(-fwd * 170 + Vector3.Up * 60, .9f, 0, 0)); Tell("alive, thrown by a car", One(fwd * 330 + Vector3.Up * 140, .4f, 1.4f, .55f)); Tell("alive, blown up", One(-fwd * 260 + Vector3.Up * 330, 1.2f, .3f, .55f));
        // hands that only dangle land first as well, so it's how far out before him they are when they land
        float With = 0, Out = 0; for (int i = 0; i < 10; i++) { var v = fwd.Rotated(Vector3.Up, (i - 4.5f) * .12f) * (50 + i * 9); With += One(v, .7f, i * .05f, .55f).reach / 10; Out += One(v, .7f, i * .05f, 0).reach / 10; }
        Is("the hips are down in about the time it takes", quick > .25 && slow < 1.0, $"{quick:0.00} to {slow:0.00} s"); Is("his waist bends", most > 20 || least < -20, $"{most:0} forward"); Is("but not in two", most < 95 && least > -60, $"{-least:0} back"); Is("nothing's stretched", stretch < .25f, /* the worst is blown up at 420, in the short sticks at his waist: the old body went to 40 */ $"{stretch * 100:0}%"); Is("alive, he gets his hands out before him", With > 2.5f && With > Out + 2, $"{With:0.0} ahead of his shoulders as they land, {Out:0.0} when he's dead"); Is("they all lie still in the end", longest < 7.5, $"{longest:0.0} s"); Is("nobody's gone to nonsense or under the ground", !wrong && sunk == 0, $"{sunk} frames under");
        GD.Print(bad == 0 ? "fall: all as it should be" : $"fall: {bad} WRONG"); GetTree().Quit();
    }
}
