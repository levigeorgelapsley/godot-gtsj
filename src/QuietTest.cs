using Godot;
using System;

/// --quiet: a minute at each of six hours, and how many are about at the end of it; and that nobody went or came where he could see it
public partial class Main
{
    static readonly double[] QuietAt = { 13, 20.5, 23, 3, 7, 12 }; int qtI = -1, qtBad, qtPops; double qtT; readonly System.Collections.Generic.Dictionary<object, bool> qtWas = new();
    void QuietTest(double dt)
    {
        void Is(string s, bool ok) { GD.Print($"  {s}: {(ok ? "yes" : "NO")}"); if (!ok) qtBad++; } if (qtI < 0) { qtI = 0; hour = QuietAt[0]; SetNight(true); }
        void One(object o, bool on, double x, double y) { if (qtWas.TryGetValue(o, out bool w) && w != on && on && Seen(x, y)) qtPops++; qtWas[o] = on; }
        foreach (var w in folk) if (Comes(w)) One(w, w.B.Root.Visible, w.X, w.Y); foreach (var c in cars) One(c, c.Root.Visible, c.Sim.X, c.Sim.Y); hour = QuietAt[qtI]; yaw += dt * .3; qtT += dt; if (qtT < 45) return;
        var (bc, bf) = Busy(hour); int nc = CarsOut, nf = FolkOut(), all = folk.FindAll(Comes).Count, odd = drivers.FindAll(d => !d.Home && ByDay(d.C.Kind.Name)).Count, lost = drivers.FindAll(d => !d.Home && !d.C.Root.Visible).Count;
        GD.Print($"at {hour:0.0}: {nc} of {drivers.Count} cars and {nf} of {all} people"); Is("  about as many cars as there should be", Math.Abs(nc - drivers.Count * bc) <= 2.5); Is("  and people", nf <= all * bf + 3 && nf >= all * bf * .5 - 2); if (Dark) Is("  no hearse nor ice cream van on the road", odd == 0); Is("  nobody drives a car that isn't there", lost == 0);
        qtT = 0; if (++qtI < QuietAt.Length) return; Is($"nobody came out of nowhere in front of him ({qtPops})", qtPops == 0); GD.Print(qtBad == 0 ? "quiet: all as it should be" : $"quiet: {qtBad} WRONG"); GetTree().Quit();
    }
}
