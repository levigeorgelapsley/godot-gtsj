using Godot;
using System;
using System.Collections.Generic;

/// The part of taking a car (Jack.cs) with somebody in it: in at the door after him, out he comes by the collar, and away with him down the road. He's a body from the seat on (Rag.cs), pinned to Dezzie's two hands and none too pleased
public partial class Main
{
    const double PullFor = .56, ReachIn = .13; static readonly string[] Clings = { "\"Get yer paws OFF me!\"", "\"I'm not DONE with it!\"", "\"I've me belt on, ye buck eejit!\"", "\"HELP! Me good JACKET!\"" };
    void Grab(Jacking j)
    {
        var c = j.C; var s = c.Sim; var r = c.SeatOf(0); Nick(c); j.Took = true; j.Dead = r.Dead; j.Step = Go.Haul; j.T = 0; bool any = false;
        // the rest of them are out the other side while they can
        for (int i = c.In.Count - 1; i >= 0; i--) { var o = c.In[i]; if (o == r || o.Me || o.Put || o.Dead) continue; int seat = o.Seat; var w2 = StepOut(c, o); if (w2 == null) continue; var (x, y) = OnCar(s, seat > 1 ? -12 : c.Doored ? Aside(c) : 3, -j.Side * (s.Wid / 2 + 10)); if (seat < 2) Opens(c, -j.Side, 1.2); if (!feel.Inside(x, y, 5)) { w2.X = x; w2.Y = y; } RunFrom(w2, px, py, 8 + jackDice.NextDouble() * 3); Cry(w2.X, w2.Y, .5f, .5, .3); any = true; }
        c.In.Remove(r); Evict(c); var (w, _) = Beside(c, r); if (w == null) { Unsit(r); GoIn(j); return; }
        var (at, size) = Chair(c, 0); var S = Shell(c) * new Transform3D(Basis.FromScale(Vector3.One * size), at); var m = people.Pose(r.Kind, r.Dead ? People.SlumpD : People.AtWheel + 2); m[Rag.Prop] = new Transform3D(new Basis(Vector3.Zero, Vector3.Zero, Vector3.Zero), Vector3.Zero); w.X = S.Origin.X; w.Y = S.Origin.Z; double g = feel.Ground(w.X, w.Y); Limbs.All(m, new Transform3D(Basis.Identity, new Vector3((float)-w.X, (float)-g, (float)-w.Y)) * S, m); Unsit(r);
        w.Rag = new Rag(feel, m, w.X, g, w.Y, new Vector3((float)s.Vx, 0, (float)s.Vy), 0, 0) { Thump = Thumped, But = s, Must = r.Dead ? null : Rag.Want.Flail }; w.Rag.Alive(r.Dead ? 0 : .5f); w.B.Lay(w.Rag.M, w.X, g, w.Y); w.FromX = s.X; w.FromY = s.Y; j.Who = w; j.Size = size;
        if (r.Dead) { w.Mood = Mood.Dead; w.T = 0; w.Life = Math.Min(w.Life, -1); } else { w.Mood = Mood.Down; w.T = 4; w.Ex.Do = 3; w.Ex.Of = c; w.Ex.Crew = c.Crew; w.Ex.T = 0; Cry(w.X, w.Y, .5f, .8); thrownOut++; any = true; if (w.Hard && jackDice.NextDouble() < .33) { j.Cling = .5; Say(Clings[jackDice.Next(Clings.Length)]); } }
        if (any) Shout(AnyOf(Robbed), 1.1);
        // the way his collar goes, measured from the car: where it is, up and out at the door, and down by the back wheel
        float o2 = (float)j.Side, hw = (float)s.Wid / 2; var A = Shell(c).AffineInverse() * (new Vector3((float)w.Rag.Ax, (float)w.Rag.Ah, (float)w.Rag.Ay) + w.Rag.X[Collar(j)]); var via = c.Kind.Name == "tractor" ? new Vector3((float)j.Hx - 1.5f, 29, o2 * (hw + 1)) : new Vector3(A.X + .5f, Math.Max(22, A.Y + 1.5f), o2 * (hw + 2)); j.A = A; j.B = new Vector3((float)j.Hx - 5.8f, 14, o2 * (hw + 11)); j.C3 = via * 2 - (j.A + j.B) / 2;   // (down out of a tractor it's forward, by the step, to where Dezzie can get a hold of him, and not over the back wheel)
    }
    static int Collar(Jacking j) => j.Side > 0 ? Rag.SR : Rag.SL;
    void Haul(Jacking j, double dt)
    {
        var c = j.C; var s = c.Sim; var w = j.Who; if (w?.Rag == null) { GoIn(j); return; } if (j.Cling > 0) { j.Cling -= dt; j.T = Math.Min(j.T, ReachIn); }
        double long_ = j.Dead ? PullFor * 1.5 : PullFor, v = Math.Clamp((j.T - ReachIn) / long_, 0, 1), a = Math.Pow(v, 1.35); float tug = j.Cling > 0 ? .06f + .06f * Mathf.Sin((float)j.Cling * 38) : 0, k = Math.Max(tug, (float)a), q = 1 - k; var S = Shell(c); var at = S * (j.A * (q * q) + j.C3 * (2 * q * k) + j.B * (k * k)); var r = w.Rag;
        r.Pin(Collar(j), at - new Vector3((float)r.Ax, (float)r.Ah, (float)r.Ay)); float size = Math.Min(1, Chair(c, 0).size + (1 - Chair(c, 0).size) * (float)Math.Min(1, v * 1.3)); if (size > j.Size) { r.Grow(size / j.Size); j.Size = size; } if (!j.Dead) w.T = 4;
        // and him: in after it from the waist, then all his weight the other way, and round
        double into = s.Angle - j.Side * Math.PI / 2, hw = s.Wid / 2; float inTo = Ease(j.T / ReachIn), turn = Ease((v - .35) / .65); double wantX = j.Hx + 4 * turn, wantY = j.Side * (hw + 6 - 1.2 * inTo * (1 - k) + 4.5 * Ease(v * 1.3)); (px, py) = OnCar(s, wantX, wantY); pface = into - j.Side * 1.15 * turn; /* a lorry's cab is higher than he can reach: up on the step, and down with him as he comes */ float up = (float)Math.Clamp(r.Ah + r.X[Collar(j)].Y - feel.Ground(px, py) - 29, 0, 10) * inTo; me.Show(px, py, feel.Ground(px, py), pface, v is > .1 and < .9 ? 40 : 0, dt); var m = jackM = me.Take(jackM); if (up > 0) for (int i = 0; i < m.Length; i++) m[i].Origin += Vector3.Up * up; var F = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); float lean = Mathf.Lerp(.42f, .9f, inTo); lean = Mathf.Lerp(lean, -.12f, Ease(v * 1.9)) + .5f * Ease((v - .55) / .45);
        Limbs.Stoop(m, F, lean, 1.6f, lean < 0 ? -.8f : 0); var hold = new Vector3((float)r.Ax, (float)r.Ah, (float)r.Ay) + r.X[Collar(j)] - Base(); var arm = r.X[Collar(j) == Rag.SR ? Rag.ER : Rag.EL] - r.X[Collar(j)]; foreach (bool right in new[] { true, false }) { var to = hold + (right == j.Side > 0 ? arm * .35f : Vector3.Up * .8f); var side = new Vector3(-F.Z, 0, F.X) * (right ? 1 : -1); var hand = Rag.Joint(m, right ? Rag.FoR : Rag.FoL, right ? Rag.WR : Rag.WL); Rag.Reach(m, right, hand.Lerp(to - F * .6f, Ease(j.T / .1)), Vector3.Down + side * .7f); Rag.Fist(m, right, .9f); }
        Laid(m); if (v < 1) return; var go = S.Basis.X.Normalized() * -.8f + S.Basis.Z.Normalized() * (.6f * (float)j.Side); j.Who = null; LetGo(j, w, j.Dead ? 45 : 95, go); w.X = r.Ax + r.Mid.X; w.Y = r.Ay + r.Mid.Z; Whoosh(px, py); j.From ??= new Transform3D[34]; Array.Copy(jackM, j.From, 34); j.Step = Go.Round; j.T = 0;
    }
    // his collar's his own again
    void LetGo(Jacking j, Walker w, float v, Vector3 way = default) { var s = j.C.Sim; w.Rag.Must = null; w.Rag.Unpin(way * v + new Vector3((float)s.Vx, 0, (float)s.Vy) * .5f); if (v > 30) w.Rag.Push(-1, way * v * .8f + Vector3.Up * 20); if (!j.Dead) w.T = .9; }
}
