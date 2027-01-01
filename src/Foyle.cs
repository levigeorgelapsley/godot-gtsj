using Godot;
using System;
using System.Collections.Generic;

/// Into the river. He wades till it's up to his chest and then he swims, as far as he likes; and here and there along the Foyle, where a road comes near it, there's a wee jetty with a boat and a jet ski that anybody could walk off with.
/// Both are ways of going about that Main asks for each frame (Afloat). While either is on he's nowhere else: not walking, with nothing in his hands. A car wades in the shallows and sinks in the deep (Sinking), and leaves him swimming
public partial class Main
{
    /// how deep it is there (0 on dry land, and under a bridge he's standing on), and how high the water is
    double Depth(double x, double y, out double z) { if (y < Feel.RoomY || feel.Water(x, y, out z) >= 0) { z = 0; return 0; } return Math.Max(0, z - feel.Ground(x, y)); }
    const double Afoot = 15.5; bool swims; double swimK, swimA, swimSplash, swamFor; Craft boat; float overK;
    /// how much slower the water makes him before he has to swim
    double Wade { get { double d = Depth(px, py, out _); return d < 3 ? 1 : 1 - .6 * Math.Min(1, d / Afoot); } }

    // ---- a car in the river
    const double Drowns = Afoot + 2; double drownT; bool splashed;
    /// left standing in water too deep to walk in: nobody gets into it, or is sent to it
    bool Sunk(Car c) { if (c == car) return false; using var at = Feel.From(c.Sim.High); return Depth(c.Sim.X, c.Sim.Y, out double z) > Drowns; }
    /// what the water does to the car he's in, each frame before it moves. It drags at her in the shallows; in the deep the engine dies (drownT: how long since, and she answers to nothing), and then he's out of her and swimming
    void Sinking(double dt)
    {
        if (car == null) { drownT = 0; splashed = false; return; }
        var c = car; var s = c.Sim; double d = 0, z = 0; using (Feel.From(s.High)) if (feel.Wet(s.X, s.Y, -10) || feel.Under(s.X, s.Y, 8)) d = Depth(s.X, s.Y, out z);
        if (d <= 0) { drownT = 0; splashed = false; return; }
        if (!splashed) { splashed = true; At("splash", s.X, s.Y); for (int i = 0; i < 14; i++) reek.Smoke(new((float)s.X + Rn(-24, 24), (float)z + 2, (float)s.Y + Rn(-24, 24)), new(Rn(-40, 40), Rn(40, 110), Rn(-40, 40)), 3, Rn(10, 20), .9f, new Color(.82f, .86f, .88f, .35f), -90, 1.2f); }
        bool deep = d > Drowns; double k = Math.Exp(-dt * (deep ? 3.5 : 2.2 * Math.Min(1, d / Afoot))); s.Vx *= k; s.Vy *= k; s.Speed *= k; if (!deep) { drownT = 0; return; }
        if (drownT == 0) { Synth(Sound.Wave.Hiss, 900, 120, 1.1f, .5f, s.X, s.Y); Say("She's goin' down!"); } drownT += dt; if (drownT < 1.2) return;
        bool wanted = run != null && (run.Lift == c || c.Hold is { Job: true } || JobOf(c) is { Loose: false }); string said = JobOf(c)?.Name ?? "the car"; s.Speed = s.Vx = s.Vy = 0; InOut(); if (car != null) return;   // (he can't get out just now: next time round)
        drownT = 0; splashed = false; if (wanted) { Fail($"Ye left {said} at the bottom o' the river"); if (c.Hold != null) { Unload(c); CheckOff(); } } else if (c.Hold != null) { Unload(c); CheckOff(); Note("There goes the profit"); } else Say(c == mine ? "That's me car drowned" : "Ach, it wasn't mine anyway");
    }

    // ---- the boats
    sealed class Craft { public bool Ski; public double X, Y, A, V, Vx, Vy, Z, Roll, Pitch, Steer, Len, Wid, HomeX, HomeY, HomeA; public Node3D Root; public Node3D Helm; public float Deck, Foot, Hold; public Sound.Engine Hum; public Wake Wake; public Node3D Pole; public double Up; public Oars Row; /* room in it for a net */ public bool Nets => !Ski && Row == null; public string Said => Row != null ? "the rowing boat" : Ski ? "the jet ski" : "the boat"; }
    readonly List<Craft> craft = new(); readonly List<(double x, double y, double a, double z)> jetties = new(); static float[] putter;

    /// every jetty and stage as a boat meets it: the bank end, which way it runs, how long, and half its width
    readonly List<(double x, double y, double dx, double dy, double len, double hw)> docks = new();

    /// where the roads come nearest the river, well apart, with deep water off them and room for a jetty
    void FoyleMake()
    {
        var ND = traffic.ND; var tried = new List<(double x, double y)>(); var rn = new Random(5); var from = new List<Traffic.Node>(); foreach (var v in feel.Towns) { var near = new List<(double d, Traffic.Node n)>(); foreach (var n in ND) if (n.Code <= 3 && Far(n.X, n.Y, v.X, v.Y) is < 4600 and var d) near.Add((d, n)); near.Sort((a, b) => a.d.CompareTo(b.d)); int had = from.Count; foreach (var (_, n) in near) from.Add(n); } foreach (var v in feel.Towns) if (v.Name is "ST JOHNSTON" or "CARRIGANS" or "MAGHERAMASON" or "NEWBUILDINGS") { bool got = false; for (double r = 200; r < 4600 && !got; r += 50) for (int i = 0; i < 64 && !got; i++) { double a = i * Math.Tau / 64, x = v.X + Math.Cos(a) * r, y = v.Y + Math.Sin(a) * r; if (feel.Water(x, y, out double z) is > 50 and < 90 && Math.Abs(z) < 1 && !feel.Inside(x, y, 40)) { from.Add(new Traffic.Node(x, y, 0, 1, Array.Empty<int>())); r += 120; } } } from.AddRange(ND); int town = from.Count - ND.Count, no = 0; foreach (var n in from)
        {
            bool first1 = no++ < town; if (n.Code > (first1 ? 3 : 2) || jetties.Count >= 16) continue; double w = feel.Water(n.X, n.Y, out double z); if (w < n.Hw + 40 || w > 250 || Math.Abs(z) > 1) continue; if (tried.Exists(q => Far(q.x, q.y, n.X, n.Y) < 1200) || jetties.Exists(q => Far(q.x, q.y, n.X, n.Y) < (first1 ? 5200 : 7000))) continue; tried.Add((n.X, n.Y));
            // out from the bank, straight off it
            var (gx, gy) = OffBank(n.X, n.Y); double bx = n.X - gx * (w - 26), by = n.Y - gy * (w - 26); if (feel.Water(bx, by, out _) is < 5 or > 60) continue; bool ok = feel.Deck(bx, by) < -1e8 && !feel.Inside(bx, by, 26); double out_ = 0; for (double r = 0; r <= 330 && ok; r += 10) { double x = bx - gx * r, y = by - gy * r; if (feel.Inside(x, y, 24) || feel.Deck(x, y) > -1e8) ok = false; if (out_ == 0 && Depth(x, y, out _) > 15) out_ = r; } if (!ok || out_ is 0 or > 190) continue; if (Depth(bx - gx * (out_ + 160), by - gy * (out_ + 160), out _) < 16 || feel.OnCars(bx, by, 4)) continue;
            Jetty(bx, by, -gx, -gy, out_ + 34, z); jetties.Add((bx, by, Math.Atan2(-gy, -gx), z)); double ex = bx - gx * (out_ + 24), ey = by - gy * (out_ + 24), tx = -gy, ty = gx, a = Math.Atan2(gy, gx) + Math.PI; int hue = rn.Next(4); craft.Add(Boat_(false, ex + tx * 28.6, ey + ty * 28.6, a, z, hue)); craft.Add(Boat_(true, ex - tx * 17.8 - gx * -6, ey - ty * 17.8 - gy * -6, a, z, hue + 1)); spots.Add(new Spot { Id = "jetty" + jetties.Count, Name = "The jetty", Kind = "boat", Town = North(bx, by) ? "Derry" : "", X = bx, Y = by });
        }
        ShellStage();
    }
    /// the way from the water to the land there
    (double x, double y) OffBank(double x, double y) { const double e = 9; double gx = feel.Water(x + e, y, out _) - feel.Water(x - e, y, out _), gy = feel.Water(x, y + e, out _) - feel.Water(x, y - e, out _), l = Math.Sqrt(gx * gx + gy * gy); return l < 1e-6 || l > 900 ? (0, 0) : (gx / l, gy / l); }
    static ShaderMaterial Matted(ShaderMaterial m) => m;
    MeshInstance3D Put_(Node3D on, Forge f, Vector3 at = default) { var i = new MeshInstance3D { Mesh = f.Mesh(), MaterialOverride = gunMat, Position = at, VisibilityRangeEnd = 700 }; on.AddChild(i); return i; }
    void Jetty(double x, double y, double dx, double dy, double len, double z, bool low = false)
    {
        docks.Add((x, y, dx, dy, len, low ? 6.3 : 11.5)); double g = feel.Ground(x, y); float up = low ? 2.6f : 7; float drop = (float)(g + .6 - (z + up)); var f = new Forge(); float L = (float)len; var r = new Random((int)x); float H(float u) => u < 60 ? drop * (1 - u / 60) : 0; for (float u = -8; u < L; u += 5.4f) { float h = H(Math.Max(0, u)); int s = 118 + r.Next(26); f.Of($"#{s + 8:x2}{s:x2}{s - 18:x2}", .06f).Box(u, h - 1.3f, u + 5, h, (low ? 5.8f : 11) + (float)r.NextDouble() * (low ? .6f : 1), .15f); }
        for (float u = 14; u < L; u += 38) foreach (int s in new[] { -1, 1 }) f.Of("#5b5142", .05f).Tube(new(u, -48, s * (low ? 5.1f : 10.2f)), new(u, H(u) + (low ? .3f : u + 38 >= L ? 9 : 2.5f), s * (low ? 5.1f : 10.2f)), 1.5f); f.Of("#4b4336", .05f); foreach (int s in new[] { -1, 1 }) f.Tube(new(-6, H(0) - 2.4f, s * (low ? 4 : 8)), new(60, -2.4f, s * (low ? 4 : 8)), 1).Tube(new(60, -2.4f, s * (low ? 4 : 8)), new(L, -2.4f, s * (low ? 4 : 8)), 1);
        var n = new Node3D { Transform = new Transform3D(new Basis(Vector3.Up, (float)-Math.Atan2(dy, dx)), new Vector3((float)x, (float)(z + up), (float)y)) }; root.AddChild(n); Put_(n, f); feel.Flag(x - dx * 40, y - dy * 40, x + dx * len, y + dy * len, 34); feel.Add(x - dx * 8, y - dy * 8, x + dx * 60, y + dy * 60, low ? 6.3 : 11.5, g + .6, z + up); feel.Add(x + dx * 58, y + dy * 58, x + dx * len, y + dy * len, low ? 6.3 : 11.5, z + up, z + up);
    }
    // a hull: sections of it from the back to the front (how far along, how wide, how deep the keel, how high the turn of the side and the top)
    static void Hull(Forge f, string outside, string rim, string inside, float floor, float inset, params (float x, float w, float keel, float turn, float top)[] s)
    {
        for (int i = 0; i + 1 < s.Length; i++)
        {
            var a = s[i]; var b = s[i + 1]; foreach (int z in new[] { -1, 1 })
            {
                Vector3 K(in (float x, float w, float keel, float turn, float top) q) => new(q.x, q.keel, 0); Vector3 T(in (float x, float w, float keel, float turn, float top) q) => new(q.x, q.turn, z * q.w * .84f); Vector3 U(in (float x, float w, float keel, float turn, float top) q) => new(q.x, q.top, z * q.w); Vector3 I(in (float x, float w, float keel, float turn, float top) q, float h) => new(q.x, h, z * Math.Max(0, q.w - inset));
                f.Of(outside, .5f).Sheet(K(a), K(b), T(b), T(a), new Vector3(0, -1, z * .5f)).Sheet(T(a), T(b), U(b), U(a), new Vector3(0, .1f, z)); f.Of(rim, .4f).Sheet(U(a), U(b), I(b, b.top), I(a, a.top), Vector3.Up); if (floor > -90) f.Of(inside, .15f).Sheet(I(a, a.top), I(b, b.top), I(b, floor), I(a, floor), new Vector3(0, .2f, -z)).Sheet(I(a, floor), I(b, floor), new(b.x, floor, 0), new(a.x, floor, 0), Vector3.Up); else f.Of(inside, .3f).Sheet(I(a, a.top), I(b, b.top), new(b.x, b.top + 1.2f, 0), new(a.x, a.top + 1.2f, 0), Vector3.Up);
            }
        }
        var t = s[0]; f.Of(outside, .5f); foreach (int z in new[] { -1, 1 }) { f.Sheet(new(t.x, t.keel, 0), new(t.x, t.turn, z * t.w * .84f), new(t.x, t.top, z * t.w), new(t.x, t.top, 0), Vector3.Left); if (floor > -90) f.Of(inside, .15f).Sheet(new(t.x + inset, floor, 0), new(t.x + inset, floor, z * (t.w - inset)), new(t.x + inset, t.top, z * (t.w - inset)), new(t.x + inset, t.top, 0), Vector3.Right).Of(rim, .4f).Sheet(new(t.x, t.top, 0), new(t.x, t.top, z * t.w), new(t.x + inset, t.top, z * (t.w - inset)), new(t.x + inset, t.top, 0), Vector3.Up).Of(outside, .5f); }
    }
    Craft Boat_(bool ski, double x, double y, double a, double z, int hue)
    {
        string[] main = { "#1f5f9a", "#b3261f", "#e8e4d8", "#1d6b4a", "#d98a14" }; string M = main[hue % 5], W = "#ece8dc"; var c = new Craft { Ski = ski, X = x, Y = y, A = a, Z = z, HomeX = x, HomeY = y, HomeA = a, Root = new Node3D(), Helm = new Node3D() }; root.AddChild(c.Root); c.Root.AddChild(c.Helm); var f = new Forge(); var h = new Forge();
        if (ski)
        {
            c.Len = 32; c.Wid = 11; c.Deck = 1; c.Foot = -6; c.Hold = 7; c.Root.RemoveChild(c.Helm); c.Root.AddChild(c.Pole = new Node3D { Position = SkiHinge }); var neck = new Node3D { Position = new(-15.4f, -.63f, 0), Rotation = new(0, 0, SkiLift) }; c.Pole.AddChild(neck); neck.AddChild(c.Helm); var coat = Ski.Coat(world); c.Pole.AddChild(new MeshInstance3D { Mesh = Ski.Part(1), MaterialOverride = coat, VisibilityRangeEnd = 400 }); c.Root.AddChild(new MeshInstance3D { Mesh = Ski.Part(0), MaterialOverride = coat, VisibilityRangeEnd = 700 }); c.Helm.AddChild(new MeshInstance3D { Mesh = Ski.Part(2), MaterialOverride = coat, VisibilityRangeEnd = 120 }); c.Root.Transform = Rides(c, 0); return c;
        }
        else
        {
            c.Len = 82; c.Wid = 31; c.Deck = 1.7f; c.Foot = -5; c.Hold = 8.6f; Hull(f, M, W, "#cfc8b4", 1, 2.4f, (-38, 13, -4.5f, .5f, 9), (-20, 15, -5.4f, .3f, 9), (4, 15.4f, -5.6f, .8f, 9.6f), (22, 12, -4.8f, 2.4f, 11), (34, 6, -2, 5.5f, 12.6f), (41, .3f, 4.5f, 10, 13.8f));
            f.Of("#8a6a42", .2f).Box(-26, 6, -20, 7, 12, .2f).Box(16, 7, 21, 8, 10.4f, .2f).Of(W, .45f).Plate(4.6f, .5f, 0, 2.5f, 1, 9, 1, 9.6f, 13, 6.4f, 15.4f, 2, 13.6f).Of("#1a1b1e", .6f).Box(3.6f, 14, 6, 15.2f, 3.4f, .2f);
            // the outboard on the back of it
            f.Of("#22252a", .5f).Plate(2.8f, .8f, 0, -45, 11, -38.4f, 11, -38, 18, -39.5f, 20, -44, 20, -45.5f, 17).Of(M, .6f).Box(-45.6f, 14.2f, -38, 15.4f, 2.9f, .1f).Of("#22252a", .4f).Box(-43, -6, -40.2f, 11.2f, 1.1f, .3f).Of("#3a3d42", .4f).Tube(new(-44.4f, -6.4f, 0), new(-39, -6.4f, 0), 1.3f).Of("#c8502a", .2f).Box(-34, 1.4f, -27, 6, 3.2f, .3f, 7).Of("#3a7a52", .1f).Tube(new(24, 1.4f, -2), new(24, 3.4f, -2), 3.2f);
            h.Of("#17181a", .3f).Tube(new(2, 0, 0), new(0, 0, 0), .7f); for (int i = 0; i < 16; i++) { float p = i * MathF.Tau / 16, q = (i + 1) * MathF.Tau / 16; h.Tube(new(0, MathF.Cos(p) * 3.4f, MathF.Sin(p) * 3.4f), new(0, MathF.Cos(q) * 3.4f, MathF.Sin(q) * 3.4f), .42f); } foreach (float p in new[] { 0f, 2.1f, 4.2f }) h.Tube(new(0, 0, 0), new(0, MathF.Cos(p) * 3.4f, MathF.Sin(p) * 3.4f), .32f); c.Helm.Position = new(1.4f, 13, 0);
        }
        // (that's it from far off. Up close it's the one out of Blender)
        var far = new Node3D(); c.Root.AddChild(far); Put_(far, f); Put_(far, h); void Range(Node n) { if (n is GeometryInstance3D g) g.VisibilityRangeBegin = 620; foreach (var q in n.GetChildren()) Range(q); } Range(far); var paint = Ski.Coat(world, M); c.Root.AddChild(new MeshInstance3D { Mesh = Ski.Boat(0), MaterialOverride = paint, VisibilityRangeEnd = 620 }); c.Helm.AddChild(new MeshInstance3D { Mesh = Ski.Boat(1), MaterialOverride = paint, VisibilityRangeEnd = 300 }); c.Root.Transform = Rides(c, 0); return c;
    }
    /// what the pole swings on, and how far up it comes: it lies down along the top till somebody's on. And where a hand goes on the bars
    static readonly Vector3 SkiHinge = new(11.17f, 4.96f, 0); const float SkiLift = 1; static Vector3 SkiGrip(int s) => new(-1.12f, .67f, s * 3.7f);
    Transform3D Rides(Craft c, double dt)
    {
        double w = t + c.HomeX * .01, v = Math.Min(1, Math.Abs(c.V) / 420), hop = v * (c.Ski ? 1.6 : 1), lift = Math.Sin(w * 1.3) * .7 + Math.Sin(w * 2.1 + 1) * .3 + Math.Sin(t * (7 + v * 6)) * .5 * hop; if (c.Row != null) { double q = Math.Min(1, dt * 5), roll = Math.Sin(w * .9 + 2) * .012 + c.Steer * .03, dip = Math.Sin(w * 1.1) * .002 + (Crewed(c) ? Math.Cos(c.Row.Ph * Math.Tau) * .004 : 0); c.Pitch += (dip - c.Pitch) * q; c.Roll += (roll - c.Roll) * q; return new Transform3D(new Basis(Vector3.Up, (float)-c.A) * new Basis(Vector3.Back, (float)c.Pitch) * new Basis(Vector3.Right, (float)c.Roll), new Vector3((float)c.X, (float)(c.Z + .12 + lift * .14), (float)c.Y)); } double pi = Math.Sin(w * 1.1) * .012 + v * (c.Ski ? .10 : .075) * Math.Sign(c.V) + Math.Sin(t * (6 + v * 5) + 1) * .018 * hop, ro = Math.Sin(w * .9 + 2) * .025 + c.Steer * v * (c.Ski ? .42 : .2); double k = dt <= 0 ? 1 : Math.Min(1, dt * 5); c.Pitch += (pi - c.Pitch) * k; c.Roll += (ro - c.Roll) * k; if (c.Ski) { c.Up += ((Crewed(c) ? 1 : 0) - c.Up) * (dt <= 0 ? 1 : Math.Min(1, dt * 7)); c.Pole.Rotation = new Vector3(0, 0, (float)(-SkiLift * c.Up)); }
        return new Transform3D(new Basis(Vector3.Up, (float)-c.A) * new Basis(Vector3.Back, (float)c.Pitch) * new Basis(Vector3.Right, (float)c.Roll), new Vector3((float)c.X, (float)(c.Z + (c.Ski ? .5 : 1.4) + lift * (c.Ski ? .7 : 1) + v * (c.Ski ? 1.9 : 1.4)), (float)c.Y));
    }
    Craft CraftBy(double far) { Craft b = null; foreach (var c in craft) { if (Crewed(c)) continue; double d = Far(c.X, c.Y, px, py) - c.Len * .3; if (d < far) { far = d; b = c; } } return b; }
    void Board(Craft c) { if (car != null || jack != null || MeDown || liftT >= 0 || inRoom != null) return; boat = c; if (c.Row != null) KickOff(c); swims = false; pvx = pvy = 0; aiming = false; yaw = pface = c.A; chase = false; At("bump", px, py, .4f, 1.4f); Say(c.Row != null ? One(new[] { "Backwards. Who thought o' that", "It's no wider than meself", "In, out. In, out. How hard can it be" }, rnd2) : c.Ski ? One(new[] { "Hold on til the cap", "He'll not miss it", "It's only a lend" }, rnd2) : One(new[] { "Captain Dezzie, reportin'", "It's only a lend. The river's big", "There's no roads out there. No guards either" }, rnd2)); }
    /// how high he stands wherever he is: on the ground, on the boards of a boat, or up to his neck in the river
    double Footing(double x, double y) { if (boat != null) return boat.Z + boat.Deck; double d = Depth(x, y, out double z); return d > Afoot ? z - 14 : feel.Ground(x, y); }
    /// knocked off it: over the side and into the water
    void Overboard() { if (boat is not { } c) return; boat = null; swims = false; px = c.X - Math.Sin(c.A) * (c.Wid / 2 + 5); py = c.Y + Math.Cos(c.A) * (c.Wid / 2 + 5); At("splash", px, py); }
    /// off it: on to dry land or a jetty if there's any near enough, and over the side if not
    void Ashore()
    {
        var c = boat; boat = null; (double x, double y, double d) best = (0, 0, 1e9); for (double r = c.Wid / 2 + 6; r <= 34 + c.Len * .85; r += 7) for (int i = 0; i < 24; i++) { double a = i * Math.Tau / 24, x = c.X + Math.Cos(a) * r, y = c.Y + Math.Sin(a) * r; if (r < best.d && Depth(x, y, out _) < 6 && Math.Abs(feel.Ground(x, y) - c.Z) < 26 && !feel.Inside(x, y, 7)) best = (x, y, r); } if (best.d < 1e8) { px = best.x; py = best.y; swims = false; } else { px = c.X - Math.Sin(c.A) * (c.Wid / 2 + 9); py = c.Y + Math.Cos(c.A) * (c.Wid / 2 + 9); swims = Depth(px, py, out _) > Afoot; if (swims) At("splash", px, py); } pvx = pvy = 0; pface = c.A; cinit = false; eyeZ = double.NaN; gz = py; gx = px;
    }
    /// F, or the top button, before cars are thought of. True: it was for this
    bool FoyleClimb() { if (boat != null) { Ashore(); return true; } if (car != null || jack != null || MeDown) return false; var c = CraftBy(swims ? 34 : 40); if (c == null) return false; foreach (var q in cars) if (Far(q.Sim.X, q.Sim.Y, px, py) < Far(c.X, c.Y, px, py) && Far(q.Sim.X, q.Sim.Y, px, py) < 62) return false; Board(c); return true; }

    /// every frame, whatever he's at: the ones near him ride the water, and one left out goes home when he's well away
    void FoyleOn(double dt)
    {
        foreach (var c in craft)
        {
            double d = Far(c.X, c.Y, px, py); if (!Crewed(c)) { if (d > 5200 && (c.X != c.HomeX || c.Y != c.HomeY)) { c.X = c.HomeX; c.Y = c.HomeY; c.A = c.HomeA; c.V = c.Vx = c.Vy = 0; c.Root.Transform = Rides(c, 0); } if (d > 3000) continue; Drift(c, default, dt); } if (d < 3000) c.Root.Transform = Rides(c, dt); c.Helm.Rotation = c.Ski ? new Vector3(0, (float)(-c.Steer * .5), 0) : new Vector3((float)(-c.Steer * 1.6), 0, 0); if (c.Row != null) { if (!Crewed(c) && (c.Up > 0 || c.V != 0 || d < 500)) { c.Up = Math.Max(0, c.Up - dt * 1.4); Sculls(c, c.Row.Turn + (Parked - c.Row.Turn) * (float)Math.Min(1, dt * 3), 1, 0, dt); } continue; }
            if (sound is { Ready: true }) { putter ??= Putter(sound.SR); var p = Place(c.X, c.Y); bool on = Crewed(c) || Math.Abs(c.V) > 25; if (!on) { if (c.Hum != null) { c.Hum.Gone = true; c.Hum = null; } } else { c.Hum ??= sound.Start(putter); float v = (float)Math.Min(1.3, Math.Abs(c.V) / 420); c.Hum.F = (c.Ski ? 1.25f : .8f) * (.55f + v * 1.15f); c.Hum.In = .9f; c.Hum.Tone = 900 + v * 3800; c.Hum.Vol = p.g * (.16f + v * .2f); c.Hum.Pan = p.pan; } }
        }
        BoatSays();
    }
    void BoatSays()
    {
        if (car == null && boat == null && inRoom == null && !MeDown && jack == null && CraftBy(swims ? 34 : 40) is { } near) Offer(near.Row != null ? "Get in the rowing boat" : near.Ski ? "Get on the jet ski" : "Get in the boat", Far(near.X, near.Y, px, py) * .5, () => Board(near)); else if (boat != null && Math.Abs(boat.V) < 70) Offer("Get off", 1, Ashore);
    }
    // a two-stroke, going round without a join
    static float[] Putter(float sr) { int beat = (int)(sr / 74), n = beat * 24; var d = new float[n]; var r = new Random(3); for (int i = 0; i < n; i++) { int k = i % beat; float a = (float)k / beat, hit = MathF.Exp(-a * 7) * MathF.Sin(a * MathF.Tau * 2.3f), rough = ((float)r.NextDouble() - .5f) * MathF.Exp(-a * 4) * .5f; d[i] = (hit * (i / beat % 2 == 0 ? 1 : .82f) + rough) * .7f; } return d; }

    /// the jetties are only boards to walk on as far as the ground knows, so the boats are kept out of them here: the whole hull against the whole jetty, and out by the shortest way
    void OffDocks(Craft c)
    {
        double hx = Math.Cos(c.A), hy = Math.Sin(c.A), hl = c.Len / 2, hb = c.Row != null ? 3.9 : c.Wid / 2; foreach (var d in docks)
        {
            double half = (d.len + 8) / 2, X = c.X - d.x - d.dx * (half - 8), Y = c.Y - d.y - d.dy * (half - 8); if (X * X + Y * Y > (half + hl + 40) * (half + hl + 40)) continue; double least = 1e9, nx = 0, ny = 0;
            foreach (var (ax, ay) in new[] { (d.dx, d.dy), (-d.dy, d.dx), (hx, hy), (-hy, hx) }) { double at = X * ax + Y * ay, o = half * Math.Abs(d.dx * ax + d.dy * ay) + d.hw * Math.Abs(-d.dy * ax + d.dx * ay) + hl * Math.Abs(hx * ax + hy * ay) + hb * Math.Abs(-hy * ax + hx * ay) - Math.Abs(at); if (o <= 0) { least = 0; break; } if (o < least) { least = o; int s = at < 0 ? -1 : 1; nx = ax * s; ny = ay * s; } }
            if (least <= 0) continue; c.X += nx * least; c.Y += ny * least; double inn = -(c.Vx * nx + c.Vy * ny); if (inn <= 0) continue; if (inn > 40 && c == boat) At("bump", c.X, c.Y, (float)Math.Min(1, inn / 260), .8f); c.Vx += inn * nx * 1.25; c.Vy += inn * ny * 1.25; c.V = c.Vx * hx + c.Vy * hy;
        }
    }
    /// how far a spot is from the nearest boards
    double ToDock(double x, double y) { double b = 1e9; foreach (var d in docks) { double X = x - d.x, Y = y - d.y, u = Math.Clamp(X * d.dx + Y * d.dy, -8, d.len); b = Math.Min(b, Far(X, Y, d.dx * u, d.dy * u) - d.hw); } return b; }
    void Drift(Craft c, Pedals p, double dt)
    {
        using var lev = Feel.From(c.Z); if (c.Row != null) Rowed(c, p, dt); else {
        double top = c.Ski ? 600 : 400, push = c.Ski ? 330 : 165; if (p.Boost && c == boat && wind > .02) { top *= 1.25; push *= 1.3; wind = Math.Max(0, wind - dt * .12); } if (p.Up) c.V += push * (.35 + .65 * p.UpAmt) * Math.Max(0, 1 - c.V / top) * 1.25 * dt; if (p.Down) c.V -= push * (c.V > 0 ? 1.3 : .5) * dt; c.V -= c.V * (p.Up ? .12 : .42) * dt; c.V = Math.Max(c.V, -90); c.Steer += (p.Steer - c.Steer) * Math.Min(1, dt * 5); c.A += c.Steer * (c.Ski ? 1.75 : .95) * Math.Min(1, Math.Abs(c.V) / 120) * Math.Sign(c.V) * dt; }
        double u = Math.Abs(c.V), g = Math.Min(1, (c.Ski ? 2.1 : 1.3) * dt), hx = Math.Cos(c.A), hy = Math.Sin(c.A); c.Vx += (hx * c.V - c.Vx) * g; c.Vy += (hy * c.V - c.Vy) * g; double ox = c.X, oy = c.Y; c.X += c.Vx * dt; c.Y += c.Vy * dt; if (u < .5 && c != boat) { Wakes(c, dt); return; }
        // the bank, whichever end of it gets there first; and whatever stands in the water
        foreach (double e in c.Row != null ? new[] { c.Len * .48, c.Len * .25, 0, -c.Len * .25, -c.Len * .48 } : new[] { c.Len * .42, 0, -c.Len * .4 }) { double x = c.X + hx * e, y = c.Y + hy * e, w = feel.Water(x, y, out _); double dp = Depth(x, y, out double z); if (z != 0 || dp > 0) c.Z += (z - c.Z) * Math.Min(1, dt * 2); if (dp > 5 || w < -40) continue; var (gx, gy) = OffBank(x, y); if (gx == 0 && gy == 0) { c.X = ox; c.Y = oy; c.V *= -.2; c.Vx = c.Vy = 0; break; } double inn = c.Vx * gx + c.Vy * gy; if (inn > 0) { if (inn > 70 && c == boat) At("bump", x, y, (float)Math.Min(1, inn / 260), .8f); c.Vx -= inn * gx * 1.25; c.Vy -= inn * gy * 1.25; c.V = (c.Vx * hx + c.Vy * hy) * .92; } c.X -= gx * Math.Min(6, (6 - dp) * .5 + .4); c.Y -= gy * Math.Min(6, (6 - dp) * .5 + .4); }
        double qx = c.X, qy = c.Y; foreach (double e in c.Row != null ? new[] { c.Len * .45, 0, -c.Len * .45 } : new[] { 0.0 }) { double ax = c.X + hx * e, ay = c.Y + hy * e, bx = ax, by = ay; foreach (var b in feel.BoxesBy(ax, ay)) if (!b.Low) Feel.PushOut(ref ax, ref ay, b.X, b.Y, b.W / 2, b.H / 2, b.A, c.Row != null ? 4 : c.Wid * .55); c.X += ax - bx; c.Y += ay - by; } if (qx != c.X || qy != c.Y) { c.V *= .9; } foreach (var o in craft) if (o != c) { double dx = c.X - o.X, dy = c.Y - o.Y, m = (c.Wid + o.Wid) * .62, d = Math.Sqrt(dx * dx + dy * dy); if (d < m && d > .1) { dx /= d; dy /= d; c.X += dx * (m - d) * .5; c.Y += dy * (m - d) * .5; o.X -= dx * (m - d) * .5; o.Y -= dy * (m - d) * .5; o.Vx = o.V = o.Vy = 0; c.V *= .97; OffDocks(o); } } OffDocks(c);
        Wakes(c, dt);
    }

    void Wakes(Craft c, double dt) { double v = Math.Sqrt(c.Vx * c.Vx + c.Vy * c.Vy); if (c.Wake == null) { if (Far(c.X, c.Y, px, py) > 900) return; root.AddChild(c.Wake = new Wake(world, c.Row != null ? 2 : c.Ski ? 0 : 1)); } c.Wake.Tick((float)dt, new Vector3((float)c.X, (float)c.Z, (float)c.Y), (float)c.A, new Vector3((float)c.Vx, 0, (float)c.Vy), (float)Math.Min(1, v / 420), (float)c.Steer, cam.Position * World.U); }

    /// true while he's in the water or on it: that's all he's doing
    bool Afloat(double dt)
    {
        if (inRoom != null || car != null || MeDown || liftT >= 0) { swims = false; return false; }
        if (boat != null && Far(px, py, boat.X, boat.Y) > 60) { boat = null; swims = false; cinit = false; }   // (somebody has put him somewhere else: the barracks, the hospital, the start of a job)
        if (boat != null) { Helmed(dt); return true; }
        double d = Depth(px, py, out double z); if (!swims && d > Afoot + 1.5 && feel.Water(px, py, out _) < -3) { swims = true; swimK = 0; swimA = 0; aiming = false; At("splash", px, py, .8f); swamFor = 0; if (weapon != 0) Say("Ye put it away. It'd only rust"); } else if (swims && d < Afoot) { swims = false; cinit = false; eyeZ = double.NaN; } if (!swims) return false;
        gun.Visible = dot.Visible = false; lmb = false; swamFor += dt; PadLook(dt); var (f, r) = Stick(); double l = Math.Min(1, Math.Sqrt(f * f + r * r)); bool fast = (K(Key.Shift) || Btn(JoyButton.A)) && wind > .02 && l > .1; wind = fast ? Math.Max(0, wind - dt * .07) : Math.Min(1, wind + dt * .05); double a = yaw + Math.Atan2(r, f), top = (fast ? 62 : 34) * l, tx = Math.Cos(a) * top, ty = Math.Sin(a) * top, q = Math.Min(1, dt * 2.2); if (l < .08) tx = ty = 0; pvx += (tx - pvx) * q; pvy += (ty - pvy) * q; px += pvx * dt; py += pvy * dt; Push(ref px, ref py, 8, false); foreach (var c in craft) { double ca = Math.Cos(c.A), sa = Math.Sin(c.A); Feel.PushOut(ref px, ref py, c.X, c.Y, c.Len * .42, c.Wid * .42, c.A, 5); }
        double v = Math.Sqrt(pvx * pvx + pvy * pvy); if (v > 4) pface += CarSim.WrapA(Math.Atan2(pvy, pvx) - pface) * Math.Min(1, dt * 4); else if (first) pface += CarSim.WrapA(yaw - pface) * Math.Min(1, dt * 3); swimK += (Math.Clamp(v / 26, 0, 1) - swimK) * Math.Min(1, dt * 2.6); swimA += dt * (1.9 + v * .085); Swimmer(z, dt); Over(dt, px, py, z, pface, 92, 34, false, z + 6.5 + Math.Sin(swimA) * .8);
        if (v > 12 && (swimSplash -= dt * (1 + v * .03)) < 0) { swimSplash = .55; At("splash", px, py, fast ? .22f : .1f, 1.5f); for (int i = 0; i < (fast ? 5 : 2); i++) reek.Smoke(new((float)(px + Math.Cos(pface) * Rn(-12, 10) + Rn(-5, 5)), (float)z + 1, (float)(py + Math.Sin(pface) * Rn(-12, 10) + Rn(-5, 5))), new(Rn(-10, 10), Rn(12, 30), Rn(-10, 10)), 1, Rn(3, 7), .6f, new Color(.82f, .86f, .88f, .3f), -60, 1.2f); } return true;
    }
    // how he lies in it: on his front with one arm after the other over the water, legs going; stopped, he's upright, treading it, with his head out
    void Swimmer(double z, double dt)
    {
        float k = (float)swimK, lean = Mathf.Lerp(.22f, 1.34f, k); var f = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); var r = new Vector3(-f.Z, 0, f.X); var up = Vector3.Up; me.Root.Visible = true; me.Show(px, py, z, pface, 0, dt); var m = me.Take(); float roll = MathF.Sin((float)swimA) * .32f * k, bob = MathF.Sin((float)swimA * 2) * .5f; var hip = Limbs.Hip(m); var turn = new Basis(f, roll) * new Basis(up.Cross(f), lean); var at = new Vector3(0, Mathf.Lerp(-9.6f, -2.6f, k) + bob, 0) - f * (3 * k); Limbs.All(m, new Transform3D(turn, at - turn * hip), m);
        Limbs.Turn(m, Limbs.Skull, m[Rag.Neck] * new Vector3(-.02f, 1.475f, 0), up.Cross(f), -lean * .72f); var body = turn * up; var front = turn * f;
        foreach (bool right in new[] { false, true }) { int s = right ? 1 : -1; var S = Rag.Joint(m, right ? Rag.ArR : Rag.ArL, right ? Rag.SR : Rag.SL); float p = (float)swimA + (right ? 0 : MathF.PI), c = MathF.Cos(p), n = MathF.Sin(p); var crawl = S + body * (9.4f * c) + (n > 0 ? up * (5.2f * n) + r * s * (2.4f * n) : front * (-6.6f * n)); var tread = S + r * s * (6.5f + 1.6f * MathF.Sin((float)swimA * 1.4f)) + f * (4 + 2 * MathF.Cos((float)swimA * 1.4f)) - up * 2.2f; Rag.Reach(m, right, tread.Lerp(crawl, k), (n > 0 ? up * k : -up) + r * s); Rag.Fist(m, right, .12f); var H = Rag.Joint(m, Rag.Pel, right ? Rag.HR : Rag.HL); float g = MathF.Sin((float)swimA * 3 + (right ? 0 : MathF.PI)), e = MathF.Sin((float)swimA * 1.2f + (right ? 0 : MathF.PI)); var kick = H - body * 11.4f + front * (-2.2f * g); var pedal = H - up * (9.6f + 1.4f * e) + r * s * 2.4f + f * (2.4f * e + 1); Rag.Leg(m, right, pedal.Lerp(kick, k), front); } me.Lay(m, px, z, py);
    }
    // on his feet at the wheel of it, or stood up on the jet ski
    void Helmed(double dt)
    {
        if (boat.Row != null) { Rower(dt); return; }
        var c = boat; PadLook(dt); BoatGun(c, dt); var p = Hands(); Drift(c, p, dt); wind = p.Boost ? wind : Math.Min(1, wind + dt * .05); c.Root.Transform = Rides(c, dt); c.Helm.Rotation = c.Ski ? new Vector3(0, (float)(-c.Steer * .5), 0) : new Vector3((float)(-c.Steer * 1.6), 0, 0); px = c.X; py = c.Y; pvx = c.Vx; pvy = c.Vy; if (Math.Abs(c.V) > 40 && t - lookT > 1.3 && boatT <= 0) yaw += CarSim.WrapA(c.A - yaw) * Math.Min(1, dt * 1.8);
        var T = c.Root.Transform; var foot = T * new Vector3(c.Foot, c.Deck, 0); var f = T.Basis.X.Normalized(); var r = T.Basis.Z.Normalized(); var up = T.Basis.Y.Normalized(); me.Root.Visible = true; boatTurn += (Math.Clamp(CarSim.WrapA(yaw - c.A), c.Ski ? -1.3 : -3.14, c.Ski ? 1.3 : 3.14) * (boatT > 0 ? 1 : 0) - boatTurn) * Math.Min(1, dt * 12); pface = c.A + boatTurn; float free = Ease(aimK); me.Show(foot.X, foot.Z, foot.Y, pface, 0, dt); var m = me.Take(); var flat = new Vector3((float)Math.Cos(c.A), 0, (float)Math.Sin(c.A)); var lay = new Basis(f, up, r) * new Basis(flat, Vector3.Up, new Vector3(-flat.Z, 0, flat.X)).Inverse(); Limbs.All(m, new Transform3D(lay, Vector3.Zero), m); float v = (float)Math.Min(1, Math.Abs(c.V) / 420); Limbs.Stoop(m, lay * new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)), (c.Ski ? .30f + .16f * v : .08f) * (1 - .8f * free), c.Ski ? 2.4f + 1.4f * v : .7f, (c.Ski ? 2.8f + 1.6f * v : .4f) * (1 - .6f * free));
        bool out_ = boatT > 0 && Ranged; gun.Visible = out_ && scopeK < .5; if (out_) { Out(weapon); Held(m, Now, foot, dt); handsN = Engine.GetProcessFrames(); }   // (one hand stays on it if one hand does for the gun, and he's not turned right away)
        var H = c.Ski ? T * c.Pole.Transform * c.Pole.GetChild<Node3D>(0).Transform * c.Helm.Transform : T * c.Helm.Transform; foreach (bool right in new[] { false, true }) { if (out_ && (right || Now.Grip != Grip.Short || Math.Abs(boatTurn) > .8 || loadT > 0)) continue; int s = right ? 1 : -1; var g = H * (c.Ski ? SkiGrip(s) : new Vector3(-.4f, .9f, s * 3.3f)) - foot; Rag.Reach(m, right, g - f * .5f, -up + r * s * .6f); Rag.Fist(m, right, .9f); } me.Lay(m, foot.X, foot.Y, foot.Z); double dist = (c.Ski ? 128 : 178) * (1 - .3 * sightK); Over(dt, c.X, c.Y, c.Z, c.A, dist, c.Ski ? 44 : 60, true, foot.Y + me.Eye); cam.Fov -= (float)(12 * sightK); Scope(dt);
    }
    // ---- a gun, out on the water: anything he has in the boat, and what he can hold in the one hand on the jet ski. The left button or RB fires, as in a car, for the triggers drive it. boatT: how long more he has it out
    double boatT, boatTurn; bool boatFire; bool Handy(int i) => arms[i].Grip is Grip.Long or Grip.Short or Grip.Throw && (boat is not { Ski: true } || arms[i].Window);
    void BoatGun(Craft c, double dt)
    {
        dot.Visible = false; bool now = lmb, held = Btn(JoyButton.RightShoulder) || Btn(JoyButton.X) || MouseHeld || forced, aim = rmb || aimAt != null; lmb = false; if (net == Net.Hauling) { now = held = aim = boatFire = false; boatT = 0; } bool wants = (now || boatFire || held && trigOn || aim) && !wheelOpen;
        if (wants && !Handy(weapon)) { int b = -1; foreach (int i in new[] { Gid.Smg, Gid.Rifle, Gid.Pistol, Gid.Revolver, Gid.Pump, Gid.Shotgun, Gid.Sawn, Gid.Hunting, Gid.Bomb }) if (has[i] && Handy(i) && loaded[i] + spare[i] > 0) { b = i; break; } if (b < 0) { if (now) Say(One(new[] { "Ye've nothin' that'd reach them from here", "Ye'd need a gun for that. Or longer arms" }, rnd2)); wants = now = held = aim = boatFire = false; boatT = 0; } else Take(b); }
        if (wants) boatT = 1.8; else boatT = Math.Max(0, boatT - dt); if (boatWas && !aim && !wants) boatT = Math.Min(boatT, .15); boatWas = aim; if (loadT > 0 && boatT > 0) boatT = Math.Max(boatT, .3);
        aiming = aim && wants; sightK += ((aiming ? 1 : 0) - sightK) * Math.Min(1, dt * 13); aimK += ((boatT > 0 ? 1 : 0) - aimK) * Math.Min(1, dt * 13);
        // (the first shot waits till it's up, if he's let go of the button by then or not)
        if (now) boatFire = true; if (wheelOpen) boatFire = false; if (boatFire && aimK > .6) { boatFire = false; Pull(true, held); } else Pull(false, held);
    }
    bool boatWas;
    // the camera out there: behind him, over the water and not under it. eye: how high his own eyes are, if he's looking out of them
    double lidK, lidY;
    void Over(double dt, double x, double y, double z, double face, double far, double high, bool rides, double eye)
    {
        if (first) { double cy0 = Math.Cos(yaw), sy0 = Math.Sin(yaw); cam.Transform = new Transform3D(new Basis(Vector3.Up, (float)(-yaw - Math.PI / 2)) * new Basis(Vector3.Right, (float)-gaze), P(rides ? x + Math.Cos(face) * (boat.Foot + 3.4) : x + cy0 * 3, eye, rides ? y + Math.Sin(face) * (boat.Foot + 3.4) : y + sy0 * 3)); cam.Fov = 70; cinit = false; return; }
        if (!cinit) { cinit = true; gx = x; gz = y; gy = z; cd = far; } double k = Math.Min(1, dt * (rides ? 20 : 12)); gx += (x - gx) * k; gz += (y - gz) * k; gy += (z - gy) * Math.Min(1, dt * 6); double p = Math.Max(.1, pitch + .02), cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(p), sp = Math.Sin(p), v = Math.Sqrt(pvx * pvx + pvy * pvy); cd += (far + (rides ? v * .05 : 0) - cd) * Math.Min(1, dt * 3); double X = gx - cy * cp * cd, Z = gz - sy * cp * cd, Y = Math.Max(gy + high * .55 + sp * cd, Math.Max(gy + 7, feel.Ground(X, Z) + 9)); double lid = Math.Min(City.Lid(X, Z, 110), City.Lid(gx, gz, 110)); if (lid < 1e8) lidY = lid - 5; lidK += ((lid < 1e8 ? 1 : 0) - lidK) * Math.Min(1, dt * 6); Y += (Math.Min(Y, Math.Max(lidY, gy + 12)) - Y) * lidK; /* (and down, to go under the Craigavon Bridge) */ double K = rides ? Ease(aimK) : 0, side = 17 * K, tilt = K * Math.Min(0, pitch + .02 - p), run_ = cp * cd + 60, drop = Y - (gy + high * .45 - sp * 30); /* with a gun out: over his shoulder, and up as far as he likes to look */ X -= sy * side; Z += cy * side; cam.Position = P(X, Y, Z); cam.LookAt(P(X + cy * run_, Y - Math.Tan(Math.Atan2(drop, run_) + tilt) * run_, Z + sy * run_)); cam.Fov = (float)(60 + (rides ? Math.Min(12, v * .02) : 0));
    }
}
