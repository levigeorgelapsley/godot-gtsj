using Godot;
using System;
using System.Collections.Generic;

/// Sheds and yards at the side of a road, for them that do business out of one: three walls of tin, a roof, a painted board to be read from the road, and what's lying about. Each is put on the first bit of ground behind its place (JobPlace) that's clear, dry and near enough level
public partial class Main
{
    /// Id: the place. What: tyres (a garage) or drums (a fuel yard). Tin: the colour of it
    record Yard_(string Id, string Name, string Under, string What, string Tin, string Board, string Letters);
    static readonly Yard_[] Yards = { new("garage", "HUGHIE'S", "CARS BOUGHT, SOLD, FOUND", "tyres", "7d8f86", "14342a", "f0c22c"), new("fuels", "NEAR ENOUGH FUELS", "NO QUESTIONS, NO RECEIPTS", "drums", "8a7f6a", "7a1f1c", "fff0c8"), new("pyard", "PACKIE'S COUSIN", "OIL, TURF, OPINIONS", "drums", "6f8290", "2a2622", "e8c868"), new("lyard", "THE LIFFORD YARD", "WE'RE CLOSED IF ANYBODY ASKS", "drums", "7a8a72", "1c2f5a", "f2f2ee"), new("lkoil", "LETTERKENNY OIL", "NO RELATION TO THE OTHER CROWD", "drums", "94908a", "8a3a14", "ffe08a") };
    static readonly (string id, double x, double y)[] YardSpots = { ("fuels", 21081, -17632), ("pyard", -2600, -12600), ("lyard", -19000, 88500), ("lkoil", -138600, -9900) };
    readonly Dictionary<string, (double x, double y, double a)> yardAt = new();
    void YardsMake()
    {
        if (spotAt.Count == 0) JobPlaces(); foreach (var (id, x, y) in YardSpots) spotAt[id] = (x, y); customsArt = Art.Words("customs", 320, 180, "#14305c", "#f2f2ee", ("STOP", .42f, "#ffd84a", 'f'), ("CUSTOMS", .24f, "#f2f2ee", 'f'), ("AN BHFUIL TADA AGAT?", .1f, "#cdd8ea", 'f')); foreach (var y in Yards)
        {
            var p = JobPlace(y.Id); const double deep = 72, wide = 108; (double x, double y, double a)? at = null; double c = Math.Cos(p.face), s = Math.Sin(p.face);
            for (double d = 62; d <= 190 && at == null; d += 16) foreach (double u in new[] { 0.0, 50, -50, 100, -100, 150, -150 }) { double X = p.x - c * d - s * u, Y = p.y - s * d + c * u, lo = 1e9, hi = -1e9; bool ok = true; for (int i = -2; i <= 2 && ok; i++) for (int j = -3; j <= 3 && ok; j++) { double x = X + c * i * deep / 4 - s * j * wide / 6, q = Y + s * i * deep / 4 + c * j * wide / 6; ok = Bare(x, q, 9) && !feel.Wet(x, q, 12) && !feel.OnCars(x, q, 6) && !feel.Under(x, q, 0); double g = feel.Ground(x, q); lo = Math.Min(lo, g); hi = Math.Max(hi, g); } if (ok && hi - lo < 15) { at = (X, Y, p.face); break; } }
            if (at is not { } w) { GD.Print($"yards: nowhere to put {y.Name}"); continue; } yardAt[y.Id] = w; double top = -1e9, low = 1e9; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { double g = feel.Ground(w.x + c * i * deep / 2 - s * j * wide / 2, w.y + s * i * deep / 2 + c * j * wide / 2); top = Math.Max(top, g); low = Math.Min(low, g); }
            var k = new Kit(); TinShed(k, y, (float)deep, (float)wide, (float)(top - low) + 3); var n = new Node3D { Transform = new Transform3D(new Basis(Vector3.Up, (float)-w.a), new Vector3((float)w.x, (float)top, (float)w.y)) }; root.AddChild(n); n.AddChild(new MeshInstance3D { Mesh = k.Mesh(), MaterialOverride = frontMat, VisibilityRangeEnd = 520 });
            // walls he can't walk through: the back and the two ends
            void Solid(double v, double u, double a, double b) => feel.Add(new Feel.Box(w.x + c * v - s * u, w.y + s * v + c * u, a, b, w.a)); Solid(-deep / 2 + 2, 0, 4, wide); Solid(0, wide / 2 - 2, deep, 4); Solid(0, -wide / 2 + 2, deep, 4);
            for (double u = -wide / 2 + 10; u < wide / 2; u += 20) feel.Flag(w.x - c * deep / 2 - s * u, w.y - s * deep / 2 + c * u, w.x + c * deep * .7 - s * u, w.y + s * deep * .7 + c * u, 21);
        }
    }
    // x looks out at the road, z goes along it, 0 is the floor
    static void TinShed(Kit k, Yard_ y, float deep, float wide, float down)
    {
        const float H = 50; var tin = Kit.Of(Stuff.Groove, y.Tin, .35f); var rust = Kit.Of(Stuff.Groove, "8a4a2a", .15f); var dark = tin with { C = tin.C * .45f }; var post = Kit.Of(Stuff.Wood, "4a3826", .2f); var floor = Kit.Of(Stuff.Stone, "8c877c", .1f); float d2 = deep / 2, w2 = wide / 2; var r = new Random(y.Id.Length * 31 + 5);
        k.Box(0, -down, 0, deep, down + .5f, wide, floor); k.Box(d2 + 10, -down, 0, 20, down + .1f, wide * .8f, floor with { C = floor.C * .8f });
        for (int i = 0; i < 9; i++) { float z = -w2 + (i + .5f) * wide / 9; k.Box(-d2 + 1.2f, 0, z, 1.4f, H, wide / 9 - .3f, r.Next(4) == 0 ? rust : tin); } foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) k.Box(-d2 + (i + .5f) * deep / 6, 0, s * (w2 - 1.2f), deep / 6 - .3f, H + i * 1.3f, 1.4f, r.Next(4) == 0 ? rust : dark);
        foreach (float z in new[] { -w2 + 3, 0, w2 - 3 }) k.Box(d2 - 2, 0, z, 3.4f, H + 8, 3.4f, post); k.Box(d2 - 2, H + 6, 0, 3, 3.4f, wide - 1, post);
        // the roof leans back, with a lip out over the front
        k.Tip(0, H + 5, 0, Vector3.Back, .11f); for (int i = 0; i < 9; i++) k.Box(2, 0, -w2 + (i + .5f) * (wide + 6) / 9 - 3, deep + 12, 1.2f, (wide + 6) / 9 - .2f, r.Next(5) == 0 ? rust : tin); k.Back();
        // the board
        k.Box(d2 + 2, H - 7, 0, 1.6f, 19, wide - 12, Kit.Of(Stuff.Paint, y.Board, .3f), 0, .3f); k.Card(d2 + 3, H + 2.5f, 0, wide - 15, 16.6f, 0, Art.Words("yard " + y.Id, 560, 100, "#" + y.Board, "#" + y.Letters, (y.Name, .56f, "#" + y.Letters, 'f'), (y.Under, .24f, "#efe6d2", 'f')), .35f, .3f, 6);
        // and what's in it
        var rubber = Kit.Of(Stuff.Leather, "17181a", .15f); void Tyre(float x, float h, float z) => k.Turned(x, h, z, rubber, 16, 3, .2f, 6.4f, 0, 7.2f, 1, 7.2f, 3.2f, 6.4f, 4.2f, 3, 4, 3, .2f); void Drum(float x, float z, string c) { var m = Kit.Of(Stuff.Metal, c, .4f); k.Turned(x, 0, z, m, 16, 0, 0, 5.4f, 0, 5.4f, 5, 5.7f, 5.4f, 5.4f, 5.8f, 5.4f, 11, 5.7f, 11.4f, 5.4f, 11.8f, 5.4f, 17, 5, 17, 5, 16.4f, 0, 16.4f); }
        k.Box(-d2 + 10, 0, 0, 15, 17, 46, Kit.Of(Stuff.Boards, "6a4a2c", .15f)); k.Box(-d2 + 10, 17, 0, 17, 1.6f, 49, Kit.Of(Stuff.Boards, "8a6438", .2f)); k.Box(-d2 + 8, 18.6f, -14, 9, 6, 13, Kit.Of(Stuff.Metal, "b3202c", .5f)); k.Box(-d2 + 9, 18.6f, 9, 5, 9, 5, Kit.Of(Stuff.Metal, "2c5a8a", .5f));
        if (y.What == "tyres") { foreach (var (x, z, n) in new[] { (d2 - 12, w2 - 12f, 5), (d2 - 14, w2 - 28f, 3), (-d2 + 14, -w2 + 14, 6) }) for (int i = 0; i < n; i++) Tyre(x + (r.NextSingle() - .5f) * 1.6f, .5f + i * 4.2f, z + (r.NextSingle() - .5f) * 1.6f); Drum(d2 - 12, -w2 + 12, "1d56a8"); }
        else { string[] c = { "8a2f22", "2c5a40", "1d56a8", "6b6f74" }; for (int i = 0; i < 9; i++) Drum(-d2 + 14 + i / 5 * 14, w2 - 13 - i % 5 * 13, c[r.Next(4)]); Drum(d2 - 12, -w2 + 12, "8a2f22"); Drum(d2 - 20, -w2 + 24, "2c5a40"); }
    }
}
public partial class Main
{
    /// where whoever keeps the yard stands: before it, a bit to the one side, looking out. The place itself if there was nowhere for a yard
    (double x, double y, double face) YardSpot(string id) { if (!yardAt.TryGetValue(id, out var w)) return JobPlace(id); double c = Math.Cos(w.a), s = Math.Sin(w.a); return (w.x + c * 48 + s * 20, w.y + s * 48 - c * 20, w.a); }
}
