using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;

/// The People's Garage, in the sheds at the bend in Carrigans: he drives up to it in a car of his own and has it done up. What has been done stays with that car (Owned.Mods) and is kept in the save under "tuned", beside "cars".
/// A stolen car isn't touched: that's Wee Hughie's trade. Test: --tune; pictures: --tune=look, --tune=car, --tune=menu, each with --shot; --tune=walls says which walls would take the front
public static class Mod { public const int Engine = 0, Tyres = 1, Brakes = 2, Turbo = 3, Armour = 4, Horn = 5, Glow = 6, Wing = 7, All = 8; }
public partial class Car
{
    /// what's been done to it, by Mod; null for nearly every car there is
    public int[] Mods; public int Got(int m) => Mods?[m] ?? 0; public Node3D Extras; public OmniLight3D Under;
}
public partial class Main
{
    partial class Owned { public readonly int[] Mods = new int[Mod.All]; }
    /// Name: in the list. Does: what's said of each step. Cost: of each step
    record Work(int Id, string Name, string[] Does, int[] Cost);
    static readonly Work[] Upgrades =
    {
        new(Mod.Engine, "Engine", new[] { "a chip in it", "bored out", "somethin' off a Subaru" }, new[] { 180, 400, 850 }),
        new(Mod.Tyres, "Tyres", new[] { "wide ones", "soft ones", "rally ones" }, new[] { 100, 240, 480 }),
        new(Mod.Brakes, "Brakes", new[] { "big discs", "bigger discs", "off a lorry" }, new[] { 80, 180, 360 }),
        new(Mod.Turbo, "Turbo", new[] { "a wee one", "a big one" }, new[] { 260, 600 }),
        new(Mod.Armour, "Armour", new[] { "tin in the doors", "a boiler, flattened", "the good stuff" }, new[] { 250, 600, 1300 }),
    };
    static readonly double[] Faster = { 1, 1.05, 1.1, 1.16 }, Keener = { 1, 1.12, 1.25, 1.4 }, Grips = { 1, 1.12, 1.24, 1.38 }, Stops = { 1, 1.25, 1.5, 1.8 }, Drains = { 1, .72, .5 }, Lets = { 1, .7, .5, .34 }, Heavier = { 1, 1.04, 1.09, 1.15 };
    static readonly (string name, uint paint)[] Glows = { ("Red", 0xff2a1a), ("Blue", 0x2a6aff), ("Green", 0x2aff5a), ("Purple", 0xb03aff), ("Gold", 0xffb020) };
    static readonly (string name, uint paint)[] Coats = { ("Party red", 0xc8141c), ("Tractor green", 0x1f7a34), ("Midnight blue", 0x10204a), ("Purple", 0x5a1f8a), ("Turquoise", 0x12a5a0), ("Orange", 0xe8641a), ("Gold", 0xc89a2a), ("Slate", 0x4a525c) };
    /// the horns: a lorry's, and two old tunes. Notes: half tones over the A below middle C, and how long each is, in beats
    static readonly (string name, float beat, (int note, float beats)[] tune)[] Horns = { ("Off a lorry", 0, null), ("La Cucaracha", .13f, new[] { (3, 1f), (3, 1f), (3, 1f), (8, 3f), (12, 2f), (3, 1f), (3, 1f), (3, 1f), (8, 3f), (12, 3f) }), ("The Red Flag", .2f, new[] { (3, 1f), (8, 2f), (7, 1f), (8, 1f), (12, 2f), (8, 1f), (10, 2f) }) };
    const int CoatCost = 60, HornCost = 70, GlowCost = 150, WingCost = 120;

    // ---- what it does to a car
    /// after the load in it has been reckoned (Weigh, Smuggle.cs)
    static void Tuned(Car c)
    {
        var s = c.Sim; s.Brakes = Stops[c.Got(Mod.Brakes)]; s.Drain = Drains[c.Got(Mod.Turbo)]; s.Hold = c.Got(Mod.Tyres) > 0 ? (c.Kind.Hold > 0 ? c.Kind.Hold : 1) * Grips[c.Got(Mod.Tyres)] : c.Kind.Hold; if (c.Mods == null) return;
        s.MaxSpeed *= Faster[c.Got(Mod.Engine)]; s.Accel *= Keener[c.Got(Mod.Engine)]; s.Mass *= Heavier[c.Got(Mod.Armour)];
    }
    /// how much of a shot gets through
    static double Armoured(Car c) => Lets[c.Got(Mod.Armour)];
    /// everything that's been done to it, put on it: how it goes, and what's to be seen
    void Dress(Car c, Owned o)
    {
        c.Mods = o.Mods; Weigh(c); c.Extras?.QueueFree(); c.Extras = null; c.Under = null; int glow = c.Got(Mod.Glow); bool wing = c.Got(Mod.Wing) > 0 && Winged(c.Kind.Name); if (glow == 0 && !wing) return;
        c.Extras = new Node3D(); c.Body.AddChild(c.Extras); float hl = c.Kind.Len / 2, hw = c.Kind.Wid / 2;
        if (glow > 0)
        {
            var k = new Color((Glows[glow - 1].paint << 8) | 255); var lit = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = k }; foreach (int s in new[] { -1, 1 }) c.Extras.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(hl * .95f, .7f, .7f) }, MaterialOverride = lit, Position = new Vector3(0, 4.2f, s * (hw - 1.5f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            foreach (var (big, a) in new[] { (1.5f, .8f), (2.4f, .4f) }) c.Extras.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(hl * 2 * (big * .4f + .75f), hw * 2 * big) }, MaterialOverride = Pool(k, a), Position = new Vector3(0, .9f + big * .1f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            c.Under = new OmniLight3D { LightColor = k, OmniRange = 4.5f, LightEnergy = 0, Position = new Vector3(0, 3, 0), ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 60, DistanceFadeLength = 20 }; c.Extras.AddChild(c.Under);
        }
        if (wing)
        {
            // stood on whatever is highest near the back of it
            float back = -hl + 7, top = TailTop(c, back); var m = new ShaderMaterial { Shader = world.Sh("plain") }; m.SetShaderParameter("col", new Vector4(.02f, .02f, .024f, 1)); m.SetShaderParameter("grain", 0f); void Bit(Vector3 size, Vector3 at, float lean = 0) => c.Extras.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = m, Position = at, Rotation = new Vector3(0, 0, lean) });
            foreach (int s in new[] { -1, 1 }) { Bit(new(3, 5.4f, .9f), new(back, top + 1.9f, s * hw * .55f)); Bit(new(6.6f, 3.6f, .7f), new(back - .6f, top + 5, s * (hw - 1.6f))); } Bit(new(6, .8f, hw * 2 - 3), new(back - .6f, top + 4.8f, 0), .14f);
        }
    }
    /// light lying on the road: bright in the middle, gone at the rim
    static StandardMaterial3D Pool(Color k, float a) => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(k.R, k.G, k.B, a), AlbedoTexture = new GradientTexture2D { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(.5f, .5f), FillTo = new Vector2(1, .5f), Width = 128, Height = 128, Gradient = new Gradient { Offsets = new[] { 0, .45f, 1f }, Colors = new[] { Colors.White, new Color(1, 1, 1, .55f), new Color(1, 1, 1, 0) } } } };
    static bool Winged(string kind) => kind is not ("tractor" or "boxlorry" or "tanker" or "lorry" or "pickup" or "icecream" or "ambulance" or "hiace");
    readonly Dictionary<string, float> tails = new();
    float TailTop(Car c, float back)
    {
        if (tails.TryGetValue(c.Kind.Name, out float y)) return y; y = 0; foreach (var b in c.Bits) if (!c.Wheels.Exists(w => w.m == b) && b.VisibilityRangeBegin == 0 && b.Mesh is ArrayMesh a) for (int i = 0; i < a.GetSurfaceCount(); i++) using (var l = a.SurfaceGetArrays(i)) foreach (var v in l[(int)Mesh.ArrayType.Vertex].AsVector3Array()) if (Math.Abs(v.X + b.Position.X - back) < 3 && Math.Abs(v.Z + b.Position.Z) < c.Kind.Wid * .4f) y = Math.Max(y, v.Y + b.Position.Y); return tails[c.Kind.Name] = y > 5 ? y : 22;
    }
    /// his horn, if he has paid for one. False: the one it came with
    double tuneHornT = -9;
    bool OwnHorn(Car c, float g)
    {
        int h = c.Got(Mod.Horn); if (h == 0) return false; if (t < tuneHornT) return true; var (_, beat, tune) = Horns[h - 1]; var s = c.Sim; if (tune == null) { At("horn_big", s.X, s.Y, g * 1.2f, .8f, 0, .3); return true; }
        double at = 0; foreach (var (note, beats) in tune) { float f = 220 * MathF.Pow(2, note / 12f), len = beat * beats; Synth(Sound.Wave.Square, f, f, len * .9f, .1f * g, s.X, s.Y, at); Synth(Sound.Wave.Saw, f * 1.5f, f * 1.5f, len * .9f, .05f * g, s.X, s.Y, at); at += len; } tuneHornT = t + at + .1; return true;
    }

    // ---- kept
    void TuneMake() => keeps["tuned"] = (() => string.Join(" ", owned.ConvertAll(o => o.Kind + "=" + string.Join(".", o.Mods))), TunedRead);
    /// the cars themselves have been read by now ("cars" is put in keeps first). A line that doesn't fit its car is left out
    void TunedRead(string s)
    {
        foreach (var o in owned) Array.Clear(o.Mods); var f = s.Split(' ', StringSplitOptions.RemoveEmptyEntries); for (int i = 0; i < f.Length && i < owned.Count; i++)
        {
            var q = f[i].Split('='); if (q.Length != 2 || q[0] != owned[i].Kind) continue; var n = q[1].Split('.'); for (int j = 0; j < Mod.All && j < n.Length; j++) if (int.TryParse(n[j], NumberStyles.None, CultureInfo.InvariantCulture, out int v)) owned[i].Mods[j] = Math.Clamp(v, 0, Most(j));
        }
        if (mine != null && ownShown == owned[ownI]) Dress(mine, owned[ownI]);
    }
    static int Most(int m) => m switch { Mod.Horn => Horns.Length, Mod.Glow => Glows.Length, Mod.Wing => 1, _ => Array.Find(Upgrades, w => w.Id == m).Cost.Length };

    // ---- the place
    const string TuneName = "THE PEOPLE'S GARAGE"; Wall tuneWall; bool tuneOn; Walker tuner; double tunerT; OmniLight3D tuneLamp;
    /// out from the wall, and along it
    (double x, double y) TuneAt(double v, double u) { double c = Math.Cos(tuneWall.A), s = Math.Sin(tuneWall.A); return (tuneWall.X + c * v - s * u, tuneWall.Y + s * v + c * u); }
    void TunePlace()
    {
        if (args.TryGetValue("tune", out var how) && how == "walls") { var l = Sides(7120, -8740, 420); var s = new Solid(feel, ProjectSettings.GlobalizePath("res://data/valley/")); var tall = s.Walls(l.ConvertAll(q => (q.w.X, q.w.Y, q.w.A, Math.Min(q.w.L, 84)))); for (int i = 0; i < l.Count; i++) GD.Print(FormattableString.Invariant($"  ({l[i].w.X:0.0}, {l[i].w.Y:0.0}, {CarSim.WrapA(l[i].w.A):0.0000}, {l[i].w.L:0}) wall {tall[i].h:0} high, drawn {tall[i].off:0.0} out, full {tall[i].full:0.00}, bad {l[i].bad:0.0}"));
            var near = new HashSet<Feel.Box>(); for (int a = -400; a <= 400; a += 100) for (int b = -400; b <= 400; b += 100) near.UnionWith(feel.BoxesBy(7120 + a, -8740 + b)); foreach (var b in near) if (!b.Low && b.W * b.H > 2500 && Far(b.X, b.Y, 7100, -8700) < 400) for (int e = 0; e < 4; e++) { double an = b.A + e * HalfPi, dp = e % 2 == 0 ? b.W : b.H, ln = e % 2 == 0 ? b.H : b.W, X = b.X + Math.Cos(an) * dp / 2, Y = b.Y + Math.Sin(an) * dp / 2, road = -1; for (double v = 4; v < 200 && road < 0; v += 4) if (feel.Edge(X + Math.Cos(an) * v, Y + Math.Sin(an) * v) < 0) road = v; var h = s.Walls(new() { (X, Y, an, Math.Min(ln, 84)) })[0]; if (road > 0) GD.Print(FormattableString.Invariant($"  side ({X:0.0}, {Y:0.0}, {CarSim.WrapA(an):0.0000}, {ln:0}) of a box {b.W:0} by {b.H:0}, road {road:0} off, wall {h.h:0} high, drawn {h.off:0.0} out, full {h.full:0.00}, ground {feel.Ground(X + Math.Cos(an) * 6, Y + Math.Sin(an) * 6):0.0}")); }
            foreach (var b in near) if (Far(b.X, b.Y, 7120, -8740) < 330) GD.Print(FormattableString.Invariant($"  (box {b.X:0}, {b.Y:0} is {b.W:0} by {b.H:0}, turned {b.A:0.000}{(b.Low ? ", low" : "")}, front {b.F != null}"));
            GetTree().Quit(); return; }
        tuneWall = TuneWall; tuneOn = true; float L = (float)Math.Min(tuneWall.L, 112); double gd = 0, low = 1e9; { var (x, y) = TuneAt(7, 0); gd = feel.Ground(x, y); } for (double u = -L / 2; u <= L / 2; u += L / 8) { var (x, y) = TuneAt(5, u); low = Math.Min(low, feel.Ground(x, y)); gd = Math.Max(gd, feel.Ground(x, y)); }
        var k = new Kit(); TuneFront(k, L, (float)(gd - low) + 5); Flags(k, tuneWall, L, gd); var n = new Node3D { Transform = new Transform3D(new Basis(Vector3.Up, (float)-tuneWall.A), new Vector3((float)tuneWall.X, (float)gd, (float)tuneWall.Y)) }; root.AddChild(n); n.AddChild(new MeshInstance3D { Mesh = k.Mesh(), MaterialOverride = frontMat, VisibilityRangeEnd = 520 });
        var (lx, ly) = TuneAt(16, 0); tuneLamp = new OmniLight3D { LightColor = new Color(1, .82f, .6f), OmniRange = 11, LightEnergy = 1.8f, Visible = false, DistanceFadeEnabled = true, DistanceFadeBegin = 60, DistanceFadeLength = 20, Position = P(lx, gd + 36, ly) }; AddChild(tuneLamp);
    }
    // x comes out to the road, z goes along the wall, 0 is the ground
    static void TuneFront(Kit k, float L, float deep)
    {
        const float H = 40; float h2 = L / 2, door = Math.Min(52, L * .56f), dz = -h2 + door / 2 + 5; var red = Kit.Of(Stuff.Paint, "a3161a", .4f); var gold = Kit.Of(Stuff.Paint, "f0c22c", .4f); var tin = Kit.Of(Stuff.Groove, "8f989c", .4f); var grey = Kit.Of(Stuff.Stone, "8f8b82", .15f); var black = Kit.Of(Stuff.Metal, "1c1e20", .4f);
        k.Box(.8f, -deep, 0, 1.8f, H + deep, L, Kit.Of(Stuff.Plaster, "e8e0cc", .1f), 0, .2f); k.Box(1.2f, -deep, 0, 2.4f, deep + 7, L + .4f, red, 0, .2f);
        // the big door, most of the way up, with the light on inside
        k.Box(2.2f, 0, dz, 1.6f, H - 5, door + 4, red, 0, .3f); Inside(k, dz, door); for (int i = 0; i < 4; i++) k.Box(3.5f, 23 + i * 2.7f, dz, 1, 2.4f, door, tin, 0, .3f); k.Box(3.8f, 22, dz, 1.4f, 1.4f, door, black, 0, .3f); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) k.Box(3.2f, i * 5.8f, dz + s * (door / 2 + 1), 1.2f, 2.9f, 2, i % 2 == 0 ? gold : black, 0, .2f);
        // the wee door, and what they do
        float wz = dz + door / 2 + 14; k.Box(2, 0, wz, 1.6f, 31, 16, gold, 0, .3f); k.Box(2.6f, 1, wz, 1.4f, 28.6f, 13, red, 0, .3f); k.Ball(3.8f, 14, wz + 4.6f, .9f, gold, 8); if (h2 - wz > 22) k.Card(2.2f, 24, (wz + 9 + h2) / 2, Math.Min(h2 - wz - 12, 26), 17, 0, Art.Words("tune list", 300, 210, "#f2ead6", "#a3161a", ("ENGINES", .17f, "#a3161a", 'f'), ("TYRES  BRAKES", .15f, "#1c1e20", 'f'), ("LIGHTS  HORNS", .15f, "#1c1e20", 'f'), ("CASH, COMRADE", .13f, "#a3161a", 'f')), .5f, .3f, 6);
        // the board, hung out before the lip of the roof
        k.Box(13, H - 3, 0, 1.6f, 18, L - 2, red, 0, .4f); foreach (float z in new[] { -L * .4f, -L * .13f, L * .13f, L * .4f }) k.Box(7.5f, H, z, 11, 1.4f, 1.4f, black, 0, .2f); k.Card(14.1f, H + 6, 0, L - 5, 16, 0, Art.Words("tune board", 760, 100, "#a3161a", "#f0c22c", (TuneName, .56f, "#ffd84a", 'f'), ("FROM EACH ACCORDING TO HIS WALLET", .24f, "#fff0c8", 'f')), .7f, .3f, 6); foreach (float z in new[] { -L * .3f, 0, L * .3f }) { k.Pipe(.35f, black, 6, new Vector3(13, H + 14, z), new Vector3(18, H + 18.5f, z), new Vector3(20, H + 17, z)); k.Ball(20, H + 16.2f, z, 1.5f, Kit.Of(Stuff.Paint, "fff0c0", .2f, 1.6f), 8); }
        // and what's lying about: tyres, and exhausts stood against the wall
        var rubber = Kit.Of(Stuff.Leather, "17181a", .15f); void Tyre(float x, float h, float z) => k.Turned(x, h, z, rubber, 16, 3, .2f, 6.4f, 0, 7.2f, 1, 7.2f, 3.2f, 6.4f, 4.2f, 3, 4, 3, .2f); for (int i = 0; i < 3; i++) Tyre(10.5f, i * 4.2f, h2 - 9 + i % 2 * .5f); Tyre(11, 0, h2 - 24); for (int i = 0; i < 3; i++) { float z = wz - 9.6f - i * 1.9f; k.Pipe(.6f, Kit.Of(Stuff.Metal, "a8a49a", .6f), 7, new Vector3(6.5f, 0, z), new Vector3(3.6f, 24 + i * 2, z)); }
    }
    // what's seen under the big door: a lit back wall, a bench, and shelves of tins and boxes
    static void Inside(Kit k, float z, float w)
    {
        k.Box(2.6f, 0, z, 1, 30, w, Kit.Of(Stuff.Plaster, "6b5a40", .1f, .35f)); var wood = Kit.Of(Stuff.Boards, "5a3c22", .2f, .2f); var r = new Random(11); string[] c = { "b3202c", "1d56a8", "e3b21c", "2c5a40", "d8d4c8", "1c1e20" };
        foreach (float h in new[] { 13f, 19 }) { k.Box(3.9f, h, z + w * .18f, 1.8f, .7f, w * .58f, wood); for (float q = -w * .09f; q < w * .45f; q += 3.1f) { float s = 1.5f + r.NextSingle() * 1.2f; k.Box(4, h + .7f, z + q, 1.3f, 2 + r.NextSingle() * 2.2f, s, Kit.Of(Stuff.Paint, c[r.Next(c.Length)], .4f, .25f)); } }
        k.Box(4, 7.4f, z + w * .18f, 2.4f, 1, w * .6f, wood); foreach (float q in new[] { -.1f, .18f, .46f }) k.Box(4, 0, z + w * q, 1.6f, 7.4f, 1.4f, wood); k.Box(4.1f, 8.4f, z + w * .1f, 1.6f, 2.6f, 6, Kit.Of(Stuff.Metal, "b3202c", .5f, .2f)); k.Box(4, 0, z - w * .32f, 2, 15, 11, Kit.Of(Stuff.Metal, "b3202c", .5f, .2f)); for (int i = 0; i < 5; i++) k.Box(5.1f, 1.4f + i * 2.7f, z - w * .32f, .3f, .5f, 8, Kit.Of(Stuff.Metal, "c8ccd0", .7f, .2f));
    }
    /// where a car is pulled up to have it done
    (double x, double y) TunePull() { for (double v = 14; v < 200; v += 5) { var (x, y) = TuneAt(v, 0); if (feel.Edge(x, y) < -14) return (x, y); } return TuneAt(60, 0); }
    void TuneOn(double dt)
    {
        if (!tuneOn) return; float n = Mathf.Clamp(night, 0, 1); tuneLamp.Visible = n > .25f; tuneLamp.LightEnergy = 1.8f * n; if (mine.Extras != null) { bool burnt = Burnt(mine); mine.Extras.Visible = !burnt; if (mine.Under != null) mine.Under.LightEnergy = burnt ? 0 : .5f + 2.6f * n; }
        if (args.ContainsKey("jobs")) return; var g = TuneAt(17, 24); double d = Far(px, py, g.x, g.y); if (car != null) d = Far(car.Sim.X, car.Sim.Y, g.x, g.y); tunerT -= dt; if (tuner == null) { if (tunerT <= 0 && d < 1500 && (d > 300 || !Seen(g.x, g.y)) && run == null && indoors == null) TunerOut(); } else if (d > 2100 || run != null || tuner.Mood == Mood.Dead && d > 700) { Unstand(tuner); tuner = null; tunerT = 4; }
        if (run != null || inRoom != null || tuner == null || tuner.Mood != Mood.Calm) return; HomeAgain(tuner, dt); TuneSays();
    }
    void TuneSays()
    {
        if (!tuneOn || run != null || inRoom != null || tuner == null || tuner.Mood != Mood.Calm) return; if (car != null)
        {
            if (Math.Abs(car.Sim.Speed) > 25) return; var q = TunePull(); double far = Far(car.Sim.X, car.Sim.Y, q.x, q.y); if (far < 95) Offer(yardSays = stars > 0 ? "The People's Garage is shut (get rid o' the guards)" : car == mine ? $"Get {CarSaid(car.Kind.Name)} done up" : "Ask about doin' this one up", far, Tune);
        }
        else { double near = Far(px, py, tuner.X, tuner.Y); if (near < 34) Offer("Talk to the Commissar", near, Tune); }
    }
    /// frightened off, or knocked down, he goes back to where he stands once he has settled
    void HomeAgain(Walker w, double dt) { if (w.Tv > 0) return; if (Far(w.X, w.Y, w.StayX, w.StayY) <= 14) { w.Face += CarSim.WrapA(w.StayFace - w.Face) * Math.Min(1, dt * 5); return; } if (!Seen(w.X, w.Y) && !Seen(w.StayX, w.StayY)) { w.X = w.StayX; w.Y = w.StayY; } else w.Go(w.StayX, w.StayY, 60); }
    void TunerOut() { var g = TuneAt(17, 24); tuner = new Walker { B = people.Make(root, 2, spareDice.NextDouble()), Stays = true, X = g.x, Y = g.y, Face = tuneWall.A, StayX = g.x, StayY = g.y, StayFace = tuneWall.A, A = Near(g.x, g.y) }; tuner.To = traffic.ND[tuner.A].To[0]; folk.Add(tuner); }

    // ---- the lists
    void Tune()
    {
        if (stars > 0) { Note("\"The revolution doesn't need that sort o' attention. Lose them first\""); return; } if (car != null && car != mine) { Note("\"That's not yours, comrade. Property is theft, but that's just theft. Try Hughie\""); return; }
        var q = TunePull(); if (car == null && Far(mine.Sim.X, mine.Sim.Y, q.x, q.y) > 420) { Note("\"I can't work on a car that isn't here, comrade. Drive her up\""); return; } if (Burnt(mine) || mine.Ablaze) { Note("\"She's on fire, comrade. That's a job for Hughie\""); return; }
        var o = owned[ownI]; var l = new List<(string words, int price, Action pick)>(); foreach (var w in Upgrades) { int has = o.Mods[w.Id]; var W = w; if (has >= w.Cost.Length) l.Add(($"{w.Name}: as good as it gets", 0, () => { Note("\"There's no more to be done there. Not legally\""); })); else l.Add(Buy($"{w.Name}: {w.Does[has]} ({has + 1} of {w.Cost.Length})", w.Cost[has], () => { o.Mods[W.Id]++; Done(o); })); }
        if (Showroom.From.ContainsKey(o.Kind)) l.Add(("A coat o' paint", 0, Coat)); l.Add(("Horn", 0, HornList)); l.Add(("Lights underneath", 0, GlowList)); if (Winged(o.Kind)) l.Add(o.Mods[Mod.Wing] > 0 ? ("Take the wing off", 0, () => { o.Mods[Mod.Wing] = 0; Done(o); }) : Buy("A wing on the back", WingCost, () => { o.Mods[Mod.Wing] = 1; Done(o); })); Menu(TuneName, l);
    }
    /// it's on: the noise of it, and back to the list
    void Done(Owned o, bool back = true)
    {
        Dress(mine, o); var s = mine.Sim; for (int i = 0; i < 3; i++) Synth(Sound.Wave.Saw, 150, 190, .22f, .09f, s.X, s.Y, i * .3); At("clang", s.X, s.Y, .5f, 1.1f, .95f); Note(One(new[] { "\"Done. The workers thank ye\"", "\"There. She's better than she deserves\"", "\"That's her. Don't tell the insurance\"", "\"History will be kind to that car\"" }, spareDice)); KeepNow(); if (back) Tune();
    }
    void Coat()
    {
        var o = owned[ownI]; var l = new List<(string words, int price, Action pick)>(); foreach (var (name, paint) in Coats) l.Add(Buy(name, CoatCost, () => { o.Paint = paint; Repaint(o); Synth(Sound.Wave.Hiss, 5000, 3000, 1.2f, .12f, px, py); Done(o, false); })); Menu("A COAT O' PAINT", l);
    }
    /// the colour changed where it stands, with him still in it. The guards don't know it after
    void Repaint(Owned o) { var k = new Color((o.Paint << 8) | 255).SrgbToLinear(); mine.Paint = k; foreach (var b in mine.Bits) b.SetInstanceShaderParameter("paint", new Vector3(k.R, k.G, k.B)); if (knownCar == mine) knownCar = null; }
    void HornList()
    {
        var o = owned[ownI]; var l = new List<(string words, int price, Action pick)>(); for (int i = 0; i < Horns.Length; i++) { int n = i + 1; if (o.Mods[Mod.Horn] != n) l.Add(Buy(Horns[i].name, HornCost, () => { o.Mods[Mod.Horn] = n; Done(o, false); tuneHornT = -9; OwnHorn(mine, .8f); })); } if (o.Mods[Mod.Horn] > 0) l.Add(("The one it came with", 0, () => { o.Mods[Mod.Horn] = 0; Done(o, false); })); Menu("A HORN", l);
    }
    void GlowList()
    {
        var o = owned[ownI]; var l = new List<(string words, int price, Action pick)>(); for (int i = 0; i < Glows.Length; i++) { int n = i + 1; if (o.Mods[Mod.Glow] != n) l.Add(Buy(Glows[i].name, GlowCost, () => { o.Mods[Mod.Glow] = n; Done(o, false); })); } if (o.Mods[Mod.Glow] > 0) l.Add(("Take them off", 0, () => { o.Mods[Mod.Glow] = 0; Done(o, false); })); Menu("LIGHTS UNDERNEATH", l);
    }
}
