using Godot;
using System;
using System.Collections.Generic;

/// --border (with --headless, and --fixed-fps 60 before the --): which side is what, the roads over the line, the signs, and him going over it and back. --bordersign=NAME,0 or 1: a look at the sign there (with --shot)
public partial class Main
{
    IEnumerator<double> boRun; double boWait; int boBad;
    void BorderTest(double dt) { if ((boWait -= dt) > 0) return; boRun ??= (args["border"] switch { _ => LineTest() }).GetEnumerator(); if (boRun.MoveNext()) { boWait = boRun.Current; return; } args.Remove("border"); GD.Print(boBad == 0 ? "border: all as it should be" : $"border: {boBad} WRONG"); GetTree().Quit(); }
    void Bo(string what, bool ok) { GD.Print($"  {what}: {(ok ? "yes" : "NO")}"); if (!ok) boBad++; }
    void PutAt(double x, double y) { if (car != null) { car.Sim.X = x; car.Sim.Y = y; car.Sim.Speed = car.Sim.Vx = car.Sim.Vy = 0; } else { px = x; py = y; pvx = pvy = 0; } }
    IEnumerable<double> LineTest()
    {
        var inNorth = new[] { "STRABANE", "DERRY", "NEWBUILDINGS" }; var south = new[] { "CARRIGANS", "ST JOHNSTON", "LIFFORD", "KILLEA", "PORTHALL", "BALLINDRAIT", "LETTERKENNY", "MANORCUNNINGHAM" }; int ns = 0, nn = 0; foreach (var v in feel.Towns) { bool n = North(v.X, v.Y); if (n) nn++; else ns++; if (Array.IndexOf(south, v.Name) >= 0 == n || Array.IndexOf(inNorth, v.Name) >= 0 && !n) Bo($"{v.Name} is on the right side", false); } Bo($"{ns} towns in the Republic and {nn} in the North, each where it should be", ns == 8 && nn == 6);
        int bad = 0; foreach (var s in spots) if (North(s.X, s.Y) != (s.Town.ToUpperInvariant() is "STRABANE" or "DERRY")) { bad++; GD.Print($"    {s.Id} of {s.Town}"); } Bo($"all {spots.Count} places with a door on the right side", bad == 0 && spots.Count > 5);
        foreach (var c in crossings) GD.Print($"    {c.Name} at {c.X:0},{c.Y:0}, code {c.Code}, north is {c.A:0.00}"); Bo($"{crossings.Count} roads over it", crossings.Count is >= 5 and <= 8); foreach (var q in CrossNames) Bo($"{q.name} found", crossings.Exists(c => Far(c.X, c.Y, q.x, q.y) < 60 && c.Name == q.name));
        bad = 0; foreach (var c in crossings) { var a = Along(c, false, 100); var b = Along(c, true, 100); if (North(a.x, a.y) || !North(b.x, b.y)) bad++; } Bo("the North starts within a hundred either side of each", bad == 0);
        foreach (var s in signs) GD.Print($"    a sign for {(s.North ? "the North" : "Donegal")} at {s.X:0},{s.Y:0}"); int main = crossings.FindAll(c => c.Code <= 2).Count; Bo($"two signs at each of the {main} roads that aren't tracks ({signs.Count})", signs.Count == main * 2); Bo("each on its own side, off the road and out of the water", signs.TrueForAll(s => North(s.X, s.Y) == s.North && !feel.OnCars(s.X, s.Y, 5) && !feel.Wet(s.X, s.Y, 5)));
        // over at Lifford and back again
        int went = 0; Crossed += _ => went++; var l = crossings.Find(c => c.Name == "LIFFORD BRIDGE"); (double x, double y) At(double d) { var p = Along(l, d > 0, Math.Abs(d)); return (p.x, p.y); } { var p = At(-400); PutAt(p.x, p.y); } yield return .1; Bo("this side of Lifford Bridge is the Republic", !up && went == 0); note = "";
        for (double d = -400; d <= 400; d += 20) { var p = At(d); PutAt(p.x, p.y); yield return 0; } Bo($"walked over: told once ({went}), and he's in the North", went == 1 && up); Bo($"and it's said: \"{note}\"", Array.IndexOf(NorthSay, note) >= 0); for (double d = 400; d >= -400; d -= 20) { var p = At(d); PutAt(p.x, p.y); yield return 0; } Bo("and back: told twice in all", went == 2 && !up);
        for (int i = 0; i < 60; i++) { var p = At(i % 2 == 0 ? 20 : -20); PutAt(p.x, p.y); yield return 0; } Bo("shaken over and back on the line itself: nothing", went == 2);
        var ca = feel.Towns.Find(v => v.Name == "CARRIGANS"); var de = feel.Towns.Find(v => v.Name == "DERRY"); PutAt(ca.X, ca.Y); yield return .1; Bo("lifted off to Carrigans: the Republic", !up); PutAt(de.X, de.Y); yield return .1; Bo("lifted off to Derry: the North, and nobody told he crossed", up && went == 2);
        var r = new Random(4); var at = new (double x, double y)[1000]; for (int i = 0; i < 1000; i++) at[i] = (r.NextDouble() * 80000 - 50000, r.NextDouble() * 160000 - 60000); int n1 = 0; var w = System.Diagnostics.Stopwatch.StartNew(); for (int k = 0; k < 100; k++) foreach (var p in at) if (North(p.x, p.y)) n1++; Bo($"asked a hundred thousand times in {w.ElapsedMilliseconds} ms ({n1 / 1000}% of it North)", w.ElapsedMilliseconds < 60);
    }
    // --bordersign=LIFFORD BRIDGE,1[,TURN,FAR]: the sign for whoever is going north (0: south) there, from where he'd see it
    void BorderLook() { if (!args.TryGetValue("bordersign", out var v)) return; var f = v.Split(','); bool n = f[1] == "1"; var c = crossings.Find(o => o.Name == f[0]); Sign_ s = null; double bd = 1e9; foreach (var o in signs) if (o.North == n && Far(o.X, o.Y, c.X, c.Y) < bd) { bd = Far(o.X, o.Y, c.X, c.Y); s = o; } double a = s.A + Math.PI + (f.Length > 2 ? SeatNum(f[2]) : -.35), d = f.Length > 3 ? SeatNum(f[3]) : 150; var at = new Vector3((float)s.X, (float)feel.Ground(s.X, s.Y) + 34, (float)s.Y); px = s.X + Math.Cos(a) * d * 1.3; py = s.Y + Math.Sin(a) * d * 1.3; cam.LookAtFromPosition((at + new Vector3((float)(Math.Cos(a) * d), 10, (float)(Math.Sin(a) * d))) / U, at / U, Vector3.Up); cam.Fov = 50; }
}
