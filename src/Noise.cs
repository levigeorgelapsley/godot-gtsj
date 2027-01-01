using Godot;
using System;
using System.Collections.Generic;

/// What there is to hear, and how loud from where he is: engines and gears, tyres and wind, steps, blows, birds. Sound.cs does the mixing. The numbers are the browser game's (sound/sound.js, game/moves.js, game/combat.js), but for the shotgun, which it hadn't got.
/// --ears tries every recording and engine. --wav=FILE.wav with any other test and --fixed-fps 60 writes down what would have been heard
public partial class Main
{
    partial class Walker { public double Foot, Spoke = -9; public float Pitch; }
    Sound sound; readonly Dictionary<Car, Motor> motors = new(); double noiseT, waterT, water, amb = 3, footAt, turboWas, breathT, hornT = -9, cryT = -9; bool inTownNow, soundOff; List<Vector2> wav; double wavOwed; bool rode; readonly List<(double d, Car c)> nearby = new();
    // each car: whose engine, how often it fires (times a second) ticking over and flat out, how loud, how bright, its gears
    record struct Make(string Bank, float Lo, float Hi, float G, float Top, int Gears, string Horn, float HornRate = 1);
    static Make MakeOf(string n) => n switch { "micra" => new("micra", 27, 135, .85f, 4600, 5, "horn_polo", 1.18f), "subaru" => new("subaru", 30, 188, 1.15f, 6000, 5, "horn_polo", .9f), "tractor" => new("tractor", 25, 78, 1.3f, 3200, 3, "horn_big", 1.1f), "van" => new("van", 25, 80, 1.1f, 3600, 4, "horn_van"), _ => Showroom.Of(n) is { } f ? new(f.Bank, f.Lo, f.Hi, f.Loud, f.Bank == "tractor" ? 3300 : f.Bank == "van" ? 3700 : 5200, f.Gears, f.Horn, f.HornRate) : new("polo", 25, 128, 1, 5200, 5, "horn_polo") };
    static readonly double[][] Ratios = { null, null, null, new[] { .3, .6, 1.02 }, new[] { .2, .4, .66, 1.02 }, new[] { .15, .3, .48, .7, 1.02 } };
    class Motor { public Make M; public Sound.Engine E; public int Gear; public double Rpm, Load, Cut, V0, Foot, Hunt, Was, Lock; }

    void SoundOn() { sound = new Sound(this, !args.ContainsKey("wav") && !args.ContainsKey("ears")); if (args.ContainsKey("wav")) wav = new(); if (args.ContainsKey("mute")) sound.Volume = 0; CarSim.Knock = (x, y, kind, g, gap) => { At(kind, x, y, (float)g, 1, 0, gap); if (kind == "crash" && g > .55) { At("glass", x, y, (float)g * .8f, 1, .03, .3); At("tinkle", x, y, (float)g * .7f, 1, .35, .5); } }; CarSim.Brush = Brushed; if (args.ContainsKey("ears")) { EarTest(); GetTree().Quit(); } }
    public override void _ExitTree() { Watch.Close(); LinkClose(); CarSim.Knock = null; CarSim.Brush = null; sound?.Stop(); if (sound == null) return; if (sound.Trouble != "") GD.PrintErr("sound: " + sound.Trouble); if (wav != null) Wav(args["wav"]); else if (args.Count > 0 && sound.Mixed > 0) GD.Print($"sound: {sound.Mixed / sound.SR:0.0} s mixed, {sound.MixMs / (sound.Mixed / sound.SR) / 10:0.0}% of one core; ran dry {sound.Skips} times, at worst {sound.Low / sound.SR * 1000:0} ms in hand; loudest {sound.Peak:0.00}"); }

    // ---- where a thing is, from his ears: how loud, how far to one side, how dulled
    (double x, double y, double a, double vx, double vy) Ears() => car != null ? (car.Sim.X, car.Sim.Y, car.Sim.Angle + (first ? headY : 0), car.Sim.Vx, car.Sim.Vy) : (px, py, yaw, pvx, pvy);
    (float g, float pan, float far, double d) Place(double x, double y) { var h = Ears(); double dx = x - h.x, dy = y - h.y, d = Math.Sqrt(dx * dx + dy * dy), side = d > 1 ? (-dx * Math.Sin(h.a) + dy * Math.Cos(h.a)) / d : 0; return ((float)(130 / (130 + Math.Max(0, d - 70)) * Math.Clamp((2600 - d) / 900, 0, 1)), (float)(side * Math.Clamp(d / 160, 0, .8)), (float)Math.Clamp((d - 150) / 2200, 0, 1), d); }
    void At(string kind, double x, double y, float g = 1, float rate = 1, double wait = 0, double gap = 0) { if (sound == null) return; var p = Place(x, y); if (p.g > .02f) sound.Play(kind, t, g * p.g, rate, p.pan, p.far, wait, gap); }
    // a car going through a hedge: twigs and leaves off it, and the swish of them
    static readonly Color[] cLeaf = { new(.16f, .34f, .06f, .9f), new(.28f, .44f, .10f, .9f), new(.09f, .20f, .04f, .9f), new(.24f, .17f, .08f, .8f) };
    void Brushed(double x, double y, double h, CarSim c)
    {
        double v = Math.Sqrt(c.Vx * c.Vx + c.Vy * c.Vy); if (v < 25) return; var p = Place(x, y); if (p.d > 1500) return; float k = (float)Math.Clamp(v / 420, .12, 1); Synth(Sound.Wave.Hiss, Rn(2600, 4200), Rn(900, 1500), Rn(.09, .17), .16f + k * .34f, x, y); if (v > 160) At("bump", x, y, k * .35f, 1.8f, 0, .3); if (reek == null || p.d > 1100) return; float g = (float)feel.Ground(x, y);
        for (int i = 0; i < 4 + (int)(k * 7); i++) reek.Chunk(new((float)x + Rn(-14, 14), g + Rn(8, h + 4), (float)y + Rn(-14, 14)), new Vector3((float)c.Vx * Rn(.3, 1.1) + Rn(-70, 70), Rn(90, 230) * (.55f + k * .6f), (float)c.Vy * Rn(.3, 1.1) + Rn(-70, 70)), new Vector3(Rn(1.2, 2.8), .16f, Rn(.8, 1.7)), cLeaf[rnd2.Next(4)], Rn(2.5, 6)); if (c.Player && v > 160) c.Shake = Math.Max(c.Shake, k * 7);
    }
    void Synth(Sound.Wave k, float f0, float f1, float s, float g, double x, double y, double wait = 0) { if (sound == null) return; var p = Place(x, y); float q = (float)Math.Clamp(1 - p.d / 1500, 0, 1); sound.Synth(k, f0, f1, s, g * q * q, p.pan, wait); }
    // ---- one thing or another happening
    void Whoosh(double x, double y) { Synth(Sound.Wave.Band, 500, 1700, .15f, .2f, x, y); At("bump", x, y, .18f, 1.7f); }
    void Blow(double x, double y, bool soft) { Synth(Sound.Wave.Sine, 170, 55, .12f, .4f, x, y); At("punch", x, y, soft ? .7f : 1, Rn(.9, 1.2)); if (soft) { At("slap", x, y, .8f); At("squelch", x, y, .95f, Rn2(.85, 1.15), .03, .03); } if (soft) Synth(Sound.Wave.Hiss, 1500, 180, .13f, .25f, x, y); }
    void Bang() { Synth(Sound.Wave.Hiss, 9000, 500, .09f, 1.1f, px, py); Synth(Sound.Wave.Hiss, 2600, 120, .5f, .8f, px, py); Synth(Sound.Wave.Sine, 130, 32, .42f, .9f, px, py); Synth(Sound.Wave.Hiss, 700, 90, inTownNow ? 1.5f : .9f, inTownNow ? .16f : .08f, px, py, .12); }   // (and it comes back off the houses)
    void Break(bool shut) { Synth(Sound.Wave.Square, shut ? 900 : 640, shut ? 260 : 420, .045f, .11f, px, py); Synth(Sound.Wave.Hiss, 4200, 1100, .05f, .16f, px, py); if (!shut) foreach (double w in new[] { .5, .85 }) { Synth(Sound.Wave.Hiss, 2600, 900, .06f, .1f, px, py, w); Synth(Sound.Wave.Sine, 420, 260, .05f, .08f, px, py, w); } }
    float Rn2(double a, double b) => (float)(a + (b - a) * rnd2.NextDouble());
    void Gore(double x, double y) { At("rip", x, y, 1); At("squelch", x, y, .9f, .75f, .2); At("bone", x, y, .9f, .8f, .03); Synth(Sound.Wave.Hiss, 1500, 180, .13f, .4f, x, y); Synth(Sound.Wave.Sine, 300, 90, .09f, .25f, x, y); Synth(Sound.Wave.Saw, 95, 48, .3f, .14f, x, y); }
    /// whoever is there cries out, in his own voice: a grunt, or a roar if g is .5 or more. Nobody oftener than every 1.2 s, and four at once at most. One big fright in fourteen is still the old film scream
    void Cry(double x, double y, float g, double odds, double wait = 0)
    {
        cries.RemoveAll(q => t - q > .5 || q > t); if (cries.Count >= 4 || rnd2.NextDouble() > odds * 1.5) return; Walker who = null; double near = 9; foreach (var w in folk) { double d = Math.Abs(w.X - x) + Math.Abs(w.Y - y); if (d < near) { near = d; who = w; } } if (who != null) { if (t - who.Spoke < 1.2 && t >= who.Spoke) return; who.Spoke = t; if (who.Pitch == 0) who.Pitch = .94f + .12f * rnd2.NextSingle(); }
        cries.Add(t); if (g >= .6f && rnd2.Next(14) == 0) { At("scream", x, y, g, 1, wait); return; } var (v, p) = VoiceOf(who?.B.Name); At((g >= .5f ? "aah" : "oof") + v, x, y, Math.Min(1.2f, g * 1.7f), p * (who?.Pitch ?? 1), wait);
    }
    readonly List<double> cries = new(); readonly Random rnd2 = new(23);   // (its own dice, so the tests fall as they did)
    (string v, float pitch) VoiceOf(string n) => n == null ? ("bcd"[rnd2.Next(3)].ToString(), 1) : n.StartsWith("granny") ? ("w", .88f) : n.StartsWith("woman") ? ("w", 1) : n.StartsWith("farmer") ? ("d", .96f) : n.StartsWith("priest") ? ("c", .94f) : n.StartsWith("garda") ? ("c", 1) : n.StartsWith("lad") ? ("b", 1.06f) : ("b", .95f);
    void Grunt() { if (t - gruntT < .35 && t >= gruntT) return; gruntT = t; At("oofa", px, py, .9f); } double gruntT = -9;
    /// a bit of a body meeting something at v: his bones, his back or his hands
    void Land(Rag r, int i, float v)
    {
        double x = r.Ax + r.X[i].X, y = r.Ay + r.X[i].Z; if (t - r.Told > .1 || r.Told > t) { r.Told = t; r.Hits = 0; } if (r.Hits++ > 2) return; float g = Math.Clamp(v / 380, .12f, .9f); bool hard = y < Feel.RoomY || feel.OnRoad(x, y);
        if (i is Rag.HD or Rag.KL or Rag.KR or Rag.EL or Rag.ER) { if (v > 190) At("bone", x, y, g * .8f, 1, 0, .08); At("flop", x, y, g * .6f, 1.25f, 0, .05); } else if (i is Rag.WL or Rag.WR or Rag.FL or Rag.FR) At(hard ? "slap" : "flop", x, y, g * .5f, hard ? 1 : 1.4f, 0, .05); else At("flop", x, y, g, hard ? 1 : .85f, 0, .05);
    }
    void Horn(Car c, float g = 1, float rate = 1) { if (c == car) hornAtT = t; if (OwnHorn(c, g)) return; var m = MakeOf(c.Kind.Name); At(m.Horn, c.Sim.X, c.Sim.Y, g, rate * m.HornRate, 0, .3); }
    void Tread(double x, double y, float loud)
    {
        bool road = y < Feel.RoomY || feel.OnRoad(x, y) || feel.OnSide(x, y, 4), deck = feel.Deck(x, y) > -1e8; var (f0, f1, s, g, low) = blood.Wet(x, y) ? (700f, 1600f, .17f, .08f, 0f) : deck ? (2200, 700, .055f, .055f, 150) : road ? (1700, 500, .06f, .05f, 120) : (900, 1900, .1f, .035f, 0); float k = .85f + .3f * rnd2.NextSingle(); if (s == .17f) At("squish", x, y, loud); Synth(Sound.Wave.Hiss, f0 * k, f1 * k, s, g * loud, x, y); if (low > 0) Synth(Sound.Wave.Sine, low * k, low * .6f, .05f, g * loud * 1.1f, x, y);
    }

    // ---- every frame
    void Hear(double dt)
    {
        if (sound == null || !sound.Ready) return; sound.Begun = true; bool still = paused || bigOpen || menuOpen; sound.Cars = still && !(InClub && menuOpen && !paused && !bigOpen) ? 0 : louQuiet; if (still) return; ClubHear(dt); var ear = Ears(); if (rode != (car != null)) { rode = car != null; At("bump", ear.x, ear.y, .3f, 1.3f); }
        if ((waterT -= dt) < 0) { waterT = .4; double w = feel.Water(ear.x, ear.y, out _); water = w < 90 ? 1 : w < 250 ? .7 : 0; if (water == 0) for (int i = 0; i < 16; i++) { double r = i < 8 ? 430 : 1050, q = i * Math.PI / 4; if (feel.Water(ear.x + Math.Cos(q) * r, ear.y + Math.Sin(q) * r, out _) < 200) { water = i < 8 ? .35 : .12; break; } } inTownNow = feel.InTown(ear.x, ear.y); }
        // the engines: his own and the five nearest
        nearby.Clear(); foreach (var c in cars) { if (c == car || c.Remote == null && !drivers.Exists(d => d.C == c) && CopOf(c) is not { In: > 0 } && !JobDriven(c)) continue; double dx = c.Sim.X - ear.x, dy = c.Sim.Y - ear.y, d = Math.Sqrt(dx * dx + dy * dy); if (d < 1700) nearby.Add((d, c)); } nearby.Sort((a, b) => a.d.CompareTo(b.d)); if (nearby.Count > 5) nearby.RemoveRange(5, nearby.Count - 5); if (car != null) nearby.Add((0, car));
        List<Car> gone = null; foreach (var (c, m) in motors) if (!nearby.Exists(q => q.c == c)) { m.E.Gone = true; (gone ??= new()).Add(c); } if (gone != null) foreach (var c in gone) motors.Remove(c);
        double skid = 0, skidV = 0, fast = 0, grass = 0, road = 0, air = 0, roar = 0;
        foreach (var (_, c) in nearby)
        {
            bool mineNow = c == car; var s = c.Sim; if (!motors.TryGetValue(c, out var m)) { var k = MakeOf(c.Kind.Name); motors[c] = m = new Motor { M = k, E = sound.Start(k.Bank), V0 = Math.Abs(s.Speed) }; } var p = mineNow ? (g: 1f, pan: 0f, far: 0f, d: 0.0) : Place(s.X, s.Y); if (car != null && first && !mineNow) { p.g *= .6f; p.far = Math.Min(1, p.far + .3f); }
            float f = (float)Rev(m, s, mineNow, dt); if (p.d > 1) { double vr = ((s.Vx - ear.vx) * (s.X - ear.x) + (s.Vy - ear.vy) * (s.Y - ear.y)) / p.d; f *= (float)(1 / (1 + Math.Clamp(vr / (343 * 7.5) * .7, -.18, .18))); }   // (they drop in pitch as they pass)
            float L = (float)m.Load, R = (float)m.Rpm; m.E.F = f; m.E.In = .8f + 1.2f * L; m.E.Tone = (380 + m.M.Top * (.12f + .36f * L + .3f * R)) * (1 - .75f * p.far) * (mineNow && first ? .7f : 1); m.E.Vol = m.M.G * p.g * (mineNow ? 1 : .95f) * (.3f + .17f * L + .2f * R) * (.62f + .38f * L) * .92f; m.E.Pan = p.pan;
            double v = Math.Sqrt(s.Vx * s.Vx + s.Vy * s.Vy), vn = Math.Clamp(v / 625, 0, 1.5), slip = v > 60 ? Math.Abs(CarSim.WrapA(Math.Atan2(s.Vy, s.Vx) - s.Angle)) : 0, sl = Math.Clamp((Math.Min(slip, Math.PI - slip) - .13) * 3.2, 0, 1) * Math.Clamp((v - 90) / 220, 0, 1); { double slow = (m.Was - v) / Math.Max(dt, 1e-3); m.Was = v; m.Lock += (Math.Clamp((slow - 260) / 160, 0, 1) * (v > 110 && s.Braking ? 1 : 0) - m.Lock) * Math.Min(1, dt * 14); sl = Math.Max(sl, m.Lock * .8); }   /* (standing on the brakes squeals too) */ if (!s.OffRoad && sl * p.g > skid) { skid = sl * p.g; skidV = vn; }
            if (mineNow) { fast = vn; if (s.OffRoad) grass = Math.Min(1.2, Math.Clamp(vn * 1.6, 0, 1) + (sl > .2 ? .2 : 0)); else road = vn; air = vn * vn; roar = s.Boosting ? 1 : s.Turbo > 0 ? .45 : 0; if (s.Turbo > turboWas + .1) sound.Play("valve", t, 1, s.Turbo > .9 ? 1 : 1.18f); turboWas = Math.Max(0, s.Turbo); }
        }
        float shut = inRoom != null ? .2f : car != null && first ? .6f : 1; void Bed(string n, double v, double rate, float slow) { var b = sound.Beds[n]; b.Vol = (float)v; b.Slow = slow; if (rate > 0) b.Rate = (float)rate; }
        Bed("skid", skid * .5, .86 + .26 * skidV, .05f); Bed("road", Math.Min(1.1, road) * .34, .7 + road * .5, .08f); Bed("grass", grass * .42, .75 + fast * .5, .05f); Bed("air", Math.Min(1.2, air) * .24 * shut, .8 + fast * .35, .15f); Bed("roar", roar * .42, .9 + fast * .15, roar > 0 ? .05f : .16f); Bed("sea", water * .22 * (1 - .45 * Math.Min(1, fast)) * shut, 0, .6f); Bed("wind", (.16 + .06 * night) * shut, 0, .8f);
        // now and then: a blackbird, a gull, a bleat over the hedge. By night there's only the odd sheep
        if (inRoom == null && (amb -= dt) < 0) { double r = rnd2.NextDouble(); float pan = (float)(rnd2.NextDouble() * 1.6 - .8), far = (float)(.25 + rnd2.NextDouble() * .35), g = (float)((.55 + rnd2.NextDouble() * .5) * (1 - .35 * Math.Min(1, fast))) * shut; bool day = nightTo < .5; if (day && water > .4 && r < .45) sound.Play("gull", t, g, 1, pan, far); else if (day && r < .8) sound.Play("bird", t, g, 1, pan, far); else if (!inTownNow) sound.Play(r > .95 ? "cow" : "sheep", t, g * .35f, 1, pan, far + .2f); amb = (day ? 3.5 : 9) + rnd2.NextDouble() * 8; }
        // steps, two to each turn of the legs; and his breath, once he's run himself out of it
        static bool Fell(ref double was, double now) { bool y = (int)(was * 2) != (int)(now * 2); was = now; return y; }
        if (car == null && meRag == null) { double v = Math.Sqrt(pvx * pvx + pvy * pvy); if (Fell(ref footAt, me.Step) && v > 6) Tread(px, py, v > 80 ? 1.5f : .9f); if (wind < .5 && (breathT -= dt) < 0) { bool inn = (footN ^= 1) == 0; float w = (float)(1 - wind); breathT = .62 - w * .12; sound.Synth(Sound.Wave.Band, inn ? 1500 : 900, inn ? 1900 : 600, .3f, .05f * w); } }
        foreach (var w in folk) if (w.Rag == null && w.B.Root.Visible && Fell(ref w.Foot, w.B.Step) && w.Speed > 6 && Math.Abs(w.X - ear.x) < 260 && Math.Abs(w.Y - ear.y) < 260) Tread(w.X, w.Y, car == null ? w.Speed > 80 ? 1.2f : .55f : .2f);
        // somebody kept waiting leans on the horn
        if (t - hornT > 10) foreach (var d in drivers) if (d.Jam > 2.5 && Math.Abs(d.C.Sim.X - ear.x) < 900 && Math.Abs(d.C.Sim.Y - ear.y) < 900 && rnd2.NextDouble() < dt * .2) { hornT = t; Horn(d.C, .7f, .95f + .1f * rnd2.NextSingle()); break; }
        if (wav != null) { wavOwed += dt * sound.SR / 64; int n = (int)wavOwed; wavOwed -= n; sound.Mix(wav, n); }
    }
    int footN;
    // how often it fires: the revs follow the wheels, gear by gear, but for pulling away, when the clutch slips
    static double Rev(Motor e, CarSim s, bool own, double dt)
    {
        double v = Math.Abs(s.Speed) / s.MaxSpeed; var G = Ratios[e.M.Gears]; int n = G.Length; double acc = (Math.Abs(s.Speed) - e.V0) / Math.Max(dt, 1e-3) / s.Accel; e.V0 = Math.Abs(s.Speed); double gas = own ? s.Gas ? 1 : 0 : s.Braking ? 0 : Math.Clamp(.55 + acc, 0, 1); if (!own) { e.Foot = s.Braking ? 0 : e.Foot + (gas - e.Foot) * Math.Min(1, dt / .6); gas = e.Foot; if (v < .02) gas = 0; }
        if (e.Cut > 0) e.Cut -= dt; else if (e.Gear < n - 1 && v > G[e.Gear] * .94) { e.Gear++; e.Cut = .17; } else if (e.Gear > 0 && v < G[e.Gear - 1] * .7) { e.Gear--; e.Cut = .09; }
        double r = v / G[e.Gear]; if (e.Gear == 0) r = Math.Max(r, gas * .3); r = Math.Clamp(r, 0, 1.12); if (s.Boosting) r = Math.Min(1.15, r + .06); e.Rpm += (r - e.Rpm) * Math.Min(1, dt * (e.Cut > 0 ? 11 : 9)); e.Load += ((e.Cut > 0 ? .1 : gas) - e.Load) * Math.Min(1, dt * 12); double q = Math.Pow(.93, dt * 30); e.Hunt = e.Hunt * q + (Random.Shared.NextDouble() - .5) * .012 * Math.Sqrt(dt * 30); return (e.M.Lo + (e.M.Hi - e.M.Lo) * e.Rpm) * (1 + e.Hunt * (1.5 - Math.Min(1, e.Rpm)));
    }
    void Mute() { soundOff = !soundOff; sound.Volume = soundOff ? 0 : .62f; toldAt = -9; Say(soundOff ? "Sound off" : "Sound on"); }

    // ---- tests
    void Wav(string file)
    {
        using var f = new System.IO.BinaryWriter(System.IO.File.Create(file)); int n = wav.Count * 4, sr = (int)sound.SR; f.Write("RIFF"u8); f.Write(36 + n); f.Write("WAVEfmt "u8); f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(sr); f.Write(sr * 4); f.Write((short)4); f.Write((short)16); f.Write("data"u8); f.Write(n); double sum = 0, jump = 0; int bad = 0; for (int i = 0; i < wav.Count; i++) { var v = wav[i]; if (!float.IsFinite(v.X + v.Y)) { bad++; v = default; } f.Write((short)(Math.Clamp(v.X, -1, 1) * 32767)); f.Write((short)(Math.Clamp(v.Y, -1, 1) * 32767)); sum += v.X * v.X + v.Y * v.Y; if (i > 0) jump = Math.Max(jump, Math.Abs(v.X - wav[i - 1].X)); }
        var l = new List<string>(); foreach (var (k, c) in sound.Played) l.Add($"{k} {c}"); GD.Print($"wav: {wav.Count / sound.SR:0.0} s, loudness {10 * Math.Log10(sum / Math.Max(1, wav.Count * 2) + 1e-12):0.0} dB, loudest {sound.Peak:0.00}, held back {sound.Held * 100.0 / Math.Max(1, wav.Count):0.00}%, biggest jump {jump:0.00}, broken {bad}; {string.Join(", ", l)}"); Picture(file + ".png");
    }
    // what was heard, drawn: time across, pitch up (40 Hz to 12 kHz), a band underneath for how loud
    void Picture(string file)
    {
        const int W = 1400, H = 420, N = 2048; var im = Image.CreateEmpty(W, H + 90, false, Image.Format.Rgb8); var re = new double[N]; var im2 = new double[N]; if (wav.Count < N * 2) return; for (int x = 0; x < W; x++) { int a = (int)((long)(wav.Count - N) * x / W); double loud = 0; for (int i = 0; i < N; i++) { var v = wav[a + i]; double q = (v.X + v.Y) / 2; loud = Math.Max(loud, Math.Abs(q)); int j = 0; for (int b = 0; b < 11; b++) if ((i >> b & 1) != 0) j |= 1 << (10 - b); re[j] = q * (.5 - .5 * Math.Cos(Math.Tau * i / N)); im2[j] = 0; } for (int s = 2; s <= N; s *= 2) for (int k = 0; k < s / 2; k++) { double c = Math.Cos(Math.Tau * k / s), d = -Math.Sin(Math.Tau * k / s); for (int i = k; i < N; i += s) { int j = i + s / 2; double r = re[j] * c - im2[j] * d, m = re[j] * d + im2[j] * c; re[j] = re[i] - r; im2[j] = im2[i] - m; re[i] += r; im2[i] += m; } } for (int y = 0; y < H; y++) { double f = 40 * Math.Pow(300, 1 - y / (double)H); int b = Math.Clamp((int)(f / sound.SR * N), 1, N / 2 - 1); double db = 10 * Math.Log10(re[b] * re[b] + im2[b] * im2[b] + 1e-9), k = Math.Clamp((db + 25) / 70, 0, 1); im.SetPixel(x, y, new Color((float)k, (float)(k * k), (float)(.25 + .3 * Math.Sin(k * 3)))); } for (int y = 0; y < loud * 88; y++) im.SetPixel(x, H + 89 - y, new Color(.4f, .9f, .5f)); } im.SavePng(file);
    }
    // --ears: is every recording there, does each engine turn at the speed it's told to, does it all stay in bounds?
    void EarTest()
    {
        int bad = 0; if (!sound.Ready) { GD.Print("ears: WRONG, not loaded: " + sound.Trouble); return; } int n = 0; foreach (var (name, d) in sound.Clips()) { n++; float top = 0; double sum = 0; foreach (float v in d) { top = Math.Max(top, Math.Abs(v)); sum += v * v; } double rms = Math.Sqrt(sum / d.Length); bool loop = name.StartsWith("e_") || name.StartsWith("L_"); double seam = 0, step = 0; if (loop) { seam = Math.Abs(d[0] - d[^1]); for (int i = 1; i < d.Length; i++) step = Math.Max(step, Math.Abs(d[i] - d[i - 1])); } bool wrong = top < .05 || top > 1.1 || rms < .004 || loop && seam > step * 1.2; if (wrong) { bad++; GD.Print($"  {name}: WRONG, top {top:0.00}, loudness {rms:0.000}, join {seam:0.000} against {step:0.000}"); } } GD.Print($"  {n} recordings"); foreach (string s in sound.Missing()) { bad++; GD.Print($"  {s}: WRONG, there's none"); }
        // ten people hurt at the one moment: four voices, not ten, and nobody twice
        { sound.Played.Clear(); t = 100; for (int i = 0; i < 10; i++) { folk[i].X = px + i * 40; folk[i].Y = py; folk[i].Spoke = -9; Cry(folk[i].X, folk[i].Y, .55f, 1); Cry(folk[i].X, folk[i].Y, .55f, 1); } int all = 0; foreach (var (k, c) in sound.Played) if (k.StartsWith("aah") || k == "scream") all += c; GD.Print($"  ten hurt at once: {all} voices{(all == 4 ? "" : " WRONG")}"); if (all != 4) bad++; }
        foreach (string b in new[] { "polo", "micra", "subaru", "tractor", "van" }) { var e = sound.Start(b); var said = ""; foreach (float f in new[] { 28f, 45, 70 }) { e.F = f; e.In = 1; e.Tone = 3000; e.Vol = .6f; var o = new List<Vector2>(); sound.Mix(o, 200); o.Clear(); sound.Mix(o, 700); double best = 0, all = 0; int at = 0; int len = 30000; for (int i = 0; i < len; i++) all += o[i].X * o[i].X; for (int lag = (int)(sound.SR / f * 3.75); lag < sound.SR / f * 4.25; lag++) { double q = 0; for (int i = 0; i < len; i++) q += o[i].X * o[i + lag].X; if (q > best) { best = q; at = lag; } } double got = 4 * sound.SR / Math.Max(1, at);   // (over four beats: the Subaru's are uneven, as they should be)
                bool ok = Math.Abs(got / f - 1) < .03; said += $"  asked {f}, got {got:0.0} (sure {best / all:0.00}){(ok ? "" : " WRONG")}"; if (!ok) bad++; } e.Gone = true; sound.Mix(new(), 800); GD.Print($"  {b}:{said}"); }
        sound.Peak = 0; for (int i = 0; i < 40; i++) { sound.Play("crash", i); sound.Synth(Sound.Wave.Hiss, 9000, 500, .3f, 1); } var w = System.Diagnostics.Stopwatch.StartNew(); sound.Mix(new(), 2000); GD.Print($"  forty crashes at once: loudest {sound.Peak:0.00}; {w.Elapsed.TotalMilliseconds / (2000 * 64 / sound.SR) / 10:0.0}% of a core"); if (sound.Peak >= 1 || sound.Peak < .3) bad++; GD.Print(bad == 0 ? "ears: all as they should be" : $"ears: {bad} WRONG");
    }
}
