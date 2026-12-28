using Godot;
using System;
using System.Collections.Generic;

/// A body gone limp: game/gore-rag.js of the browser game. Thirteen points held together by sticks. It starts from the very pose he was in when he was hit,
/// and every bone is carried along with the stick it belongs to. Measured from where he fell (Ax, Ah, Ay), so the sums stay small. A body lying still costs nothing
public class Rag
{
    public const int SL = 0, SR = 1, HL = 2, HR = 3, HD = 4, EL = 5, ER = 6, WL = 7, WR = 8, KL = 9, KR = 10, FL = 11, FR = 12, WA = 13, NP = 14;
    // the bones, by the browser game's numbers
    public const int Pel = 0, Chest = 1, Head = 2, ArL = 3, ArR = 4, FoL = 5, FoR = 6, ThL = 7, ThR = 8, ShL = 9, ShR = 10, FtL = 11, FtR = 12, Prop = 13, Abd = 14, Neck = 15, ClL = 16, ClR = 17, HaL = 18, HaR = 19;
    static readonly Vector3[] Rest = { new(0, 1.405f, -.185f), new(0, 1.405f, .185f), new(0, .915f, -.088f), new(0, .915f, .088f), new(0, 1.648f, 0), new(0, 1.13f, -.19f), new(0, 1.13f, .19f), new(.004f, .86f, -.2f), new(.004f, .86f, .2f), new(.004f, .5f, -.094f), new(.004f, .5f, .094f), new(-.02f, .085f, -.097f), new(-.02f, .085f, .097f), new(-.006f, 1.07f, 0) };
    static readonly int[] On = { Chest, Chest, Pel, Pel, Head, ArL, ArR, FoL, FoR, ThL, ThR, ShL, ShR, Abd }; static readonly float[] Fat = { 2, 2, 2.1f, 2.1f, 1.9f, .85f, .85f, .65f, .65f, 1.15f, 1.15f, .9f, .9f, 1.9f }, Light = { .8f, .8f, .7f, .7f, 1.1f, 1.3f, 1.3f, 1.6f, 1.6f, 1, 1, 1.3f, 1.3f, .7f };
    static readonly (int a, int b)[] Sticks = { (SL, SR), (HL, HR), (WA, SL), (WA, SR), (WA, HL), (WA, HR), (HD, SL), (HD, SR), (SL, EL), (SR, ER), (EL, WL), (ER, WR), (HL, KL), (HR, KR), (KL, FL), (KR, FR) };
    static readonly (int a, int b, float l)[] Apart = { (HD, HL, .60f), (HD, HR, .60f), (SL, KL, .36f), (SR, KR, .36f), (WL, SL, .2f), (WR, SR, .2f), (HL, FL, .34f), (HR, FR, .34f), (KL, KR, .13f), (FL, FR, .11f), (EL, ER, .3f), (WL, HD, .17f), (WR, HD, .17f), (EL, HL, .16f), (ER, HR, .16f), (WL, HL, .12f), (WR, HR, .12f) };
    /// between the shoulders and the hips: how near and how far they can be, against how he stands straight. What lies between is his waist bending
    static readonly (int a, int b)[] Waist = { (SL, HL), (SR, HR), (SL, HR), (SR, HL) }; const float Bent = .84f, Long = 1.03f;
    static readonly int[] OnArmL = { ArL }, OnArmR = { ArR }, OnForeL = { FoL, 18, 20, 22, 24 }, OnForeR = { FoR, 19, 21, 23, 25, Prop }, OnThighL = { ThL }, OnThighR = { ThR }, OnShinL = { ShL, FtL, 26 }, OnShinR = { ShR, FtR, 27 }, OnChest = { Chest, ClL, ClR }, OnPel = { Pel, 32, 33 }, OnHead = { Head, 28, 29, 30, 31 };
    const float Step = 1f / 110, Grav = 300; static readonly double Top = 900 * Step;

    public double Ax, Ah, Ay; public readonly Vector3[] X = new Vector3[NP]; readonly Vector3[] O = new Vector3[NP], P0 = new Vector3[NP]; readonly Transform3D[] M0; public readonly Transform3D[] M = new Transform3D[34]; readonly float[] len = new float[Sticks.Length], span = new float[Waist.Length]; float s; readonly Feel feel; readonly Basis c0, p0; Vector3 midS, midH; /// a car he goes through (he's being pulled out of it), till he's let go and clear of it
    public CarSim But; float butT; /// what he does with himself, whatever way he's falling
    public Want? Must;
    public bool Awake = true; public float Still, Age, Speed; public double Told = -9; public int Hits; float acc, near; readonly List<Feel.Box> box = new(); bool wet; float sea; public Action<Rag, int, float> Thump; float hitT;
    static Vector3 Bind(int point) => Rest[point];
    // roughly where each bone turns, as he was made
    static readonly Vector3[] Pivots = Hinges(); static Vector3[] Hinges() { var p = new Vector3[34]; for (int i = 0; i < 34; i++) p[i] = new Vector3(0, 1.6f, 0); void S(int b, float x, float y, float z) => p[b] = new Vector3(x, y, z); S(0, 0, .95f, 0); S(1, 0, 1.18f, 0); S(2, 0, 1.545f, 0); S(14, 0, 1.05f, 0); S(15, 0, 1.475f, 0); S(16, 0, 1.43f, -.03f); S(17, 0, 1.43f, .03f); S(32, 0, .93f, 0); S(33, 0, .93f, 0); foreach (int s in new[] { -1, 1 }) { int r = s > 0 ? 1 : 0; S(3 + r, 0, 1.408f, s * .185f); S(5 + r, 0, 1.128f, s * .19f); S(7 + r, 0, .915f, s * .088f); S(9 + r, 0, .5f, s * .094f); S(11 + r, -.02f, .082f, s * .097f); S(18 + r, 0, .878f, s * .2f); S(20 + r, 0, .793f, s * .2f); S(22 + r, 0, .755f, s * .2f); S(24 + r, .02f, .862f, s * .2f); S(26 + r, .1f, .03f, s * .1f); } S(13, .02f, .795f, .2f); return p; } public static Vector3 PivotOf(int b) => Pivots[b];
    public static void Points(Transform3D[] m, Vector3[] into) { for (int i = 0; i < NP; i++) into[i] = m[On[i]] * Rest[i]; }
    public static Vector3 Joint(Transform3D[] m, int bone, int point) => m[bone] * Bind(point);
    /// m: his bones as they stand, measured from ax, ah, ay
    public Rag(Feel f, Transform3D[] m, double ax, double ah, double ay, Vector3 v, float spin, float trip)
    {
        feel = f; M0 = (Transform3D[])m.Clone(); Ax = ax; Ah = ah; Ay = ay; s = m[Pel].Basis.Column1.Length(); Points(m, X); Array.Copy(X, P0, NP); for (int i = 0; i < Sticks.Length; i++) len[i] = X[Sticks[i].a].DistanceTo(X[Sticks[i].b]);
        for (int i = 0; i < Waist.Length; i++) span[i] = Rest[Waist[i].a].DistanceTo(Rest[Waist[i].b]) * s;
        midS = (P0[SL] + P0[SR]) / 2; midH = (P0[HL] + P0[HR]) / 2; c0 = ChestWay(P0); p0 = HipWay(P0); float mh = 0; foreach (var q in X) mh += q.Y / NP; var flat = new Vector3(v.X, 0, v.Z); var n = flat.Length() > 1 ? flat.Normalized() : Vector3.Right;
        for (int i = 0; i < NP; i++) { float up = (X[i].Y - mh) / s, w = 1 - trip * up * .9f, j = (float)Math.Sin(i * 7.7 + ax) * .06f; O[i] = X[i] - (flat * w + n * up * spin * 60 + Vector3.Up * (v.Y * (v.Y > 0 ? Lift : 1) + j * 60) + new Vector3(v.Z, 0, -v.X) * j) * Step; } Around(); Pose();
    }
    // throws were reckoned for a heavier world than this: as high as they ever went, and no higher
    const float Lift = .73f;
    static Basis ChestWay(Vector3[] x) => Way((x[SL] + x[SR]) / 2 - x[WA], x[SR] - x[SL]); static Basis HipWay(Vector3[] x) => Way(x[WA] - (x[HL] + x[HR]) / 2, x[HR] - x[HL]);
    static Basis Way(Vector3 up, Vector3 right) { up = up.Normalized(); var f = up.Cross(right); f = f.LengthSquared() < 1e-6f ? up.Cross(Mathf.Abs(up.X) < .9f ? Vector3.Right : Vector3.Up).Normalized() : f.Normalized(); return new Basis(f, up, f.Cross(up)); }
    public Vector3 Mid => (X[SL] + X[SR] + X[HL] + X[HR]) / 4;
    void Around() { box.Clear(); double x = Ax + X[0].X, y = Ay + X[0].Z; foreach (var b in feel.BoxesBy(x, y)) if (Math.Sqrt((b.X - x) * (b.X - x) + (b.Y - y) * (b.Y - y)) < Math.Sqrt(b.W * b.W + b.H * b.H) / 2 + 110) box.Add(b); foreach (var q in feel.TreesBy(x, y)) if (Math.Abs(q.X - x) < 90 && Math.Abs(q.Y - y) < 90) { double w = Math.Max(1.5, q.R * .14) * 2; box.Add(new Feel.Box(q.X, q.Y, w, w, 0)); } }
    public void Wake() { if (Awake) return; Awake = true; Still = 0; Age = Math.Min(Age, 2); near = 0; Array.Copy(X, O, NP); }
    /// bigger by so much: they are made smaller to sit in a car
    public void Grow(float k) { var by = Transform3D.Identity.Scaled(Vector3.One * k); var mid = Mid; for (int i = 0; i < M0.Length; i++) M0[i] = by * M0[i]; for (int i = 0; i < NP; i++) { P0[i] *= k; var d = (X[i] - mid) * (k - 1); X[i] += d; O[i] += d; } for (int i = 0; i < len.Length; i++) len[i] *= k; for (int i = 0; i < span.Length; i++) span[i] *= k; midS *= k; midH *= k; s *= k; }
    /// a shove at one point, dying away round it; or all over (k under 0)
    public void Push(int k, Vector3 v, float wide = .35f) { Wake(); if (v.Y > 0) v.Y *= Lift; for (int i = 0; i < NP; i++) { float w = k < 0 || i == k ? 1 : Math.Max(0, wide * (1 - X[i].DistanceTo(X[k]) / (s * .9f))); O[i] -= v * w * Step; } }

    static void Hold(Vector3[] x, int i, int j, float l, bool only, float wi, float wj) { var d = x[j] - x[i]; float n = Math.Max(1e-4f, d.Length()); if (only && n >= l) return; d *= (n - l) / n / (wi + wj); x[i] += d * wi; x[j] -= d * wj; }
    void Go(List<CarSim> cars)
    {
        float keep = wet ? .965f : .9985f, most = 0; for (int i = 0; i < NP; i++) { var v = (X[i] - O[i]) * keep; float n = v.Length(); if (n > Top) v *= (float)Top / n; most = Math.Max(most, n); O[i] = X[i]; X[i] += v - Vector3.Up * (Grav * Step * Step); } Speed = most / Step; Muscle();
        for (int n = 0; n < 5; n++)
        {
            for (int q = 0; q < Sticks.Length; q++) Hold(X, Sticks[q].a, Sticks[q].b, len[q], false, Light[Sticks[q].a], Light[Sticks[q].b]); foreach (var (a, b, l) in Apart) Hold(X, a, b, l * s, true, Light[a], Light[b]);
            for (int q = 0; q < Waist.Length; q++) { var (a, b) = Waist[q]; float l = X[a].DistanceTo(X[b]); if (l < span[q] * Bent) Hold(X, a, b, span[q] * Bent, false, Light[a], Light[b]); else if (l > span[q] * Long) Hold(X, a, b, span[q] * Long, false, Light[a], Light[b]); }
            // knees bend the one way and elbows the other
            var hip = HipWay(X); var top = ChestWay(X); Vector3 fh = hip.Column0, fc = top.Column0; void Bend(int h, int k, int e, float d, Vector3 f) { float w = d * (X[k] - (X[h] + X[e]) / 2).Dot(f); if (w < 0) { var q = f * (-w * d * .3f); X[k] += q; X[e] -= q; } } Bend(HL, KL, FL, 1, fh); Bend(HR, KR, FR, 1, fh); Bend(SL, EL, WL, -1, fc); Bend(SR, ER, WR, -1, fc);
            // the back goes a long way forward and hardly any way back: his ends one way and his middle the other
            { var u = top.Column1; float lean = Mathf.Atan2(u.Dot(fh), u.Dot(hip.Column1)), over = lean > 1.22f ? lean - 1.22f : lean < -.44f ? lean + .44f : 0; if (over != 0) { var q = fh * (over * .1f * s * .3f); X[SL] -= q; X[SR] -= q; X[HL] -= q; X[HR] -= q; X[WA] += q * 3.75f; } }
            // a thigh doesn't go far behind him, or out past the splits; nor an arm up behind his back
            void Cone(int h, int k, Vector3 way, float least) { var d = X[k] - X[h]; float l = d.Length(), w = least * l - d.Dot(way); if (w > 0) { var q = way * (w * .3f); X[k] += q; X[h] -= q * .7f; } }
            Cone(HL, KL, fh, -.42f); Cone(HR, KR, fh, -.42f); Cone(HL, KL, hip.Column2, -.77f); Cone(HR, KR, -hip.Column2, -.77f); Cone(SL, EL, fc, -.86f); Cone(SR, ER, fc, -.86f);
        }
        for (int i = 0; i < NP; i++) Touch(i, cars); foreach (var (k, at) in pins) X[k] = at;
        // a car can pull one end of him away from the other: brought back together before anybody sees it
        for (int n = 0; n < 12; n++) { bool ok = true; for (int q = 0; q < Sticks.Length; q++) { var (a, b) = Sticks[q]; float l = X[a].DistanceTo(X[b]); if (l > len[q] * 1.12f) { ok = false; var a0 = X[a]; var b0 = X[b]; Hold(X, a, b, len[q] * 1.05f, false, Light[a], Light[b]); O[a] += (X[a] - a0) * .8f; O[b] += (X[b] - b0) * .8f; } } if (ok) break; }
        foreach (var (k, at) in pins) { X[k] = at; O[k] = at; }
    }

    // ---- what life is left in him. Tone: 0 is a sack of spuds, 1 has all his strength. ToneTo is where that's going, and how quickly (ToneRate a second)
    public enum Want { Limp, Brace, Flail, Curl }
    public float Tone, ToneTo, ToneRate = 4; public Want Doing; float air; readonly Vector3[] move = new Vector3[NP]; readonly Dictionary<int, Vector3> pins = new();
    /// held by that point (a hand on his collar), measured from Ax, Ah, Ay, till Unpin
    public void Pin(int k, Vector3 at) { Wake(); pins[k] = at; } public void Unpin(Vector3 v) { foreach (int k in pins.Keys) O[k] = X[k] - v * Step; pins.Clear(); }
    /// he's alive (and how much of him is), or he's dead and it goes out of him
    public void Alive(float tone) { Tone = ToneTo = tone; } public void Dying(bool atOnce) { ToneTo = 0; if (atOnce) Tone = 0; else { Tone = Math.Min(Tone, .3f); ToneRate = 1.2f; } }
    // each limb is drawn to where he'd want it, and the rest of him pushed the other way by as much, so that he can't pull himself along by his own collar
    void Muscle()
    {
        Tone = Mathf.MoveToward(Tone, ToneTo, ToneRate * Step); air += Step; if (Tone <= .02f || Age > 2.5f && Speed < 40) { Doing = Want.Limp; return; }
        var mid = Mid; Vector3 v = Vector3.Zero; foreach (int i in new[] { SL, SR, HL, HR }) v += (X[i] - O[i]) / (4 * Step); var top = ChestWay(X); var hip = HipWay(X); var flat = new Vector3(v.X, 0, v.Z); float h = Ah + mid.Y - lie[WA].h is var q && q < 99 ? (float)q : 99;
        Doing = air > .35f && h > 14 ? Want.Flail : air < .1f && flat.Length() > 120 && h < 12 ? Want.Curl : v.Y < -12 && top.Column1.Y < .93f ? Want.Brace : Want.Limp; if (Must is { } must) Doing = must; if (Doing == Want.Limp) { Hold_(HD, (X[SL] + X[SR]) / 2 + top.Column1 * (.243f * s), .5f); Shift(); return; }
        var lean = new Vector3(top.Column1.X, 0, top.Column1.Z); lean = lean.Length() > .1f ? lean.Normalized() : flat.Length() > 1 ? flat.Normalized() : top.Column0;
        foreach (int side in new[] { 0, 1 })
        {
            int S = SL + side, H = HL + side, E = EL + side, W = WL + side, K = KL + side, F = FL + side; float o = side == 0 ? -1 : 1; Vector3 cf = top.Column0, cu = top.Column1, co = top.Column2 * o, hf = hip.Column0, hu = hip.Column1, ho = hip.Column2 * o;
            if (Doing == Want.Brace) { Hold_(E, X[S] + (lean * .22f + Vector3.Down * .1f + co * .1f) * s, 1); Hold_(W, X[S] + (lean * .44f + Vector3.Down * .2f + co * .05f) * s, 1); Hold_(K, X[H] + (-hu * .36f + hf * .18f + ho * .03f) * s, .5f); }
            else if (Doing == Want.Flail) { float a = Mathf.Sin(Age * 14.5f + side * 2.4f), b = Mathf.Sin(Age * 10.7f + side * 3.1f); Hold_(E, X[S] + (co * .22f + cu * (.12f * a) + cf * .08f) * s, 1); Hold_(W, X[S] + (co * .38f + cu * (.3f * a) + cf * (.12f + .1f * b)) * s, 1); Hold_(K, X[H] + (-hu * .33f + hf * (.12f + .2f * b) + ho * .1f) * s, .7f); }
            else { Hold_(E, X[S] + (cf * .24f + cu * -.05f + co * .04f) * s, 1); Hold_(W, X[HD] + (cf * .13f + co * .1f) * s, 1); Hold_(K, X[H] + (hf * .34f + hu * .1f + ho * .04f) * s, 1); Hold_(F, X[H] + (hf * .16f - hu * .24f + ho * .04f) * s, .7f); }
        }
        Hold_(HD, (X[SL] + X[SR]) / 2 + (top.Column1 * .235f + top.Column0 * (Doing == Want.Curl ? .09f : -.03f)) * s, 1); Shift();
        void Hold_(int k, Vector3 to, float much) { var d = to - X[k]; float n = d.Length(), most = .5f * s; if (n > most) d *= most / n; move[k] += d * (Tone * 16 * Step * much); }
        void Shift() { Vector3 all = Vector3.Zero; float m = 0; for (int i = 0; i < NP; i++) { all += move[i] / Light[i]; m += 1 / Light[i]; } all /= m; for (int i = 0; i < NP; i++) { var d = move[i] - all; X[i] += d; O[i] += d * .85f; move[i] = Vector3.Zero; } }
    }
    // dragged along what it's touching: it sticks if it's barely moving
    void Rub(int i, Vector3 n, float pen, float mu, Vector3 with = default) { var v = X[i] - O[i] - with * Step; var q = v - n * v.Dot(n); float l = q.Length(); if (l > 1e-6f) X[i] -= q * Math.Min(1, mu * (pen + .012f) / l); }
    void Knock(int i, float pen) { float v = pen / Step; if (v > 75 && hitT <= 0) { hitT = .12f; Thump?.Invoke(this, i, v); } }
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
            if (c == But) continue; double dx = x - c.X, dy = y - c.Y; if (Math.Abs(dx) > 90 || Math.Abs(dy) > 90) continue; double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle), lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca, w = c.Len / 2 - 1 + r, d = c.Wid / 2 - 1.5 + r; if (Math.Abs(lx) >= w || Math.Abs(ly) >= d) continue; double g = feel.Ground(c.X, c.Y), top = g + Deck(c, lx / w) + r; if (h < g + 5.5 || h >= top) continue;
            var v = new Vector3((float)c.Vx, 0, (float)c.Vy); double up = top - h; if (up < 7 || up < w - Math.Abs(lx) && up < d - Math.Abs(ly)) { X[i].Y += (float)up; float cap = (70 + .16f * v.Length()) * Step; Knock(i, (float)up); if (X[i].Y - O[i].Y > cap) O[i].Y = X[i].Y - cap; Rub(i, Vector3.Up, (float)Math.Min(up, 1), .5f, v); h = Ah + X[i].Y; } else Out(c.X, c.Y, w, d, c.Angle, v, .25f);
        }
        void Out(double bx, double by, double w, double d, double a, Vector3 v, float mu)
        {
            double dx = x - bx, dy = y - by, ca = Math.Cos(a), sa = Math.Sin(a), lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca, ox = w - Math.Abs(lx), oy = d - Math.Abs(ly); if (ox <= 0 || oy <= 0) return; Vector3 n; float pen; if (ox < oy) { float g = lx < 0 ? -1 : 1; n = new((float)ca * g, 0, (float)sa * g); pen = (float)ox; } else { float g = ly < 0 ? -1 : 1; n = new(-(float)sa * g, 0, (float)ca * g); pen = (float)oy; }
            // (a body that finds itself deep inside something is eased out, not fired out)
            X[i] += n * pen; if (pen > 6) O[i] += n * (pen - 1); Knock(i, pen); Rub(i, n, Math.Min(pen, 1), mu, v); x = Ax + X[i].X; y = Ay + X[i].Z;
        }
        var fl = lie[i]; double floor = fl.h + (x - fl.x) * fl.sx + (y - fl.y) * fl.sy + (wet ? 0 : r * .82); if (wet && h < sea) X[i].Y += (float)Math.Min(.5, (sea - h) * .16);
        if (h < floor) { air = 0; float pen = (float)(floor - h); var n = new Vector3((float)-fl.sx, 1, (float)-fl.sy).Normalized(); Knock(i, pen); X[i] += n * (pen * n.Y); Rub(i, n, Math.Min(pen, 1.2f), .72f); if (pen > 3) { X[i].Y = (float)(floor - Ah); if (pen > 6) O[i].Y = X[i].Y; } }
    }
    static Quaternion Arc(Vector3 a, Vector3 b) { a = a.Normalized(); b = b.Normalized(); if (a.Dot(b) < -.9999f) return new Quaternion((Mathf.Abs(a.Y) < .9f ? a.Cross(Vector3.Up) : a.Cross(Vector3.Right)).Normalized(), Mathf.Pi); if (a.Dot(b) > .99999f) return Quaternion.Identity; return new Quaternion(a, b); }
    static Transform3D About(Basis r, Vector3 from, Vector3 to) => new(r, to - r * from);
    void Pose()
    {
        var rc = ChestWay(X) * c0.Transposed(); var rp = HipWay(X) * p0.Transposed(); var tc = About(rc, midS, (X[SL] + X[SR]) / 2); var tp = About(rp, midH, (X[HL] + X[HR]) / 2); foreach (int b in OnChest) M[b] = tc * M0[b]; foreach (int b in OnPel) M[b] = tp * M0[b]; var qc = rc.GetRotationQuaternion(); var qp = rp.GetRotationQuaternion();
        M[Abd] = About(new Basis(qp.Slerp(qc, .5f)), P0[WA], X[WA]) * M0[Abd];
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
        var far = Mid; if (far.Length() > 15) { Ax += far.X; Ah += far.Y; Ay += far.Z; for (int i = 0; i < NP; i++) { X[i] -= far; O[i] -= far; } if (pins.Count > 0) foreach (int k in new List<int>(pins.Keys)) pins[k] -= far; }
        if (But != null && pins.Count == 0) { butT += dt; bool clear = true; for (int i = 0; i < NP; i++) { double x = Ax + X[i].X, y = Ay + X[i].Z; if (Feel.PushOut(ref x, ref y, But.X, But.Y, But.Len / 2, But.Wid / 2, But.Angle, Fat[i] - 1)) { clear = false; break; } } if (clear || butT > .9f) { But = null; butT = 0; } }
        Pose(); if (Speed < 14 || Age > 7 && Speed < 60) Still += dt; else Still = 0; StepMs += Ms(t0); if (Still > .45f && !wet) Awake = false; return true;
    }
    /// how far the worst of his sticks is from the length it ought to be, as a part of it
    public float Stretch() { float w = 0; for (int q = 0; q < Sticks.Length; q++) w = Math.Max(w, Math.Abs(X[Sticks[q].a].DistanceTo(X[Sticks[q].b]) / len[q] - 1)); return w; }

    /// how far his back is bent, in degrees: forward is over 0
    public float Lean() { var u = ChestWay(X).Column1; var hip = HipWay(X); return Mathf.RadToDeg(Mathf.Atan2(u.Dot(hip.Column0), u.Dot(hip.Column1))); }

    /// a hand closed: 1 a fist, less a grip
    public static void Fist(Transform3D[] m, bool right, float k)
    {
        int r = right ? 1 : 0; float s = right ? 1 : -1, w = .2f * s; Transform3D Turn(Vector3 at, Vector3 axis, float a) { var b = new Basis(axis, a); return new Transform3D(b, at - b * at); }
        m[20 + r] = m[HaL + r] * Turn(new(.012f, .793f, w), Vector3.Right, s * 1.45f * k); m[22 + r] = m[20 + r] * Turn(new(.016f, .755f, w), Vector3.Right, s * 1.6f * k); { var at = new Vector3(.026f, .862f, w); var b = new Basis(Vector3.Back, -.85f * k) * new Basis(Vector3.Right, s * .62f * k); m[24 + r] = m[HaL + r] * new Transform3D(b, at - b * at); }   // (the thumb: out from the palm a bit, and over across the fingers)
    }
    /// a hand put just so (hand: from where it was made, in metres, to where it's wanted), its fingers bent this far at the knuckle and in the middle, its thumb out and over. Radians
    public static void Hand(Transform3D[] m, bool right, Transform3D hand, float knuckle, float middle, float thumb, float over)
    {
        int r = right ? 1 : 0; float s = right ? 1 : -1, w = .2f * s; Transform3D Turn(Vector3 at, Basis b) => new(b, at - b * at); m[HaL + r] = hand; m[20 + r] = hand * Turn(new(.012f, .793f, w), new Basis(Vector3.Right, s * knuckle)); m[22 + r] = m[20 + r] * Turn(new(.016f, .755f, w), new Basis(Vector3.Right, s * middle)); m[24 + r] = hand * Turn(new(.026f, .862f, w), new Basis(Vector3.Back, -thumb) * new Basis(Vector3.Right, s * over));
    }
    /// a leg put where it's wanted: the ankle to a spot, the knee out that way, the foot as flat as it was
    public static void Leg(Transform3D[] m, bool right, Vector3 to, Vector3 pole)
    {
        int th = right ? ThR : ThL, sh = right ? ShR : ShL, ft = right ? FtR : FtL, toe = right ? 27 : 26; var H = Joint(m, th, right ? HR : HL); var K = Joint(m, th, right ? KR : KL); var F = Joint(m, sh, right ? FR : FL); float a = K.DistanceTo(H), b = F.DistanceTo(K); if (a + b < 2) return;
        var d = to - H; float l = Math.Clamp(d.Length(), Math.Abs(a - b) + 2f, (a + b) * .998f); d = d.Normalized(); float along = (a * a + l * l - b * b) / (2 * l), off = (float)Math.Sqrt(Math.Max(0, a * a - along * along)); pole -= d * pole.Dot(d); if (pole.LengthSquared() < 1e-4f) pole = d.Cross(Vector3.Up).LengthSquared() > .01f ? d.Cross(Vector3.Up) : Vector3.Right; pole = pole.Normalized(); var K2 = H + d * along + pole * off; var F2 = H + d * l;
        m[th] = About(new Basis(Arc(K - H, K2 - H)), H, H) * m[th]; m[sh] = About(new Basis(Arc(F - K, F2 - K2)), K, K2) * m[sh]; m[ft].Origin += F2 - F; m[toe].Origin += F2 - F;
    }
    /// an arm put where it's wanted: the wrist to a spot, the elbow hanging down and out
    public static void Reach(Transform3D[] m, bool right, Vector3 to, Vector3 pole)
    {
        int ar = right ? ArR : ArL; var S = Joint(m, ar, right ? SR : SL); var E = Joint(m, ar, right ? ER : EL); var W = Joint(m, right ? FoR : FoL, right ? WR : WL); float a = E.DistanceTo(S), b = W.DistanceTo(E); if (a + b < 2) return; /* no arm left to reach with */ var d = to - S; float l = Math.Clamp(d.Length(), Math.Abs(a - b) + .3f, (a + b) * .995f); d = d.Normalized(); float along = (a * a + l * l - b * b) / (2 * l), off = (float)Math.Sqrt(Math.Max(0, a * a - along * along)); pole = (pole - d * pole.Dot(d)).Normalized(); var E2 = S + d * along + pole * off; var W2 = S + d * l;
        var t = About(new Basis(Arc(E - S, E2 - S)), S, S); foreach (int q in right ? OnArmR : OnArmL) m[q] = t * m[q]; t = About(new Basis(Arc(W - E, W2 - E2)), E, E2); foreach (int q in right ? OnForeR : OnForeL) m[q] = t * m[q];
    }
    /// for his own eyes: the arm taken off his shoulder and put so that it comes up to that spot from that way, and the hand turned over so that its palm faces that way
    public static void Lend(Transform3D[] m, bool right, Vector3 wrist, Vector3 from, Vector3 pole, Vector3 palm)
    {
        int ar = right ? ArR : ArL; var S = Joint(m, ar, right ? SR : SL); var E = Joint(m, ar, right ? ER : EL); var W = Joint(m, right ? FoR : FoL, right ? WR : WL); float l = E.DistanceTo(S) + W.DistanceTo(E); if (l < 2) return; var by = wrist - from * (l * .96f) - S; foreach (int q in right ? OnArmR : OnArmL) m[q].Origin += by; foreach (int q in right ? OnForeR : OnForeL) m[q].Origin += by; Reach(m, right, wrist, pole);
        E = Joint(m, ar, right ? ER : EL); W = Joint(m, right ? FoR : FoL, right ? WR : WL); var on = (W - E).Normalized(); var now = m[right ? FoR : FoL].Basis * new Vector3(0, 0, right ? -1 : 1); now = (now - on * now.Dot(on)).Normalized(); palm = (palm - on * palm.Dot(on)).Normalized(); if (palm.LengthSquared() < .5f || now.LengthSquared() < .5f) return; var t = About(new Basis(on, now.SignedAngleTo(palm, on)), W, W); foreach (int q in right ? OnForeR : OnForeL) m[q] = t * m[q];
    }
}
