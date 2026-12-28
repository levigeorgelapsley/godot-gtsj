using Godot;
using System;
using System.Collections.Generic;

/// Doors that open: a car's own front doors, window and mirror and all, cut out of its sides along the shut lines as it's loaded, and hung on their hinges. (game/car-doors.js of the browser game did it too.)
/// Nothing is any different while they're shut: a car is given its cut body and its two doors when the first of them opens, and gets its old body back when the last one shuts. So a shut car costs nothing.
/// Pictures: --seatpic=SORT,TURN,UP,FAR --open (Seats.cs)
public class DoorCut
{
    /// from where to where along each, half its width, how far up the doors start, and how high the bottom of the window is. (The first three are from the browser game; the Polo's are off its own sheet)
    static readonly Dictionary<string, (float d0, float d1, float w, float low, float belt)> Where = new()
    {
        ["polo"] = (-5.2f, 10.7f, 14.7f, 5, 17.2f), ["micra"] = (-7, 11, 14, 4.4f, 17.2f), ["subaru"] = (-7, 11, 14.5f, 4.4f, 15.6f), ["van"] = (1, 17, 15.1f, 4.4f, 18.6f), ["corolla"] = (-10, 11, 13.9f, 4.4f, 16), ["saloon"] = (-4.2f, 10.6f, 13.9f, 4.4f, 16.2f), ["estate"] = (-4.6f, 11, 14.6f, 4.4f, 16.6f), ["jeep"] = (-5, 10.6f, 15.2f, 4.4f, 18.6f),
        ["pickup"] = (-3.8f, 13.6f, 15, 4.4f, 18.6f), ["landy"] = (-8, 7, 13.9f, 4.4f, 20), ["hearse"] = (1, 17, 14.7f, 4.4f, 16.4f), ["hiace"] = (12, 29, 14.9f, 4.4f, 20), ["ambulance"] = (4.6f, 16.2f, 16.8f, 9.3f, 21), ["boxlorry"] = (34, 48.6f, 18.2f, 18, 28), ["tanker"] = (34, 48.6f, 18.2f, 18, 28), ["icecream"] = (2.6f, 16.6f, 15.1f, 4.4f, 17.4f), ["asu"] = (-9.5f, 13, 17.2f, 11.3f, 26.4f), ["lorry"] = (26, 42, 18, 14, 31),
    };
    public static bool Has(string kind) => Where.ContainsKey(kind);
    public float D0, D1, Belt; float w, low, top; public readonly Vector3[] Hinge = new Vector3[2]; public const float Wide = 1.13f; public static double Took; const float Rim = 5.5f;   // (how far one opens)
    /// which bit of the car, what's left of it without its doors, and the doors (0 his side, 1 the other)
    public readonly List<(int part, Mesh rest, Mesh[] leaf)> Bits = new(); public readonly Mesh[] Card = new Mesh[2];

    // (cut on another thread, one bit after another, while everything else is loading: about half a second for the lot of them)
    System.Threading.Tasks.Task job = System.Threading.Tasks.Task.CompletedTask; public void Later(Action a) => job = job.ContinueWith(t => { t.GetAwaiter().GetResult(); a(); }, System.Threading.Tasks.TaskScheduler.Default); public DoorCut Done() { if (!job.IsCompletedSuccessfully) job.GetAwaiter().GetResult(); return this; }
    struct Pt { public Vector3 P, N, C, M; public Vector2 T; public static Pt Mix(in Pt a, in Pt b, float k) => new() { P = a.P.Lerp(b.P, k), N = a.N.Lerp(b.N, k), C = a.C.Lerp(b.C, k), M = a.M.Lerp(b.M, k), T = a.T.Lerp(b.T, k) }; }
    class Heap
    {
        public readonly List<Pt> L = new(); public void Tri(in Pt a, in Pt b, in Pt c) { L.Add(a); L.Add(b); L.Add(c); } public void Fan(List<Pt> q) { for (int i = 2; i < q.Count; i++) Tri(q[0], q[i - 1], q[i]); }
        /// four corners, turned to face that way
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to, Pt like) { var n = (b - a).Cross(c - a); if (n.LengthSquared() < 1e-9f) n = (c - a).Cross(d - a); if (n.LengthSquared() < 1e-10f) return; n = n.Normalized(); if (n.Dot(to) < 0) { (b, d) = (d, b); n = -n; } Pt V(Vector3 p) { var q = like; q.P = p; q.N = n; return q; } Tri(V(a), V(b), V(c)); Tri(V(a), V(c), V(d)); }
        public void Box(Vector3 lo, Vector3 hi, Pt like) { Vector3 P(int i) => new((i & 1) != 0 ? hi.X : lo.X, (i & 2) != 0 ? hi.Y : lo.Y, (i & 4) != 0 ? hi.Z : lo.Z); Quad(P(0), P(1), P(3), P(2), Vector3.Forward, like); Quad(P(4), P(5), P(7), P(6), Vector3.Back, like); Quad(P(0), P(1), P(5), P(4), Vector3.Down, like); Quad(P(2), P(3), P(7), P(6), Vector3.Up, like); Quad(P(0), P(2), P(6), P(4), Vector3.Left, like); Quad(P(1), P(3), P(7), P(5), Vector3.Right, like); }
        public ArrayMesh Make()
        {
            int n = L.Count; if (n == 0) return null; float[] p = new float[n * 3], d = new float[n * 3], c = new float[n * 3], m = new float[n * 3], t = new float[n * 2]; void V(float[] a, int i, Vector3 v) { a[i * 3] = v.X; a[i * 3 + 1] = v.Y; a[i * 3 + 2] = v.Z; }
            for (int i = 0; i < n; i++) { var q = L[i]; V(p, i, q.P); V(d, i, q.N); V(c, i, q.C); V(m, i, q.M); t[i * 2] = q.T.X; t[i * 2 + 1] = q.T.Y; } return World.Lump(p, d, 3, t, c, 3, null, m, 3);
        }
    }
    // the part of it where that's more than nought is kept, and the rest goes into the other
    static List<Pt> Cut(List<Pt> q, Func<Pt, float> how, Heap other)
    {
        var a = new List<Pt>(q.Count + 1); var b = new List<Pt>(q.Count + 1); for (int i = 0; i < q.Count; i++) { var u = q[i]; var v = q[(i + 1) % q.Count]; float x = how(u), y = how(v); if (x >= 0) a.Add(u); if (x <= 0) b.Add(u); if (x > 0 && y < 0 || x < 0 && y > 0) { var m = Pt.Mix(u, v, x / (x - y)); a.Add(m); b.Add(m); } } if (b.Count > 2) other?.Fan(b); return a;
    }
    // how far out a sheet of it is, there, or `not` if there's none of it there
    static float Face(List<Pt> L, int n, float x, float y, float e, float not) { float o = -99; var S = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(L); for (int i = 0; i < n; i += 3) { ref var a = ref S[i].P; ref var b = ref S[i + 1].P; ref var c = ref S[i + 2].P; if (a.X < x - .01f && b.X < x - .01f && c.X < x - .01f || a.X > x + .01f && b.X > x + .01f && c.X > x + .01f || a.Y < y - .01f && b.Y < y - .01f && c.Y < y - .01f || a.Y > y + .01f && b.Y > y + .01f && c.Y > y + .01f) continue; float d = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y); if (Math.Abs(d) < 1e-6f) continue; float u = ((x - a.X) * (c.Y - a.Y) - (c.X - a.X) * (y - a.Y)) / d, v = ((b.X - a.X) * (y - a.Y) - (x - a.X) * (b.Y - a.Y)) / d; if (u >= -.001f && v >= -.001f && u + v <= 1.001f) { float z = (a.Z + (b.Z - a.Z) * u + (c.Z - a.Z) * v) * e; o = Math.Max(o, z); } } return o > -99 ? o : not; }
    public static DoorCut For(string kind) => Where.TryGetValue(kind, out var q) ? new DoorCut { D0 = q.d0, D1 = q.d1, w = q.w, low = q.low, Belt = q.belt, top = kind == "asu" ? 40 : Showroom.Of(kind) is { } o ? o.Eye.Y + 2.8f : 99 } : null;
    static readonly Pt Trim = new() { C = new(.045f, .045f, .05f), M = new(.22f, 0, .5f) }, Pale = new() { C = new(.13f, .13f, .135f), M = new(.3f, 0, .5f) }, Chrome = new() { C = new(.5f, .5f, .52f), M = new(1.2f, .8f, 0) };
    /// one bit of the body, as it's loaded: P where, N facing, T on the sheet, C colour, M what it's made of, I the corners
    public void Take(int part, float[] P, float[] N, float[] T, float[] C, float[] M, int[] I)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();         Pt V(int i) => new() { P = new(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]), N = new Vector3(N[i * 3], N[i * 3 + 1], N[i * 3 + 2]).Normalized(), C = C == null ? Vector3.One : new(C[i * 3], C[i * 3 + 1], C[i * 3 + 2]), M = M == null ? Vector3.Zero : new(M[i * 3], M[i * 3 + 1], M[i * 3 + 2]), T = T == null ? Vector2.Zero : new(T[i * 2], T[i * 2 + 1]) };
        var rest = new Heap(); var skin = new[] { new Heap(), new Heap() }; var glued = new[] { new Heap(), new Heap() };
        for (int i = 0; i + 2 < I.Length; i += 3)
        {
            var a = V(I[i]); var b = V(I[i + 1]); var c = V(I[i + 2]); var mid = (a.P + b.P + c.P) / 3; int s = mid.Z > 0 ? 0 : 1; float e = s == 0 ? 1 : -1, z = mid.Z * e, lo = Math.Min(a.P.X, Math.Min(b.P.X, c.P.X)), hi = Math.Max(a.P.X, Math.Max(b.P.X, c.P.X));
            if (hi < D0 || lo > D1 + 5 || mid.Y < low - 6) { rest.Tri(a, b, c); continue; }
            if (z > w + .7f && mid.Y > 14 && mid.X > D1 - 7) { glued[s].Tri(a, b, c); continue; }   // the mirror
            if (lo > D1 || Math.Max(a.N.Z * e, Math.Max(b.N.Z * e, c.N.Z * e)) < .4f || z < w - 4.2f - Math.Max(0, mid.Y - 16) * .5f) { rest.Tri(a, b, c); continue; }
            var q = new List<Pt> { a, b, c }; q = Cut(q, p => p.P.X - D0, rest); if (q.Count > 2) q = Cut(q, p => D1 - p.P.X, rest); if (q.Count > 2) q = Cut(q, p => p.P.Y - low, rest); if (q.Count > 2) q = Cut(q, p => p.N.Z * e - .4f /* where the side turns over into the roof */, rest); if (q.Count > 2) q = Cut(q, p => top - p.P.Y, rest); if (q.Count > 2) skin[s].Fan(q);
        }
        // and whatever else is in the way goes with them: the sides of the handles, the strips, and the ledge under the window. What would come out through the lining is pushed back behind it
        for (int s = 0; s < 2; s++)
        {
            var L = skin[s].L; if (L.Count < 6) continue; float e = s == 0 ? 1 : -1;
            // (what has a bit of door outside of it isn't door: the side of a seat)
            var all = new List<Pt>(L); L.Clear(); for (int i = 0; i < all.Count; i += 3) { var (a, b, c) = (all[i], all[i + 1], all[i + 2]); var m = (a.P + b.P + c.P) / 3; (Bits.Count == 0 && Face(all, all.Count, m.X, m.Y, e, -99) > m.Z * e + 1.3f ? rest : skin[s]).Tri(a, b, c); }
            int n = L.Count; var from = rest.L.ToArray(); rest.L.Clear(); for (int i = 0; i < from.Length; i += 3)
            {
                var (a, b, c) = (from[i], from[i + 1], from[i + 2]); float x0 = Math.Min(a.P.X, Math.Min(b.P.X, c.P.X)), x1 = Math.Max(a.P.X, Math.Max(b.P.X, c.P.X)), y0 = Math.Min(a.P.Y, Math.Min(b.P.Y, c.P.Y)), y1 = Math.Max(a.P.Y, Math.Max(b.P.Y, c.P.Y)), z1 = Math.Max(a.P.Z * e, Math.Max(b.P.Z * e, c.P.Z * e)); var m = (a.P + b.P + c.P) / 3; bool ledge = (a.N.Y + b.N.Y + c.N.Y) / 3 > .2f && m.Y > Belt - 3; if (x1 <= D0 || x0 >= D1 || y1 <= low + 1.2f || y0 >= Belt + 3 || z1 <= w - Rim || !ledge && m.Z * e < Face(L, n, Math.Clamp(m.X, D0 + .1f, D1 - .1f), Math.Clamp(m.Y, low + .1f, Belt - .3f), e, 99) - 1.2f) { rest.Tri(a, b, c); continue; }
                var q = new List<Pt> { a, b, c }; foreach (var how in new Func<Pt, float>[] { p => p.P.X - D0, p => D1 - p.P.X, p => p.P.Y - low - 1.2f, p => Belt + 3 - p.P.Y, p => p.P.Z * e - w + Rim }) if (q.Count > 2) q = Cut(q, how, rest); if (q.Count < 3) continue;
                for (int k = 0; k < q.Count; k++) { var v = q[k]; if (v.P.Y < Belt - .4f) { float z = Face(L, n, v.P.X, v.P.Y, e, w - .5f) - 1.2f; if (v.P.Z * e < z) { v.P.Z = z * e; q[k] = v; } } } glued[s].Fan(q);
            }
        }
        var leaf = new Mesh[2]; for (int s = 0; s < 2; s++)
        {
            var L = skin[s].L; if (Bits.Count > 0) { L.AddRange(glued[s].L); leaf[s] = skin[s].Make(); continue; } if (L.Count < 6) { foreach (var o in new[] { skin[s], glued[s] }) rest.L.AddRange(o.L); continue; } /* the first is the car, and any more are signs stuck on it */ float e = s == 0 ? 1 : -1; var into = new Vector3(0, 0, -e);
            // an even bit of paint in the middle of it, for the edges to be the colour of
            var paint = L[0]; { float x = (D0 + D1) / 2, y = low + (Belt - low) * .84f, best = 1e9f; for (int i = 0; i < L.Count; i += 3) { var (a, b, c) = (L[i], L[i + 1], L[i + 2]); if (a.M.X is < .88f or > 1.16f || a.M.Z > .2f) continue; float d = (b.P.X - a.P.X) * (c.P.Y - a.P.Y) - (c.P.X - a.P.X) * (b.P.Y - a.P.Y); if (Math.Abs(d) < 1e-6f) continue; float u = Math.Clamp(((x - a.P.X) * (c.P.Y - a.P.Y) - (c.P.X - a.P.X) * (y - a.P.Y)) / d, 0, 1), v = Math.Clamp(((b.P.X - a.P.X) * (y - a.P.Y) - (x - a.P.X) * (b.P.Y - a.P.Y)) / d, 0, 1 - u); var o = a; o.P = a.P + (b.P - a.P) * u + (c.P - a.P) * v; o.T = a.T + (b.T - a.T) * u + (c.T - a.T) * v; float far2 = new Vector2(o.P.X - x, o.P.Y - y).LengthSquared(); if (far2 < best) { best = far2; paint = o; } } }
            // round its edge: how thick it is, and the side of the hole it came out of
            var edge = new Dictionary<((int, int, int), (int, int, int)), (Vector3 a, Vector3 b)>(); static (int, int, int) At(Vector3 p) => ((int)MathF.Round(p.X * 40), (int)MathF.Round(p.Y * 40), (int)MathF.Round(p.Z * 40));
            for (int i = 0; i < L.Count; i += 3) for (int k = 0; k < 3; k++) { var a = L[i + k].P; var b = L[i + (k + 1) % 3].P; var (x, y) = (At(a), At(b)); if (x == y) continue; if (!edge.Remove((y, x))) edge[(x, y)] = (a, b); }
            float far = 0; foreach (var (a, b) in edge.Values)
            {
                var way = (b - a).Cross(new Vector3(0, 0, e)); if (way.LengthSquared() < 1e-8f) continue; way = way.Normalized(); var mid = (a + b) / 2; if (Face(L, L.Count, mid.X + way.X * .5f, mid.Y + way.Y * .5f, e, -99) > -99 == Face(L, L.Count, mid.X - way.X * .5f, mid.Y - way.Y * .5f, e, -99) > -99) continue;   // (only a seam in the middle of it)
                bool sill = Math.Abs(mid.Y - Belt) < 1.8f && Math.Abs(way.Y) > .7f, window = (a.Y + b.Y) / 2 > Belt + .3f; float deep = window ? .7f : 1.5f; skin[s].Quad(a, b, b + into * deep, a + into * deep, way, paint); if (!sill) rest.Quad(a, b, b + into * (deep + 1), a + into * (deep + 1), -way, paint); if (a.X > D1 - .1f && a.Y < Belt) far = Math.Max(far, a.Z * e);
            }
            if (far == 0) far = w; if (Hinge[s] == default) Hinge[s] = new(D1, 0, far * e); skin[s].L.AddRange(glued[s].L); leaf[s] = skin[s].Make();
            // what's on the inside of it, up to the window
            var card = new Heap(); for (int i = 0; i < L.Count - glued[s].L.Count; i += 3) { if ((L[i].N.Z + L[i + 1].N.Z + L[i + 2].N.Z) / 3 * e < .4f) continue; var q = Cut(new() { L[i], L[i + 1], L[i + 2] }, p => Belt - p.P.Y, null); for (int k = 0; k < q.Count; k++) { var u = q[k]; var v = q[(k + 1) % q.Count]; if (u.P.Y > Belt - .01f && v.P.Y > Belt - .01f) card.Quad(u.P, v.P, v.P + into * 1.5f, u.P + into * 1.5f, Vector3.Up, Trim); } for (int k = 2; k < q.Count; k++) { Pt In(Pt v) { var o = Trim; o.P = v.P + into * 1.5f; o.N = -v.N; return o; } card.Tri(In(q[0]), In(q[k]), In(q[k - 1])); } }
            if (card.L.Count == 0) continue; float l = D1 - D0, mx = (D0 + D1) / 2; int flat = card.L.Count;
            void B(float x0, float x1, float y0, float y1, float deep, Pt like) { float z = Face(card.L, flat, (x0 + x1) / 2, (y0 + y1) / 2, e, far - 1.5f); card.Box(new(x0, y0, Math.Min((z - deep) * e, (z + .7f) * e)), new(x1, y1, Math.Max((z - deep) * e, (z + .7f) * e)), like); }
            float tall = Belt - low; B(D0 + l * .2f, D1 - l * .3f, Belt - tall * .42f, Belt - tall * .34f, 1.3f, Pale); B(D0 + l * .3f, D0 + l * .42f, Belt - tall * .2f, Belt - tall * .15f, .35f, Chrome); B(D0 + l * .15f, D1 - l * .22f, low + tall * .1f, low + tall * .3f, .7f, Trim); Card[s] = card.Make();
        }
        if (leaf[0] != null || leaf[1] != null) Bits.Add((part, rest.Make(), leaf)); Took += clock.Elapsed.TotalMilliseconds;
    }
}

public partial class Car
{
    class Leaf { public Node3D N; public double K, To, Till; public readonly List<MeshInstance3D> Bits = new(); }
    readonly Leaf[] leaf = new Leaf[2]; readonly List<(MeshInstance3D m, Mesh was)> uncut = new(); static int Of(double side) => side > 0 ? 0 : 1; static readonly StringName[] Told = { "lamp", "tail", "lined", "eye", "paint", "garda", "burnt" };
    /// has it doors that open (side: 1 his, -1 the other), how far open it is, and where a spot on it has got to
    public bool Doored => Kind.Door != null; public double DoorK(double side) => leaf[Of(side)]?.K ?? 0; public bool AnyDoor => leaf[0] != null || leaf[1] != null;
    Transform3D Hung(int s) { var h = Kind.Door.Hinge[s]; float k = (float)(leaf[s]?.K ?? 0); k = k * k * (3 - 2 * k); var B = new Basis(Vector3.Up, (s == 0 ? 1 : -1) * k * DoorCut.Wide); return new Transform3D(B, h - B * h); }
    public Vector3 OnDoor(double side, Vector3 at) => Doored ? Hung(Of(side)) * at : at;
    /// open it, for so many seconds, and then it shuts. False: it hasn't one
    public bool Open(double side, double hold, double most = 1)
    {
        if (!Doored) return false; int s = Of(side); if (leaf[s] is { } o) { o.To = most; o.Till = Math.Max(o.Till, hold); return true; }
        if (!AnyDoor) foreach (var (p, rest, _) in Kind.Door.Bits) { uncut.Add((Bits[p], Bits[p].Mesh)); Bits[p].Mesh = rest; } o = Hang(s); o.To = most; o.Till = hold; if (leaf[1 - s] == null) Hang(1 - s); return true;
    }
    Leaf Hang(int s)
    {
        var l = leaf[s] = new Leaf { N = new Node3D() }; Body.AddChild(l.N); foreach (var (p, _, m) in Kind.Door.Bits) { if (m[s] == null) continue; var b = Bits[p]; var i = new MeshInstance3D { Mesh = m[s], MaterialOverride = b.MaterialOverride, VisibilityRangeEnd = b.VisibilityRangeEnd, Position = b.Position }; foreach (var n in Told) { var v = b.GetInstanceShaderParameter(n); if (v.VariantType != Variant.Type.Nil) i.SetInstanceShaderParameter(n, v); } l.N.AddChild(i); l.Bits.Add(i); Bits.Add(i); if (Kind.Door.Card[s] != null) l.N.AddChild(new MeshInstance3D { Mesh = Kind.Door.Card[s], MaterialOverride = CarKind.DoorTrim, VisibilityRangeEnd = b.VisibilityRangeEnd, Position = b.Position }); } return l;
    }
    public void Shut(double side) { if (leaf[Of(side)] is { } l) { l.To = 0; l.Till = 0; } }
    /// every frame, while any of them is open: how many have just shut
    public int Doors(double dt)
    {
        int n = 0; bool open = false; for (int s = 0; s < 2; s++)
        {
            if (leaf[s] is not { } l) continue; l.Till -= dt; if (l.Till <= 0) l.To = 0; double was = l.K; l.K = l.To > l.K ? Math.Min(l.To, l.K + dt / .24) : Math.Max(l.To, l.K - dt / .26); if (was > 0 && l.K <= 0) n++; open |= l.K > 0 || l.To > 0; l.N.Transform = Hung(s);
            foreach (var m in Kind.Mirrors) if (m.left == (s == 1) && m.part < Bits.Count) Bits[m.part].Transform = Hung(s) * new Transform3D(Basis.Identity, m.at);
        }
        if (!open) DoorsOff(); return n;
    }
    /// all of them shut, and its own body back
    public void DoorsOff() { if (!AnyDoor) return; foreach (var m in Kind.Mirrors) Bits[m.part].Transform = new Transform3D(Basis.Identity, m.at); foreach (var (m, was) in uncut) m.Mesh = was; uncut.Clear(); for (int s = 0; s < 2; s++) { if (leaf[s] is not { } l) continue; foreach (var b in l.Bits) Bits.Remove(b); l.N.QueueFree(); leaf[s] = null; } }
}

public partial class Main
{
    readonly List<Car> ajar = new();
    /// somebody opens a door of it: his side (1) or the other (-1), for so long. False: it hasn't doors that open
    bool Opens(Car c, double side, double hold, bool loud = true) { if (!c.Doored || !c.Root.Visible) return false; bool was = c.DoorK(side) > 0; var d = c.Kind.Door; double most = 1; foreach (double k in new[] { 1, .75, .5, .3 }) { double l = d.D1 - d.D0, a = k * DoorCut.Wide; var (x, y) = OnCar(c.Sim, d.D1 - l * Math.Cos(a), side * (Math.Abs(d.Hinge[0].Z) + l * Math.Sin(a))); most = k; if (!feel.Inside(x, y, .5)) break; } if (!c.Open(side, hold, most)) return false;   // (only as far as there's room for)
        if (!ajar.Contains(c)) ajar.Add(c); if (!was && loud) At("bump", c.Sim.X, c.Sim.Y, .2f, 1.7f); return true; }
    void DoorsStep(double dt)
    {
        for (int i = ajar.Count - 1; i >= 0; i--) { var c = ajar[i]; if (!c.Root.Visible || !cars.Contains(c)) { c.DoorsOff(); ajar.RemoveAt(i); continue; } if (Math.Abs(c.Sim.Speed) > 110 && jack?.C != c) { c.Shut(1); c.Shut(-1); } if (c.Doors(dt) > 0) At("bump", c.Sim.X, c.Sim.Y, .42f, 1.25f); if (!c.AnyDoor) ajar.RemoveAt(i); }
    }
    /// how far along it whoever is getting in or out stands, so that the door goes by him
    static double Aside(Car c) { double hx = HandleOf(c).X - 3.5; if (c.Kind.Door is not { } d) return hx; double l = d.D1 - d.D0 + 3.4, o = Stood(c) - Math.Abs(d.Hinge[0].Z); return Math.Min(hx, d.D1 - Math.Sqrt(Math.Max(0, l * l - o * o))); }
}
