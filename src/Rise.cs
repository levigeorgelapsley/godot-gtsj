using Godot;
using System;
using System.Collections.Generic;

/// Getting up off the ground the way people do. On his face: hands under him, all fours, a knee, and up. On his back: sat up, over onto a knee, and up. The same for everybody, Dezzie as well, only that he's quicker about it, and quicker again with somewhere to go.
/// The ways of being half up are worked out once for each sort of person, from how he stands (as in SeatPose.cs), and he goes from the one to the next with his hands and feet left where he put them. Test: --rise (RiseTest.cs)
public partial class Main
{
    class Up { public Transform3D[] M = new Transform3D[34], Tmp = new Transform3D[34]; public Transform3D[][] P; public double[] D; public double T, Long, X, Y, Size, X0, Y0; public bool Back; public Vector3 F, R; }
    partial class Walker { public Up Rising; } Up meUp; readonly Dictionary<int, Transform3D[][]> risings = new(); static readonly double[] FromFace = { .36, .48, .44, .52 }, FromBack = { .5, .56, .54 }, FromKnees = { .55, .44, .52 };
    // where his hips are before the spot he'll stand on: his feet come to it, not it to his feet
    const float OnFace = 5, OnBack = 8.5f;
    static readonly int[] Everything = All34(); static int[] All34() { var l = new int[34]; for (int i = 0; i < 34; i++) l[i] = i; return l; }
    /// 0 on his face with his hands under him, 1 on all fours, 2 on one knee, 3 sat up. Facing along x, with where he'll stand at 0
    Transform3D[][] Halfway(int kind)
    {
        if (risings.TryGetValue(kind, out var got)) return got; var stand = people.Stood(kind); var all = new Transform3D[4][]; var back = Vector3.Back;
        for (int p = 0; p < 4; p++)
        {
            var m = (Transform3D[])stand.Clone(); var hip0 = Limbs.Hip(m); var hip = p switch { 0 => new Vector3(-OnFace, 2.3f, 0), 1 => new(-OnFace, 8.5f, 0), 2 => new(-OnFace, 8.4f, 0), _ => new(-OnBack, 2.4f, 0) }; Limbs.Shift(m, hip - new Vector3(hip0.X, hip0.Y, 0)); hip = Limbs.Hip(m);
            void Trunk(float whole, float rest) { Limbs.Turn(m, Limbs.Top, hip, back, whole); Limbs.Turn(m, new[] { 0, 32, 33 }, hip, back, whole); Limbs.Turn(m, Limbs.Top, m[Rag.Abd] * new Vector3(0, 1.0f, 0), back, rest); } void Head(float a) => Limbs.Turn(m, Limbs.Skull, m[Rag.Neck] * new Vector3(-.024f, 1.475f, 0), back, a);
            void Toes(bool right, float a) => Limbs.Turn(m, right ? new[] { Rag.FtR, 27 } : new[] { Rag.FtL, 26 }, Limbs.Ankle(m, right), back, a); void Hand(bool right, Vector3 to, Vector3 pole, float flat) { Rag.Reach(m, right, to, pole); if (flat != 0) Limbs.Turn(m, right ? new[] { 19, 21, 23, 25, 13 } : new[] { 18, 20, 22, 24 }, Rag.Joint(m, right ? Rag.FoR : Rag.FoL, right ? Rag.WR : Rag.WL), back, flat); }
            foreach (bool right in new[] { false, true })
            {
                float s = right ? 1 : -1; if (p == 0) { if (!right) { Trunk(-1.5f, .1f); Head(.45f); } Toes(right, -1.45f); Rag.Leg(m, right, new(-OnFace - 13.9f, 2.2f, s * 1.9f), new(0, -1, s * .2f)); Hand(right, new(2.6f, 1.1f, s * 4.4f), new(-.6f, 1, s * .8f), 1.0f); }
                else if (p == 1) { if (!right) { Trunk(-1.32f, .05f); Head(.55f); } Toes(right, -1.3f); Rag.Leg(m, right, new(-OnFace - 6.8f, 2.3f, s * 1.9f), new(1, -1, 0)); Hand(right, new(2.8f, 1.1f, s * 3.6f), new(-.7f, 0, s), 1.5f); }
                else if (p == 2) { if (!right) { Trunk(-.2f, -.42f); Head(.3f); Toes(false, -1.35f); Rag.Leg(m, false, new(-OnFace - 6.6f, 2.3f, -1.8f), new(1, -1, 0)); Hand(false, new(-1.6f, 8.2f, -3.4f), new(-1, -.2f, -.6f), 0); } else { Rag.Leg(m, true, new(0, 1.45f, 1.9f), new(1, 1, 0)); Hand(true, Rag.Joint(m, Rag.ThR, Rag.KR) + new Vector3(-.4f, 1.6f, 0), new(-1, 0, .7f), 0); } }
                else { if (!right) { Trunk(.22f, .22f); Head(-.35f); } Rag.Leg(m, right, new(right ? 0 : 1, 1.45f, s * 2.2f), new(0, 1, s * .25f)); Hand(right, new(-OnBack - 6.4f, 1.1f, s * 4.2f), new(-1, .1f, s * .5f), -1.2f); }
            }
            all[p] = m;
        }
        return risings[kind] = all;
    }
    /// how a body lies, and so which way he gets up. x, y come back as the spot he'll be standing on
    Up RiseFrom(Rag r, int kind, double times, out double x, out double y, out double face)
    {
        var chest = r.X[Rag.SR] - r.X[Rag.SL]; var up = (r.X[Rag.SL] + r.X[Rag.SR]) / 2 - r.X[Rag.WA]; var front = up.Cross(chest).Normalized(); bool onBack = front.Y > .15f; var f = r.X[Rag.HD] - (r.X[Rag.HL] + r.X[Rag.HR]) / 2; f.Y = 0; f = f.LengthSquared() < .5f ? Vector3.Right : f.Normalized(); if (onBack) f = -f; var hip = Limbs.Hip(r.M);
        // (some come to rest sat up, or on their knees already. They go on from there, and not down on their face first)
        bool propped = up.Normalized().Y > .45f; if (propped) { var flat = new Vector3(front.X, 0, front.Z); if (flat.LengthSquared() > .05f) { f = flat.Normalized(); onBack = ((r.X[Rag.KL] + r.X[Rag.KR] + r.X[Rag.FL] + r.X[Rag.FR]) / 4 - (r.X[Rag.HL] + r.X[Rag.HR]) / 2).Dot(f) > 1; } } float off = onBack ? OnBack : OnFace;
        x = r.Ax + hip.X + f.X * off; y = r.Ay + hip.Z + f.Z * off; Push(ref x, ref y, 6, true); face = Math.Atan2(f.Z, f.X); var turn = new Transform3D(new Basis(Vector3.Up, (float)-face), Vector3.Zero); var ways = Halfway(kind); double g = feel.Ground(x, y), atX = x, atY = y; var u = new Up { Back = onBack, X = x, Y = y, F = f, R = new Vector3(-f.Z, 0, f.X), D = onBack ? FromBack : propped ? FromKnees : FromFace }; foreach (double d in u.D) u.Long += d * times; u.Size = times; u.X0 = r.Ax + r.Mid.X; u.Y0 = r.Ay + r.Mid.Z;
        var lay = new Transform3D[34]; Limbs.All(r.M, new Transform3D(Basis.Identity, new Vector3((float)(r.Ax - x), (float)(r.Ah - g), (float)(r.Ay - y))), lay); Transform3D[] Way(int i) { var m = new Transform3D[34]; Limbs.All(ways[i], turn, m); Settle(m, atX, atY, g); return m; } u.P = onBack ? new[] { lay, Way(3), Way(2) } : propped ? new[] { lay, Way(1), Way(2) } : new[] { lay, Way(0), Way(1), Way(2) }; Array.Copy(lay, u.M, 34); return u;
    }
    // no part of him in the ground, nor all of him off it. How high each point of him is with that part flat on the ground
    static readonly float[] Lies = { 1.6f, 1.6f, 1.7f, 1.7f, 1.6f, .7f, .7f, .6f, .6f, .95f, .95f, .74f, .74f, 1.5f }; readonly Vector3[] risePts = new Vector3[Rag.NP];
    float Low(Transform3D[] m, double x, double y, double g) { Rag.Points(m, risePts); float low = 1e9f, s = m[0].Basis.Column1.Length() / 17.2f; for (int i = 0; i < Rag.NP; i++) { var p = risePts[i]; float c = Lies[i]; if (i is Rag.FL or Rag.FR) { var b = m[i == Rag.FL ? Rag.FtL : Rag.FtR].Basis; c += .71f * Math.Max(0, b.Column1.Normalized().Y) + 1.4f * Math.Max(0, -b.Column0.Normalized().Y); } low = Math.Min(low, (float)(p.Y + g - feel.Ground(x + p.X, y + p.Z)) - c * s); } return low; }
    void Settle(Transform3D[] m, double x, double y, double g) => Limbs.Shift(m, Vector3.Down * Low(m, x, y, g));
    /// a bit further up. to: how he'll be standing, measured from u.X, u.Y. True when he's there
    bool RiseOn(Up u, Transform3D[] to, double dt)
    {
        u.T += dt; double t0 = u.T / u.Size; int i = 0; while (i < u.D.Length - 1 && t0 > u.D[i]) t0 -= u.D[i++]; float w = (float)Math.Min(1, t0 / u.D[i]), k = Ease(w); bool last = i == u.D.Length - 1; var a = u.P[i]; var b = last ? to : u.P[i + 1]; var m = u.M; Vector3 Elbow(bool right) { int ar = right ? Rag.ArR : Rag.ArL; return Rag.Joint(m, ar, right ? Rag.ER : Rag.EL) - Rag.Joint(m, ar, right ? Rag.SR : Rag.SL); } Vector3 el0 = Elbow(false), er0 = Elbow(true); var hip = Limbs.Hip(a).Lerp(Limbs.Hip(b), k); Limbs.Mix(a, b, stackalloc float[] { k, k, k, k, k, k }, hip, m);
        // (from how he lay there's nothing planted yet. After that his hands and feet go from where they are to where they're wanted, and nowhere else)
        if (i > 0) foreach (bool right in new[] { false, true })
            {
                float arc = Mathf.Sin(Mathf.Pi * w), s = right ? 1 : -1; var fa = Limbs.Ankle(a, right); var fb = Limbs.Ankle(b, right); var on = fa.Lerp(fb, k); bool goes = fa.DistanceTo(fb) > 4; if (goes) on += Vector3.Up * (arc * (last ? 1.6f : .6f)) + (u.Back && !last ? u.R * (s * 3.6f * arc) : Vector3.Zero); int th = right ? Rag.ThR : Rag.ThL; var H = Rag.Joint(m, th, right ? Rag.HR : Rag.HL); var K = Rag.Joint(m, th, right ? Rag.KR : Rag.KL); var pole = K - (H + Limbs.Ankle(m, right)) / 2; Rag.Leg(m, right, on, pole.LengthSquared() > .2f ? pole : u.F);
                if (last) continue; int fo = right ? Rag.FoR : Rag.FoL, wr = right ? Rag.WR : Rag.WL, ar = right ? Rag.ArR : Rag.ArL; var S = Rag.Joint(m, ar, right ? Rag.SR : Rag.SL); var E = Rag.Joint(m, ar, right ? Rag.ER : Rag.EL); var bend = E - (S + Rag.Joint(m, fo, wr)) / 2; Rag.Reach(m, right, Rag.Joint(a, fo, wr).Lerp(Rag.Joint(b, fo, wr), k), bend.LengthSquared() > .2f ? bend : Vector3.Down);
            }
        double g = feel.Ground(u.X, u.Y);
        // (turning over, an arm or a leg that would go through the ground is folded out of its way: else all the rest of him is lifted to clear it)
        if (i == 0) foreach (bool right in new[] { false, true })
            {
                float Up(Vector3 p) => (float)(p.Y + g - feel.Ground(u.X + p.X, u.Y + p.Z)); int th = right ? Rag.ThR : Rag.ThL, fo = right ? Rag.FoR : Rag.FoL; var K = Rag.Joint(m, th, right ? Rag.KR : Rag.KL); var A = Limbs.Ankle(m, right); var E = Rag.Joint(m, fo, right ? Rag.ER : Rag.EL); var W = Rag.Joint(m, fo, right ? Rag.WR : Rag.WL);
                float ka = Up(K) - 1.6f, aa = Up(A) - 2.2f; if (ka < 0 || aa < 0) { var H = Rag.Joint(m, th, right ? Rag.HR : Rag.HL); A.Y -= Math.Min(0, aa); Rag.Leg(m, right, A, K + Vector3.Up * Math.Max(0, -2 * ka) - (H + A) / 2); }
                float ea = Up(E) - 1, wa = Up(W) - 1; if (ea < 0 || wa < 0) { var S = Rag.Joint(m, right ? Rag.ArR : Rag.ArL, right ? Rag.SR : Rag.SL); W.Y -= Math.Min(0, wa); Rag.Reach(m, right, W, E + Vector3.Up * Math.Max(0, -2 * ea) - (S + W) / 2); }
            }
        // (an arm that's nearly straight can bend either way, and the elbow was across to the other side of it in one frame. It goes round, and no faster than this)
        if (!last) foreach (bool right in new[] { false, true })
            {
                var was = right ? er0 : el0; var e = Elbow(right) - was; float most = (float)(dt * 130); if (e.Length() <= most) continue; int fo = right ? Rag.FoR : Rag.FoL; var S = Rag.Joint(m, right ? Rag.ArR : Rag.ArL, right ? Rag.SR : Rag.SL); var W = Rag.Joint(m, fo, right ? Rag.WR : Rag.WL); var pole = S + was + e.Normalized() * most - (S + W) / 2; if (pole.LengthSquared() > .05f) Rag.Reach(m, right, W, pole);
            }
        if (!last || w < 1) Settle(m, u.X, u.Y, g); return u.T >= u.Long;
    }
    // (where he's reckoned to be goes over to it as he gets up, and doesn't hop there. What's drawn is measured from u.X, u.Y all along)
    static (double x, double y) RiseAt(Up u) { double k = Ease(u.T / u.Long * 1.5); return (u.X0 + (u.X - u.X0) * k, u.Y0 + (u.Y - u.Y0) * k); }
    // everybody else
    void StartRise(Walker w)
    {
        string n = w.B.Name; double q = (w.Law != null || n == "lad" ? .8 : n == "granny" ? 1.5 : 1) * (w.Life < 40 ? 1.35 : 1); w.Rising = RiseFrom(w.Rag, w.B.Kind, q, out _, out _, out w.Face); (w.X, w.Y) = RiseAt(w.Rising); w.Mood = Mood.Rise; w.T = 0; w.Rag = null; w.Wits = 35; w.Speed = 0;
        if (Far(w.X, w.Y, px, py) < 260 && riseDice.NextDouble() < .25 && t - sayAt > 4) Say(UpSay[riseDice.Next(UpSay.Length)]);
    }
    static readonly string[] UpSay = { "\"Me back! Me GOOD back!\"", "\"Right. That's me for the day\"", "\"I'm away to me bed\"" }; readonly Random riseDice = new(61);
    // Dezzie. Down: he can't do anything yet, whether he's lying or half way up
    // (60: from a car's roof the nearest spot he can stand on is a good bit off. Further than that, and somebody has put him somewhere else)
    bool MeDown => meRag != null || meUp != null && Far(px, py, meUp.X, meUp.Y) < 60; void UpOff() { if (meUp == null) return; meUp = null; me.Cut(first); }
    bool MeRising(double dt)
    {
        if (meUp is not { } u) return false; if (car != null || Far(px, py, u.X, u.Y) >= 60) { UpOff(); return false; } PadLook(dt); var (f, r) = Stick(); bool push = f * f + r * r > .1; pvx = pvy = 0; lmb = false; double g = feel.Ground(u.X, u.Y); me.Show(u.X, u.Y, g, pface, 0, dt); bool up = RiseOn(u, me.Take(meTo), dt * (push ? 1.36 : 1)); me.Lay(u.M, u.X, g, u.Y); (px, py) = RiseAt(u); if (up) UpOff(); return true;
    }
    readonly Transform3D[] meTo = new Transform3D[34];
}
