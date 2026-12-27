using Godot;
using System;

/// Photographs in place of what RoomStuff.cs works out, for the rooms that ask for them (Room.Photo). tools/pub-textures.mjs makes the two sheets out of CC0 sets (textures/SOURCES.md says whose), and prints the figures that are here and in shaders/room.gdshader.
/// Everything in the pictures is its real size, for people of 15 units to the metre (they're twice life size), and equally sharp
public static class Photo
{
    public const int Wood = 0, Top = 1, Planks = 2, Barrel = 3, Brick = 4, Quarry = 5, Tile = 6, Ceiling = 7, Plain = 8, Leather = 9, Cloth = 10, Slate = 11, Grime = 12, Handle = 13, N = 14, /* no photograph on it */ None = 14, /* bare metal: added to the layer's number */ Bare = 32;
    /// cm of the real thing across one go of each layer
    public static readonly float[] Cm = { 200, 150, 150, 180, 150, 200, 247.5f, 250, 166, 215.6f, 189, 229, 250, 180, 100 };
    public const float PerCm = .15f; public static float Size(int lay) => Cm[lay % Bare] * PerCm;
    /// which photograph for that stuff. across: how wide the piece is across the grain (wider than a board: it's made of boards)
    public static int Of(in Kit.M m, float across = 0) => m.Lay >= 100 ? m.Lay - 100 : m.Lay switch
    {
        Stuff.Wood => m.Gloss >= .9f ? Top : across > 4.5f ? Planks : Wood, Stuff.Boards => Planks, Stuff.Groove => Barrel, Stuff.Brick => Brick, Stuff.Quarry => Quarry, Stuff.Tiles => Tile, Stuff.Leather => Leather, Stuff.Cloth or Stuff.Carpet => Cloth, Stuff.Stone or Stuff.Flags => Slate,
        Stuff.Metal when m.Gloss >= .85f || m.C == Room.Iron.C => Plain + Bare, _ => Plain
    };
    // brick, floor tiles and the bar go most of the way to the colour they were when they were photographed
    static readonly Color brick = Kit.Hex("8f6752"), quarry = Kit.Hex("74483a"), top = Kit.Hex("553420"); public static Color Tint(int lay, Color c) => lay == Brick ? c.Lerp(brick, .75f) : lay == Quarry ? c.Lerp(quarry, .8f) : lay == Top ? c.Lerp(top, .8f) : c;
    public static bool Grained(int lay) => lay <= Barrel;
    static TextureLayered colour, shape;
    public static void Give(ShaderMaterial m) { colour ??= GD.Load<TextureLayered>("res://textures/pub_colour.jpg"); shape ??= GD.Load<TextureLayered>("res://textures/pub_shape.jpg"); m.SetShaderParameter("photo", 1f); m.SetShaderParameter("photo_colour", colour); m.SetShaderParameter("photo_shape", shape); }
}
