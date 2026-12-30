using Godot;
using System;
using System.Collections.Generic;

/// --craigavon: the boat under each long span of the Craigavon Bridge, the boat into a pier, and Dezzie along both its footpaths. --craigavon=FOLDER for pictures (in a window)
public partial class Main
{
    IEnumerator<int> cvRun; int cvWait, cvBad; void BridgeTest() { if (!ready || t < 1) return; stars = 0; life = 100; if (cvWait-- > 0) return; cvRun ??= Bridging(); if (cvRun.MoveNext()) { cvWait = cvRun.Current; return; } GD.Print(cvBad == 0 ? "craigavon: all as it should be" : $"craigavon: {cvBad} WRONG"); GetTree().Quit(); }
    IEnumerator<int> Bridging()
    {
        string dir = args["craigavon"]; void Is(string s, bool ok) { GD.Print($"  {s}: {(ok ? "yes" : "NO")}"); if (!ok) cvBad++; } async void Pic(string n) { if (dir is "" or "1" or "true") return; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{dir}/{n}.png"); }
        gardaOff = true; Is("it's there", city.CvSpans == 5); var B = craft.Find(c => c.Nets); Vector2 Spot(float s, float o) { var (p, d) = City.CvAt(s); return p + new Vector2(-d.Y, d.X) * o; }
        void Put(Craft c, float s, float o, float face) { var p = Spot(s, o); var (_, d) = City.CvAt(s); c.X = px = p.X; c.Y = py = p.Y; c.A = Math.Atan2(d.X * face, -d.Y * face); c.V = c.Vx = c.Vy = 0; swims = false; if (boat != c) { boat = null; Board(c); } yaw = c.A; lookT = -9; pitch = .2; }
        for (int k = 0; k < 5; k++) { float s = city.CvM0 + city.CvMain * (k + .5f); Put(B, s, -420, 1); yield return dir.Length > 1 ? 90 : 5; FmKey(Key.W, true); double low = 1e9, high = -1e9; int took = 0; var goal = Spot(s, 420); for (; took < 900 && Far(B.X, B.Y, goal.X, goal.Y) > 90; took++) { var m = Spot(s, 0); double away = Far(B.X, B.Y, m.X, m.Y); if (City.Lid(B.X, B.Y) < 1e8) { low = Math.Min(low, City.Lid(B.X, B.Y) - B.Z); high = Math.Max(high, cam.Position.Y * U - City.Lid(cam.Position.X * U, cam.Position.Z * U)); } if (took == 60 || took == 170 || took == 205 || took == 235) Pic($"span{k}-{took}"); yield return 0; } FmKey(Key.W, false); Is($"the boat goes under span {k + 1} (in {took / 60.0:0.0} s, {low:0} from the water to the bottom of it, the camera {-high:0} under it)", took < 900 && boat == B && high < 0); }
        // into a pier
        { float s = city.CvM0 + city.CvMain * 2; Put(B, s, -330, 1); yield return 5; FmKey(Key.W, true); yield return 400; FmKey(Key.W, false); var m = Spot(s, -62); Is($"and a pier stops it ({Far(B.X, B.Y, m.X, m.Y):0} from the middle of the pier)", Far(B.X, B.Y, m.X, m.Y) is > 15 and < 130); }
        // on foot
        foreach (int z in new[] { -1, 1 })
        {
            float a = 700, b = 1900; boat = null; swims = false; var p = Spot(a, City.CvPath * z); px = p.X; py = p.Y; myLev.Set(px, py, double.NaN); Feel.Stand(double.NaN); FmKey(Key.W, true); int took = 0; float s = a; double lowest = 1e9; for (; took < 3000 && s < b; took++) { var q = Spot(s + 40, City.CvPath * z); yaw = Math.Atan2(q.Y - py, q.X - px); lookT = t; while (s < b && Spot(s, City.CvPath * z).DistanceTo(new Vector2((float)px, (float)py)) < 60) s += 5; lowest = Math.Min(lowest, feel.Ground(px, py)); if (took == 120) Pic($"walk{z}"); yield return 0; } FmKey(Key.W, false); Is($"he can walk over it, {(z < 0 ? "one" : "the other")} side ({took / 60.0:0} s for {(b - a) / 7.5:0} m, never lower than {lowest:0})", took < 3000 && lowest > 80 && !swims);
        }
        // off the end of it, on to the road
        foreach (int z in new[] { -1, 1 }) foreach (bool far in new[] { false, true }) { var (g0, g1) = city.CvEnds(z); float s0 = far ? g1 - 200 : g0 + 200, s1 = far ? g1 + 30 : g0 - 30; var p = Spot(s0, City.CvPath * z); px = p.X; py = p.Y; myLev.Set(px, py, double.NaN); Feel.Stand(double.NaN); double lowest = 1e9; int took = 0; var goal = Spot(s1, 70 * z); FmKey(Key.W, true); bool off = false; for (; took < 1500 && Far(px, py, goal.X, goal.Y) > 25; took++) { var mid_ = Spot(far ? g1 - 30 : g0 + 30, City.CvPath * z); off |= Far(px, py, mid_.X, mid_.Y) < 22; var q = off ? goal : mid_; yaw = Math.Atan2(q.Y - py, q.X - px); lookT = t; lowest = Math.Min(lowest, feel.Ground(px, py)); yield return 0; } FmKey(Key.W, false); Is($"off the {(far ? "city" : "Waterside")} end of the footpath on side {z}, on to the road ({took / 60.0:0.0} s, never lower than {lowest:0})", took < 1500 && lowest > 75); }
        if (args.ContainsKey("roads")) for (int i = 0; i < traffic.ND.Count; i++) { var n = traffic.ND[i]; if (n.X < 59000 || n.X > 62600 || n.Y < -43400 || n.Y > -40300) continue; string to = ""; foreach (int j in n.To) to += $" {j}"; GD.Print($"node {i} {n.X:0},{n.Y:0} hw {n.Hw:0} code {n.Code} land {feel.Land(n.X, n.Y):0} ground {feel.Ground(n.X, n.Y):0} ->{to}"); }
        // how it is for whoever walks on to it: where the footpaths begin, and whether there's a step up
        foreach (int z in new[] { -1, 1 }) { double step = 0, was = double.NaN; float at = 0; for (float s = 2; s < City.CvLong - 2; s += 4) { var p = Spot(s, City.CvPath * z); double h = feel.Ground(p.X, p.Y); if (feel.Inside(p.X, p.Y, 2)) { was = double.NaN; continue; } if (!double.IsNaN(was) && Math.Abs(h - was) > step) { step = Math.Abs(h - was); at = s; } was = h; } GD.Print($"    side {z}: the biggest step along it is {step:0.0}, {at:0} along"); }
    }
}
