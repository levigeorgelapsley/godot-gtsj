using Godot;
using System;
using System.Collections.Generic;

/// --idlers: outside each sort of place at its busy hour, are they there, does the queue shuffle up and go in and come out, does a fright send them off, and is nobody put there before his eyes
public partial class Main
{
    IEnumerator<double> idRun; double idWait; int idBad; readonly Dictionary<Walker, bool> idWas = new(); int idPops; readonly Dictionary<Walker, (double x, double y)> idAt = new(); double idFar;
    void IdleTest(double dt)
    {
        if (!ready || t < .4) return; foreach (var w in folk) { bool on = w.B.Root.Visible; if (idWas.TryGetValue(w, out bool b) && (on && !b && w.Idle == null && w.In == null && w.X < 9e6 && Shows(w.X, w.Y) && Seen(w.X, w.Y) && Far(w.X, w.Y, px, py) < 700) && !spots.Exists(s => Far(s.X, s.Y, w.X, w.Y) < 12)) idPops++; idWas[w] = on; if (w.Idle != null && on && idAt.TryGetValue(w, out var q) && Far(q.x, q.y, w.X, w.Y) is var d && d > 12 && Seen(w.X, w.Y) && Shows(w.X, w.Y) && Far(w.X, w.Y, px, py) < 420) { idPops++; GD.Print($"    {w.B.Name} jumped {d:0} units in sight, {w.Idle.Do}"); } idAt[w] = (w.X, w.Y); }
        idRun ??= IdlePlay(); if ((idWait -= dt) > 0) return; if (!idRun.MoveNext()) { GD.Print(idBad == 0 ? "idlers: all as it should be" : $"idlers: {idBad} WRONG"); GetTree().Quit(); return; } idWait = idRun.Current;
    }
    List<Walker> IdlersAt(string id) => folk.FindAll(w => w.Idle?.At == id && w.B.Root.Visible);
    IEnumerator<double> IdlePlay()
    {
        void Is(string s, bool ok) { GD.Print($"  {s}: {(ok ? "yes" : "NO")}"); if (!ok) idBad++; }
        void Off(string id, double o) { var w = walls_[id]; px = w.X + Math.Cos(w.A) * o; py = w.Y + Math.Sin(w.A) * o; for (int i = 0; i < 12 && feel.Inside(px, py, 8); i++) { px -= Math.Cos(w.A) * o * .06; py -= Math.Sin(w.A) * o * .06; } yaw = pface = w.A; cinit = false; }
        foreach (var (id, h, least) in new[] { ("pub_stjohnston", 21.0, 3), ("chipper", 17.5, 3), ("shop", 14.0, 2), ("post", 11.0, 3), ("pub_carrigans", 13.5, 2), ("bookies", 14.0, 1), ("pub_derry", 21.0, 3), ("chipper_letterkenny", 23.0, 2) })
        {
            hour = h; Off(id, 300); foreach (var w in folk) Unidle(w); yield return 9; var l = IdlersAt(id); Is($"{id} at {h:0.0}: {string.Join(", ", l.ConvertAll(w => $"{w.B.Name} ({w.Idle.Do})"))}", l.Count >= least); bool clear = true; foreach (var a in l) { if (feel.Inside(a.X, a.Y, 3)) clear = false; foreach (var b in l) if (a != b && Far(a.X, a.Y, b.X, b.Y) < 7) clear = false; } Is("  none of them in the wall, nor in one another", clear);
        }
        hour = 17.5; Off("chipper", 260); yield return 6; yaw += Math.PI; yield return 3; int in0 = idleIn, out0 = idleOut; for (int k = 0; k < 14; k++) { yield return 5; if (args["idlers"] == "tell") GD.Print($"    {t:0} next {served.GetValueOrDefault("chipper"):0}: {string.Join("; ", folk.FindAll(w => w.Idle?.At == "chipper").ConvertAll(w => $"{w.Idle.Slot} {(w.Idle.There ? "there" : $"{Far(w.X, w.Y, w.Idle.X, w.Idle.Y):0} off")}{(w.Idle.Enters ? " going in" : "")} {w.Idle.In:0} act {w.Act}"))}"); } Is($"in a minute and a bit {idleIn - in0} went in and {idleOut - out0} came out", idleIn - in0 >= 2 && idleOut - out0 >= 1); Is("and there's still a queue", IdlersAt("chipper").Count >= 1);
        Is($"people stop on their way too ({idleHalts})", idleHalts >= 2);
        var q = IdlersAt("chipper"); Off("chipper", 60); yaw += Math.PI; yield return .5; Fright(px, py, 950, 1); yield return 3; int still = q.FindAll(w => w.Idle != null && w.Mood == Mood.Calm && w.Act == Act.None).Count; Is($"a shot: {still} of {q.Count} still stood in the queue", q.Count > 0 && still < q.Count); yield return 1; foreach (var w in folk) if (w.Mood != Mood.Calm && w.Idle != null) { Is("nobody fleeing with a smoke in his hand", false); break; }
        Is($"nobody came out of nowhere, or jumped, in front of him ({idPops})", idPops == 0); Is($"bones left for the rest ({people.Free})", people.Free >= 12);
    }
}
