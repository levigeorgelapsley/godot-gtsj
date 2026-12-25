using System;
using System.Threading;

/// If a frame takes over two seconds, says which part of it is stuck
public static class Watch
{
    public static volatile string At = "starting"; static long beat = Environment.TickCount64; static bool on;
    public static void Beat() { Interlocked.Exchange(ref beat, Environment.TickCount64); if (on) return; on = true; new Thread(() => { string said = null; while (true) { Thread.Sleep(500); long q = Environment.TickCount64 - Interlocked.Read(ref beat); if (q > 2000 && said != At) { said = At; Console.Error.WriteLine($"STUCK for {q} ms in: {At}"); Godot.GD.PrintErr($"STUCK for {q} ms in: {At}"); } } }) { IsBackground = true }.Start(); }
}
