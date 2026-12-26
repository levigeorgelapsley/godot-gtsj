using Godot;
using System;
using System.Collections.Generic;

/// A body gone limp: game/gore-rag.js of the browser game. Thirteen points held together by sticks. It starts from the very pose he was in when he was hit,
/// and every bone is carried along with the stick it belongs to. Measured from where he fell (Ax, Ah, Ay), so the sums stay small. A body lying still costs nothing
public class Rag
{
    public const int SL = 0, SR = 1, HL = 2, HR = 3, HD = 4, EL = 5, ER = 6, WL = 7, WR = 8, KL = 9, KR = 10, FL = 11, FR = 12, NP = 13;
    // the bones, by the browser game's numbers
    public const int Pel = 0, Chest = 1, Head = 2, ArL = 3, ArR = 4, FoL = 5, FoR = 6, ThL = 7, ThR = 8, ShL = 9, ShR = 10, FtL = 11, FtR = 12, Prop = 13, Abd = 14, Neck = 15, ClL = 16, ClR = 17, HaL = 18, HaR = 19;
    static readonly Vector3[] Rest = { new(0, 1.405f, -.185f), new(0, 1.405f, .185f), new(0, .915f, -.088f), new(0, .915f, .088f), new(0, 1.648f, 0), new(0, 1.13f, -.19f), new(0, 1.13f, .19f), new(.004f, .86f, -.2f), new(.004f, .86f, .2f), new(.004f, .5f, -.094f), new(.004f, .5f, .094f), new(-.02f, .085f, -.097f), new(-.02f, .085f, .097f) };
    static readonly int[] On = { Chest, Chest, Pel, Pel, Head, ArL, ArR, FoL, FoR, ThL, ThR, ShL, ShR }; static readonly float[] Fat = { 2, 2, 2.1f, 2.1f, 1.9f, .85f, .85f, .65f, .65f, 1.15f, 1.15f, .9f, .9f }, Light = { .8f, .8f, .7f, .7f, 1.1f, 1.3f, 1.3f, 1.6f, 1.6f, 1, 1, 1.3f, 1.3f };
    static readonly (int a, int b)[] Sticks = { (SL, SR), (HL, HR), (SL, HL), (SR, HR), (SL, HR), (SR, HL), (HD, SL), (HD, SR), (SL, EL), (SR, ER), (EL, WL), (ER, WR), (HL, KL), (HR, KR), (KL, FL), (KR, FR) };
    static readonly (int a, int b, float l)[] Apart = { (HD, HL, .60f), (HD, HR, .60f), (SL, KL, .36f), (SR, KR, .36f), (WL, SL, .2f), (WR, SR, .2f), (HL, FL, .34f), (HR, FR, .34f), (KL, KR, .13f), (FL, FR, .11f), (EL, ER, .3f), (WL, HD, .17f), (WR, HD, .17f), (EL, HL, .16f), (ER, HR, .16f), (WL, HL, .12f), (WR, HR, .12f) };
    static readonly int[] OnArmL = { ArL }, OnArmR = { ArR }, OnForeL = { FoL, 18, 20, 22, 24 }, OnForeR = { FoR, 19, 21, 23, 25, Prop }, OnThighL = { ThL }, OnThighR = { ThR }, OnShinL = { ShL, FtL, 26 }, OnShinR = { ShR, FtR, 27 }, OnChest = { Chest, ClL, ClR }, OnPel = { Pel, 32, 33 }, OnHead = { Head, 28, 29, 30, 31 };
    const float Step = 1f / 110, Grav = 560; static readonly double Top = 900 * Step;

    public double Ax, Ah, Ay; public readonly Vector3[] X = new Vector3[NP]; readonly Vector3[] O = new Vector3[NP], P0 = new Vector3[NP]; readonly Transform3D[] M0; public readonly Transform3D[] M = new Transform3D[34]; readonly float[] len = new float[Sticks.Length]; readonly float s; readonly Feel feel; readonly Basis c0, p0; readonly Vector3 midS, midH;
    public bool Awake = true; public float Still, Age, Speed; float acc, near; readonly List<Feel.Box> box = new(); bool wet; float sea; public Action<Rag, int, float> Thump; float hitT;
    static Vector3 Bind(int point) => Rest[point];
    // roughly where each bone turns, as he was made
    static readonly Vector3[] Pivots = Hinges(); static Vector3[] Hinges() { var p = new Vector3[34]; for (int i = 0; i < 34; i++) p[i] = new Vector3(0, 1.6f, 0); void S(int b, float x, float y, float z) => p[b] = new Vector3(x, y, z); S(0, 0, .95f, 0); S(1, 0, 1.18f, 0); S(2, 0, 1.545f, 0); S(14, 0, 1.05f, 0); S(15, 0, 1.475f, 0); S(16, 0, 1.43f, -.03f); S(17, 0, 1.43f, .03f); S(32, 0, .93f, 0); S(33, 0, .93f, 0); foreach (int s in new[] { -1, 1 }) { int r = s > 0 ? 1 : 0; S(3 + r, 0, 1.408f, s * .185f); S(5 + r, 0, 1.128f, s * .19f); S(7 + r, 0, .915f, s * .088f); S(9 + r, 0, .5f, s * .094f); S(11 + r, -.02f, .082f, s * .097f); S(18 + r, 0, .878f, s * .2f); S(20 + r, 0, .793f, s * .2f); S(22 + r, 0, .755f, s * .2f); S(24 + r, .02f, .862f, s * .2f); S(26 + r, .1f, .03f, s * .1f); } S(13, .02f, .795f, .2f); return p; } public static Vector3 PivotOf(int b) => Pivots[b];
    public static void Points(Transform3D[] m, Vector3[] into) { for (int i = 0; i < NP; i++) into[i] = m[On[i]] * Rest[i]; }
    public static Vector3 Joint(Transform3D[] m, int bone, int point) => m[bone] * Bind(point);
    /// m: his bones as they stand, measured from ax, ah, ay
    public Rag(Feel f, Transform3D[] m, double ax, double ah, double ay, Vector3 v, float spin, float trip)
    {
        feel = f; M0 = (Transform3D[])m.Clone(); Ax = ax; Ah = ah; Ay = ay; s = m[Pel].Basis.Column1.Length(); Points(m, X); Array.Copy(X, P0, NP); for (int i = 0; i < Sticks.Length; i++) len[i] = X[Sticks[i].a].DistanceTo(X[Sticks[i].b]);
        midS = (P0[SL] + P0[SR]) / 2; midH = (P0[HL] + P0[HR]) / 2; c0 = Way(P0, P0[SR] - P0[SL]); p0 = Way(P0, P0[HR] - P0[HL]); float mh = 0; foreach (var q in X) mh += q.Y / NP; var flat = new Vector3(v.X, 0, v.Z); var n = flat.Length() > 1 ? flat.Normalized() : Vector3.Right;
        for (int i = 0; i < NP; i++) { float up = (X[i].Y - mh) / s, w = 1 - trip * up * .9f, j = (float)Math.Sin(i * 7.7 + ax) * .06f; O[i] = X[i] - (flat * w + n * up * spin * 60 + Vector3.Up * (v.Y + j * 60) + new Vector3(v.Z, 0, -v.X) * j) * Step; } Around(); Pose();
    }
    static Basis Way(Vector3[] x, Vector3 right) { var up = (x[SL] + x[SR] - x[HL] - x[HR]).Normalized(); var f = up.Cross(right); f = f.LengthSquared() < 1e-6f ? up.Cross(Mathf.Abs(up.X) < .9f ? Vector3.Right : Vector3.Up).Normalized() : f.Normalized(); return new Basis(f, up, f.Cross(up)); }
    public Vector3 Mid => (X[SL] + X[SR] + X[HL] + X[HR]) / 4;
    void Around() { box.Clear(); double x = Ax + X[0].X, y = Ay + X[0].Z; foreach (var b in feel.BoxesBy(x, y)) if (Math.Sqrt((b.X - x) * (b.X - x) + (b.Y - y) * (b.Y - y)) < Math.Sqrt(b.W * b.W + b.H * b.H) / 2 + 110) box.Add(b); foreach (var q in feel.TreesBy(x, y)) if (Math.Abs(q.X - x) < 90 && Math.Abs(q.Y - y) < 90) { double w = Math.Max(1.5, q.R * .14) * 2; box.Add(new Feel.Box(q.X, q.Y, w, w, 0)); } }
    public void Wake() { if (Awake) return; Awake = true; Still = 0; Age = Math.Min(Age, 2); near = 0; Array.Copy(X, O, NP); }
    /// a shove at one point, dying away round it; or all over (k under 0)
    public void Push(int k, Vector3 v, float wide = .35f) { Wake(); for (int i = 0; i < NP; i++) { float w = k < 0 || i == k ? 1 : Math.Max(0, wide * (1 - X[i].DistanceTo(X[k]) / (s * .9f))); O[i] -= v * w * Step; } }

    static void Hold(Vector3[] x, int i, int j, float l, bool only, float wi, float wj) { var d = x[j] - x[i]; float n = Math.Max(1e-4f, d.Length()); if (only && n >= l) return; d *= (n - l) / n / (wi + wj); x[i] += d * wi; x[j] -= d * wj; }
    void Go(List<CarSim> cars)
    {
        float keep = wet ? .965f : .9985f, most = 0; for (int i = 0; i < NP; i++) { var v = (X[i] - O[i]) * keep; float n = v.Length(); if (n > Top) v *= (float)Top / n; most = Math.Max(most, n); O[i] = X[i]; X[i] += v - Vector3.Up * (Grav * Step * Step); } Speed = most / Step;
        for (int n = 0; n < 5; n++)
        {
            for (int q = 0; q < Sticks.Length; q++) Hold(X, Sticks[q].a, Sticks[q].b, len[q], false, Light[Sticks[q].a], Light[Sticks[q].b]); foreach (var (a, b, l) in Apart) Hold(X, a, b, l * s, true, Light[a], Light[b]);
            // knees bend the one way and elbows the other
            var f = Way(X, X[SR] - X[SL] + X[HR] - X[HL]).Column0; void Bend(int h, int k, int e, float d) { float w = d * (X[k] - (X[h] + X[e]) / 2).Dot(f); if (w < 0) { var q = f * (-w * d * .3f); X[k] += q; X[e] -= q; } } Bend(HL, KL, FL, 1); Bend(HR, KR, FR, 1); Bend(SL, EL, WL, -1); Bend(SR, ER, WR, -1);
        }
        for (int i = 0; i < NP; i++) Touch(i, cars);
        // a car can pull one end of him away from the other: brought back together before anybody sees it
        for (int n = 0; n < 12; n++) { bool ok = true; for (int q = 0; q < Sticks.Length; q++) { var (a, b) = Sticks[q]; float l = X[a].DistanceTo(X[b]); if (l > len[q] * 1.12f) { ok = false; var a0 = X[a]; var b0 = X[b]; Hold(X, a, b, len[q] * 1.05f, false, Light[a], Light[b]); O[a] += (X[a] - a0) * .8f; O[b] += (X[b] - b0) * .8f; } } if (ok) break; }
    }
    // dragged along what it's touching: it sticks if it's barely moving
    void Rub(int i, Vector3 n, float pen, float mu, Vector3 with = default) { var v = X[i] - O[i] - with * Step; var q = v - n * v.Dot(n); float l = q.Length(); if (l > 1e-6f) X[i] -= q * Math.Min(1, mu * (pen + .012f) / l); }
    void Knock(int i, float pen) { float v = pen / Step; if (v > 130 && hitT <= 0) { hitT = .12f; Thump?.Invoke(this, i, v); } }
    // a car's shape, near enough: bonnet, windscreen, roof and boot
    static double Deck(CarSim c, double u) => c.Len > 78 ? (u > .72 ? 22 : 38) : u > .5 ? 13.5 + (1 - u) * 3 : u > .16 ? 15 + (.5 - u) * 30 : u > -.62 ? 25 : u > -.8 ? 25 - (-.62 - u) * 45 : 16.5;
    // how the ground lies under each point: looked up once a frame, not every step
    readonly (double x, double y, double h, double sx, double sy)[] lie = new (double, double, double, double, double)[NP];
    void Lie() { const double e = 3; for (int i = 0; i < NP; i++) { double x = Ax + X[i].X, y = Ay + X[i].Z, h = feel.Ground(x, y); lie[i] = Ah + X[i].Y > h + 40 ? (x, y, h, 0, 0) : (x, y, h, Math.Clamp((feel.Ground(x + e, y) - h) / e, -2, 2), Math.Clamp((feel.Ground(x, y + e) - h) / e, -2, 2)); } }
    public static double AroundMs, StepMs; static double Ms(long a) => (System.Diagnostics.Stopwatch.GetTimestamp() - a) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    void Touch(int i, List<CarSim> cars)
    {
        float r = Fat[i] * s / 17.2f; double x = Ax + X[i].X, y = Ay + X[i].Z, h = Ah + X[i].Y;
        foreach (var b in box) { if (b.Low && h > feel.Ground(b.X, b.Y) + 11) continue; Out(b.X, b.Y, b.W / 2 + r, b.H / 2 + r, b.A, default, .25f); }
        foreach (var c in cars)
        {
            double dx = x - c.X, dy = y - c.Y; if (Math.Abs(dx) > 90 || Math.Abs(dy) > 90) continue; double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle), lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca, w = c.Len / 2 - 1 + r, d = c.Wid / 2 - 1.5 + r; if (Math.Abs(lx) >= w || Math.Abs(ly) >= d) continue; double g = feel.Ground(c.X, c.Y), top = g + Deck(c, lx / w) + r; if (h < g + 5.5 || h >= top) continue;
            var v = new Vector3((float)c.Vx, 0, (float)c.Vy); double up = top - h; if (up < 7 || up < w - Math.Abs(lx) && up < d - Math.Abs(ly)) { X[i].Y += (float)up; float cap = (70 + .16f * v.Length()) * Step; Knock(i, (float)up); if (X[i].Y - O[i].Y > cap) O[i].Y = X[i].Y - cap; Rub(i, Vector3.Up, (float)Math.Min(up, 1), .5f, v); h = Ah + X[i].Y; } else Out(c.X, c.Y, w, d, c.Angle, v, .25f);
        }
        void Out(double bx, double by, double w, double d, double a, Vector3 v, float mu)
        {
            double dx = x - bx, dy = y - by, ca = Math.Cos(a), sa = Math.Sin(a), lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca, ox = w - Math.Abs(lx), oy = d - Math.Abs(ly); if (ox <= 0 || oy <= 0) return; Vector3 n; float pen; if (ox < oy) { float g = lx < 0 ? -1 : 1; n = new((float)ca * g, 0, (float)sa * g); pen = (float)ox; } else { float g = ly < 0 ? -1 : 1; n = new(-(float)sa * g, 0, (float)ca * g); pen = (float)oy; }
            // (a body that finds itself deep inside something is eased out, not fired out)
            X[i] += n * pen; if (pen > 6) O[i] += n * (pen - 1); Knock(i, pen); Rub(i, n, Math.Min(pen, 1), mu, v); x = Ax + X[i].X; y = Ay + X[i].Z;
        }
        var fl = lie[i]; double floor = fl.h + (x - fl.x) * fl.sx + (y - fl.y) * fl.sy + (wet ? 0 : r * .82); if (wet && h < sea) X[i].Y += (float)Math.Min(.5, (sea - h) * .16);
        if (h < floor) { float pen = (float)(floor - h); var n = new Vector3((float)-fl.sx, 1, (float)-fl.sy).Normalized(); Knock(i, pen); X[i] += n * (pen * n.Y); Rub(i, n, Math.Min(pen, 1.2f), .72f); if (pen > 3) { X[i].Y = (float)(floor - Ah); if (pen > 6) O[i].Y = X[i].Y; } }
    }
    static Quaternion Arc(Vector3 a, Vector3 b) { a = a.Normalized(); b = b.Normalized(); if (a.Dot(b) < -.9999f) return new Quaternion((Mathf.Abs(a.Y) < .9f ? a.Cross(Vector3.Up) : a.Cross(Vector3.Right)).Normalized(), Mathf.Pi); if (a.Dot(b) > .99999f) return Quaternion.Identity; return new Quaternion(a, b); }
    static Transform3D About(Basis r, Vector3 from, Vector3 to) => new(r, to - r * from);
    void Pose()
    {
        var rc = Way(X, X[SR] - X[SL]) * c0.Transposed(); var rp = Way(X, X[HR] - X[HL]) * p0.Transposed(); var tc = About(rc, midS, (X[SL] + X[SR]) / 2); var tp = About(rp, midH, (X[HL] + X[HR]) / 2); foreach (int b in OnChest) M[b] = tc * M0[b]; foreach (int b in OnPel) M[b] = tp * M0[b]; var qc = rc.GetRotationQuaternion(); var qp = rp.GetRotationQuaternion();
        var a0 = M0[Abd] * new Vector3(-.006f, 1.05f, 0); M[Abd] = About(new Basis(qp.Slerp(qc, .5f)), a0, (tp * a0 + tc * a0) / 2) * M0[Abd];
        var n0 = M0[Neck] * new Vector3(-.024f, 1.475f, 0); var n1 = tc * n0; var rh = new Basis(Arc(rc * (P0[HD] - n0), X[HD] - n1)) * rc; var tn = About(new Basis(qc.Slerp(rh.GetRotationQuaternion(), .45f)), n0, n1); M[Neck] = tn * M0[Neck]; var h0 = M0[Head] * new Vector3(-.012f, 1.545f, 0); var th = About(rh, h0, tn * h0); foreach (int b in OnHead) M[b] = th * M0[b];
        Transform3D Limb(in Transform3D par, int i, int j, int[] on) { var at = par * P0[i]; var t = About(new Basis(Arc(par.Basis * (P0[j] - P0[i]), X[j] - at)) * par.Basis, P0[i], at); foreach (int b in on) M[b] = t * M0[b]; return t; }
        Limb(Limb(tc, SL, EL, OnArmL), EL, WL, OnForeL); Limb(Limb(tc, SR, ER, OnArmR), ER, WR, OnForeR); Limb(Limb(tp, HL, KL, OnThighL), KL, FL, OnShinL); Limb(Limb(tp, HR, KR, OnThighR), KR, FR, OnShinR);
    }
    /// true if he moved
    public bool Update(float dt, List<CarSim> cars)
    {
        if (hitT > 0) hitT -= dt; if (!Awake) { var m = Mid; double x = Ax + m.X, y = Ay + m.Z; foreach (var c in cars) if (Math.Abs(c.X - x) < 75 && Math.Abs(c.Y - y) < 75 && c.Vx * c.Vx + c.Vy * c.Vy > 81) { double px = x, py = y; if (Feel.PushOut(ref px, ref py, c.X, c.Y, c.Len / 2, c.Wid / 2, c.Angle, 13)) { Wake(); break; } } if (!Awake) return false; }
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); near -= dt; if (near <= 0) { near = .35f; Around(); double x = Ax + X[HL].X, y = Ay + X[HL].Z; wet = feel.Wet(x, y, -4); if (wet) { feel.Water(x, y, out double z); sea = (float)z; } }
        AroundMs += Ms(t0); t0 = System.Diagnostics.Stopwatch.GetTimestamp(); Lie(); Age += dt; acc = Math.Min(acc + dt, Step * 5); while (acc >= Step) { acc -= Step; Go(cars); }
        // what he is measured from goes along with him, or the engine thinks he is still back where he fell and leaves him out of the picture
        var far = Mid; if (far.Length() > 15) { Ax += far.X; Ah += far.Y; Ay += far.Z; for (int i = 0; i < NP; i++) { X[i] -= far; O[i] -= far; } }
        Pose(); if (Speed < 14 || Age > 7 && Speed < 60) Still += dt; else Still = 0; StepMs += Ms(t0); if (Still > .45f && !wet) Awake = false; return true;
    }
    /// how far the worst of his sticks is from the length it ought to be, as a part of it
    public float Stretch() { float w = 0; for (int q = 0; q < Sticks.Length; q++) w = Math.Max(w, Math.Abs(X[Sticks[q].a].DistanceTo(X[Sticks[q].b]) / len[q] - 1)); return w; }

    /// a hand closed: 1 a fist, less a grip
    public static void Fist(Transform3D[] m, bool right, float k)
    {
        int r = right ? 1 : 0; float s = right ? 1 : -1, w = .2f * s; Transform3D Turn(Vector3 at, Vector3 axis, float a) { var b = new Basis(axis, a); return new Transform3D(b, at - b * at); }
        m[20 + r] = m[HaL + r] * Turn(new(.012f, .793f, w), Vector3.Right, s * 1.45f * k); m[22 + r] = m[20 + r] * Turn(new(.016f, .755f, w), Vector3.Right, s * 1.6f * k); m[24 + r] = m[HaL + r] * Turn(new(.026f, .862f, w), new Vector3(.5f, .85f, 0).Normalized(), s * 1.35f * k);
    }
    /// an arm put where it's wanted: the wrist to a spot, the elbow hanging down and out
    public static void Reach(Transform3D[] m, bool right, Vector3 to, Vector3 pole)
    {
        int ar = right ? ArR : ArL; var S = Joint(m, ar, right ? SR : SL); var E = Joint(m, ar, right ? ER : EL); var W = Joint(m, right ? FoR : FoL, right ? WR : WL); float a = E.DistanceTo(S), b = W.DistanceTo(E); if (a + b < 2) return; /* no arm left to reach with */ var d = to - S; float l = Math.Clamp(d.Length(), Math.Abs(a - b) + .3f, (a + b) * .995f); d = d.Normalized(); float along = (a * a + l * l - b * b) / (2 * l), off = (float)Math.Sqrt(Math.Max(0, a * a - along * along)); pole = (pole - d * pole.Dot(d)).Normalized(); var E2 = S + d * along + pole * off; var W2 = S + d * l;
        var t = About(new Basis(Arc(E - S, E2 - S)), S, S); foreach (int q in right ? OnArmR : OnArmL) m[q] = t * m[q]; t = About(new Basis(Arc(W - E, W2 - E2)), E, E2); foreach (int q in right ? OnForeR : OnForeL) m[q] = t * m[q];
    }
}
