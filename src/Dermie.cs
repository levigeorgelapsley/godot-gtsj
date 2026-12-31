using Godot;
using System;
using Inn = Room; // (Main has a Room() of its own)

/// Dermie's, in St Johnston: Dezzie's son's house, the green one in the terrace with the board fence before it. What's inside is in DermieRoom.cs, and what he wants done is "jailbreak" in JobList.cs.
/// It isn't a shop front like the others (RoomFront.cs): it goes over the whole of the middle house that's drawn there, up to the gutter. That house is 103 wide and 74 to the gutter, with a glass porch 8.5 out to the one side, which the big window here goes round
public partial class Main
{
    /// the fence stands so far out from the wall, with a way in through it before the door
    const double FenceOut = 21, GateHalf = 11;
    static readonly (double u0, double u1)[] DermieBoards = { (-51, -14 - GateHalf), (-14 + GateHalf, 51) };
    static (double x, double y) OffWall(Wall w, double v, double u) => (w.X + Math.Cos(w.A) * v - Math.Sin(w.A) * u, w.Y + Math.Sin(w.A) * v + Math.Cos(w.A) * u);

    /// what he can't walk through: the fence, its two ends, and the big window
    void DermieFence(Wall w)
    {
        void Put(double v, double u, double wide, double along, bool low) { var (x, y) = OffWall(w, v, u); feel.Add(new Feel.Box(x, y, wide, along, w.A) { Low = low }); }
        foreach (var (a, b) in DermieBoards) Put(FenceOut, (a + b) / 2, 1, b - a, true); foreach (int s in new[] { -1, 1 }) Put(FenceOut / 2, s * 51, FenceOut, 1, true); Put(4.4, 35, 8.8, 29, false);
    }

    // x comes out to the street, z goes along the wall (up the street is more), 0 is the ground at the door
    static void DermieFront(Kit k, float dz, float deep, int no)
    {
        const float H = 73.4f, h2 = 51.4f; var green = Kit.Of(Stuff.Plaster, "9dac96", .08f); var foot = Kit.Of(Stuff.Plaster, "6d866c", .1f); var trim = Kit.Of(Stuff.Paint, "7c937a", .3f); var white = Kit.Of(Stuff.Paint, "eeeee8", .5f); var dark = Kit.Of(Stuff.Paint, "2c3230", .6f);
        k.Box(.6f, -deep, 0, 2.2f, H + deep, h2 * 2, green, 0, .1f); k.Box(1, -deep, 0, 2.4f, deep + 5, h2 * 2 + .2f, foot, 0, .2f); k.Box(1.3f, H - 1.4f, 0, 3, 1.4f, h2 * 2, trim, 0, .2f);
        void Window(float x, float z, float y, float w, float h, int s) { k.Card(x + .1f, y + h / 2, z, w, h, 0, Art.Glimpse("home", no * 5 + s), 1.3f, .8f, 6); foreach (int e in new[] { -1, 1 }) k.Box(x + .5f, y, z + e * (w / 2 + .4f), 1.3f, h, 1.2f, white, 0, .2f); k.Box(x + .5f, y + h - .4f, z, 1.3f, 1.2f, w + 2, white, 0, .2f); k.Box(x + .5f, y - .6f, z, 1.3f, 1.2f, w + 2, white, 0, .2f); if (w > 10) k.Box(x + .45f, y, z - w * .12f, 1.1f, h, 1, white, 0, .2f); k.Box(x + 1.1f, y - 2, z, 3, 1.5f, w + 4, trim, 0, .3f); }
        Window(1.7f, 26, 47, 18, 17, 0); Window(1.7f, -26, 47, 18, 17, 1); Window(1.7f, dz - 24, 14, 6, 16, 2);
        // the big window, out over where the porch is, with a flat lid on it
        k.Box(4.4f, -deep, 35, 8.8f, 43.4f + deep, 29, green, 0, .2f); k.Box(4.6f, -deep, 35, 9, deep + 5, 29.4f, foot, 0, .2f); k.Box(4.9f, 43.4f, 35, 10.6f, 1.4f, 31, trim, 0, .3f); Window(8.8f, 35, 14, 23, 19, 3); for (int i = 0; i < 5; i++) k.Ball(10.2f, 14.6f, 27 + i * 4, .8f + i % 2 * .3f, Kit.Of(Stuff.Stone, i % 2 == 0 ? "d8c8a8" : "b87a5a", .2f), 7);
        // the door, dark glass down the side of it, a step, and the lid over it
        k.Box(3.6f, -deep, dz + 6, 7, deep + 1.4f, 40, Kit.Of(Stuff.Stone, "a49a88", .15f), 0, .4f); k.Box(5, 1.4f, dz, 4, .3f, 13, Kit.Of(Stuff.Cloth, "3a3026", .05f)); k.Box(2, 1.4f, dz, 1.2f, 31, 16, white, 0, .3f); foreach (int e in new[] { -1, 1 }) k.Box(2.3f, 1.4f, dz + e * 8.6f, 1.6f, 32, 1.4f, white, 0, .3f); k.Card(2.75f, 23.4f, dz, 7, 12, 0, Art.Glimpse("home", no * 5 + 4), 1.7f, .8f, 6); foreach (float y in new[] { 4f, 8.6f }) k.Box(2.7f, y, dz, .4f, 3.4f, 10, white, 0, .2f); k.Box(3, 13.6f, dz, .8f, 1.6f, 6, Inn.Brass); k.Box(3, 16, dz - 5.8f, 1, 2.6f, .9f, Inn.Brass);
        k.Box(2, 1.4f, dz + 12.4f, 1, 31, 6, dark, 0, .2f); k.Box(5, 35.6f, dz - 9, 10, 1.5f, 40, trim, 0, .3f); k.Box(2.1f, 21, dz - 14.4f, 1.6f, 4.4f, 3.6f, dark, 0, .4f);
        k.Card(1.9f, 29.4f, dz - 14.4f, 10, 4.4f, 0, Art.Words("dermies", 220, 96, "2c4a30", "e8e4d0", ("DERMIE'S", .44f, "f4f0dc", 's'), ("chap hard", .24f, "c8d8b8", 'h')), .6f, .3f, 6);
        // an oul' cartwheel on the wall
        { var m = Kit.Of(Stuff.Wood, "7a8a72", .3f); const int n = 18; var ring = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float a = i * MathF.Tau / n; ring[i] = new(2.5f, 28 + MathF.Sin(a) * 5, 11 + MathF.Cos(a) * 5); } k.Pipe(.5f, m, 5, ring); for (int i = 0; i < 4; i++) { float a = i * MathF.PI / 4; var o = new Vector3(0, MathF.Sin(a) * 4.8f, MathF.Cos(a) * 4.8f); var c = new Vector3(2.5f, 28, 11); k.Pipe(.3f, m, 4, c - o, c + o); } k.Ball(2.7f, 28, 11, 1, m, 8); }
    }

    /// the wee garden: grass, the path, roses, the fence, and the ladder that never got put away
    void DermieGarden(Kit k, Wall w, double gd)
    {
        float H(float v, float u) { var (x, y) = OffWall(w, v, u); return (float)(feel.Ground(x, y) - gd); } var r = new Random(7); var lawn = Kit.Of(Stuff.Carpet, "4f7a38", .03f); var slab = Kit.Of(Stuff.Flags, "a8a294", .12f); float dz = (float)w.Dz, gate = (float)GateHalf, F = (float)FenceOut;
        void Laid(float v0, float v1, float u0, float u1, Kit.M m, float up) { int n = Math.Max(1, (int)((u1 - u0) / 9)), q = Math.Max(1, (int)((v1 - v0) / 5)); for (int i = 0; i < n; i++) for (int j = 0; j < q; j++) { Vector3 P(int a, int b) { float v = v0 + (v1 - v0) * a / q, u = u0 + (u1 - u0) * b / n; return new(v, H(v, u) + up, u); } var a0 = P(j, i); var b0 = P(j + 1, i); var c0 = P(j + 1, i + 1); var d0 = P(j, i + 1); Vector2 T(Vector3 p) => new(p.X / 42, p.Z / 42); k.Quad(a0, b0, c0, d0, (d0 - a0).Cross(b0 - a0).Normalized(), m, T(a0), T(b0), T(c0), T(d0)); } }
        Laid(1, F, dz + gate, 51, lawn, .5f); Laid(1, F, -51, dz - gate, lawn, .5f); Laid(6, F + 3, dz - gate, dz + gate, slab, .6f);
        for (float u = -44; u <= 44; u += 14) { var (ax, ay) = OffWall(w, 3, u); var (bx, by) = OffWall(w, F, u); feel.Flag(ax, ay, bx, by, 14); }   // (nothing grows up through it)
        // roses
        foreach (var (v, u) in new[] { (11f, 4f), (5f, 17f), (13f, 46f), (6f, -46f) }) { float g = H(v, u); for (int i = 0; i < 7; i++) { float a = r.NextSingle() * 6.28f, o = r.NextSingle() * 2.6f, h = 7 + r.NextSingle() * 8; var top = new Vector3(v + MathF.Cos(a) * o, g + h, u + MathF.Sin(a) * o); k.Pipe(.18f, Kit.Of(0, "3a5a2a", .1f), 4, new(v, g, u), new((v + top.X) / 2, g + h * .5f, (u + top.Z) / 2 + .4f), top); k.Ball(top.X, top.Y - 1.6f, top.Z, 1.4f, Kit.Of(0, "2f6a2a", .15f), 6); if (i % 2 == 0) k.Ball(top.X, top.Y, top.Z, .8f, Kit.Of(0, i % 4 == 0 ? "e87a9a" : "d8405a", .25f), 6); } }
        // the boards of the fence, no two the one height, on two rails with posts behind
        Kit.M Board() => Kit.Of(Stuff.Wood, r.Next(3) switch { 0 => "6f8f6a", 1 => "7a9a74", _ => "668660" }, .15f); void Run(bool along, float at, float a, float b) { float n = MathF.Max(1, MathF.Round((b - a) / 3.1f)), st = (b - a) / n; for (int i = 0; i < n; i++) { float q = a + (i + .5f) * st, v = along ? at : q, u = along ? q : at, h = 12 + r.NextSingle() * 1.4f; k.Box(v, H(v, u) - 1, u, along ? .7f : st - .35f, h + 1, along ? st - .35f : .7f, Board(), 0, .12f); } float m = (a + b) / 2, l = b - a; foreach (float y in new[] { 3f, 9 }) k.Box(along ? at - .8f : m, H(along ? at : m, along ? m : at) + y, along ? m : at, along ? .8f : l, 1.2f, along ? l : .8f, Board(), 0, .1f); foreach (float e in new[] { a + .8f, b - .8f }) { float v = along ? at - 1 : e, u = along ? e : at; k.Box(v, H(v, u) - 1, u, 1.6f, 14.6f, 1.6f, Board(), 0, .2f); } }
        foreach (var (a, b) in DermieBoards) Run(true, F, (float)a, (float)b); foreach (int s in new[] { -1, 1 }) Run(false, s * 51, 2, F - 1);
        { var tin = Kit.Of(Stuff.Metal, "c4c9ce", .6f); float g = H(F + 2, 24); foreach (float y in new[] { .8f, 6 }) k.Box(F + 1.8f, g + y, 24, .8f, 1, 40, tin, 0, .2f); for (int i = 0; i < 11; i++) k.Box(F + 1.8f, g + 1.6f, 5.5f + i * 3.7f, .6f, 4.6f, .7f, tin, 0, .1f); }
    }
}
