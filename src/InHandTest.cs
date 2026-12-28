using Godot;
using System;
using System.Collections.Generic;

/// --inhand (with --headless --fixed-fps 60): every weapon through his own eyes, taken out, stood, walked, run, aimed, fired, swung, thrown and loaded, and every frame of it measured: that no cut end of an arm is ever in the picture (nor in one a good deal wider), that nothing comes so near his eye that it's cut open, that it never jumps, that the sights are in the middle, and that his real arms aren't seen as well.
/// It can't say how a thing looks. --film and --griplook are for that
public partial class Main
{
    int ihW = -1, ihF, ihBad, ihEnds, ihNear, ihTwo; double ihJump, ihSight; string ihWhere = "", ihNearAt = ""; Transform3D ihWas; bool ihHad, ihGone; readonly Dictionary<Mesh, Vector3[]> ihPts = new(); double ihT;
    Vector3[] IhPoints(Mesh m) { if (ihPts.TryGetValue(m, out var p)) return p; var a = m.SurfaceGetArrays(0); p = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); GC.KeepAlive(a); return ihPts[m] = p; }
    void InHandTest()
    {
        void Is(string s, bool ok) { GD.Print($"  {s}: {(ok ? "yes" : "NO")}"); if (!ok) ihBad++; } if (!ready || t < .5) return; if (seenOff) { GD.Print("inhand: 1 WRONG, no hands"); GetTree().Quit(); return; }
        if (ihW < 0) { ihW = 0; FirstOn(true); foreach (var a in arms) if (a.Id != "fists") GiveGun(a.Id, 60); weapon = 0; swingT = 9; } stars = 0; heat = 0; life = 100; foreach (var w in folk) w.X = w.Y = 1e7; int i = RoundThem[ihW]; var q = arms[i]; bool swing = q.Grip is Grip.Swing or Grip.Fists, gunny = q.Grip is Grip.Long or Grip.Short; int L = (int)(q.Load * 60) * (q.Single ? 2 : 1), last = 330 + (gunny ? L + 60 : 60), f = ihF++;
        switch (f) { case 0: weapon = i; if (q.Clip > 0) { loaded[i] = q.Clip; spare[i] = q.Most; } loadT = 0; ihEnds = ihNear = ihTwo = 0; ihJump = 0; ihSight = 0; ihHad = ihGone = false; ihWhere = ihNearAt = ""; break; case 40: FmKey(Key.W, true); break; case 80: FmKey(Key.Shift, true); break; case 150: FmKey(Key.W, false); FmKey(Key.Shift, false); break; case 180: if (swing) lmb = true; else rmb = true; break; case 215: if (!swing) lmb = true; break; case 245: rmb = false; break; case 250: if (swing) lmb = true; break; case 285: if (gunny) lmb = true; break; case 330: if (gunny) { shells = q.Single ? q.Clip - 2 : 0; loadT = 0; Load(true); } break; }
        if (f is < 178 or > 214) yaw += Math.Sin(f * .05) * .03; gaze = f < 100 ? Math.Sin(f * .06) * .9 : 0; if (f >= 330 && f < 330 + L / 2) gaze = .6;
        if (SeenOn && f > 1)
        {
            string at = $"frame {f}, hour {hour:0}"; float tv = MathF.Tan(SeenFov * MathF.PI / 360), th = tv * 2.4f; bool any = false; var inv = seen.Transform.AffineInverse(); void Look(Node3D n) { foreach (var c in n.GetChildren()) { if (c is MeshInstance3D { Visible: true } m) { var T = inv * (root.GlobalTransform.AffineInverse() * m.GlobalTransform); var p = IhPoints(m.Mesh); bool hand = p.Length > 6000; for (int k = hand ? p.Length % 7 : 0; k < p.Length; k += hand ? 7 : 1) { var v = T * p[k]; bool inside = v.Z < 0 && Math.Abs(v.X) < -v.Z * th && Math.Abs(v.Y) < -v.Z * tv; if (!inside) continue; any = true; if (-v.Z < 2.7f) { ihNear++; ihNearAt = at; } } if (hand) for (int k = p.Length - 40; k < p.Length; k++) { var v = T * p[k]; if (v.Z < -.5f && Math.Abs(v.X) < -v.Z * th && Math.Abs(v.Y) < -v.Z * tv) { ihEnds++; ihWhere = at; } } } else if (c is Node3D d && d.Visible) Look(d); } } Look(seen);
            if (!armless || me.M[0] != null && (float)me.M[0].GetInstanceShaderParameter("headless") < 1.5f) ihTwo++; if (f > 330 + 14 && gunny && f < 330 + L - 16 && !any) ihGone = true;
            var n0 = i == 0 ? fistR.All : inHand[i].All; if (ihHad && any) ihJump = Math.Max(ihJump, n0.Transform.Origin.DistanceTo(ihWas.Origin) + n0.Transform.Basis.X.DistanceTo(ihWas.Basis.X) * 20); ihWas = n0.Transform; ihHad = any;
            if (f == 212 && gunny && i != Gid.Hunting) { float sy = i switch { Gid.Shotgun or Gid.Sawn => 1.93f, Gid.Pistol => 2.5f, Gid.Revolver => 2.86f, Gid.Smg => 2.62f, Gid.Rifle => 2.95f, _ => 2.09f }; var v = inHand[i].All.Transform * (new Vector3(q.End.X, sy, 0) * inHand[i].Cm); ihSight = Math.Sqrt(v.X * v.X + v.Y * v.Y) / -v.Z / tv; }
        }
        else ihHad = false; if (f < last) return; string who = q.Id; Is($"{who}: no cut end of a sleeve ever seen{(ihEnds > 0 ? $" ({ihEnds}, {ihWhere})" : "")}", ihEnds == 0); Is($"{who}: nothing cut open before his eye{(ihNear > 0 ? $" ({ihNear}, {ihNearAt})" : "")}", ihNear == 0); Is($"{who}: his real arms not seen as well", ihTwo == 0); Is($"{who}: no jumps ({ihJump:0.0} at most from one frame to the next)", ihJump < (swing ? 26 : q.Grip == Grip.Throw ? 22 : 14)); if (gunny && i != Gid.Hunting) Is($"{who}: the front sight's in the middle ({ihSight * 100:0.0} in 100 off)", ihSight < .012); if (gunny) { Is($"{who}: out of sight while it's loaded", ihGone); Is($"{who}: and loaded ({loaded[i]})", loaded[i] == q.Clip || q.Single && loaded[i] >= q.Clip - 1); }
        ihF = 0; if (++ihW < RoundThem.Length) return; Is("out of first person, his own arms are back", IhBack()); GD.Print(ihBad == 0 ? "inhand: all as it should be" : $"inhand: {ihBad} WRONG"); GetTree().Quit();
    }
    bool IhBack() { FirstOn(false); SeenHide(); return !SeenOn && !armless && (float)me.M[0].GetInstanceShaderParameter("headless") < .5f && arms[Gid.Shotgun].Shown.CastShadow == GeometryInstance3D.ShadowCastingSetting.On; }
}
