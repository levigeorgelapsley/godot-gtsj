using Godot;
using System;
using System.Collections.Generic;
using static Kit;
using System.Threading.Tasks;
using Inn = Room;

/// Svetlanas in Letterkenny: a brothel, and a dismal one. Svetlana has the counter, and hers are all from Niš and thereabouts. No stage and no singer: a strip light going, lino, plastic chairs along a wall, a stove, a wireless, coffee, rakija, three doors with numbers on them, and bother now and then.
/// What goes on behind the doors is never seen, only that it's as sad as the rest. Everybody in it is a grown man or woman, and it and all of them are made up. (In the code and the saved games it's still "club": it was the Velvet Turnip till 1 January 2027)
public partial class Room
{
    void Club()
    {
        Wood = Of(Stuff.Wood, "5c4630", .25f); Trim = Of(Stuff.Paint, "6a6250", .25f); Hide = Of(Stuff.Paint, "b9b6a8", .3f); Floor = Of(Stuff.Lino, "84806a", .25f); Wall = Of(Stuff.Paper, "8f8868", .05f); Dado = Of(Stuff.Paint, "5d6a5c", .3f); Ceil = Of(Stuff.Ceiling, "a39a78", .05f); Sky = new(.125f, .135f, .115f); Ground = new(.055f, .055f, .045f); Pale = .1f; Shell(170, 130, 44, 40);
        M plastic = Of(Stuff.Paint, "c9c6b8", .35f), damp = Of(Stuff.Plaster, "5a4c2e", .05f), damp2 = Of(Stuff.Plaster, "7a6c48", .05f), ply = Of(Stuff.Wood, "7a5a3a", .2f), red = Of(0, "8a1f1c", .3f), cloth = Of(Stuff.Cloth, "8f9088", .05f), lace = Of(Stuff.Cloth, "d6d0bc", .05f), enamel = Of(Stuff.Paint, "d2d2c6", .5f);
        // damp: on the ceiling, and down one corner. It has the shape of somewhere
        foreach (var (x, z, r) in new[] { (-8f, -22f, 9f), (1f, -17f, 7f), (8f, -12f, 5.4f), (-14f, -30f, 5f), (58f, 40f, 8f), (64f, 34f, 5f) }) { K.Turned(x, H - .12f, z, damp, 18, r, 0, 0, 0); K.Turned(x, H - .08f, z, damp2, 18, r + 1.6f, 0, 0, 0); }
        // and a bucket under the worst of it
        K.Turned(-4, 0, -20, Of(Stuff.Metal, "5a6a7a", .4f), 14, 0, 0, 3, 0, 4, 8, 3.7f, 8, 3.3f, 3, 0, 3); K.Turned(-4, 5, -20, Of(0, "4a4a3a", .95f), 12, 3.4f, 0, 0, 0); K.Pipe(.18f, Iron, 6, new(-8, 8, -20), new(-6.6f, 3, -24), new(-1.4f, 3, -24), new(0, 8, -20)); Solid(-4, -20, 7, 7, 8);
        // the counter: chipboard, oilcloth, a wireless, a price list, and Svetlana behind it
        Counter(-58, -4, 46, 0, ply, Of(Stuff.Lino, "9a3a34", .45f), 17); Spot("staff", -71, -8); Spot("staff2", -71, 8); Spot("till", -66, 12); Does(-49, -4, "ask at the counter", "bar", 22); Mark(-44, -30, MathF.PI); Till(-59, 17, 12, 0);
        K.Box(-59, 17, -18, 4, 6.4f, 11, Of(Stuff.Wood, "4a2e1a", .4f), .1f, .4f); K.Box(-56.9f, 18.2f, -20, .3f, 4, 5.4f, Of(Stuff.Cloth, "6a5a3a", .05f), .1f); K.Card(-56.6f, 21, -15, 4, 2, 0, Art.Words("radio nis", 120, 60, "c8a860", null, ("РАДИО НИШ", .5f, "3a1a10", 'b')), .9f); K.Pipe(.12f, Steel, 4, new(-59, 23, -22), new(-60, 34, -27)); K.Box(-59, 23.4f, -18, 5, .12f, 9, lace, .1f);
        foreach (var (z, c) in new[] { (-8f, "d8d4c4"), (-3.4f, "c8c4b0") }) { K.Turned(-55.4f, 17, z, Of(0, c, .5f), 12, 0, 0, 1.7f, 0, 2.1f, .3f, 0, .3f); K.Turned(-55.4f, 17.3f, z, Of(0, c, .5f), 10, .7f, 0, 1.1f, 1.5f, .9f, 1.5f, 0, 1.2f); K.Turned(-55.4f, 18.4f, z, Of(0, "1a0e08", .8f), 8, .9f, 0, 0, 0); } K.Turned(-55, 17, 2, Of(0, "6a6a5a", .6f), 12, 0, 0, 2, 0, 2.3f, 1, 2, 1, 1.8f, .4f, 0, .4f); for (int i = 0; i < 11; i++) K.Box(-55 + Rn(-1.3f, 1.3f), 17.6f + i * .07f, 2 + Rn(-1.3f, 1.3f), 1.3f, .3f, .3f, Of(0, i % 3 == 0 ? "c89050" : "d8d4c8", .1f), Rn(0, 3));
        // behind her: jars of ajvar nobody opens, bottles with no name on them, the ring with the coffee pot on it
        On('w', -4); foreach (float y in new[] { 20f, 28f, 36f }) { K.Box(2.6f, y, 0, 5.2f, .7f, 40, ply); } for (int i = 0; i < 9; i++) { float z = -18 + i * 2.7f; K.Turned(2.6f, 20.7f, z, Of(0, i % 4 == 3 ? "5a6a2a" : "9a2c14", .8f), 9, 0, 0, 1, 0, 1.1f, .4f, 1.1f, 2.6f, .8f, 3, 0, 3); K.Turned(2.6f, 23.6f, z, Of(Stuff.Cloth, i % 2 == 0 ? "b8b0a0" : "a83a34", .1f), 9, 1.2f, 0, 1.1f, .7f, 0, .8f); }
        for (int i = 0; i < 8; i++) { float z = -18 + i * 3.1f; K.Turned(2.6f, 28.7f, z, Of(0, i % 3 == 0 ? "c8b070" : "c4ccc4", .9f), 9, 0, 0, 1.1f, 0, 1.1f, 3.6f, .4f, 4.8f, .4f, 6, 0, 6); K.Turned(2.6f, 34.5f, z, Of(0, "8a7a5a", .1f), 7, .5f, 0, .5f, .9f, 0, .9f); } for (int i = 0; i < 6; i++) K.Box(2.6f, 36.7f, -17 + i * 3.4f, 2.4f, 4, 2.7f, Of(0, i % 2 == 0 ? "6a1a1a" : "3a2a1a", .3f), Rn(-.1f, .1f));
        foreach (float z in new[] { 11f, 16f }) K.Turned(2.8f, 20.7f, z, Of(Stuff.Metal, "8a5a30", .7f), 10, 0, 0, 1.5f, 0, 1.6f, .6f, 1, 2.4f, 1.3f, 3, 0, 2.8f); K.Pipe(.2f, Iron, 5, new(4, 23, 11), new(8, 24.6f, 11)); Off();
        // what hangs over it: the saint of the house with his wee red lamp, the flag, and what it all costs
        On('w', -36, 33); K.Box(.5f, -6.4f, 0, 1, 12.8f, 10, Of(Stuff.Wood, "6a4a1a", .5f)); K.Card(1.1f, 0, 0, 8.6f, 11.4f, 0, Ikona(), .15f); K.Box(2.2f, -9.4f, 0, 4, .6f, 8, ply); K.Turned(2.6f, -8.8f, 0, Of(0, "c01a14", .8f, 1.6f), 10, 0, 0, .8f, 0, 1.1f, 1.8f, 0, 1.8f); for (int i = 0; i < 5; i++) K.Pipe(.14f, Of(0, "6a6a3a", .1f), 4, new(1.4f, 6.4f, -3 + i), new(2.4f, 9 + i % 2, -5 + i * 1.9f)); Off();
        Notice('w', 32, 31, 24, 24, Say("svet prices", 260, 260, "cfc8ae", "6a5a3a", ("ЦЕНОВНИК", .14f, "7a1a16", 'b'), ("КАФА ......... €2", .085f, "2a2a2a", 'h'), ("РАКИЈА ....... €4", .085f, "2a2a2a", 'h'), ("СОБА ........ €80", .085f, "2a2a2a", 'h'), ("ПЕШКИР ....... €1", .085f, "2a2a2a", 'h'), ("НЕМА ВЕРЕСИЈЕ", .075f, "7a1a16", 'b'), ("no credit", .065f, "5a5a5a", 'h')), .08f);
        // three doors, and a light under the one
        for (int i = 0; i < 3; i++) { On('n', -30 + i * 32); K.Box(.6f, 0, -10.6f, 1.6f, 37, 1.6f, Trim); K.Box(.6f, 0, 10.6f, 1.6f, 37, 1.6f, Trim); K.Box(.6f, 36, 0, 1.6f, 1.6f, 22.8f, Trim); K.Box(.35f, .8f, 0, .8f, 35, 19.6f, Of(Stuff.Wood, i == 2 ? "66482e" : "725236", .2f)); K.Turned(1.6f, 16, 7.6f, Steel, 8, 0, 0, .9f, .2f, .7f, 1, 0, 1.1f); K.Card(1.2f, 27, 0, 4, 5, 0, Say("svet door " + i, 80, 100, "b8b09a", "4a4438", ((i + 1).ToString(), .7f, "2a2620", 'b')), .1f); if (i == 1) { K.Box(.9f, .1f, 0, .6f, .6f, 19, Of(0, "e8b060", .1f, 2.2f)); K.Pipe(.1f, Iron, 4, new(1, 20, -2.4f), new(1.6f, 23, 0), new(1, 20, 2.4f)); K.Card(1.3f, 18.4f, 0, 7, 3.4f, 0, Say("svet busy", 140, 68, "8a1f1c", null, ("ЗАУЗЕТО", .5f, "e0d8c8", 'b')), .1f); } Off(); }
        Does(18, -50, "ask about the rooms", "stair", 20); Notice('n', -14, 24, 9, 12, Say("svet arrow", 120, 160, "cfc8ae", null, ("СОБЕ", .24f, "2a2a2a", 'b'), ("rooms", .14f, "5a5a5a", 'h'), ("->", .2f, "7a1a16", 'b')), .05f); Radiator('n', -64, 20);
        // plastic chairs in a row, the way it is at the dentist's, and the number that's being seen to
        for (int i = 0; i < 5; i++) Chair(76, -26 + i * 10.5f, MathF.PI, true, plastic, .05f); Notice('e', -4, 29, 20, 11, Say("svet number", 240, 130, "1a1614", "3a342c", ("НА РЕДУ", .2f, "a89a7a", 'b'), ("4", .56f, "ff3a20", 'b')), .6f);
        Notice('e', 20, 29, 17, 15, Say("svet smoke", 200, 180, "cfc8ae", "8a1f1c", ("ЗАБРАЊЕНО", .16f, "8a1f1c", 'b'), ("ПУШЕЊЕ", .16f, "8a1f1c", 'b'), ("no smoking", .1f, "4a4a4a", 'h')), .05f); Notice('e', -28, 29, 15, 20, Kalendar(), .05f);
        // the telly nobody watches, with its doily and its dog; a dead plant
        K.Box(74, 0, -50, 15, 12, 18, ply, 0, .3f); K.Box(74, 12, -50, 13, 13, 17, Of(Stuff.Paint, "2a2826", .35f), 0, 1); K.Pane(67.3f, 19, -50.6f, 12, 10, MathF.PI, 2, new Color(.55f, .6f, .6f), .8f); K.Box(74, 25, -50, 12, .14f, 13, lace, .5f); K.Box(74, 25.2f, -50, 5, 2, 2.4f, Of(0, "c8b8a0", .6f), .3f, .7f); K.Ball(71.4f, 27.6f, -51, 1.2f, Of(0, "c8b8a0", .6f), 8); foreach (int s in new[] { -1, 1 }) K.Pipe(.12f, Steel, 4, new(77, 25, -50), new(79, 36, -50 + s * 8)); Solid(74, -50, 15, 18, 25); Glow(60, 20, -50, "8aa0a8", .35f, 6);
        K.Turned(75, 0, 34, Of(Stuff.Quarry, "7a5038", .2f), 12, 0, 0, 2.4f, 0, 3.2f, 5, 3.5f, 6, 3, 5, 0, 5); for (int i = 0; i < 7; i++) { float a = i * .9f; K.Pipe(.16f, Of(0, "5a4a2c", .05f), 4, new(75, 5, 34), new(75 + MathF.Cos(a) * 2, 13 + i % 3 * 2, 34 + MathF.Sin(a) * 2), new(75 + MathF.Cos(a) * 5, 10 + i % 3, 34 + MathF.Sin(a) * 5)); } Solid(75, 34, 6, 6, 14);
        // the one table, in an oilcloth, and the stove
        Table(6, 16, 20, 14, 0, Of(Stuff.Lino, "a03a34", .4f), false); foreach (var (x, z) in new[] { (2f, 14f), (9f, 18f) }) { K.Turned(x, 12.8f, z, Of(0, "d8d4c4", .5f), 10, 0, 0, .8f, 0, 1.1f, 1.6f, .9f, 1.6f, 0, 1.3f); } Bottle(6, 12.8f, 13, 7, "c4ccc4"); K.Box(3, 12.9f, 19, 4.4f, .5f, 3, Of(0, "1a1a1a", .2f), .4f); Chair(-7.4f, 16, 0, true, plastic); Chair(19.6f, 16, MathF.PI, true, plastic); Chair(6, 27, -HP, true, plastic);
        On('s', -34); K.Box(7, 2, 0, 13, 14, 20, enamel, 0, .5f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) K.Turned(7 + a * 5, 0, b * 8.4f, Iron, 6, .7f, 0, .6f, 2); K.Box(7, 16, 0, 14, 1, 21, Iron, 0, .2f); K.Box(13.6f, 4, 4, .5f, 8, 9, Of(Stuff.Paint, "b8b8aa", .5f)); K.Box(13.6f, 8.4f, -5.4f, .5f, 4, 7, Iron); K.Box(13.9f, 9.4f, -5.4f, .3f, 1.6f, 5, Of(0, "ff6a1a", .1f, 1.5f)); K.Pipe(1.5f, Iron, 10, new(4, 17, -5), new(4, 36, -5), new(-1, 38, -5)); K.Turned(8, 17, 4, Of(Stuff.Paint, "7a2a24", .5f), 14, 0, 0, 4, 0, 4.2f, 5, 4.4f, 5.2f, 0, 5.8f); K.Box(13.7f, 12.6f, 0, .4f, 2, 12, Of(Stuff.Metal, "a8a8a0", .6f)); Solid(7, 0, 14, 21, 17); Glow(20, 8, -5, "ff8a3a", .7f, 7); Off();
        // on the walls: a rug off somebody's mother, a stitched cloth, the car they came in, grandfather
        On('s', -2, 27); K.Card(.6f, 0, 0, 26, 18, 0, Kilim(), 0, .02f); Off(); Notice('s', 64, 30, 22, 14, Kuvarica(), .04f); Pic('w', 54, 32, 17, 12, Yugo(), "3a2a1a"); Portrait('e', 44, 32, 7, "ДЕДА МИЛОШ", 14); Notice('s', 21, 33, 11, 12, Say("svet draught", 150, 160, "cfc8ae", null, ("ЗАТВОРИ", .16f, "7a1a16", 'b'), ("ВРАТА!", .16f, "7a1a16", 'b'), ("ПРОМАЈА!", .16f, "7a1a16", 'b'), ("shut the door", .1f, "3a3a3a", 'h')), .05f);
        On('w', -4, 42.4f); K.Card(.5f, -1, 0, 15, .01f, 0, Zastava()); Off(); Pic('w', -52, 33, 14, 9, Zastava(), null);
        // towels, drying since Tuesday. A mattress. The mop
        K.Pipe(.14f, Iron, 4, new(-84, 34, 46), new(-48, 32.6f, 46), new(-20, 34, 63)); for (int i = 0; i < 6; i++) { float x = -79 + i * 6; K.Box(x, 21 + i % 2 * 1.4f, 46, 5, 12.4f - i % 2 * 1.4f, .5f, i % 3 == 1 ? cloth.In("8a7a74") : i % 3 == 2 ? cloth.In("74808a") : cloth, 0, .1f); }
        K.Tip(-80, 0, 60, Vector3.Back, -.14f); K.Box(0, 0, 0, 4.4f, 30, 17, Of(Stuff.Cloth, "a49c86", .05f), 0, 1.2f); K.Box(2.3f, 11, 2, .2f, 7, 6, Of(Stuff.Cloth, "8a7a54", .05f), 0, .1f); K.Back(); Solid(-79, 60, 9, 17, 30); K.Pipe(.35f, Pine, 6, new(-80, 2, 34), new(-84, 30, 33)); K.Turned(-80, 0, 34, cloth.In("6a6a62"), 9, 3, 0, 2.4f, 1.6f, .6f, 3.4f);
        // one strip light that's nearly done, one that is, and a bulb
        Strip(8, -6, 34, false, 2.1f, 15, true, "d4dcc0"); At(-40, H, 26); K.Box(0, -2, 0, 30, 2, 4.4f, White); Off(); K.Pipe(.15f, Iron, 4, new(-66, H, -6), new(-66, 36, -6)); K.Ball(-66, 35, -6, 1.1f, Of(0, "ffe0a0", .1f, 3.4f), 8); Glow(-62, 34, -4, "e8b870", 1.1f, 10);
        Mark(56, 46, MathF.PI); Mark(34, -50, HP); Mark(-20, 40, -HP); Mark(40, -20, MathF.PI); Bin(60, 56);
    }
    // ---- what's on its walls, drawn
    static Color Ink(string s) => new(s);
    /// red, blue and white, and faded
    static Rect2 Zastava() => Art.Put("svet flag", 150, 96, (p, W, H) => { int i = 0; foreach (var c in new[] { "96302c", "2c3c66", "c4beb0" }) p.DrawRect(new Rect2(0, H / 3 * i++, W, H / 3 + 1), Ink(c)); for (float x = 8; x < W; x += 22) p.DrawRect(new Rect2(x, 0, 6, H), new Color(0, 0, 0, .10f)); });
    /// a saint on gold, gone brown with the smoke
    static Rect2 Ikona() => Art.Put("svet icon", 120, 160, (p, W, H) =>
    {
        p.DrawRect(new Rect2(0, 0, W, H), Ink("8a6424")); p.DrawRect(new Rect2(6, 6, W - 12, H - 12), Ink("b08a38")); p.DrawCircle(new(W / 2, 52), 30, Ink("c8a450")); p.DrawArc(new(W / 2, 52), 30, 0, MathF.Tau, 32, Ink("6a2014"), 2); p.DrawColoredPolygon(new Vector2[] { new(18, H - 8), new(28, 92), new(48, 78), new(72, 78), new(92, 92), new(102, H - 8) }, Ink("5a1c18")); p.DrawColoredPolygon(new Vector2[] { new(46, 80), new(74, 80), new(66, H - 8), new(54, H - 8) }, Ink("c8bc98")); foreach (float y in new[] { 96f, 120 }) { p.DrawRect(new Rect2(58, y - 7, 4, 15), Ink("2a1a14")); p.DrawRect(new Rect2(53, y - 3, 14, 4), Ink("2a1a14")); }
        p.DrawCircle(new(W / 2, 50), 15, Ink("9a6a42")); p.DrawColoredPolygon(new Vector2[] { new(46, 54), new(74, 54), new(70, 72), new(60, 80), new(50, 72) }, Ink("b8b0a0")); foreach (int s in new[] { -1, 1 }) { p.DrawCircle(new(W / 2 + s * 6, 49), 2, Ink("1a100c")); p.DrawLine(new(W / 2 + s * 3, 45), new(W / 2 + s * 10, 46), Ink("3a2418"), 1.6f); } p.Text(Piece.Bold, "СВ. НИКОЛА", W / 2, 20, 12, Ink("5a1c18"), .5f);
    });
    /// a flat-woven rug, the Pirot sort: red, black, and the one pattern over and over
    static Rect2 Kilim() => Art.Put("svet kilim", 260, 180, (p, W, H) =>
    {
        p.DrawRect(new Rect2(0, 0, W, H), Ink("1e1614")); p.DrawRect(new Rect2(10, 10, W - 20, H - 20), Ink("7a221c")); void Dia(float x, float y, float r, string c) { for (float q = -r; q < r; q += 4) { float w = r - Math.Abs(q + 2); p.DrawRect(new Rect2(x - w * 1.2f, y + q, w * 2.4f, 4), Ink(c)); } }
        for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) { float x = 42 + i * 58, y = 55 + j * 70; Dia(x, y, 30, "1e1614"); Dia(x, y, 24, "b8a878"); Dia(x, y, 18, j == i % 2 ? "2c3c5a" : "3a4a2c"); Dia(x, y, 10, "7a221c"); Dia(x, y, 4, "b8a878"); } for (float x = 4; x < W; x += 14) foreach (float y in new[] { 2f, H - 8 }) p.DrawRect(new Rect2(x, y, 7, 6), Ink("b8a878")); for (float y = 14; y < H - 10; y += 14) foreach (float x in new[] { 2f, W - 8 }) p.DrawRect(new Rect2(x, y, 6, 7), Ink("b8a878"));
    });
    /// the cloth that hangs over every cooker, with a saying stitched in blue
    static Rect2 Kuvarica() => Art.Put("svet cloth", 260, 165, (p, W, H) =>
    {
        p.DrawRect(new Rect2(0, 0, W, H), Ink("cac4b0")); var b = Ink("34486e"); for (float x = 4; x < W; x += 10) foreach (float y in new[] { 5f, H - 5 }) p.DrawArc(new(x, y), 4, 0, MathF.Tau, 8, b, 1.3f); p.Text(Piece.Bold, "МОЈА КУЋА,", W / 2, 40, 23, b, .5f); p.Text(Piece.Bold, "МОЈА ТУГА", W / 2, 68, 23, b, .5f); p.Text(Piece.Plain, "my house, my sorrow", W / 2, 88, 13, b, .5f);
        float c = W / 2; p.DrawRect(new Rect2(c - 30, 104, 60, 30), b, false, 2); p.DrawLine(new(c - 36, 104), new(c, 92), b, 2); p.DrawLine(new(c + 36, 104), new(c, 92), b, 2); p.DrawRect(new Rect2(c - 6, 114, 12, 20), b, false, 2); foreach (int s in new[] { -1, 1 }) { float x = c + s * 76; p.DrawLine(new(x, 136), new(x, 104), b, 2); for (int i = 0; i < 3; i++) { p.DrawLine(new(x, 128 - i * 9), new(x - 9, 120 - i * 9), b, 2); p.DrawLine(new(x, 128 - i * 9), new(x + 9, 120 - i * 9), b, 2); } p.DrawCircle(new(x, 101), 5, Ink("8a2a26")); }
    });
    /// off a butcher, and eleven years out
    static Rect2 Kalendar() => Art.Put("svet calendar", 150, 200, (p, W, H) =>
    {
        p.DrawRect(new Rect2(0, 0, W, H), Ink("c8c2ae")); p.DrawRect(new Rect2(6, 6, W - 12, 78), Ink("6a5a4a")); p.DrawCircle(new(W / 2, 52), 22, Ink("a8806a")); p.DrawCircle(new(W / 2, 57), 9, Ink("8a5a4c")); foreach (int s in new[] { -1, 1 }) { p.DrawCircle(new(W / 2 + s * 4, 57), 2, Ink("2a1a16")); p.DrawCircle(new(W / 2 + s * 9, 45), 2, Ink("1a1210")); p.DrawColoredPolygon(new Vector2[] { new(W / 2 + s * 10, 36), new(W / 2 + s * 24, 26), new(W / 2 + s * 21, 44) }, Ink("a8806a")); }
        p.Text(Piece.Bold, "МЕСАРА СТОЈКОВ", W / 2, 99, 14, Ink("7a1a16"), .5f); p.Text(Piece.Plain, "НИШ · НОВЕМБАР 2016", W / 2, 114, 11, Ink("2a2a2a"), .5f); for (int i = 0; i < 30; i++) p.Text(Piece.Plain, (i + 1).ToString(), 18 + (i + 1) % 7 * 19, 132 + (i + 1) / 7 * 15, 11, Ink((i + 1) % 7 == 6 ? "7a1a16" : "3a3a3a"), .5f);
    });
    /// the car they came in
    static Rect2 Yugo() => Art.Put("svet yugo", 220, 155, (p, W, H) =>
    {
        p.DrawRect(new Rect2(0, 0, W, H), Ink("8a8c80")); p.DrawRect(new Rect2(0, 88, W, H), Ink("6a6658")); foreach (var (x, h) in new[] { (10f, 52f), (58f, 66f), (112f, 46f), (160f, 60f) }) { p.DrawRect(new Rect2(x, 88 - h, 40, h), Ink("74746a")); for (float y = 92 - h; y < 82; y += 10) for (float q = x + 4; q < x + 36; q += 9) p.DrawRect(new Rect2(q, y, 5, 5), Ink("565850")); }
        var red = Ink("8a2c22"); p.DrawColoredPolygon(new Vector2[] { new(48, 112), new(54, 92), new(74, 88), new(90, 68), new(146, 68), new(162, 92), new(164, 112) }, red); p.DrawColoredPolygon(new Vector2[] { new(82, 88), new(94, 73), new(114, 73), new(114, 88) }, Ink("3a4244")); p.DrawColoredPolygon(new Vector2[] { new(119, 88), new(119, 73), new(142, 73), new(152, 88) }, Ink("3a4244")); foreach (float x in new[] { 74f, 142 }) { p.DrawCircle(new(x, 112), 12, Ink("181614")); p.DrawCircle(new(x, 112), 6, Ink("9a9a92")); } p.DrawRect(new Rect2(0, 130, W, 25), Ink("c8c2ae")); p.Text(Piece.Bold, "НИШ, 1987. НАЈБОЉИ ДАНИ", W / 2, 147, 14, Ink("3a3a3a"), .5f);
    });
}

public partial class People
{
    /// those who work there: 0 and 1 the men on the door, 2 Svetlana, 3 Ruža who does the floors, 4 who minds the rooms; from 5 on, the men who sit in it, over from Serbia for the work, the most of them not young. Nobody else is ever one of them
    public readonly List<int> House = new(); readonly List<Kind> house = new();
    static IEnumerable<Look_> HouseLooks(int man, int man2, int woman2, int priest)
    {
        Look_ P(string n, int head, int top, int legs, string topC, string legC, string hair, float fat, float tall) => new() { House = true, Name = n, Head = head, Top = top, Legs = legs, TopC = Hex(topC), LegC = Hex(legC), Hair = Hex(hair), Fat = fat, Tall = tall, NoCollar = top == priest };
        // a leather jacket; a tracksuit gone at the knees
        var a = P("man", man, priest, priest, "#1d1612", "#23262c", "#1c1410", .75f, 1.09f); a.Do = Hair_.Close; yield return a; a = P("man", man2, man2, man2, "#2a3a5c", "#2a3a5c", "#3a342c", 1.05f, 1.06f); a.Do = Hair_.Close; a.Tash = true; yield return a;
        // a black cardigan and hair out of a bottle; a housecoat; a grey cardigan
        a = P("woman", woman2, man2, woman2, "#1c1b1e", "#15131a", "#c8ad72", .5f, .99f); a.Skirt = true; a.Extra2 = Hex("#2a2622"); yield return a; a = P("woman", woman2, man2, woman2, "#5c6672", "#3a3632", "#8a867c", .45f, .94f); a.Gown = Robe.Wrapper; a.C1 = Hex("#5c6672"); a.C2 = Hex("#7c7a72"); a.C3 = Hex("#454c56"); yield return a;
        a = P("woman", woman2, man2, woman2, "#6a675f", "#3a3632", "#3a2c22", 0, 1.0f); a.Skirt = true; a.Extra2 = Hex("#3a3a3c"); yield return a;
        // who sits in it: off the sites and the meat factory. Work jackets, tracksuits, one good leather coat; grey, and tired
        foreach (var (head, top, tc, lc, hc, fat, tall, tash, beard, cap) in new (int, int, string, string, string, float, float, bool, bool, bool)[] { (man, man2, "#3c4148", "#2a2c30", "#6a655e", .7f, 1.02f, true, false, false), (man2, priest, "#1a1512", "#2c2c2e", "#8a8680", .9f, .99f, false, false, false), (man, man2, "#39414a", "#39414a", "#1c1510", .2f, 1.05f, false, false, false), (man2, man, "#4c4638", "#34322c", "#b5b0a8", .4f, .96f, true, false, true), (man, priest, "#2b3026", "#26262a", "#2c1f16", 1.1f, 1.0f, false, false, false), (man2, man2, "#4a3030", "#26282c", "#4a4038", -.3f, 1.03f, true, false, false), (man, man, "#55534c", "#3a3a36", "#9a958c", 0, .98f, true, false, false) })
        { a = P("man", head, top, head == man ? man2 : man, tc, lc, hc, fat, tall); a.Tash = tash; a.Beard = beard; a.Cap = cap; if (!cap && hc is not ("#8a8680" or "#2c1f16" or "#9a958c")) a.Do = Hair_.Close; a.Extra = a.Extra2 = Hex("#2e2c28"); yield return a; }
    }
}

public partial class Main
{
    const string ClubId = "club_letterkenny"; int clubBar = -1; Walker clubIn, clubRuza, clubStair, clubOut, clubRow; double clubT = 40, clubLed, clubSaid, clubNear, clubSong, clubDraw; bool clubWarn; int clubLamp = -1; Task<float[]> clubTune; Sound.Engine clubPlay;
    bool ClubBarred => days < clubBar; bool InClub => inRoom?.Id == ClubId;
    void ClubMake() { keeps["club"] = (() => clubBar.ToString(), s => clubBar = int.Parse(s)); }

    // ---- the door of it
    /// why he won't be let in, or null
    string ClubNo() => ClubBarred ? "Barred. Not today" : GunOut ? "Put that away. They have seen enough of them" : stars > 0 ? "Police behind you. No. Go" : drunk > 1.15 ? "Too drunk. Go home, if you have one" : null;
    void ClubDoor(Spot s, double d) { var no = ClubNo(); if (no == null) { Offer("Go intil Svetlanas", d, () => GoIn(s.Id)); return; } Offer("Try the door", d, () => { if (clubOut != null && clubOut.Mood == Mood.Calm && clubOut.B.Root.Visible) Chat(clubOut, no, 3.4); else Say(ClubBarred ? "Barred. The door doesn't open" : no); At("bump", px, py, .3f, .8f); }); }
    void ClubStreet(double dt)
    {
        if (people.House.Count < 5 || SpotOf(ClubId) is not { } s) return; if (clubOut == null) { double bx = 0, by = 0; bool ok = false; foreach (int k in new[] { 1, -1 }) foreach (double u in new[] { 21.0, 26, 32 }) { double x = s.X - Math.Sin(s.Face) * u * k - Math.Cos(s.Face) * 2, y = s.Y + Math.Cos(s.Face) * u * k - Math.Sin(s.Face) * 2; if (!ok && !feel.Inside(x, y, 6) && !feel.OnTar(x, y, 0)) { bx = x; by = y; ok = true; } } if (!ok) return; clubOut = Stand(people.House[0], bx, by, s.Face + Math.PI); clubOut.Who = "BOGDAN"; clubOut.Hard = true; clubOut.Life = 160; clubOut.Wits = 80; }
        var w = clubOut; var h = Him(); if (w.Mood == Mood.Dead || !w.B.Root.Visible || w.X > 1e6) { if (Far(w.StayX, w.StayY, h.x, h.y) > 1300 && !Seen(w.StayX, w.StayY) && !(w.Mood == Mood.Dead && (w.T < 20 || Seen(w.X, w.Y)))) { Mended(w); w.Life = 160; w.B.Root.Visible = true; (w.X, w.Y, w.Face) = (w.StayX, w.StayY, w.StayFace); } return; }
        if (w.Mood != Mood.Calm) return; double off = Far(w.X, w.Y, w.StayX, w.StayY), d = Far(w.X, w.Y, h.x, h.y); if (off > 12 && w.Tv <= 0) { if (!Seen(w.X, w.Y) && !Seen(w.StayX, w.StayY)) (w.X, w.Y) = (w.StayX, w.StayY); else w.Go(w.StayX, w.StayY, 60); } if (w.Tv > 0) return; w.Face += CarSim.WrapA((d < 150 ? Math.Atan2(h.y - w.Y, h.x - w.X) : w.StayFace) - w.Face) * Math.Min(1, dt * 4);
        if (d < 70 && car == null && indoors == null && t - clubSaid > 16) { clubSaid = t; Chat(w, ClubNo() ?? One(new[] { "In or out. The heat goes", "Nobody in there will be glad to see you", "In Niš I had a trade. Now I have a door", "Fifteen years I stand here. Same rain", "My daughter is married now. I saw a photo", "Some of them don't come out to look at the day any more", "You don't look well. Nobody who comes here looks well", "Go home, old man. ...No? Then go in" }, rnd2), 3.4); }
    }

    // ---- who's in it
    void ClubFolk(Room r, Func<int, float, float, float, Inn.How, Walker> put)
    {
        clubIn = clubRuza = clubStair = clubRow = null; clubT = 26 + rnd2.NextDouble() * 40; clubLed = clubNear = 0; clubWarn = false; if (people.House.Count < 5) return; var H = people.House; float hp = MathF.PI / 2;
        clubIn = put(H[1], r.Marks[1].x, r.Marks[1].z, r.Marks[1].face, Inn.How.Stand); clubIn.Who = "DRAGAN"; clubIn.Hard = true; clubIn.Life = 170; clubIn.Wits = 80; clubRuza = put(H[3], r.Marks[3].x, r.Marks[3].z, r.Marks[3].face, Inn.How.Stand); clubRuza.Who = "RUŽA"; clubStair = put(H[4], r.Marks[2].x, r.Marks[2].z, r.Marks[2].face, Inn.How.Stand); clubStair.Who = "VESNA";
    }
    /// a grown man for the chairs in there. They're Serbs, near enough nine in ten, whatever the town outside is (Levi, 1 January 2027); the odd one's from round about
    int Grown(Random d) { if (people.House.Count >= People.Chavs && d.NextDouble() < .88) { var l = people.House.GetRange(5, People.Chavs - 5);   /* (the chavs come after them) */ var not = l.FindAll(k => !crowd.Exists(w => w.B.Kind == k)); if (not.Count > 0) l = not; return l[d.Next(l.Count)]; } var s = SpotOf(ClubId); int k = s == null ? 0 : Local(s.X, s.Y, d, n => n is "man" or "farmer"); return k > 0 ? k : 4; }

    // ---- once a frame while he's in there
    void ClubOn(double dt)
    {
        if (!InClub) return; if (clubLamp < 0) clubLamp = inRoom.Lamps.FindIndex(l => l.Shade); if (clubLamp >= 0 && clubLamp < lamps.Count) { double k = t * 1.7 % 11, dip = k < .5 ? (Math.Sin(t * 71) > -.2 ? .35 : 1) : k is > .8 and < .9 ? .5 : .94 + .06 * Math.Sin(t * 38); lamps[clubLamp].LightEnergy = inRoom.Lamps[clubLamp].E * (float)dip; }   // (the tube that's nearly done)
        // has he started something?
        bool mine_ = false; if (!clubWarn) foreach (var w in crowd) if (w != clubRow && w.Mood is Mood.Down or Mood.Dead or Mood.Fight && w != clubIn) mine_ = true; bool up = clubIn is { Mood: Mood.Calm or Mood.Fight } && clubIn.B.Root.Visible;
        if (GunOut && !MeDown) clubDraw += dt; else clubDraw = 0; if (!clubWarn && (mine_ || clubDraw > 2.2 || stars > 0 && raidOn || clubIn?.Mood == Mood.Fight)) { clubWarn = true; if (up) { Chat(clubIn, GunOut ? "Gun. Spusti to. Out" : "Dosta. Out", 3); clubIn.Mood = Mood.Fight; clubIn.T = 60; clubIn.Pose = null; } }
        if (clubWarn && up) { clubIn.Mood = Mood.Fight; clubIn.T = Math.Max(clubIn.T, 20); double d = Far(clubIn.X, clubIn.Y, px, py); if (d < 17 && !GunOut && !MeDown && dimT < 0) clubNear += dt; if (clubNear > 1.3) ClubOutHim(); }
        // the odd night somebody takes a set against him
        if (clubWarn || GunOut || stars > 0 || play != null || menuOpen || dimT >= 0) return; if (clubRow != null) { ClubRow(dt); return; } if ((clubT -= dt) > 0 || hour is > 5 and < 19) return; Walker best = null; double bd = 130; foreach (var w in crowd) if (w.Mood == Mood.Calm && !w.Staff && w.Who == null && w.B.Name is "man" or "farmer") { double d = Far(w.X, w.Y, px, py); if (d < bd && d > 18 && w.Mood == Mood.Calm && !w.Staff && w.Who == null) { bd = d; best = w; } } clubT = 50 + rnd2.NextDouble() * 60; if (best == null) return; clubRow = best; clubLed = 0; Chat(best, One(new[] { "Šta gledaš? What you look at", "You. You laugh at me?", "That is my chair. I have nothing else, I have that chair", "Two months they don't pay me. And you, you sit there" }, rnd2), 3.2);
    }
    void ClubRow(double dt)
    {
        var w = clubRow; double was = clubLed; clubLed += dt; if (!crowd.Contains(w) || w.Mood is Mood.Dead or Mood.Flee || !w.B.Root.Visible) { clubRow = null; return; } if (was < 3 && clubLed >= 3 && w.Mood == Mood.Calm) { w.Mood = Mood.Fight; w.T = 40; w.Pose = null; if (w.Held != null) { w.Held.QueueFree(); w.Held = null; } }
        // the man on the door lets it run a wee while. He has to put down his coffee
        if (clubLed > 13 && w.Mood is Mood.Fight or Mood.Calm && clubLed > 13) { if (clubIn is { Mood: Mood.Calm }) Chat(clubIn, "You. Out. Sleep somewhere. ...Sit, everybody. Sit", 3.2); w.Mood = Mood.Flee; w.T = 9; clubRow = null; clubT = 90 + rnd2.NextDouble() * 60; }
    }
    /// put out by the scruff, and barred till tomorrow
    void ClubOutHim() { clubNear = 0; clubBar = days + 1; At("bump", px, py, .9f, .7f); life = Math.Max(1, life - 9); GoOut(true); Say("Barred till tomorrow. Ye landed on yer good side"); if (clubOut is { Mood: Mood.Calm }) { Chat(clubOut, "Stay out. Go home to somebody", 3.4); clubSaid = t; } }

    // ---- what's to be had
    void ClubBarList(List<(string words, int price, Action pick)> l, string act)
    {
        l.Add(Buy("Coffee", 2, () => Sup(10, -.25, "It's cold"), act)); l.Add(Buy("Rakija, out of a bottle with no name on it", 4, () => Sup(8, .55, "It burns, and then it doesn't"), act)); l.Add(Buy("The cheap one", 3, () => Sup(4, .7, "Nobody tastes it. That's not what it's for"), act)); l.Add(Buy("Bread and ajvar", 5, () => Sup(35, -.12, "The bread's yesterday's"), act)); l.Add(Buy("Tay. Two bags", 3, () => { Sup(5, -.4, "She didn't look up"); TwoBags(); }));
        l.Add(Buy("Rakija for everybody in it", 4 * Math.Max(4, crowd.Count), () => { OnHim(); if (clubRuza != null) Chat(clubRuza, "Živeli. ...They don't say it back. They are tired", 3.4); }, null));
    }
    void ClubStairList(List<(string words, int price, Action pick)> l)
    {
        l.Add(Buy("An hour", 80, () => ClubUp(One(new[] { "She kept her coat on. Ye sat at the one end o' the bed and looked at the lino. Neither of ye said anythin'", "There was a wean's photo on the sill, turned til the wall. Ye didn't ask. She saw ye lookin'", "She asked was it still rainin'. It was the only thing she said", "She cried a while with her back til ye, and then stopped, and then the hour was up" }, rnd2), 1))); l.Add(Buy("Ten minutes", 20, () => ClubUp("She looked at the clock the whole time. So did you", .2))); l.Add(("Ask what's in there", 0, () => { if (clubStair != null) Chat(clubStair, One(new[] { "Bed. Chair. Window does not open", "Number two is taken. He only sleeps. He has nowhere", "They are from home, same as me. They send the money back. Don't ask them more" }, rnd2), 3.6); }));
    }
    /// in one of the rooms: the screen goes black, and it's later. It does nobody any good
    void ClubUp(string after, double hours) { if (dimT >= 0) return; dimTo = null; dimT = 0; dimSwap = false; bool his = noKeys; dimRest = () => { double from = hour; hour = (hour + hours) % 24; if (hour < from) { days++; } hourSeen = hour; roomHour = null; void Him_() { drunk = Math.Max(0, drunk - hours * .5); pvx = pvy = 0; Say(after); } if (his) AsHim(Him_); else Him_(); }; }

    // ---- the wireless on the counter: made here, a slow sad air on an accordion with a bass and a wee drum, out of a speaker the size of a biscuit. From the street ye'd hardly hear it
    const double Beats = 76;
    static float[] ClubTune(float sr)
    {
        int beat = (int)(sr * 60 / Beats), n = beat * 32; var d = new float[n]; var r = new Random(8); void At(double b, double secs, Func<double, double> f) { int i0 = (int)(b * beat), m = (int)(secs * sr); for (int i = 0; i < m; i++) d[(i0 + i) % n] += (float)f(i / (double)sr); } double Hz(double note) => 440 * Math.Pow(2, (note - 69) / 12);
        // (a reed is two, a hair out of tune with each other, and the bellows breathe)
        double Reed(double s, double f) { double a = 0; foreach (double k in new[] { .9955, 1.0045 }) for (int h = 1; h <= 6; h++) a += Math.Sin(s * f * k * h * Math.Tau) / h * (h % 2 == 0 ? .6 : 1); return a * .5; } double beatS = 60 / Beats;
        int[] root = { 45, 45, 50, 45, 50, 45, 40, 45 }; int[][] chord = { new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 57, 62, 65 }, new[] { 57, 60, 64 }, new[] { 57, 62, 65 }, new[] { 57, 60, 64 }, new[] { 56, 59, 64 }, new[] { 57, 60, 64 } };
        for (int b = 0; b < 32; b++) { int bar = b / 4; double low = Hz(root[bar] - (b % 4 == 2 ? 5 : 0)); if (b % 2 == 0) At(b, .5, s => .30 * (Math.Sin(s * low * Math.Tau) + .35 * Math.Sin(s * low * 2 * Math.Tau)) * Math.Exp(-s * 4) * Math.Min(1, s * 200)); else foreach (int k in chord[bar]) { double f = Hz(k); At(b, .24, s => .055 * Reed(s, f) * Math.Min(1, s * 60) * Math.Exp(-s * 7)); } if (b % 4 == 3) At(b + .5, .08, s => .05 * (r.NextDouble() * 2 - 1) * Math.Exp(-s * 40)); }
        // the air, in the minor with the gap in it (A B C D# E F G# A): when, how long, which note
        foreach (var (b, l, k) in new (double, double, int)[] { (0, 1.5, 76), (1.5, .5, 75), (2, .5, 76), (2.5, 1.5, 72), (4, 1, 71), (5, .5, 72), (5.5, .5, 71), (6, 2, 69), (8, 1.5, 77), (9.5, .5, 76), (10, 1, 74), (11, 1, 77), (12, 3.4, 76), (16, 1.5, 81), (17.5, .5, 80), (18, .5, 77), (18.5, 1.5, 76), (20, 1, 75), (21, .5, 76), (21.5, .5, 75), (22, 2, 72), (24, 1, 71), (25, .5, 72), (25.5, .5, 74), (26, 1, 71), (27, 1, 68), (28, 3.6, 69) }) { double f = Hz(k), secs = l * beatS, ph = 0; At(b, secs, s => { ph += f * (1 + .006 * Math.Sin(s * 34) * Math.Min(1, s * 2)) / sr; return .15 * Reed(ph / f, f) * Math.Min(1, s * 30) * Math.Min(1, (secs - s) * 14); }); }
        // (the biscuit: nothing low gets out of it, nor much that's high, and it hisses)
        double lo = 0, hi = 0, kl = 1 - Math.Exp(-Math.Tau * 260 / sr), kh = 1 - Math.Exp(-Math.Tau * 2600 / sr); for (int pass = 0; pass < 2; pass++) for (int i = 0; i < n; i++) { lo += (d[i] - lo) * kl; hi += (d[i] - lo - hi) * kh; if (pass == 1) d[i] = (float)(hi + (r.NextDouble() * 2 - 1) * .006); } float top = 0; foreach (float v in d) top = Math.Max(top, Math.Abs(v)); for (int i = 0; i < n; i++) d[i] *= .9f / top; return d;
    }

    void ClubHear(double dt)
    {
        clubSong += dt; double vol = 0; bool on = InClub; if (on) vol = .13; else if (inRoom == null && SpotOf(ClubId) is { } s && hour is > 18 or < 4) { var e = Ears(); double d = Far(SpotOf(ClubId).X, SpotOf(ClubId).Y, e.x, e.y); vol = d < 260 ? .05 * (1 - d / 260) * (1 - d / 260) : 0; } if (vol <= 0) { if (clubPlay != null) { clubPlay.Vol = 0; clubPlay.Gone = true; clubPlay = null; } return; } float sr = sound.SR; clubTune ??= Task.Run(() => ClubTune(sr)); if (!clubTune.IsCompletedSuccessfully) return; if (clubPlay == null) { clubPlay = sound.Start(clubTune.Result); clubSong = 0; } clubPlay.F = 1; clubPlay.In = .8f; clubPlay.Tone = on ? 4200 : 500; clubPlay.Vol = (float)vol; clubPlay.Pan = 0;
    }

    // ---- --club (--headless, --fixed-fps 60): in by the key, a drink, the rooms, the row, thrown out and barred, a gun, and the wireless only heard near
    IEnumerator<double> clRun; double clWait = .5; int clBad; void ClIs(string what, bool ok, string more = "") { GD.Print($"  {what}: {(ok ? "yes" : "NO")}{(more == "" ? "" : " (" + more + ")")}"); if (!ok) clBad++; }
    void ClubTest(double dt) { if ((clWait -= dt) > 0) return; clRun ??= ClubTries().GetEnumerator(); if (clRun.MoveNext()) { clWait = clRun.Current; return; } GD.Print(clBad == 0 ? "club: all as it should be" : $"club: {clBad} WRONG"); args.Remove("club"); GetTree().Quit(); }
    IEnumerable<double> ClubTries()
    {
        if (car != null) InOut(); Quiet(); gardaOff = true; money = 5000; hour = 22; clubBar = -1; var s = SpotOf(ClubId); ClIs("it's there, in Letterkenny", s is { Inside: true, Town: "LETTERKENNY" }); void Stood() { px = s.X; py = s.Y; yaw = pface = s.Face; pvx = pvy = 0; cinit = false; } Stood(); yield return 1.2; ClIs("a man on the door, out of the wall and off the road", clubOut != null && !feel.Inside(clubOut.X, clubOut.Y, 5) && Far(clubOut.X, clubOut.Y, s.X, s.Y) < 40); weapon = 1; yield return .3; ClIs("not in with a gun in his hand", GunOut && offerNow == "Try the door", offerNow); Tap(Key.E); yield return .9; ClIs("and the key doesn't take him in", inRoom == null); weapon = 0; yield return .3; Tap(Key.E); yield return 1; ClIs("without it he's let in", InClub);
        int all = crowd.Count, grown = 0, house = 0, over = 0; foreach (var w in crowd) { if (people.House.IndexOf(w.B.Kind) > 4) { over++; continue; } if (w.B.Name is "man" or "woman" or "farmer") grown++; if (people.House.Contains(w.B.Kind)) house++; } grown += over; ClIs($"{all} in it, all of them grown, {house} of the house", all is > 5 and < 13 && grown == all && house == 4); ClIs($"and {house + over} of the {all} are Serbs", house + over >= all - 2); { int lot = 0; var cd = new Random(3); for (int i = 0; i < 1000; i++) if (people.House.Contains(Grown(cd))) lot++; ClIs($"over a thousand goes at it, {lot / 10} in 100 of who sits there are", lot is > 840 and < 920); } yield return 2; ClIs("Ruža's about, and nobody's singing", clubRuza is { Mood: Mood.Calm });
        clubT = 1e9; int m = money; foreach (var act in new[] { "bar", "stair", "ruza" }) { Does(act); ClIs($"{act} puts up a list", menuOpen, menuL.Count + " on it"); if (act == "stair") { menuI = 0; life = 30; double h0 = hour; MenuPick(); yield return 1.4; ClIs("in and out again an hour after, and none the better of it", money == m - 80 && life < 40 && hour - h0 is > .9 and < 1.2 && InClub, $"€{m - money}, life {life:0}, {hour - h0:0.00} h"); m = money; } if (menuOpen) MenuShut(); yield return .2; }
        // somebody takes a set against him
        life = 100; px = inRoom.X; py = inRoom.Y + 12; clubT = 0; yield return .5; ClIs("somebody takes a set against him", clubRow != null); var bad = clubRow; bool fought = false; for (int i = 0; i < 170 && clubRow != null; i++) { life = 100; if (meRag != null) { meRag = null; me.Mend(); } fought |= bad.Mood == Mood.Fight; yield return .1; } ClIs("he comes at him, and the man on the door ends it", fought && clubRow == null && InClub && !ClubBarred); clubT = 1e9; yield return 1; ClIs("and it's quiet after", !clubWarn && clubIn.Mood == Mood.Calm);
        // he starts it himself
        Fright(px, py, 260, 1, "punch"); yield return .3; ClIs("a punch thrown doesn't frighten the man on the door", clubIn is { Mood: not Mood.Flee } && clubIn.B.Root.Visible && crowd.Contains(clubIn)); foreach (var w in crowd) if (w != clubIn && w.Mood == Mood.Flee) w.Mood = Mood.Calm;
        var one = crowd.Find(w => w.Who == null && !w.Staff && w.Mood == Mood.Calm); Fell(one, new Vector3(30, 20, 0), .5f, 0); one.Mood = Mood.Down; one.T = 2; for (int i = 0; i < 250 && InClub; i++) { life = 100; if (meRag != null) { meRag = null; me.Mend(); } yield return .1; } ClIs("he puts somebody down, and he's put out", inRoom == null && ClubBarred && !feel.Inside(px, py, 5)); yield return 1.2; ClIs("the wireless is hardly heard now, or not", clubPlay == null || clubPlay.Tone < 600); Stood(); yield return .4; ClIs("barred: the door won't have him", offerNow == "Try the door", offerNow); var kept = keeps["club"].get(); clubBar = -1; keeps["club"].set(kept); ClIs("and it's kept with the game", ClubBarred); days++; yield return .3; ClIs("tomorrow he's let in", ClubNo() == null);
        // a gun
        GoIn(ClubId, true); yield return .5; weapon = 1; int had = crowd.Count; for (int i = 0; i < 30; i++) { life = 100; yield return .1; } ClIs("he stands about with a gun out, and the man on the door comes for him", clubIn.Mood is Mood.Fight or Mood.Down or Mood.Dead); Fright(px, py, 400, 1); yield return 5; ClIs($"a shot, and they run: {had} were in, {crowd.Count} are left", crowd.Count < had * .7); GoOut(true); weapon = 0; Quiet(); yield return .5; px = feel.Towns[0].X; py = feel.Towns[0].Y; yield return 1; ClIs("a town away there's no music", clubPlay == null);
    }
}
