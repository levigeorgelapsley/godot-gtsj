using System;
using System.Threading;

/// If a frame takes over two seconds, says which part of it is stuck
public static class Watch
{
    static volatile string at = "starting"; static long since; static double most; static string which = "";
    /// what is being done now. The longest part of each frame is kept for Worst()
    public static string At { get => at; set { long now = System.Diagnostics.Stopwatch.GetTimestamp(); double d = (now - since) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; if (d > most) { most = d; which = at; } since = now; at = value; } }
    public static string Worst() { string s = $"{which} {most:0.0} ms"; most = 0; return s; }
    static long beat = Environment.TickCount64; static bool on; static volatile bool shut;
    /// the game is closing, and all that's to be kept has been. On the first go on a PC, with the graphics driver still making its shaders, the engine could stop for good in here, with nothing on the screen and the game still in the list of what's running: five seconds, and it's ended from outside. (Nor is anything said to the engine after this)
    public static void Close() { if (shut) return; shut = true; new Thread(() => { Thread.Sleep(5000); if (OperatingSystem.IsWindows()) TerminateProcess(GetCurrentProcess(), 0); }) { IsBackground = true }.Start(); }
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess(); [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr p, uint code);
    public static void Beat() { since = System.Diagnostics.Stopwatch.GetTimestamp(); most = 0; Interlocked.Exchange(ref beat, Environment.TickCount64); if (on) return; on = true; new Thread(() => { string said = null; while (true) { Thread.Sleep(500); long q = Environment.TickCount64 - Interlocked.Read(ref beat); if (shut) return; if (q > 2000 && said != At) { said = At; Console.Error.WriteLine($"STUCK for {q} ms in: {At}"); Godot.GD.PrintErr($"STUCK for {q} ms in: {At}"); } } }) { IsBackground = true }.Start(); }
}
