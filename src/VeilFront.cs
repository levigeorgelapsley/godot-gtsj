using Godot;
using System;
using Inn = Room;

/// Outside of Veil's, at Lismonaghan: a house like the rest of them in the estate, only for the state of it. No shop front (RoomFront.cs): a door, a window with the curtains shut, and what the bin men wouldn't take
public partial class Main
{
    const float VeilWin = 10.5f, VeilBin = -37;
    /// what he can't walk through out there
    void VeilYard(Wall w) { void Put(double v, double u, double wide, double along, bool low) { var (x, y) = OffWall(w, v, u); feel.Add(new Feel.Box(x, y, wide, along, w.A) { Low = low }); } Put(7.5, VeilBin, 9, 9, true); Put(6.5, 36, 9, 13, true); }

    // x comes out to the street, z goes along the wall, 0 is the ground at the door
    void VeilFront(Kit k, Wall w, double gd, float deep)
    {
        float dz = (float)w.Dz; float H(float v, float u) { var (x, y) = OffWall(w, v, u); return (float)(feel.Ground(x, y) - gd); } var r = new Random(36); var frame = Kit.Of(Stuff.Paint, "cfcbbb", .3f); var door = Kit.Of(Stuff.Paint, "54403a", .25f); var stone = Kit.Of(Stuff.Stone, "8f897c", .1f);
        // the step and the door: it was red. Letters he hasn't lifted are sticking out of it
        k.Box(5, -deep, dz, 10, deep + 1.3f, 19, stone, 0, .4f); k.Box(5.6f, 1.3f, dz + .5f, 6, .35f, 12, Kit.Of(Stuff.Cloth, "4a4034", .04f), .06f); k.Box(.9f, 1.3f, dz, 1.8f, 31.6f, 15.4f, door, 0, .3f); foreach (int e in new[] { -1, 1 }) k.Box(1.2f, 1.3f, dz + e * 8.3f, 2.4f, 33, 1.5f, frame, 0, .25f); k.Box(1.2f, 32.9f, dz, 2.4f, 1.5f, 18.1f, frame, 0, .25f);
        foreach (float y in new[] { 4f, 12.4f }) k.Box(1.7f, y, dz, .5f, 7, 10.6f, Kit.Of(Stuff.Paint, "4a3833", .25f), 0, .2f); k.Card(1.95f, 27.2f, dz, 10, 6, 0, Art.Glimpse("home", 1), .25f, .8f, 6); for (int i = 0; i < 9; i++) k.Box(1.84f, 2 + r.NextSingle() * 26, dz - 7 + r.NextSingle() * 14, .12f, .8f + r.NextSingle() * 2.4f, .4f + r.NextSingle() * 1.1f, Kit.Of(Stuff.Wood, i % 2 == 0 ? "a8937a" : "8a2e28", .1f), 0, .03f);
        k.Box(2.1f, 20.7f, dz, .7f, 1.9f, 6.4f, Inn.Steel); for (int i = 0; i < 5; i++) { k.Tip(3.3f, 21 + i * .28f, dz - 2 + i * .9f, Vector3.Back, -.35f + i * .1f); k.Box(0, 0, 0, 3, .14f, 3.4f, Kit.Of(0, i % 2 == 0 ? "efe8d4" : "d8b8a8", .1f), 0, .03f); k.Back(); } k.Box(2.4f, 17, dz + 6.2f, 1.2f, 2.2f, .9f, Inn.Steel);
        k.Card(2.02f, 15.4f, dz, 9.4f, 5.6f, 0, Art.Words("veil door", 170, 100, "b89468", null, ("NOT IN", .34f, "2a2018", 'h'), ("leave the cans", .20f, "2a2018", 'h')), .12f, .05f);
        // the window: curtains shut, and the telly going behind them. One pane's a pizza box
        { const float W = 36, T = 26, Y = 15; var cloth = Kit.Of(Stuff.Cloth, "54424e", .04f); k.Box(.35f, Y, VeilWin, .7f, T, W, Kit.Of(0, "15141a", .5f)); int n = 25; for (int i = 0; i < n; i++) { float z = VeilWin - W / 2 + (i + .5f) * W / n; if (i == 10) { k.Box(.8f, Y, z, .3f, T, .9f, Kit.Of(0, "8ab4ff", .2f, .9f)); continue; } k.Turned(.55f, Y, z, i % 4 == 0 ? cloth with { C = cloth.C * .75f } : cloth, 7, .85f, 0, .75f, T); }
          foreach (int e in new[] { -1, 1 }) k.Box(1, Y, VeilWin + e * (W / 2 + .5f), 2.2f, T, 1.5f, frame, 0, .25f); foreach (float y in new[] { Y - .9f, Y + T - .4f }) k.Box(1, y, VeilWin, 2.2f, 1.4f, W + 2.5f, frame, 0, .25f); k.Box(1.1f, Y, VeilWin + 5, 1.8f, T, 1.1f, frame, 0, .2f); k.Box(1.1f, Y + 13.6f, VeilWin + 11.6f, 1.8f, 1, 12.4f, frame, 0, .2f); k.Box(1.6f, Y - 2.4f, VeilWin, 4, 1.6f, W + 5, stone, 0, .3f);
          k.Box(1.55f, Y + .5f, VeilWin + 11.6f, .5f, 13, 12, Kit.Of(Stuff.Cloth, "b08a5c", .04f), 0, .05f); k.Card(1.84f, Y + 6.4f, VeilWin + 11.6f, 8.4f, 8.4f, 0, Inn.PizzaArt, .1f, .05f); for (int i = 0; i < 8; i++) Inn.CanOn(k, 2.4f, Y - .8f, VeilWin - 16.5f + i * 1.9f + r.NextSingle() * .3f, r.NextSingle() * 6, i == 5 ? 2 : 0, i % 3 == 0); }
        // a dish that's let go, hanging by its wire
        k.Box(1.2f, 44, -33, 2.4f, 3, 2, Inn.Iron); k.Pipe(.14f, Inn.Iron, 4, new(1.6f, 45, -33), new(2.2f, 38, -31.6f), new(3, 33.5f, -32.4f)); k.Tip(2.4f, 30, -32.4f, new Vector3(0, .3f, 1), -1.1f); k.Turned(0, 0, 0, Kit.Of(Stuff.Metal, "8f9296", .4f), 16, 0, 0, 3.2f, .5f, 4.6f, 1.5f, 4.6f, 1.7f, 3.1f, .8f, 0, .3f); k.Back();
        // the wheelie bin, with its lid up on a heap of them, and the bags beside
        { float g = H(7.5f, VeilBin); k.Put(7.5f, g, VeilBin, .2f); var b = Kit.Of(Stuff.Paint, "26382c", .35f); k.Box(0, .9f, 0, 7.4f, 13.6f, 7.4f, b, 0, .6f); k.Box(0, 14, 0, 8.4f, 1, 8.4f, b, 0, .4f); foreach (int e in new[] { -1, 1 }) { k.Tip(-3, 1.3f, e * 3.4f, Vector3.Right, Mathf.Pi / 2); k.Turned(0, -.5f, 0, Inn.Black, 12, 0, 0, 1.4f, 0, 1.4f, 1, 0, 1); k.Back(); } k.Tip(-4, 15, 0, Vector3.Back, -.75f + 1.5f); k.Box(0, 0, 0, .7f, 9, 8.6f, b, 0, .3f); k.Back(); for (int i = 0; i < 26; i++) { float a = i * 2.4f, q = MathF.Sqrt(i / 26f) * 3.2f; Inn.CanOn(k, MathF.Cos(a) * q, 14.6f + (3.2f - q) * .8f, MathF.Sin(a) * q, a * 3, i % 4, i % 4 == 1); } k.Back(); }
        foreach (var (v, u, s) in new[] { (6.5f, 34.5f, 4.6f), (7, 40, 3.9f), (11.5f, 36.4f, 3.5f), (12.5f, VeilBin + 5, 3.6f) }) { float g = H(v, u); var b = Kit.Of(Stuff.Leather, "18191b", .8f); k.Turned(v, g - .2f, u, b, 11, s * .8f, 0, s, s * .5f, s * .92f, s, s * .5f, s * 1.45f, .5f, s * 1.75f, 1.1f, s * 2.05f); k.Ball(v + s * .5f, g + s * .6f, u + s * .4f, s * .55f, b, 8); }
        for (int i = 0; i < 46; i++) { float v = 1.5f + r.NextSingle() * r.NextSingle() * 22, u = -40 + r.NextSingle() * 84; if (Math.Abs(u - dz) < 7 && v > 3) continue; if (Math.Abs(u - dz) < 10 && v < 10.5f) { Inn.CanOn(k, 1.6f + r.NextSingle() * 2.6f, 1.3f, dz + (r.Next(2) * 2 - 1) * (7.4f + r.NextSingle() * 1.5f), i, r.Next(4), i % 4 == 0); continue; } Inn.CanOn(k, v, H(v, u) + .1f, u, i * 1.7f, r.Next(4), i % 4 == 0); }
        // (the path's trod bare; the rest of it he never cut)
        for (float u = -42; u <= 42; u += 12) { var (ax, ay) = OffWall(w, 2, u); var (bx, by) = OffWall(w, 13, u); feel.Flag(ax, ay, bx, by, 12); } { var (ax, ay) = OffWall(w, 2, dz); var (bx, by) = OffWall(w, 30, dz); feel.Flag(ax, ay, bx, by, 14); }
    }
}
