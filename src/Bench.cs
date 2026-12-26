using Godot;
using System;
using System.Collections.Generic;

/// Times a drive, leaving out the first minute (or fifth, of a short one): the processor's part of each frame, the whole frame, and how much memory
public class Bench
{
    long last; readonly double secs, skip; public bool Stop; readonly List<(double ms, string at)> slow = new(); double t; readonly List<double> all = new(), cpu = new(), gpu = new(), mine = new(), draw = new(); int over; double worst; TimeSpan from; bool begun; public double Metres;
    public Bench(double s) { secs = s; skip = s > 1000 ? 3 : Math.Min(60, s / 5); }
    public bool Frame(double raw, double game, Node n, string at = "")
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp(); if (last != 0) raw = (now - last) / (double)System.Diagnostics.Stopwatch.Frequency; last = now;   // (by the clock: Godot trims what it tells us after a long stop)
        t += raw; if (t < skip) return false; if (raw > 0.022) slow.Add((raw * 1000, $"{raw * 1000:0} ms (our code {game:0}) {at}")); if (!begun) { begun = true; from = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime; } var v = n.GetViewport().GetViewportRid(); double d = RenderingServer.ViewportGetMeasuredRenderTimeCpu(v) + RenderingServer.GetFrameSetupTimeCpu(); all.Add(raw * 1000); mine.Add(game); draw.Add(d); cpu.Add(game + d); gpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(v)); if (raw > 0.05) over++; worst = Math.Max(worst, raw * 1000); if (t < secs && !Stop) return false; slow.Sort((a, b) => b.ms.CompareTo(a.ms)); GD.Print($"frames over 22 ms: {slow.Count}"); for (int i = 0; i < Math.Min(8, slow.Count); i++) GD.Print("  " + slow[i].at);
        string S(List<double> l) { double sum = 0; foreach (var x in l) sum += x; l.Sort(); return $"average {sum / l.Count:0.00}, middle {l[l.Count / 2]:0.00}, worst 1 in 100 {l[(int)(l.Count * 0.99)]:0.00}"; }
        GD.Print($"{all.Count} frames in {t - skip:0} s, driven {Metres:0} m, window {DisplayServer.WindowGetSize()}\n  whole frame ms: {S(all)}, longest {worst:0.0}, over 50 ms: {over}\n  processor ms: {S(cpu)}  (the game's own code: {S(mine)}; drawing: {S(draw)})\n  processor ms a frame as Windows counts it, every thread: {(System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime - from).TotalMilliseconds / all.Count:0.00}\n  graphics card ms: {S(gpu)}\n  memory MB: {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576}, on the card {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576}\n  drawn: {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} calls, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} triangles"); return true;
    }
}
