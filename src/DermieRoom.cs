using Godot;
using System;
using static Kit;

/// Inside of Dermie's: the one room, tidier than his da's, and Noah's things all over it
public partial class Room
{
    void Dermies()
    {
        Wood = Pine; Trim = Of(Stuff.Wood, "e4e0d2", .35f); Hide = Of(Stuff.Leather, "4a5a4a", .35f); Floor = Of(Stuff.Boards, "8a6a48", .4f); Wall = Of(Stuff.Paper, "b4c0a2", .06f); Dado = Of(Stuff.Groove, "dcd8c8", .25f); Ceil = Of(Stuff.Plaster, "e4e0d2", .1f); Sky = new(.30f, .26f, .20f); Ground = new(.13f, .11f, .07f); Shell(178, 124, 45, 14);
        // about the fire
        Fire('w', -8, Of(Stuff.Brick, "8a4a38", .1f), "BLESS THIS HOUSE (AND NOAH, MOSTLY)"); Rug(-58, -4, 30, 40, "3a5a48"); Sofa(-36, -8, MathF.PI, 26, "5a6a58", 0); Sofa(-60, 26, -HP - .5f, 14, "7a4a3a"); Telly('w', 42, 38, 24); Radiator('s', -26, 20); Window('s', -58, 26, 19, 19, "4a6a4a"); Portrait('w', -44, 31, 1, "DA, 1974. WANTED ALREADY", 15);
        Table(-34, 14, 12, 9, 0, Pine, false, 8.6f); Mug(-36, 8.6f, 14, "8ab0c8"); K.Lying(-31, 8.7f, 14, 6, 7.6f, .4f, Art.Paper("dermie paper", "THE LAGGAN LEADER", "SQUAD CAR RETURNED WITH CHIPS IN IT", 23));
        // the kitchen, along the back
        On('n', 14); K.Box(5, 0, 0, 10, 17, 50, Of(Stuff.Paint, "e4e0d2", .3f)); K.Box(5.3f, 17, 0, 11, 1.2f, 51, Of(Stuff.Wood, "8a5a34", .6f)); for (int i = 0; i < 4; i++) { if (i == 1) continue; K.Box(10.1f, 2, -18.6f + i * 12.4f, .6f, 13.4f, 11, Of(Stuff.Paint, "9db095", .3f), 0, .3f); K.Ball(10.8f, 11, -15 + i * 12.4f, .5f, Brass, 7); } K.Box(5.4f, 14.6f, 14, 8, 3.8f, 11, Glaze, 0, .8f); K.Pipe(.4f, Steel, 7, new(1.4f, 18, 14), new(1.4f, 23, 14), new(4, 23.6f, 14), new(4.6f, 22, 14)); K.Box(5.4f, 1, -6, 10.4f, 17.6f, 13, White, 0, .6f); K.Pane(10.75f, 8, -6, 8, 5, 0, 3, new Color(.2f, 0, 0), .9f); foreach (int s in new[] { -1, 1 }) K.Turned(5.4f, 18.6f, -6 + s * 3.2f, Iron, 14, 0, 0, 2.6f, 0, 2.6f, .3f, 0, .3f);
        K.Turned(5.4f, 18.9f, -2.8f, Steel, 14, 2.2f, 0, 2.6f, 2, 1.8f, 4.4f, .4f, 5, .5f, 5.8f, 0, 6); K.Box(3, 31, 0, 6, 1, 50, Trim); for (int i = 0; i < 12; i++) { float z = -23 + i * 4.1f; if (i % 3 == 0) K.Turned(3, 32, z, Glaze, 12, 1.4f, 0, 1.8f, 2.4f, 1.4f, 3.2f, 0, 3.6f); else if (i % 3 == 1) Mug(3, 32, z, Any("9db095", "8ab0c8", "e8d8a0")); else Tin(3, 32, z, 1.3f, 3.6f, Art.Label(i)); } Solid(5.3f, 0, 11, 51, 19); Does(16, -5, "wet the tay", "kettle", 15); Off();
        Table(34, -18, 20, 14, 0, Pine, false); foreach (int s in new[] { -1, 1 }) Chair(34 + s * 13.4f, -18, s < 0 ? 0 : MathF.PI, false); K.Turned(34, 12.8f, -18, Of(0, "8a4a2c", .8f), 12, 1.2f, 0, 2, 1.4f, 1.8f, 2.8f, .5f, 3.4f, 0, 4); Mug(29, 12.8f, -16, "9db095"); K.Turned(39, 12.8f, -20, Glaze, 14, 1.4f, 0, 3.4f, .7f, 3.2f, .9f, 0, .5f); Window('n', 62, 22, 19, 19, "4a6a4a"); Clock('n', -30, 39); Notice('n', -54, 32, 22, 17, Say("dermie visit", 220, 170, "f4f0e4", null, ("GARDA SÍOCHÁNA", .11f, "1c3a7c", 'f'), ("VISITIN' HOURS", .13f, "222222", 'b'), ("Thursdays, 2 to 2.05", .1f, "222222", 's'), ("NO CAKES", .17f, "b8242a", 'f'), ("(we know what's in them)", .09f, "222222", 'h')));
        // Noah's end of it
        At(74, 0, 30, HP); K.Box(-1, 0, 0, 30, 5, 13, Dark, 0, .5f); K.Box(-1, 5, 0, 29, 4, 12.4f, White, 0, 1.2f); K.Box(3, 7.4f, 0, 21, 2.8f, 13, Of(Stuff.Carpet, "2c4a7a", .05f), .03f, 1.1f); K.Box(-12, 8.8f, 0, 6, 2.8f, 9.4f, White, .12f, 1.2f); Solid(-1, 0, 32, 14, 11); Off();
        Notice('e', 30, 32, 26, 18, Say("noahs end", 260, 180, "20242a", "ffd84a", ("NOAH'S END", .22f, "ffd84a", 'f'), ("NO DAS. NO GRANDAS", .13f, "ffffff", 'b'), ("NO GUARDS", .15f, "e8405a", 'b'))); Notice('e', -2, 31, 15, 20, Say("noah cert", 150, 200, "f4ecd4", "8a6a2c", ("CERTIFICATE", .11f, "8a6a2c", 's'), ("Noah", .17f, "222222", 'h'), ("attended", .1f, "222222", 's'), ("(some of it)", .1f, "222222", 'h'))); Crate(78, 6, "3a4a5a", 1.7f); Bin(48, 52); K.Box(58, 0, 53, 9, 5, 6, Of(Stuff.Cloth, "d8402c", .1f), .3f, 1.2f); for (int i = 0; i < 3; i++) K.Box(66 + i * 4, .3f, 47 + i % 2 * 3, 6, .7f, 4, Of(Stuff.Cloth, Any("e8e4d8", "2c3a5a", "7a2c3a"), .05f), i * .8f);
        On('e', -36); K.Box(5, 0, 0, 10, 14, 26, Dark, 0, .5f); K.Turned(5, 14, -7, Of(0, "c8a048", .5f), 14, 0, 0, 3, 0, 3.2f, 3.6f, 3.3f, 4.4f, 0, 5); K.Card(8.4f, 16.3f, -7, 4.4f, 2.2f, 0, Say("biscuit tin", 100, 50, "f4ecd4", null, ("BISCUITS?", .5f, "b8242a", 'h')), .1f); Solid(5, 0, 10, 26, 16); Does(16, -7, "look in the biscuit tin", "tin", 15); Off(); Pic('e', -36, 33, 20, 14, Art.View("dermie view", 41, 190, 130, "The fence, before it leaned"));
        Coats('s', 42, 20); Plant(-82, 54, 15); Plant(82, -54, 18); Hang(-46, 6, 38, "e8c080", 1.8f, 17, true); Hang(30, -16, 38, "e8c080", 1.7f, 16, true, 1); Hang(52, 26, 38, "e8c080", 1.5f, 16, true); Mark(8, 6, HP); Mark(-10, -30, HP); Mark(48, 6, MathF.PI);
    }
}
