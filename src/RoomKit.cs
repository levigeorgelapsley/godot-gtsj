using Godot;
using System;
using System.Collections.Generic;

/// Shapes for the insides of buildings and the fronts of them: boxes with their edges taken off, turned legs and bottles, bent pipes, printed cards. All of a room goes into one shape (and its glass into another).
/// In the game's units, y up, x and z across the floor from the middle of the room. Nothing here touches the engine till Mesh(), so rooms can be put together on any thread
public class Kit
{
    /// what a thing is made of: which stuff (RoomStuff.cs), its colour, how polished, how much it shines by itself, and what sort of thing it is (shaders/room.gdshader says which)
    public record struct M(int Lay, Color C, float Gloss = .3f, float Glow = 0, int What = 0) { public M Lit(float g) => this with { Glow = g }; public M In(string c) => this with { C = Hex(c) }; public M Shine(float g) => this with { Gloss = g }; }
    public static Color Hex(string s) => new Color(s).SrgbToLinear();
    public static M Of(int lay, string c, float gloss = .3f, float glow = 0, int what = 0) => new(lay, Hex(c), gloss, glow, what);
    readonly List<Vector3> P = new(), N = new(); readonly List<Vector2> T = new(); readonly List<Color> C = new(), K = new(); readonly List<int> I = new(); public int Tris => I.Count / 3; public bool Any => I.Count > 0;
    /// where the next things go: everything is put through this
    public Transform3D At = Transform3D.Identity; readonly Stack<Transform3D> was = new(); public float Ao = 1; readonly Random r = new(7);
    /// made of photographs (RoomPhoto.cs): the shapes are the same, only where the pictures lie on them isn't. Own dice, so that nothing else falls differently
    public bool Photo; readonly Random q = new(11); float thing = 1, part = 1, warm; int lay = -1;
    /// the next thing is a shade darker or lighter than the last of its kind
    public void Another() { if (Photo) { thing = .9f + .2f * q.NextSingle(); warm = (q.NextSingle() - .5f) * .07f; } }
    void Part() { if (Photo) part = thing * (.96f + .08f * q.NextSingle()); }
    public Kit Put(float x, float y, float z, float turn = 0) { was.Push(At); At *= new Transform3D(new Basis(Vector3.Up, -turn), new Vector3(x, y, z)); return this; }
    public Kit Tip(float x, float y, float z, Vector3 axis, float a) { was.Push(At); At *= new Transform3D(new Basis(axis.Normalized(), a), new Vector3(x, y, z)); return this; }
    public void Back() => At = was.Pop();

    int V(Vector3 p, Vector3 n, Vector2 t, in M m0)
    {
        var m = m0; if (Photo && m.What is 0 or 5) { int l = lay >= 0 ? lay : global::Photo.Of(m); m.Lay = l; m.C = global::Photo.Tint(l, m.C); if (m.Glow == 0 && l is not (global::Photo.Brick or global::Photo.Quarry or global::Photo.Tile or global::Photo.Ceiling)) m.C = new Color(m.C.R * part * (1 + warm), m.C.G * part, m.C.B * part * (1 - warm)); }
        P.Add(At * p); N.Add((At.Basis * n).Normalized()); T.Add(t); C.Add(new Color(m.C.R, m.C.G, m.C.B, m.Glow)); K.Add(new Color(m.Lay / 255f, Math.Clamp(m.Gloss, 0, 1), m.What / 255f, Ao)); return P.Count - 1; }
    // (Godot's fronts go round the way of the clock: turned round here if they don't)
    void F(int a, int b, int c) { var n = N[a] + N[b] + N[c]; if ((P[b] - P[a]).Cross(P[c] - P[a]).Dot(n) > 0) (b, c) = (c, b); I.Add(a); I.Add(b); I.Add(c); }
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, M m, Vector2 ta, Vector2 tb, Vector2 tc, Vector2 td) { int i = V(a, n, ta, m); V(b, n, tb, m); V(c, n, tc, m); V(d, n, td, m); F(i, i + 1, i + 2); F(i, i + 2, i + 3); }
    float Sz(in M m) => m.What is not (0 or 5) ? 1 : Photo ? global::Photo.Size(lay >= 0 ? lay : global::Photo.Of(m)) : Stuff.Size[m.Lay];
    /// a flat piece from a corner along u and up v, the stuff on it in its own size. big: cut up so that the light on it is right
    public void Flat(Vector3 o, Vector3 u, Vector3 v, Vector3 n, M m, bool turn = false) { if (Photo) { part = 1; warm = 0; lay = m.Lay == Stuff.Metal ? global::Photo.Ceiling : -1; } float s = Sz(m), lu = u.Length() / s, lv = v.Length() / s, a = o.Dot(u.Normalized()) / s, b = o.Dot(v.Normalized()) / s; Vector2 Q(float x, float y) => turn ? new(y, x) : new(x, y); Quad(o, o + u, o + u + v, o + v, n, m, Q(a, b), Q(a + lu, b), Q(a + lu, b + lv), Q(a, b + lv)); lay = -1; }

    /// a box standing at y, its middle at x, z; edge: how much is taken off its edges
    public void Box(float x, float y, float z, float w, float h, float d, M m, float turn = 0, float edge = -1)
    {
        if (edge < 0) edge = Math.Min(.35f, Math.Min(w, Math.Min(h, d)) * .12f); edge = Math.Min(edge, Math.Min(w, Math.Min(h, d)) * .46f); if (turn != 0) { Put(x, y, z, turn); x = y = z = 0; } var H = new Vector3(w / 2, h / 2, d / 2); var mid = new Vector3(x, y + h / 2, z); float s = Sz(m), ou = r.NextSingle(), ov = r.NextSingle(); int from = P.Count; Span<int> at = stackalloc int[24]; int longest = w >= h && w >= d ? 0 : h >= d ? 1 : 2; Part(); int[] us = Photo ? new int[6] : null, ls = Photo ? new int[6] : null; var local = Photo ? new Vector3[24] : null; bool laid = Photo && m.Lay is Stuff.Brick or Stuff.Tiles;
        for (int f = 0; f < 6; f++)
        {
            int ax = f / 2, sg = f % 2 * 2 - 1, u = (ax + 1) % 3, v = (ax + 2) % 3; if (m.Lay == Stuff.Groove || m.Lay == Stuff.Tiles || m.Lay == Stuff.Brick || m.Lay == Stuff.Paper) { if (v != 1 && ax != 1) (u, v) = (v, u); } else if (v == longest || u != longest && H[v] > H[u]) (u, v) = (v, u); if (Photo) { us[f] = u; ls[f] = lay = global::Photo.Of(m, 2 * H[v]); s = global::Photo.Size(lay); }
            for (int c = 0; c < 4; c++) { int su = c is 1 or 2 ? 1 : -1, sv = c > 1 ? 1 : -1; var p = new Vector3(); p[ax] = sg * H[ax]; p[u] = su * (H[u] - edge); p[v] = sv * (H[v] - edge); var n = new Vector3(); n[ax] = sg; float keep = Ao; if (ax == 1 && sg < 0) Ao *= .55f; if (Photo) local[f * 4 + c] = p; int k = V(mid + p, n, On(p, u, v, s), m); Ao = keep; int key = f * 4 + (p[(ax + 1) % 3] > 0 ? 1 : 0) + (p[(ax + 2) % 3] > 0 ? 2 : 0); at[key] = k; if (c == 2) F(k - 2, k - 1, k); if (c == 3) F(k - 3, k - 1, k); }
        }
        Vector2 On(Vector3 p, int u, int v, float s) => laid ? new((mid + p)[u] / s, (mid + p)[v] / s) : new((p[u] + H[u]) / s + ou, (p[v] + H[v]) / s + ov);
        if (edge > 0)
        {
            // the corner of a face that's nearest (sx, sy, sz): faces are numbered by which way they look, corners by the two others
            static int Key(int ax, int sx, int sy, int sz) { int f = ax * 2 + ((ax == 0 ? sx : ax == 1 ? sy : sz) > 0 ? 1 : 0); int a = (ax + 1) % 3, b = (ax + 2) % 3; int S(int q) => q == 0 ? sx : q == 1 ? sy : sz; return f * 4 + (S(a) > 0 ? 1 : 0) + (S(b) > 0 ? 2 : 0); }
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { E(Key(0, a, b, -1), Key(0, a, b, 1), Key(1, a, b, 1), Key(1, a, b, -1), at); E(Key(1, -1, a, b), Key(1, 1, a, b), Key(2, 1, a, b), Key(2, -1, a, b), at); E(Key(2, a, -1, b), Key(2, a, 1, b), Key(0, a, 1, b), Key(0, a, -1, b), at); }
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) Cut(at[Key(0, a, b, c)], at[Key(1, a, b, c)], at[Key(2, a, b, c)]);
        }
        lay = -1; if (was.Count > 0 && turn != 0) Back(); void E(int a, int b, int c, int d, Span<int> at) { Cut(at[a], at[b], at[c]); Cut(at[a], at[c], at[d]); }
        // a bit of an edge. With photographs it carries on the picture of the face it starts from; the old stuffs smear one into the other
        void Cut(int a, int b, int c)
        {
            if (!Photo) { F(a, b, c); return; } int f = (a - from) / 4, ax = f / 2, u = us[f], v = 3 - ax - u; float s = global::Photo.Size(ls[f]); int X(int i) { var p = local[i - from]; P.Add(P[i]); N.Add(N[i]); T.Add(On(p, u, v, s)); C.Add(C[i]); var k = K[i]; K.Add(new Color(ls[f] / 255f, k.G, k.B, k.A)); return P.Count - 1; }
            F(X(a), X(b), X(c));
        }
    }
    /// something turned: (how far out, how high) from the bottom to the top, round a line that goes up from x, y, z
    public void Turned(float x, float y, float z, M m, int seg, params float[] rh)
    {
        if (Photo) { TurnedPhoto(x, y, z, m, seg, rh); return; }
        int n = rh.Length / 2; float s = Sz(m); for (int i = 0; i + 1 < n; i++)
        {
            float r0 = rh[i * 2], h0 = rh[i * 2 + 1], r1 = rh[i * 2 + 2], h1 = rh[i * 2 + 3]; Vector2 Nor(int j) { if (j < 0 || j + 1 >= n) return default; var d = new Vector2(rh[j * 2 + 2] - rh[j * 2], rh[j * 2 + 3] - rh[j * 2 + 1]); return d.Length() < 1e-5f ? default : new Vector2(d.Y, -d.X).Normalized(); }
            var me = Nor(i); if (me == default) continue; var a = Nor(i - 1); var b = Nor(i + 1); a = a.Dot(me) > .55f ? (a + me).Normalized() : me; b = b.Dot(me) > .55f ? (b + me).Normalized() : me; int from = P.Count; float round = Math.Max(1, MathF.Round(MathF.Tau * Math.Max(r0, r1) / s)), up = h1 == h0 ? Math.Abs(r1 - r0) / s : (h1 - h0) / s;
            for (int k = 0; k <= seg; k++) { float q = k * MathF.Tau / seg, c = MathF.Cos(q), d = MathF.Sin(q); V(new(x + c * r0, y + h0, z + d * r0), new(c * a.X, a.Y, d * a.X), new(k * round / seg, h0 / s), m); V(new(x + c * r1, y + h1, z + d * r1), new(c * b.X, b.Y, d * b.X), new(k * round / seg, h0 / s + up), m); }
            for (int k = 0; k < seg; k++) { int q = from + k * 2; if (r0 > 0) F(q, q + 2, q + 1); if (r1 > 0) F(q + 1, q + 2, q + 3); }
        }
    }
    // the same shape to the last corner; the picture goes round it at its real size with the grain up it, and lies flat on flat ends, instead of being wound round them
    void TurnedPhoto(float x, float y, float z, M m, int seg, float[] rh)
    {
        Part(); int n = rh.Length / 2; float widest = 0, run = 0, ou = q.NextSingle(), ov = q.NextSingle(); for (int i = 0; i < n; i++) widest = Math.Max(widest, rh[i * 2]); for (int i = 0; i + 1 < n; i++)
        {
            float r0 = rh[i * 2], h0 = rh[i * 2 + 1], r1 = rh[i * 2 + 2], h1 = rh[i * 2 + 3]; Vector2 Nor(int j) { if (j < 0 || j + 1 >= n) return default; var d = new Vector2(rh[j * 2 + 2] - rh[j * 2], rh[j * 2 + 3] - rh[j * 2 + 1]); return d.Length() < 1e-5f ? default : new Vector2(d.Y, -d.X).Normalized(); }
            var me = Nor(i); if (me == default) continue; var a = Nor(i - 1); var b = Nor(i + 1); a = a.Dot(me) > .55f ? (a + me).Normalized() : me; b = b.Dot(me) > .55f ? (b + me).Normalized() : me; int from = P.Count; bool flat = Math.Abs(me.Y) > .75f; lay = global::Photo.Of(m, flat ? 2 * Math.Max(r0, r1) : 0); float s = global::Photo.Size(lay), len = new Vector2(r1 - r0, h1 - h0).Length(), round = MathF.Tau * widest / s; if (lay == global::Photo.Barrel) round = MathF.Round(round * 18) / 18; else if (round > .8f) round = MathF.Round(round);
            Vector2 On(float r, float c, float d, int k, float up) => flat ? new(c * r / s + ou, d * r / s + ov) : global::Photo.Grained(lay) ? new(up / s + ou, k * round / seg + ov) : new(k * round / seg + ou, -up / s + ov);
            for (int k = 0; k <= seg; k++) { float t = k * MathF.Tau / seg, c = MathF.Cos(t), d = MathF.Sin(t); V(new(x + c * r0, y + h0, z + d * r0), new(c * a.X, a.Y, d * a.X), On(r0, c, d, k, run), Deep == null ? m : m with { Glow = Deep(h0) }); V(new(x + c * r1, y + h1, z + d * r1), new(c * b.X, b.Y, d * b.X), On(r1, c, d, k, run + len), Deep == null ? m : m with { Glow = Deep(h1) }); } run += len; lay = -1;
            for (int k = 0; k < seg; k++) { int t = from + k * 2; if (r0 > 0) F(t, t + 2, t + 1); if (r1 > 0) F(t + 1, t + 2, t + 3); }
        }
    }
    /// how much is in it, and back to that: what was put in since is out again, though the dice stay thrown
    public int Depth => was.Count; public IEnumerable<Vector3> Since((int p, int i) m) { for (int i = m.p; i < P.Count; i++) yield return P[i]; }
    public (int p, int i) Mark => (P.Count, I.Count); public void Undo((int p, int i) m) { int n = P.Count - m.p; P.RemoveRange(m.p, n); N.RemoveRange(m.p, n); T.RemoveRange(m.p, n); C.RemoveRange(m.p, n); K.RemoveRange(m.p, n); I.RemoveRange(m.i, I.Count - m.i); }
    /// something made elsewhere: eight figures to a corner (where, which way it looks, where on the picture)
    public void Model(float[] v, int[] f, M m) { Part(); float s = global::Photo.Size(global::Photo.Of(m)); int from = P.Count; for (int i = 0; i < v.Length; i += 8) V(new(v[i], v[i + 1], v[i + 2]), new(v[i + 3], v[i + 4], v[i + 5]), new(v[i + 6] / s, v[i + 7] / s), m); for (int i = 0; i < f.Length; i += 3) F(from + f[i], from + f[i + 1], from + f[i + 2]); }
    /// a round picture, that fills its square of the sheet. u, v: right and up on it. rings: how far out, and how far it stands up there (told which way round)
    public void Round(Vector3 o, Vector3 u, Vector3 v, Rect2 art, float whole, int seg, M m, params (float r, Func<float, float> up)[] rings)
    {
        var n = u.Cross(v); int from = P.Count; var mid = art.GetCenter(); V(o + n * rings[0].up(0), n, mid, m); foreach (var (r, up) in rings) for (int k = 0; k < seg; k++) { float a = k * MathF.Tau / seg, c = MathF.Cos(a), d = MathF.Sin(a); V(o + (u * c + v * d) * r + n * up(a), n, mid + new Vector2(c * art.Size.X, -d * art.Size.Y) * r / whole / 2, m); }
        for (int k = 0; k < seg; k++) { int j = (k + 1) % seg; F(from, from + 1 + k, from + 1 + j); for (int i = 1; i < rings.Length; i++) { int a = from + 1 + (i - 1) * seg, b = a + seg; F(a + k, b + k, b + j); F(a + k, b + j, a + j); } }
    }
    public void Post(float x, float y, float z, float r0, float r1, float h, M m, int seg = 10) => Turned(x, y, z, m, seg, 0, 0, r0, 0, r1, h, 0, h);
    public void Ball(float x, float y, float z, float r, M m, int seg = 10) { int e = r > 1.9f ? 12 : 6; if (r > 1.9f) seg = Math.Max(seg, 22); var p = new float[e * 2 + 2]; for (int i = 0; i <= e; i++) { float a = -MathF.PI / 2 + i * MathF.PI / e; p[i * 2] = i == 0 || i == e ? 0 : MathF.Cos(a) * r; p[i * 2 + 1] = MathF.Sin(a) * r; } Turned(x, y, z, m, seg, p); }
    /// a pipe bent through these places
    public void Pipe(float r, M m, int seg, params Vector3[] at)
    {
        Part(); float s = Sz(m), run = 0, ou = Photo ? this.q.NextSingle() : 0, ov = Photo ? this.q.NextSingle() : 0; Vector3 side = default; int from = P.Count; for (int i = 0; i < at.Length; i++) { var d = ((i + 1 < at.Length ? at[i + 1] : at[i]) - (i > 0 ? at[i - 1] : at[i])).Normalized(); if (i == 0) side = d.Cross(Math.Abs(d.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized(); else side = (side - d * side.Dot(d)).Normalized(); var up = d.Cross(side); if (i > 0) run += at[i].DistanceTo(at[i - 1]); for (int k = 0; k <= seg; k++) { float q = k * MathF.Tau / seg; var o = side * MathF.Cos(q) + up * MathF.Sin(q); V(at[i] + o * r, o, new(run / s + ou, k * MathF.Tau * r / seg / s + ov), m); } }
        for (int i = 0; i + 1 < at.Length; i++) for (int k = 0; k < seg; k++) { int q = from + i * (seg + 1) + k; F(q, q + 1, q + seg + 1); F(q + 1, q + seg + 2, q + seg + 1); }
    }
    /// something flat with a picture on it, its middle at x, y, z, looking along turn (0: east). art: where on the sheet
    public void Card(float x, float y, float z, float w, float h, float turn, Rect2 art, float glow = 0, float gloss = .15f, int what = 4, float lean = 0, Color? c = null) { var n = new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn)); var u = new Vector3(n.Z, 0, -n.X) * w / 2; var v = Vector3.Up * h / 2; if (lean != 0) { v = v.Rotated(u.Normalized(), lean); n = n.Rotated(u.Normalized(), lean); } var o = new Vector3(x, y, z); var a = art.Position; var b = art.End; Quad(o - u - v, o + u - v, o + u + v, o - u + v, n, new M(0, c ?? Colors.White, gloss, glow, what), new(a.X, b.Y), new(b.X, b.Y), new(b.X, a.Y), new(a.X, a.Y)); }
    /// paper round something turned: r out, from h0 up to h1, that far round, the middle of it looking along turn
    public void Wrap(float x, float y, float z, float r, float h0, float h1, float turn, float round, Rect2 art, float gloss = .05f) { int n = Math.Max(6, (int)(round * 7)), from = P.Count; var m = new M(0, Colors.White, gloss, 0, 4); for (int i = 0; i <= n; i++) { float a = turn + (.5f - (float)i / n) * round, c = MathF.Cos(a), d = MathF.Sin(a), u = Mathf.Lerp(art.Position.X, art.End.X, (float)i / n); V(new(x + c * r, y + h0, z + d * r), new(c, 0, d), new(u, art.End.Y), m); V(new(x + c * r, y + h1, z + d * r), new(c, 0, d), new(u, art.Position.Y), m); } for (int i = 0; i < n; i++) { int q = from + i * 2; F(q, q + 2, q + 1); F(q + 1, q + 2, q + 3); } }
    /// how much a turned thing shines (or how thick it is) by how high up it: set for one, and put back
    public Func<float, float> Deep;
    /// the same lying down, its top towards turn
    public void Lying(float x, float y, float z, float w, float h, float turn, Rect2 art, float glow = 0, float gloss = .2f, int what = 4) { var v = new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn)) * h / 2; var u = new Vector3(-v.Z, 0, v.X).Normalized() * w / 2; var o = new Vector3(x, y, z); var a = art.Position; var b = art.End; Quad(o - u - v, o + u - v, o + u + v, o - u + v, Vector3.Up, new M(0, Colors.White, gloss, glow, what), new(a.X, b.Y), new(b.X, b.Y), new(b.X, a.Y), new(a.X, a.Y)); }
    /// a pane with something of the shader's own on it (daylight, a match, a fire)
    public void Pane(float x, float y, float z, float w, float h, float turn, int what, Color c, float glow) { Card(x, y, z, w, h, turn, new Rect2(0, 0, 1, 1), glow, .3f, what, 0, c); }

    byte[] packed; Vector3[] pa, na; Vector2[] ta; Color[] ka; int[] ia;
    /// the slow half of Mesh(), for whatever thread there is
    public Kit Ready() { if (packed != null) return this; pa = P.ToArray(); na = N.ToArray(); ta = T.ToArray(); ka = K.ToArray(); ia = I.ToArray(); var b = new byte[P.Count * 8]; for (int i = 0; i < P.Count; i++) { var c = C[i]; BitConverter.TryWriteBytes(b.AsSpan(i * 8), (Half)c.R); BitConverter.TryWriteBytes(b.AsSpan(i * 8 + 2), (Half)c.G); BitConverter.TryWriteBytes(b.AsSpan(i * 8 + 4), (Half)c.B); BitConverter.TryWriteBytes(b.AsSpan(i * 8 + 6), (Half)c.A); } packed = b; return this; }
    /// its shapes are on the card: let go of them here
    public void Drop() { foreach (var l in new[] { P, N }) { l.Clear(); l.TrimExcess(); } T.Clear(); T.TrimExcess(); foreach (var l in new[] { C, K }) { l.Clear(); l.TrimExcess(); } I.Clear(); I.TrimExcess(); }
    public ArrayMesh Mesh()
    {
        Ready(); var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = pa; a[(int)Godot.Mesh.ArrayType.Normal] = na; a[(int)Godot.Mesh.ArrayType.TexUV] = ta; a[(int)Godot.Mesh.ArrayType.Color] = ka; a[(int)Godot.Mesh.ArrayType.Index] = ia;
        var b = packed; a[(int)Godot.Mesh.ArrayType.Custom0] = b;
        var m = new ArrayMesh(); m.Give(Godot.Mesh.PrimitiveType.Triangles, a, null, null, (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaHalf << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift)); GC.KeepAlive(b); GC.KeepAlive(pa); GC.KeepAlive(na); GC.KeepAlive(ta); GC.KeepAlive(ka); GC.KeepAlive(ia); packed = null; pa = na = null; ta = null; ka = null; ia = null; return m;
    }
}
