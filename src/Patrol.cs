using Godot;
using System;
using System.Collections.Generic;

/// A launch on the river with two men in it and a lamp: the bailiffs, after salmon nets (Poach.cs). It comes from up or down the river, goes by where it was told to look, and away out of sight; and if it sees him at something it comes for him.
/// It finds its way over the water by a rough map of squares round about, filled in as it's wanted. It isn't one of the craft: nobody can take it
public partial class Main
{
    enum Rounds { Beat, Chase, Home }
    sealed class Patrol
    {
        public Craft C; public People.Body Helm, Bow; public SpotLight3D Lamp; public MeshInstance3D Glass; public OmniLight3D Blue; public Rounds Do; public double Eye, Unseen, Hold, Hail, Dry, Search, Think, LampA, Age, Best; public double After; public bool Told, Heard, Hailed, Fled; public double Gx, Gy, Ex, Ey;
        /// is he doing anything they'd want him for; what they do when they have him; and when they've lost him
        public Func<bool> Dirty; public Action Got, Lost; public string Who;
        public double Ox, Oy; public byte[] Wet; public short[] Way;
    }
    Patrol patrol; const double PCell = 50; const int PN = 116;

    // ---- the water about, in squares
    void Chart(Patrol p, double x, double y) { p.Ox = x - PCell * PN / 2; p.Oy = y - PCell * PN / 2; p.Wet = new byte[PN * PN]; p.Way = new short[PN * PN]; }
    int PAt(Patrol p, double x, double y) { int i = (int)((x - p.Ox) / PCell), j = (int)((y - p.Oy) / PCell); return i < 1 || j < 1 || i >= PN - 1 || j >= PN - 1 ? -1 : j * PN + i; }
    (double x, double y) PMid(Patrol p, int k) => (p.Ox + (k % PN + .5) * PCell, p.Oy + (k / PN + .5) * PCell);
    bool PWet(Patrol p, int k) { if (p.Wet[k] == 0) { var (x, y) = PMid(p, k); double w = feel.Water(x, y, out double z); p.Wet[k] = (byte)(w < -20 && Math.Abs(z) < 1.5 && (w < -60 || Depth(x, y, out _) > 7) && !feel.Inside(x, y, 14) && ToDock(x, y) > 26 ? 1 : 2); } return p.Wet[k] == 1; }
    static readonly int[] PStep = { 1, -1, PN, -PN, PN + 1, PN - 1, -PN + 1, -PN - 1 }; readonly Queue<int> pq = new();
    /// how far every square is from there by water, out as far as till (a square), or the whole lot. False: no water there
    bool Flood(Patrol p, double x, double y, int till = -1)
    {
        Array.Fill(p.Way, (short)-1); int s = PAt(p, x, y); if (s < 0) return false; if (!PWet(p, s)) { int b = -1; double bd = 1e9; for (int dj = -7; dj <= 7; dj++) for (int di = -7; di <= 7; di++) { int i = s % PN + di, j = s / PN + dj; if (i < 1 || j < 1 || i >= PN - 1 || j >= PN - 1) continue; int k = j * PN + i; double d = di * di + dj * dj; if (d < bd && PWet(p, k)) { bd = d; b = k; } } if (b < 0) return false; s = b; }
        pq.Clear(); pq.Enqueue(s); p.Way[s] = 0; int stop = 32000; while (pq.Count > 0) { int k = pq.Dequeue(); if (p.Way[k] > stop) break; if (k == till) stop = p.Way[k] + 2; int i = k % PN, j = k / PN; if (i < 2 || j < 2 || i >= PN - 2 || j >= PN - 2) continue; for (int q = 0; q < 8; q++) { int n = k + PStep[q]; if (p.Way[n] >= 0 || !PWet(p, n)) continue; if (q > 3 && (!PWet(p, k + (n % PN - i)) || !PWet(p, j * PN + n % PN + (n / PN - j) * PN))) continue; p.Way[n] = (short)(p.Way[k] + 1); pq.Enqueue(n); } } return true;
    }

    // ---- out it comes
    /// sent for: to go by there, from well off and out of his sight. False: there's no water far enough
    bool Launch_(string who, int man, double x, double y, Color paint, Func<bool> dirty, Action got, Action lost)
    {
        if (patrol != null) return false; var p = new Patrol { Who = who, Dirty = dirty, Got = got, Lost = lost, Gx = x, Gy = y }; Chart(p, x, y); if (!Flood(p, x, y)) return false; var l = new List<int>(); int most = 0; for (int k = 0; k < p.Way.Length; k++) if (p.Way[k] >= 26) { var (sx, sy) = PMid(p, k); if (Far(sx, sy, px, py) is < 1250 or > 3900 /* (past 4200 they're given up) */ || Seen(sx, sy)) continue; l.Add(k); most = Math.Max(most, p.Way[k]); } if (l.Count == 0) return false;
        int from = l[spareDice.Next(l.Count)]; for (int g = 0; g < 12 && p.Way[from] < Math.Min(most, 34); g++) from = l[spareDice.Next(l.Count)]; var (fx, fy) = PMid(p, from); (p.Ex, p.Ey) = (fx, fy); double bd = 0; foreach (int k in l) { var (ax, ay) = PMid(p, k); double d = Far(ax, ay, fx, fy); if (d > bd) { bd = d; p.Ex = ax; p.Ey = ay; } }
        var c = p.C = Boat_(false, fx, fy, Math.Atan2(y - fy, x - fx), 0, 2); if (feel.Water(fx, fy, out double z) < 0) c.Z = z; var f = new Forge(); string hex = "#" + paint.ToHtml(false);
        // what makes a launch of it: a stripe, a frame over the wheel with the lamp on it, a blue light, a box for what they take off people
        foreach (int s in new[] { -1, 1 }) f.Of(hex, .4f).Sheet(new(-37, 6.2f, s * 13.2f), new(4, 6.4f, s * 15.5f), new(4, 8.6f, s * 15.7f), new(-37, 8.2f, s * 13.4f), new(0, 0, s)).Sheet(new(4, 6.4f, s * 15.5f), new(22, 7.6f, s * 12.1f), new(22, 9.8f, s * 12.3f), new(4, 8.6f, s * 15.7f), new(.3f, 0, s)).Of("#c9ccd0", .7f).Tube(new(-13, 8.8f, s * 13.4f), new(-11, 34, s * 11), .7f); f.Of("#c9ccd0", .7f).Tube(new(-11, 34, -11.4f), new(-11, 34, 11.4f), .7f).Of("#22252a", .4f).Tube(new(-11, 34, 0), new(-11, 37, 0), .8f).Of("#3a6fd0", .8f).Tube(new(-11, 34, 7), new(-11, 37.4f, 7), 1.5f).Of("#5a5f66", .3f).Box(-20, 1.7f, -12.5f, 7.4f, 6, .3f);
        Put_(c.Root, f); var lens = new Forge(); lens.Of("#1c1e22", .5f).Turned(Vector3.Zero, Vector3.Right, -3, 0, -3, 1.4f, 1, 2.6f, 1.4f, 2.6f); p.Glass = new MeshInstance3D { Mesh = lens.Mesh(), MaterialOverride = gunMat }; var bulb = new MeshInstance3D { Mesh = new SphereMesh { Radius = 2.1f, Height = 4.2f, RadialSegments = 12, Rings = 6 }, Position = new(.8f, 0, 0), MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1, .97f, .86f) } }; p.Glass.AddChild(bulb); p.Glass.Position = new(-11, 39, 0); c.Root.AddChild(p.Glass);
        p.Lamp = new SpotLight3D { LightColor = new Color(1, .96f, .86f), SpotRange = 120, SpotAngle = 8.5f, SpotAngleAttenuation = .8f, SpotAttenuation = .35f, Visible = false }; AddChild(p.Lamp); p.Blue = new OmniLight3D { LightColor = new Color(.15f, .35f, 1), OmniRange = 34, OmniAttenuation = .9f, Visible = false }; AddChild(p.Blue); p.Helm = people.Make(root, man, .3); p.Bow = people.Make(root, man, .7); p.LampA = c.A; Flood(p, x, y, PAt(p, c.X, c.Y)); p.Best = 1e9; patrol = p; Mans(p, 0); return true;
    }
    void PatrolGone() { var p = patrol; if (p == null) return; patrol = null; p.Helm.Free(); p.Bow.Free(); p.Lamp.QueueFree(); p.Blue.QueueFree(); if (p.C.Hum != null) { p.C.Hum.Gone = true; p.C.Hum = null; } p.C.Wake?.QueueFree(); p.C.Root.QueueFree(); }

    /// how far off they'd make him out: a long way by day, not far by night unless he's going at it, or is in the lamp
    double Spied(Patrol p) { double n = Mathf.Clamp(night, 0, 1), r = 950 + (310 - 950) * n; var h = Him(); if (h.v > 120) r *= 1.4; if (boat == null) r *= .6; if (InLamp(p)) r = Math.Max(r, boat == null ? 480 : 720); return r; }
    bool InLamp(Patrol p) { var h = Him(); return night > .3 && Math.Abs(CarSim.WrapA(Math.Atan2(h.y - p.C.Y, h.x - p.C.X) - p.LampA)) < .15; }
    void PatrolOn(double dt)
    {
        if (patrol is not { } p) return; if (inRoom != null && p.Do != Rounds.Home) Turned(p, false); var c = p.C; var h = Him(); double d = Far(c.X, c.Y, h.x, h.y); p.Age += dt; p.Hail = Math.Max(0, p.Hail - dt); if (d > 4200 || p.Do == Rounds.Home && d > 1100 && !Seen(c.X, c.Y) || p.Age > 400 && d > 900 && !Seen(c.X, c.Y)) { PatrolGone(); return; }
        // do they see him?
        double r = Spied(p) * (p.Do == Rounds.Chase ? 1.7 : 1); bool sees = d < r && inRoom == null && Open(c.X, c.Y, h.x, h.y); if (p.Do == Rounds.Beat) { p.Eye = sees && p.Dirty() && p.Hail <= 0 ? p.Eye + dt * (1.5 - d / r) * (InLamp(p) ? 3.5 : 1) : Math.Max(0, p.Eye - dt * .4); if (p.Eye > 1) { p.Do = Rounds.Chase; p.Think = p.Unseen = 0; Hailed_(p, d); } }
        if (p.Do == Rounds.Chase)
        {
            // (a bit slower than his own boat is without boost, 324, and slower again the longer it goes on: matched, they could never be shaken off)
            p.After += dt; p.Unseen = sees ? 0 : p.Unseen + dt; if (d > 230 && h.v > 150 && !p.Fled && p.Hailed) { p.Fled = true; Note("Away he goes! They're after ye"); } bool dry = boat == null && !swims; p.Dry = dry ? p.Dry + dt : 0;
            if (p.Unseen > 9 || d > 1700 || p.Dry > 7) { bool wet = p.Dry <= 7, hot = bag.Count > 0 || cargoN > 0; Turned(p, true); if (!wet && p.Fled && hot && stars == 0 && !gardaOff && run == null) { Wanted(1); Note("They'll not leave the boat. They've rung the guards"); } else if (!wet) Note(One(new[] { "They've no legs for it. Away ye go", "\"I'm not wadin' in after ye!\"", "They'll not leave the boat. It's not theirs" }, spareDice)); else Note(One(new[] { "Ye lost them", "Their lamp's away the other way", "Not a sign o' them" }, spareDice)); return; }
            double rel = Math.Sqrt((h.vx - c.Vx) * (h.vx - c.Vx) + (h.vy - c.Vy) * (h.vy - c.Vy)); p.Hold = !dry && d < 125 && rel < 130 && p.Hail <= 0 ? p.Hold + dt : Math.Max(0, p.Hold - dt); if (p.Hold > 1.1 && !MeDown) { p.Hold = 0; p.Hail = 6; p.Got(); if (patrol != p) return; }
        }
        if (d < 1300 && !p.Heard && p.Do == Rounds.Beat) { p.Heard = true; Note(night > .5 ? $"An engine, and a lamp. {p.Who}. Sit tight, or go" : $"{p.Who}, comin' up the water. Look natural"); }
        // where they're for, and how to get there
        double tx = p.Do == Rounds.Chase ? h.x : p.Do == Rounds.Beat ? p.Gx : p.Ex, ty = p.Do == Rounds.Chase ? h.y : p.Do == Rounds.Beat ? p.Gy : p.Ey; double left = Far(c.X, c.Y, tx, ty); if (p.Do == Rounds.Beat && left < 90 && p.Search <= 0 && p.Eye <= 0 /* (not with an eye on somebody) */) { p.Do = Rounds.Home; p.Think = 0; (tx, ty) = (p.Ex, p.Ey); } int at = PAt(p, c.X, c.Y); if (at < 0 || PAt(p, tx, ty) < 0 && p.Do == Rounds.Chase) { Chart(p, c.X, c.Y); at = PAt(p, c.X, c.Y); p.Think = 0; }
        if ((p.Think -= dt) <= 0) { p.Think = p.Do == Rounds.Chase ? .6 : 4; if (!Flood(p, tx, ty, at) && p.Do == Rounds.Home && !Seen(c.X, c.Y)) { PatrolGone(); return; } }
        double ax = tx, ay = ty; int way = at >= 0 ? p.Way[at] : -1; if (way < 0) { for (int q = 0; q < 8 && at >= 0; q++) { int k = at + PStep[q]; if (k >= 0 && k < p.Way.Length && p.Way[k] >= 0) { (ax, ay) = PMid(p, k); break; } } } else if (way > 1 && !(p.Do == Rounds.Chase && d < 260 && way <= d / PCell + 2)) { int k = at; for (int g = 0; g < 4 && p.Way[k] > 0; g++) { int b = k; for (int q = 0; q < 8; q++) { int n = k + PStep[q]; if (n >= 0 && n < p.Way.Length && p.Way[n] >= 0 && p.Way[n] < p.Way[b]) b = n; } if (b == k) break; k = b; } (ax, ay) = PMid(p, k); }
        // (alongside, not through him)
        p.Search = Math.Max(0, p.Search - dt); bool stop = p.Do == Rounds.Beat && p.Search > 0; double most = p.After < 25 ? 290 : 250, want = stop ? 0 : p.Do == Rounds.Chase ? d < 85 ? Math.Max(0, h.v * .9 - 10) : d < 340 ? Math.Min(most, Math.Max(h.v + 80, 40 + (d - 85) * .62)) : most : p.Do == Rounds.Home ? 230 : 165, turn = CarSim.WrapA(Math.Atan2(ay - c.Y, ax - c.X) - c.A); if (Math.Abs(turn) > 1) want = Math.Min(want, d < 340 ? 55 : 130); var pd = new Pedals { Up = c.V < want, UpAmt = 1, Down = c.V > want + 40, DownAmt = 1, Steer = Math.Clamp(turn * 1.8, -1, 1) }; Drift(c, pd, dt); c.Root.Transform = Rides(c, dt); c.Helm.Rotation = new Vector3((float)(-c.Steer * 1.6), 0, 0);
        // stuck on something? They back off it. (Out of everybody's sight, they're away home)
        p.Best = c.V < 20 && want > 100 ? p.Best == 1e9 ? 0 : p.Best + dt : 1e9; if (p.Best is > 3 and < 1e8) { c.V = -70; c.A += turn * dt; if (p.Best > 5) p.Best = 1e9; if (p.Best > 4 && !Seen(c.X, c.Y)) { PatrolGone(); return; } }
        // the lamp: about the water before them, and on him when they have him
        double look = p.Do == Rounds.Chase && p.Unseen < 1.5 ? Math.Atan2(h.y - c.Y, h.x - c.X) : p.Eye > .1 ? Math.Atan2(h.y - c.Y, h.x - c.X) : c.A + Math.Sin(p.Age * .55) * 1.15; if (stop && p.Eye <= .1) p.LampA = CarSim.WrapA(p.LampA + dt * 1.05); else p.LampA += CarSim.WrapA(look - p.LampA) * Math.Min(1, dt * (p.Do == Rounds.Chase ? 6 : 1.6)); float lit = Mathf.SmoothStep(.15f, .5f, night); p.Glass.Rotation = new Vector3(0, (float)(c.A - p.LampA), -.10f); ((MeshInstance3D)p.Glass.GetChild(0)).Visible = lit > .05f; p.Lamp.Visible = lit > .05f && d < 2600; if (p.Lamp.Visible) { var eye = c.Root.Transform * new Vector3(-9, 39, 0) / U; double fall = p.Do == Rounds.Chase ? Math.Min(1.3, 30 / Math.Max(20, d)) : .10; p.Lamp.LookAtFromPosition(eye, eye + new Vector3((float)Math.Cos(p.LampA), (float)-fall, (float)Math.Sin(p.LampA))); p.Lamp.LightEnergy = 60 * lit; }
        bool blue = p.Do == Rounds.Chase && (int)(p.Age * 5) % 2 == 0; p.Blue.Visible = blue; if (blue) { p.Blue.Position = c.Root.Transform * new Vector3(-11, 41, 7) / U; p.Blue.LightEnergy = 5; }
        if (sound is { Ready: true }) { putter ??= Putter(sound.SR); var s = Place(c.X, c.Y); c.Hum ??= sound.Start(putter); float v = (float)Math.Min(1.3, Math.Abs(c.V) / 420); c.Hum.F = .62f * (.55f + v * 1.15f); c.Hum.In = .9f; c.Hum.Tone = 800 + v * 3000; c.Hum.Vol = s.g * (.2f + v * .2f); c.Hum.Pan = s.pan; } if (d < 3000) Mans(p, dt);
    }
    void Hailed_(Patrol p, double d) { p.Hailed = true; At("latch", p.C.X, p.C.Y, .8f); Note(d < 260 ? "\"Hold it there, you!\"" : $"{p.Who} have seen ye. Heave to, or run for it"); }
    /// they've had enough of him, for whatever reason
    void Turned(Patrol p, bool lost) { p.Do = Rounds.Home; p.Think = p.Eye = p.Hold = 0; if (lost) p.Lost?.Invoke(); }
    // one at the wheel of it, and one up at the front with a hand up to his eyes when they're after somebody
    void Mans(Patrol p, double dt)
    {
        var c = p.C; var T = c.Root.Transform; var f = T.Basis.X.Normalized(); var r = T.Basis.Z.Normalized(); var up = T.Basis.Y.Normalized(); var flat = new Vector3((float)Math.Cos(c.A), 0, (float)Math.Sin(c.A)); var lay = new Basis(f, up, r) * new Basis(flat, Vector3.Up, new Vector3(-flat.Z, 0, flat.X)).Inverse(); float v = (float)Math.Min(1, Math.Abs(c.V) / 420);
        foreach (bool bow in new[] { false, true })
        {
            var b = bow ? p.Bow : p.Helm; var foot = T * new Vector3(bow ? 18.5f : c.Foot, bow ? 8.1f : c.Deck, bow ? 2 : 0); b.Show(foot.X, foot.Z, foot.Y, c.A, 0, dt); var m = b.Take(); Limbs.All(m, new Transform3D(lay, Vector3.Zero), m); Limbs.Stoop(m, f, .08f + (bow ? .1f * v : 0), bow ? 1.8f : .7f, bow ? 1.2f : .4f);
            if (!bow) { var H = T * c.Helm.Transform; foreach (bool right in new[] { false, true }) { int s = right ? 1 : -1; var g = H * new Vector3(-.4f, .9f, s * 3.3f) - foot; Rag.Reach(m, right, g - f * .5f, -up + r * s * .6f); Rag.Fist(m, right, .9f); } }
            else if (p.Do == Rounds.Chase) { var S = Rag.Joint(m, Rag.ArR, Rag.SR); var to = new Vector3((float)Math.Cos(p.LampA), 0, (float)Math.Sin(p.LampA)); Rag.Reach(m, true, S + to * 9.5f + up * 1.2f, -up + r); Rag.Fist(m, true, .2f); }
            b.Lay(m, foot.X, foot.Y, foot.Z);
        }
    }
}
