using Godot;
using System;
using System.Collections.Generic;

/// The Garda's cars, and the PSNI's: six and five, made once and used over and over. Who's sent and from where, the blue lights and the siren, and how they're driven: by road till they're near him, then straight at him
public partial class Main
{
    enum Beat { Off, Patrol, Chase, Block, Leave, Taken, /* stopped at the border, and he's over it */ Line }
    class Cop
    {
        /* how far round it has turned since it last got anywhere, and where that was */ public double Wound, WasA, AtX, AtY; /* he has parked as near as the road goes, and is out looking on foot: not twice for the one look */ public bool Parked; /* how near it has got to where it was to park, and how long since it got any nearer */ public double ParkD = 1e9, ParkT; /* and where it was then: no distance from it after all that time, and it is stuck */ public double ParkX, ParkY; /* there's no way there by road from where it is, or none that isn't very long */ public bool Lost; /* it could not get to that end of it, so it tries the other */ public int End; /* as fast as it'll go, whatever it's told */ public double Top = 1e9; public Force F; /* none: somebody's own car, driven by the same rules */ public Crossing Over; public Car C; public Traffic.Driver D; public Beat Do; public int In, Role, At, Wedged; public bool Sees, Lit, Straight, Way1; public readonly List<int> Way = new(); public double T, WayT, Stuck, Back, BackS, RoadT, Ram = 3, Keen = 9, Dodge, Near = 1e9, Still, SpotX, SpotY, SpotT, PVx, PVy, Want, OutT, WatchX, WatchY, WatchT, AX, AY, A;
        public MeshInstance3D[] Lens = new MeshInstance3D[2], Halo = new MeshInstance3D[2]; public OmniLight3D Glow; public int Blink = -1; public Sound.Engine Siren;
    }
    readonly List<Cop> cops = new(); const int Fleets = 11, Gardai = 6; Cop CopOf(Car c) { foreach (var q in cops) if (q.C == c) return q; return null; }
    static readonly StringName gGarda = "garda", gOn = "on";

    bool Theirs(CarSim c) { foreach (var q in cops) if (q.C.Sim == c) return q.Do != Beat.Taken; return false; }

    // ---------------------------------------------------------------- made
    void CarsMake()
    {
        var word = Letters(); foreach (string s in new[] { "subaru", "van" }) kinds[s].Badge(word); var dark = new ShaderMaterial { Shader = world.Sh("plain") }; dark.SetShaderParameter("col", new Vector4(.015f, .015f, .02f, 1)); dark.SetShaderParameter("grain", 0f); var lens = new ShaderMaterial { Shader = world.Sh("beacon") }; var halo = new ShaderMaterial { Shader = world.Sh("beaconhalo") }; var box = new BoxMesh { Size = new(4.4f, .7f, 19) }; var dome = new BoxMesh { Size = new(3.6f, 2.1f, 8.4f) }; var mid = new BoxMesh { Size = new(3.4f, 1.8f, 1.6f) }; var quad = new QuadMesh { Size = Vector2.One * 2 };
        for (int i = 0; i < Fleets; i++)
        {
            // (two of the PSNI's are wagons: heavy, slow, and hard shifted)
            bool wagon = i == Gardai + 2 || i == Gardai + 4; var c = kinds[wagon ? "van" : "subaru"].Make(root, feel); foreach (var b in c.Bits) b.SetInstanceShaderParameter(gGarda, i < Gardai ? 1f : wagon ? 3f : 2f); var q = new Cop { C = c, F = i < Gardai ? garda : psni, D = new Traffic.Driver { C = c, V0 = 190, Side = i >= Gardai }, Role = i }; c.Sim.Mass = 1.25; c.Sim.Off = .72; c.Sim.Turn = 2.7; c.Sim.Accel = 330; if (wagon) { c.Sim.Mass = 2.1; c.Sim.Turn = 2.4; c.Sim.Accel = 290; q.Top = 560; } float y = wagon ? 34 : 25.1f, x = wagon ? -2.5f : -3.5f;
            void Put(Mesh m, Material a, float py, float pz, MeshInstance3D[] into = null, int k = 0) { var o = new MeshInstance3D { Mesh = m, MaterialOverride = a, Position = new(x, py, pz), VisibilityRangeEnd = 260 }; if (into != null) into[k] = o; c.Body.AddChild(o); }
            Put(box, dark, y + .35f, 0); Put(mid, dark, y + 1.5f, 0); Put(dome, lens, y + 1.7f, -5.1f, q.Lens, 0); Put(dome, lens, y + 1.7f, 5.1f, q.Lens, 1); Put(quad, halo, y + 2, -5.1f, q.Halo, 0); Put(quad, halo, y + 2, 5.1f, q.Halo, 1); foreach (var o in q.Halo) { o.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; o.Visible = false; o.VisibilityRangeEnd = 0; o.ExtraCullMargin = 20; }
            q.Glow = new OmniLight3D { LightColor = new Color(.12f, .3f, 1), OmniRange = 26, OmniAttenuation = .8f, LightEnergy = 0, Visible = false, Position = new(x, y + 7, 0) }; c.Body.AddChild(q.Glow); c.Root.Visible = false; cops.Add(q);
        }
    }
    // GARDA, and POLICE under it, drawn from strokes: how near each dot is to the nearest line or bend
    static ImageTexture Letters()
    {
        const int W = 384, H = 80; var im = Image.CreateEmpty(W, H * 2, false, Image.Format.R8); float S(Vector2 p, float ax, float ay, float bx, float by) { var a = new Vector2(ax, ay); var d = new Vector2(bx, by) - a; return (p - a - d * Math.Clamp((p - a).Dot(d) / d.LengthSquared(), 0, 1)).Length(); }
        // (a letter is one across and 1.4 down)
        float Bend(Vector2 p, float cx, float cy, float rx, float ry, float from, float to) { float m = 9; const int N = 12; for (int i = 0; i < N; i++) { float a = from + (to - from) * i / N, b = from + (to - from) * (i + 1) / N; m = Math.Min(m, S(p, cx + MathF.Cos(a) * rx, cy + MathF.Sin(a) * ry, cx + MathF.Cos(b) * rx, cy + MathF.Sin(b) * ry)); } return m; }
        float G(Vector2 p) => Math.Min(Math.Min(Math.Min(Bend(p, .5f, .47f, .39f, .36f, -.55f, -Mathf.Pi), S(p, .11f, .47f, .11f, .93f)), Bend(p, .5f, .93f, .39f, .36f, Mathf.Pi, 0)), Math.Min(S(p, .89f, .93f, .89f, .75f), S(p, .89f, .75f, .56f, .75f))); float A(Vector2 p) => Math.Min(Math.Min(S(p, .5f, .11f, .08f, 1.29f), S(p, .5f, .11f, .92f, 1.29f)), S(p, .22f, .88f, .78f, .88f));
        float R(Vector2 p) => Math.Min(Math.Min(S(p, .14f, .11f, .14f, 1.29f), Math.Min(S(p, .14f, .11f, .55f, .11f), S(p, .14f, .74f, .55f, .74f))), Math.Min(Bend(p, .55f, .425f, .32f, .315f, -Mathf.Pi / 2, Mathf.Pi / 2), S(p, .5f, .74f, .88f, 1.29f))); float D(Vector2 p) => Math.Min(Math.Min(S(p, .14f, .11f, .14f, 1.29f), Math.Min(S(p, .14f, .11f, .42f, .11f), S(p, .14f, 1.29f, .42f, 1.29f))), Bend(p, .42f, .7f, .45f, .59f, -Mathf.Pi / 2, Mathf.Pi / 2));
        float P(Vector2 p) => Math.Min(Math.Min(S(p, .14f, .11f, .14f, 1.29f), Math.Min(S(p, .14f, .11f, .55f, .11f), S(p, .14f, .74f, .55f, .74f))), Bend(p, .55f, .425f, .32f, .315f, -Mathf.Pi / 2, Mathf.Pi / 2)); float O(Vector2 p) => Bend(p, .5f, .7f, .39f, .59f, 0, Mathf.Tau); float L(Vector2 p) => Math.Min(S(p, .18f, .11f, .18f, 1.29f), S(p, .18f, 1.29f, .84f, 1.29f)); float C(Vector2 p) => Bend(p, .53f, .7f, .41f, .59f, .85f, Mathf.Tau - .85f); float E(Vector2 p) => Math.Min(Math.Min(S(p, .16f, .11f, .16f, 1.29f), S(p, .16f, .7f, .74f, .7f)), Math.Min(S(p, .16f, .11f, .84f, .11f), S(p, .16f, 1.29f, .84f, 1.29f)));
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float u = (x + .5f) / W * 7.6f - .1f, v = (y + .5f) / H * 1.5f - .05f; int k = (int)MathF.Floor(u / 1.25f); if (k is < 0 or > 5 || u < 0) continue; var p = new Vector2(u - k * 1.25f, v); if (p.X > 1.12f) continue; float d = k switch { 0 => P(p), 1 => O(p), 2 => L(p), 3 => S(p, .5f, .11f, .5f, 1.29f), 4 => C(p), _ => E(p) }; float c = Math.Clamp((.125f - d) * 40 + .5f, 0, 1); im.SetPixel(x, H + y, new Color(c, c, c)); }
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float u = (x + .5f) / W * 6.4f - .1f, v = (y + .5f) / H * 1.5f - .05f; int k = (int)MathF.Floor(u / 1.25f); if (k is < 0 or > 4 || u < 0) continue; var p = new Vector2(u - k * 1.25f, v); if (p.X > 1.12f) continue; float d = k switch { 0 => G(p), 2 => R(p), 3 => D(p), _ => A(p) }; float c = Math.Clamp((.125f - d) * 40 + .5f, 0, 1); im.SetPixel(x, y, new Color(c, c, c)); } im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im);
    }

    // ---------------------------------------------------------------- the roads
    int[] skBy, skMark; double[] skD; int skN; readonly PriorityQueue<int, double> skQ = new();
    /// the nearest bit of road a car can go on
    int Road(double x, double y, double? high = null) { double z = high ?? Feel.Eye; int b = -1; double bd = 1e18; for (int r = 0; r < 3 && b < 0; r++) for (int i = -r - 1; i <= r + 1; i++) for (int j = -r - 1; j <= r + 1; j++) { if (r > 0 && Math.Abs(i) <= r && Math.Abs(j) <= r) continue; foreach (int k in traffic.By.At(x + i * 1000, y + j * 1000)) { var n = traffic.ND[k]; if (n.Code > 3 || n.To.Length == 0 || !traffic.SameLevel(k, x, y, z)) continue; double d = (n.X - x) * (n.X - x) + (n.Y - y) * (n.Y - y); if (d < bd) { bd = d; b = k; } } } return b; }
    /// Traffic.Route, but making nothing new and giving up when it has looked far enough: this one is asked every second for every car
    bool Seek(int from, int to, List<int> way, int most = 5000, Force f = null)
    {
        way.Clear(); if (from < 0 || to < 0) return false; var ND = traffic.ND; Marks(); skN++; skQ.Clear(); var e = ND[to]; skMark[from] = skN; skD[from] = 0; skBy[from] = -1; skQ.Enqueue(from, 0); bool got = false;
        while (skQ.TryDequeue(out int i, out double g)) { if (i == to) { got = true; break; } if (--most < 0) break; var n = ND[i]; if (g > skD[i] + Far(n.X, n.Y, e.X, e.Y) + 1e-6) continue; foreach (int j in n.To) { var m = ND[j]; if (m.Code > 3 && j != to || f != null && nth[i] == f.North && nth[j] != f.North) continue; double d = skD[i] + Far(n.X, n.Y, m.X, m.Y) * (m.Code == 0 ? 1 : m.Code <= 2 ? 1.1 : 1.6); if (skMark[j] == skN && skD[j] <= d) continue; skMark[j] = skN; skD[j] = d; skBy[j] = i; skQ.Enqueue(j, d + Far(m.X, m.Y, e.X, e.Y)); } }
        if (!got) return false; for (int i = to; i >= 0; i = skBy[i]) way.Add(i); way.Reverse(); return way.Count > 1;
    }

    // ---------------------------------------------------------------- who's sent
    void Show(Cop q, bool on) { if (on == cars.Contains(q.C)) return; q.C.Root.Visible = on; if (on) { cars.Add(q.C); sims.Add(q.C.Sim); } else { cars.Remove(q.C); sims.Remove(q.C.Sim); } }
    void Off(Cop q) { if (q.C == car) return; q.Do = Beat.Off; q.Sees = false; q.In = 0; Show(q, false); Blue(q, false); q.C.Sim.X = q.C.Sim.Y = 1e7; foreach (var w in law) if (w.Law.Of == q) w.Law.Of = null; }
    void Stand(Cop q, double x, double y, double a, double v) { var c = q.C.Sim; c.X = x; c.Y = y; c.Angle = a; c.Speed = v; c.Vx = q.PVx = Math.Cos(a) * v; c.Vy = q.PVy = Math.Sin(a) * v; c.Steer = 0; c.Player = false; q.Stuck = q.Back = q.RoadT = q.WayT = q.Dodge = q.Still = q.T = q.OutT = 0; q.Wedged = 0; q.Near = 1e9; q.SpotT = 0; q.WatchT = 0; q.At = 0; q.Sees = false; }
    /// one put on a road out of sight, that comes to him. The roads are followed outwards from where he is, so there's always a way. False if there's nowhere
    bool Lost => stars > 0 && !hunted && unseen >= Told_;
    bool Send(Cop q, (double x, double y, double vx, double vy, double v) h, double from, double to)
    {
        if (Lost) h = (seekX, seekY, 0, 0, 0);   // (they are sent to where they think he is, not to where he is)
        double tx = stars > 0 && !hunted ? seekX : h.x, ty = stars > 0 && !hunted ? seekY : h.y; int at = Ours(q.F, Road(tx, ty, Far(tx, ty, px, py) < 60 ? myLev.Z : null)), got = Outward(at, h, from, to); if (got < 0) { at = Ours(q.F, Near(tx, ty)); got = Outward(at, h, from, to); } if (got < 0) return false; q.Way.Clear(); for (int i = got; i >= 0; i = skBy[i]) q.Way.Add(i); if (q.Way.Count < 2) return false;
        var a = traffic.ND[q.Way[0]]; var b = traffic.ND[q.Way[1]]; double g = Math.Atan2(b.Y - a.Y, b.X - a.X), o = Traffic.Lane(a.Hw) * .6; Stand(q, a.X + Math.Sin(g) * o, a.Y - Math.Cos(g) * o, g, 260); q.WayT = 1; q.In = 2; q.Do = Beat.Chase; q.Parked = q.Lost = false; q.ParkD = 1e9; q.ParkT = 0; q.End = 0; Show(q, true); return true;
    }
    // any bit of road that far off that he can't see, more likely one he's heading for (skBy then says the way back)
    int Outward(int at, (double x, double y, double vx, double vy, double v) h, double from, double to)
    {
        if (at < 0) return -1; var ND = traffic.ND; Marks(); skN++; skQ.Clear(); skMark[at] = skN; skD[at] = 0; skBy[at] = -1; skQ.Enqueue(at, 0); int got = -1, most = 6000; double all = 0;
        while (skQ.TryDequeue(out int i, out double f)) { if (--most < 0 || f > to * 1.7) break; if (f > skD[i] + 1e-6) continue; var n = ND[i]; double d = Far(n.X, n.Y, h.x, h.y); if (d > from && d < to && n.Code <= 2 && f > from) { double w = h.v > 200 && (n.X - h.x) * h.vx + (n.Y - h.y) * h.vy > 0 ? 3 : 1; all += w; if (dice.NextDouble() * all < w && !Seen(n.X, n.Y) && !feel.Under(n.X, n.Y, 0) && !sims.Exists(c => Math.Abs(c.X - n.X) < 130 && Math.Abs(c.Y - n.Y) < 130)) got = i; } foreach (int j in n.To) { var m = ND[j]; if (m.Code > 3 || nth[j] != up) continue; double e = f + Far(n.X, n.Y, m.X, m.Y) * (m.Code <= 2 ? 1 : 1.5); if (skMark[j] == skN && skD[j] <= e) continue; skMark[j] = skN; skD[j] = e; skBy[j] = i; skQ.Enqueue(j, e); } }
        return got;
    }
    void Marks() { if (skBy == null) { int n = traffic.ND.Count; skBy = new int[n]; skMark = new int[n]; skD = new double[n]; } }
    // back to being like anybody else on the road, and gone when nobody's looking
    void Away(Cop q) { q.Sees = false; q.Do = Beat.Leave; q.T = 0; q.C.Sim.MaxSpeed = 560; q.D.V0 = 210; q.D.Jam = q.D.Stuck = q.D.Back = q.D.PassT = q.D.ShoveT = q.D.Dodge = q.D.Veer = 0; q.D.To = -1; q.D.Bad = 0; q.D.What = null; q.D.Gap = 1e9; int i = Road(q.C.Sim.X, q.C.Sim.Y); if (i < 0) { Off(q); return; } var n = traffic.ND[i]; int j = n.To[0]; double best = -9; foreach (int k in n.To) { if (nth[k] != q.F.North) continue; double u = Math.Cos(Math.Atan2(traffic.ND[k].Y - n.Y, traffic.ND[k].X - n.X) - q.C.Sim.Angle); if (u > best) { best = u; j = k; } } q.D.Way = new List<int> { i, j }; }
    /// the crew's back in (or what's left of it)
    void Again(Cop q) { if (q.F != Here && q.Do == Beat.Line) return; if (stars > 0 && q.F == Here) { q.Do = Beat.Chase; q.WayT = q.Still = q.Stuck = 0; q.Near = 1e9; q.OutT = 0; } else Away(q); }

    void Fleet((double x, double y, double vx, double vy, double v) h, double dt)
    {
        int on = 0, chasing = 0; foreach (var q in cops) { if (q.Do != Beat.Off) on++; if (q.F != Here && q.Do is Beat.Chase or Beat.Block) ToLine(q); if (q.Do == Beat.Chase) q.Role = chasing++; }
        if (stars > 0 && liftT < 0)
        {
            copT -= dt; int want = Wants[stars]; if (chasing < want) foreach (var q in cops) if (q.F == Here && q.Do is Beat.Patrol or Beat.Leave or Beat.Line && q.In > 0 && Far(q.C.Sim.X, q.C.Sim.Y, h.x, h.y) < 1900) { Again(q); chasing++; break; }
            if (copT <= 0 && chasing < want && (hunted || coolK < .6)) { copT = .4; foreach (var q in cops) if (q.F == Here && q.Do == Beat.Off) { if (Send(q, h, met ? 1200 : 1400, 2900)) copT = Gaps[stars]; break; } }
            blockT -= dt; if (stars >= 3 && blockT <= 0 && car != null && hunted && h.v > 170) { blockT = 1.2; if (Block(h)) blockT = stars == 3 ? 45 : stars == 4 ? 30 : 18; }
        }
        // one out for a dander when all's quiet
        else if (liftT < 0 && (patrolT -= dt) < 0) { patrolT = Dice(70, 150); int n = 0; foreach (var q in cops) if (q.Do == Beat.Patrol) n++; if (n < 2) foreach (var q in cops) if (q.F == Here && q.Do == Beat.Off) { int i = Ahead(h.x, h.y, 1600, true); if (i >= 0) { q.C.Sim.MaxSpeed = 560; q.D.V0 = 190; Stand(q, 0, 0, 0, 0); traffic.Put(q.D, i); q.In = 2; q.Do = Beat.Patrol; Show(q, true); } else patrolT = 1; break; } }
        foreach (var q in cops)
        {
            if (q.Do == Beat.Off) continue; var c = q.C.Sim; double d = Far(c.X, c.Y, h.x, h.y); q.T += dt; Bumped(q, h, d); q.PVx = c.Vx; q.PVy = c.Vy;
            switch (q.Do)
            {
                case Beat.Taken: if (q.C != car && d > 2200 && !Seen(c.X, c.Y)) Off(q); break;
                case Beat.Patrol: if (d > 5400) Off(q); break;   // (Ahead puts them down as far off as 4400)
                case Beat.Leave: { bool back = false; foreach (var w in law) back |= w.Law.Of == q && w.B.Root.Visible && w.Mood != Mood.Dead; if (d > 3800 || (d > 900 || q.T > 60 || q.In == 0) && !back && !Seen(c.X, c.Y)) Off(q); break; }
                case Beat.Block: { double past = (h.x - q.AX) * Math.Cos(q.A) + (h.y - q.AY) * Math.Sin(q.A); if (d > 4200 && !Seen(c.X, c.Y)) Off(q); else if (past > 120 && d > 260 || q.T > 40 || d > 3600) { q.Do = Beat.Chase; q.WayT = 0; q.OutT = 0; foreach (var w in law) if (w.Law.Of == q) w.Law.Post = false; } break; }
                case Beat.Chase: Chasing(q, h, d, dt); break;
                case Beat.Line: if (d > 2600 && !Seen(c.X, c.Y)) Off(q); else if (q.T > 16 && q.In > 0 || q.T > 60) Away(q); break;
            }
            Blue(q, q.Do is Beat.Block or Beat.Chase or Beat.Line);
        }
        Sirens(dt);
    }
    void Chasing(Cop q, (double x, double y, double vx, double vy, double v) h, double d, double dt)
    {
        var c = q.C.Sim; c.MaxSpeed = Math.Min(q.Top, Tops[stars] * (d > 800 ? 1.1 : 1)); c.Accel = (q.Top < 1e8 ? 200 : 215) + 18 * stars; c.Turn = 1.95 + .1 * stars; if (liftT >= 0) return; if (d < 300) q.Near = d;
        if (q.In == 0) { q.OutT += dt; int about = 0; foreach (var w in law) if (w.Law.Of == q && w.B.Root.Visible && w.Mood != Mood.Dead) about++; if (about == 0 && q.OutT > 4 && d > 900 && !Seen(c.X, c.Y)) Off(q); return; }
        // out they get: he's on foot and they're near, or he's stopped, or this is as near as the road goes
        q.Still = hunted && (car == null ? d < 260 : h.v < 45 && d < 190) || q.Wedged > 3 && d < 900 && hunted && car == null || /* he's stopped in a field, and there's a wall they can't get the car through */ car != null && hunted && h.v < 45 && d < 320 && (q.Wedged > 3 || !feel.OnTar(h.x, h.y, 2) && feel.LowBetween(c.X, c.Y, h.x, h.y, 0, true)) ? q.Still + dt : 0; if (q.Still > (car == null ? .15 : .6) && Math.Abs(c.Speed) < 60) { Out(q, 2); return; }
        // somewhere no car gets to: parked where the road ends, and the rest of it on foot
        if (hunted) q.Parked = false; if (car == null && !q.Parked && d < 2400 && RchPark(q, hunted || unseen < Told_ ? h.x : seekX, hunted || unseen < Told_ ? h.y : seekY, out double ex, out double ey) && Far(c.X, c.Y, ex, ey) is var pd && Math.Abs(c.Speed) < 60 && (pd < RchNear || /* (it can't get there) */ q.ParkT > 9 && RchStep(c.X, c.Y, out _, out _, out _))) { q.Parked = !hunted; q.ParkD = 1e9; q.ParkT = 0; Out(q, 2); return; } else if (rch != null && car == null) { double p = Far(c.X, c.Y, rch.Ends.Count > 0 ? rch.Ends[(q.Role + q.End) % rch.Ends.Count].x : rch.X, rch.Ends.Count > 0 ? rch.Ends[(q.Role + q.End) % rch.Ends.Count].y : rch.Y); if (p < q.ParkD - 120 || p > q.ParkD + 1500) { q.ParkD = p; q.ParkT = 0; q.ParkX = c.X; q.ParkY = c.Y; } else if ((q.ParkT += dt) > 10 && Far(c.X, c.Y, q.ParkX, q.ParkY) < 300 && q.In > 0 && !Seen(c.X, c.Y)) { q.ParkD = 1e9; q.ParkT = 0; Off(q); return; /* (stuck, and nobody looking: another one is sent, by another road) */ } else if (q.ParkT > 14) { q.End++; q.ParkD = 1e9; q.ParkT = 0; } } else { q.ParkD = 1e9; q.ParkT = 0; }
        // too far off to matter, or stuck where nobody can see: they turn up somewhere nearer
        q.WatchT += dt; if (q.WatchT > 3) { if (Far(c.X, c.Y, q.WatchX, q.WatchY) < 70 && q.Want > 60) q.Wedged += 2; else q.Wedged = Math.Max(0, q.Wedged - 1); q.WatchT = 0; q.WatchX = c.X; q.WatchY = c.Y; }
        double off = Lost ? Far(c.X, c.Y, seekX, seekY) : d; if ((off > 2900 || q.Wedged >= 4 && d > 330) && !Seen(c.X, c.Y) && (hunted || coolK < .6) && copT < 3) { copT += .5; int n = q.In; if (Send(q, h, 1000, 2300)) q.In = n; }
        if (feel.Wet(c.X, c.Y, -10) || feel.Under(c.X, c.Y, 8)) { At("splash", c.X, c.Y); int n = Math.Max(1, q.In); if (Send(q, h, 1000, 2600)) q.In = n; else Off(q); }
    }
    // he's gone into one of theirs, or one of theirs into him
    int rams; double ramT = -9; void Bumped(Cop q, (double x, double y, double vx, double vy, double v) h, double d)
    {
        if (car == null || q.C == car || d > 60) return; var c = q.C.Sim; double dv = Math.Sqrt((c.Vx - q.PVx) * (c.Vx - q.PVx) + (c.Vy - q.PVy) * (c.Vy - q.PVy)); if (dv < 45 || t - ramT < .35) return; ramT = t; rams++; double nx = (c.X - h.x) / Math.Max(1, d), ny = (c.Y - h.y) / Math.Max(1, d), his = Math.Max(0, h.vx * nx + h.vy * ny), its = Math.Max(0, -(q.PVx * nx + q.PVy * ny)); if (his > its && t - crashT > 1.5) { crashT = t; Crime(c.X, c.Y, dv > 200 ? 2.4 : 1.6); }
    }

    // ---------------------------------------------------------------- the road shut ahead of him
    bool Block((double x, double y, double vx, double vy, double v) h)
    {
        int f = 0; foreach (var q in cops) if (Spare(q)) f++; if (f < 2) return false; bool Spare(Cop q) => q.F == Here && (q.Do == Beat.Off || q.Do == Beat.Chase && q.In == 2 && !q.Sees && Far(q.C.Sim.X, q.C.Sim.Y, h.x, h.y) > 1100 && !Seen(q.C.Sim.X, q.C.Sim.Y));
        // along the road he's on, the way he's going, far enough that he doesn't see it put there
        var ND = traffic.ND; int i = Road(h.x, h.y), was = -1; if (i < 0) return false; double a = Math.Atan2(h.vy, h.vx), go = 0, far = Dice(2000, 2700); for (int g = 0; g < 160; g++) { var n = ND[i]; int b = -1; double bd = 1.3; foreach (int j in n.To) { if (j == was || ND[j].Code > 2) continue; double u = Math.Abs(CarSim.WrapA(Math.Atan2(ND[j].Y - n.Y, ND[j].X - n.X) - a)); if (u < bd) { bd = u; b = j; } } if (b < 0 || nth[b] != up) return false; var m = ND[b]; a = Math.Atan2(m.Y - n.Y, m.X - n.X); go += Far(m.X, m.Y, n.X, n.Y); was = i; i = b; if (go > far + 1500) return false; if (go > far && m.To.Length == 2 && !Seen(m.X, m.Y) && Far(m.X, m.Y, h.x, h.y) > 1300 && !feel.Inside(m.X, m.Y, 45) && !feel.Wet(m.X, m.Y, 30) && !sims.Exists(c => Math.Abs(c.X - m.X) < 150 && Math.Abs(c.Y - m.Y) < 150)) break; if (g == 159) return false; }
        var at = ND[i]; double s = Math.Sin(a), k = Math.Cos(a), o = Math.Clamp(at.Hw * .62, 27, 46); int side = -1; foreach (var q in cops)
        {
            if (side > 1 || !Spare(q)) continue; q.Do = Beat.Off; Stand(q, at.X - s * o * side + k * side * 12, at.Y + k * o * side + s * side * 12, a + Math.PI / 2 * side + side * .3, 0); q.AX = at.X; q.AY = at.Y; q.A = a; q.In = 2; Show(q, true); q.Do = Beat.Block; Out(q, 2); int n = 0; foreach (var w in law) if (w.Law.Of == q && w.B.Root.Visible) { w.Law.Post = true; w.X = at.X + k * (46 + n * 14) - s * side * (16 + n * 34); w.Y = at.Y + s * (46 + n * 14) + k * side * (16 + n * 34); Push(ref w.X, ref w.Y, 6, true); w.Face = a + Math.PI; n++; } side += 2;
        } blocks++; return true;
    } int blocks;

    // ---------------------------------------------------------------- driving
    Pedals GardaDrive(Car it, double dt)
    {
        if (palSus && pal != null && !noKeys && CopOf(it) != null) { PalSwap(); try { return GardaDrive(it, dt); } finally { PalSwap(); } }
        using var lev = Feel.From(it.Sim.High); var q = CopOf(it); if (q == null && it == mine && fetch != null) return FetchDrive(dt); if (q == null && JobOf(it) is { } jq) return JobDrive(jq, dt); if (q == null || q.Do == Beat.Taken) return Loose(it); if (q.Do is Beat.Off or Beat.Block) return default; if (q.In == 0 && it.SeatOf(0) is { Dead: true }) return Loose(it); if (q.In == 0) { q.Want = 0; return Whoa(it.Sim); } if (q.Do == Beat.Line) return AtLine(q, dt); if (q.Do is Beat.Patrol or Beat.Leave) { q.Want = 0; return traffic.Drive(q.D, dt, sims, bodies); } return After(q, dt);
    }
    static Pedals Whoa(CarSim c) => new() { Down = c.Speed > 12, Up = c.Speed < -12, UpAmt = 1, DownAmt = 1, Hand = Math.Abs(c.Speed) < 60 };
    static Pedals To(CarSim c, double steer, double v, double slack) => new() { Up = c.Speed < v, UpAmt = 1, Down = c.Speed > v + slack, DownAmt = 1, Steer = Math.Clamp(steer, -1, 1) };
    // where each of them wants to be, along and across from him: up his back, across his nose, alongside
    static readonly (double x, double y)[] Places = { (-10, 0), (135, -28), (62, 42), (-25, -44), (150, 32), (-60, 30) };
    Pedals After(Cop q, double dt)
    {
        var c = q.C.Sim; var h = Him(); double d = Far(c.X, c.Y, h.x, h.y), v, st; if (liftT >= 0 || MeDown && d < 300) { q.Want = 0; return Whoa(c); } if (q.Back > 0) { q.Back -= dt; return new Pedals { Down = true, DownAmt = 1, Steer = q.BackS }; } q.RoadT -= dt;
        double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle), look = 90 + Math.Max(0, c.Speed) * .3; if (feel.Wet(c.X + ca * look, c.Y + sa * look, -5) || c.Speed > -10 && Past(q.F, c.X + ca * look, c.Y + sa * look)) { if (Math.Abs(c.Speed) < 30) { q.Back = 1; q.BackS = q.Role % 2 * 2 - 1; q.RoadT = 3; } q.Want = 0; return Whoa(c); }   // (not in after him, thanks)
        q.WayT -= dt; bool know = hunted || unseen < Told_, near = know && q.RoadT <= 0 && !feel.Apart(c.X, c.Y, c.Lev.Z, h.x, h.y, myLev.Z) && d < (car == null ? 420 : 620); if ((q.OutT -= dt) <= 0) { q.OutT = .25; q.Straight = near && (d < 80 || Open(c.X, c.Y, h.x, h.y, true, 14) && !feel.LowBetween(c.X, c.Y, h.x, h.y, 14, !feel.OnTar(h.x, h.y, 2))); }
        if (near && q.Straight)
        {
            // straight at him
            double tx = h.x + h.vx * .3, ty = h.y + h.vy * .3; if (car == null) v = Pull(d);
            else if (h.v < 40 && d < 120) v = 0;
            else
            {
                bool ram = q.Ram < 1.1; if ((q.Ram -= dt) < 0) q.Ram = Dice(5.5, 9) - stars * .9; var p = stars < 4 ? (x: -30.0 - q.Role * 75, y: 0.0) : Places[q.Role % Places.Length]; double k = ram ? 0 : Math.Clamp(h.v / 320, .1, 1), cb = Math.Cos(car.Sim.Angle), sb = Math.Sin(car.Sim.Angle), lead = Math.Clamp(d / 550, 0, .5); tx = h.x + h.vx * lead + (cb * p.x - sb * p.y) * k; ty = h.y + h.vy * lead + (sb * p.x + cb * p.y) * k;
                v = stars < 2 && !ram ? Math.Max(150, h.v + (d - 95) * .9) : Math.Max(170, h.v + (ram ? 50 + stars * 18 : 5 + stars * 8) + d * .2);
                // (once he is slowing they only lean on him: shoved at full tilt he would be pushed across half the county and never stop)
                if (d < 170 && (h.v < 130 || !car.Sim.Gas)) v = Math.Min(v, h.v * (h.v < 160 ? .7 : .97));
                // (nobody keeps his foot down for ever, but at the top: that's when to lose them)
                if (stars < 5 && (q.Keen -= dt) < 0) { v = Math.Min(v, Math.Max(150, h.v * .7)); if (q.Keen < -4.4 + stars * .5) q.Keen = Dice(4, 8) + stars; }
            }
            double to = Math.Atan2(ty - c.Y, tx - c.X), df = CarSim.WrapA(Clearest(c, to, d) - c.Angle); st = df * 2.6; if (Math.Abs(df) > 1) v = Math.Min(v, 140); return Going(q, c, st, v, 12, dt);
        }
        double gx = seekX, gy = seekY, top = Tops[stars] * 1.1; if (car == null && !q.Parked && RchPark(q, know ? h.x : seekX, know ? h.y : seekY, out double ex, out double ey) && !(d < 900 && Drives(c.X, c.Y, rch.X, rch.Y)))
        {
            double e = Far(c.X, c.Y, ex, ey); if (e < RchNear * .8) { q.Want = 0; return Whoa(c); } (st, v) = ByRoad(q, c, ex, ey, top, dt); if (q.Lost && rch.Ends.Count > 1) { q.Lost = false; q.End++; q.WayT = 0; q.ParkD = 1e9; q.ParkT = 0; }   /* (over the river from it: the near end, then) */ return Going(q, c, st, Math.Min(v, 70 + Math.Sqrt(620 * Math.Max(0, e - RchNear * .6))), 30, dt);
        }
        if (know) { gx = h.x; gy = h.y; }
        else
        {
            // lost him: where he was, then all round it, in a circle that gets smaller
            if (q.SpotT <= 0 || Far(c.X, c.Y, q.SpotX, q.SpotY) < 170) { q.SpotT = 11; q.WayT = 0; q.SpotX = seekX; q.SpotY = seekY; if (unseen > 9 || q.Role > 1) { double a = Dice(0, 6.283), r = Math.Max(400, seekR) * Math.Sqrt(dice.NextDouble()); int i = Road(seekX + Math.Cos(a) * r, seekY + Math.Sin(a) * r); if (i >= 0) { q.SpotX = traffic.ND[i].X; q.SpotY = traffic.ND[i].Y; } } } q.SpotT -= dt; gx = q.SpotX; gy = q.SpotY; top = 470;
        }
        (st, v) = ByRoad(q, c, gx, gy, top, dt); if (car == null && know && d < 600) v = Math.Min(v, Pull(d)); return Going(q, c, st, v, 30, dt);
    }
    // he is on foot: pulled up a bit short of him, and not in his lap
    static double Pull(double d) => d < 150 ? 0 : Math.Min(420, 60 + Math.Sqrt(620 * (d - 150)));
    // wedged against something: back off and go round
    // (round and round on the one spot after something nearer than he can turn: back a bit, the other way)
    Pedals Going(Cop q, CarSim c, double st, double v, double slack, double dt) { q.Want = v; q.Wound += CarSim.WrapA(c.Angle - q.WasA); q.WasA = c.Angle; if (Math.Abs(c.X - q.AtX) + Math.Abs(c.Y - q.AtY) > 260) { q.AtX = c.X; q.AtY = c.Y; q.Wound = 0; } if (Math.Abs(q.Wound) > Math.PI * 2.5) { q.BackS = -Math.Sign(q.Wound); q.Back = 1.3; q.Wound = 0; q.WayT = 0; } if (Math.Abs(c.Speed) < 16 && v > 60) { q.Stuck += dt; if (q.Stuck > .9) { q.Stuck = 0; q.Back = Dice(.7, 1.2); q.BackS = st == 0 ? 1 : -Math.Sign(st); if (++q.Wedged > 1) { q.RoadT = 2.5; q.WayT = 0; } } } else if (Math.Abs(c.Speed) > 90) q.Stuck = 0; return To(c, st, v, slack); }
    // the clear way nearest to the one he wants: a feel ahead, then to either side
    double Clearest(CarSim c, double to, double d)
    {
        double l = Math.Min(d - 40, 60 + Math.Abs(c.Speed) * .38); if (l < 50) return to; foreach (double o in Fan) { double a = to + o, x = Math.Cos(a), y = Math.Sin(a); bool ok = true; for (double u = 45; u <= l && ok; u += 30) { double X = c.X + x * u, Y = c.Y + y * u; if (feel.Shut(X, Y, 15, true)) ok = false; else foreach (var q in feel.TreesBy(X, Y)) if (Math.Abs(q.X - X) < q.R * .5 + 18 && Math.Abs(q.Y - Y) < q.R * .5 + 18) { ok = false; break; } } if (ok) return a; } return to;
    } static readonly double[] Fan = { 0, .28, -.28, .6, -.6, 1, -1 };
    // by road to there
    (double steer, double v) ByRoad(Cop q, CarSim c, double tx, double ty, double top, double dt)
    {
        var ND = traffic.ND; if (q.WayT <= 0 || q.Way.Count < 2) { q.WayT = 1.1 + dice.NextDouble() * .5; q.At = 0; int a = Road(c.X, c.Y), b = Ours(q.F, Road(tx, ty, Far(tx, ty, Him().x, Him().y) < 60 ? myLev.Z : null)); q.Lost = a != b && !Seek(a, b, q.Way, 5000, q.F); if (a == b || q.Lost) { double df = CarSim.WrapA(Clearest(c, Math.Atan2(ty - c.Y, tx - c.X), 500) - c.Angle); q.Way.Clear(); q.WayT = .4; return (df * 2.4, Math.Abs(df) > 1 ? 130 : 260); } }
        double L, u, dx, dy; while (true) { var a = ND[q.Way[q.At]]; var b = ND[q.Way[q.At + 1]]; dx = b.X - a.X; dy = b.Y - a.Y; L = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)); u = ((c.X - a.X) * dx + (c.Y - a.Y) * dy) / L; if (u >= L - 6 && q.At + 2 < q.Way.Count) q.At++; else break; }
        // the bends to come: as fast as leaves room to slow for each
        double sp = Math.Max(0, c.Speed), s = L - Math.Clamp(u, 0, L), h0 = Math.Atan2(dy, dx), v = top; for (int k = q.At + 1; k + 1 < q.Way.Count && s < 1000; k++) { var a = ND[q.Way[k]]; var b = ND[q.Way[k + 1]]; double l = Far(a.X, a.Y, b.X, b.Y), h1 = Math.Atan2(b.Y - a.Y, b.X - a.X), turn = Math.Abs(CarSim.WrapA(h1 - h0)); if (turn > .06) { double vt = Math.Max(95, 1.35 * Math.Max(a.Hw * 1.5, 60) / turn); v = Math.Min(v, Math.Sqrt(vt * vt + 620 * Math.Max(0, s - 25))); } s += l; h0 = h1; }
        if (s < 150 && !hunted) v = Math.Min(v, 160);
        // others on the road: round them, whichever side has the room
        double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle), reach = 80 + sp * .6, dodge = 0, near = reach; foreach (var o in sims) { if (o == c || o == car?.Sim && hunted) continue; double ex = o.X - c.X, ey = o.Y - c.Y; if (Math.Abs(ex) > reach + 40 || Math.Abs(ey) > reach + 40) continue; double lx = ex * ca + ey * sa, ly = -ex * sa + ey * ca; if (lx < 10 || lx > near || Math.Abs(ly) > 36) continue; near = lx; dodge = ly > 0 ? 46 : -46; double ov = Math.Max(0, o.Vx * ca + o.Vy * sa); v = Math.Min(v, Math.Max(100, ov + (lx - 70) * 1.8)); }
        foreach (var w in folk) { if (w.Rag != null || !w.B.Root.Visible) continue; double ex = w.X - c.X, ey = w.Y - c.Y; if (Math.Abs(ex) > near || Math.Abs(ey) > near) continue; double lx = ex * ca + ey * sa, ly = -ex * sa + ey * ca; if (lx < 10 || lx > near || Math.Abs(ly) > 22) continue; near = lx; dodge = ly > 0 ? 34 : -34; } q.Dodge += (dodge - q.Dodge) * Math.Min(1, dt * 3.5);
        // a spot on the road ahead to aim for
        double f = Math.Max(0, u) + 55 + sp * .3; int i = q.At; var A = ND[q.Way[i]]; var B = ND[q.Way[i + 1]]; double l2 = L; while (f > l2 && i + 2 < q.Way.Count) { f -= l2; i++; A = ND[q.Way[i]]; B = ND[q.Way[i + 1]]; l2 = Math.Max(1, Far(A.X, A.Y, B.X, B.Y)); } f = Math.Min(f, l2); double h2 = Math.Atan2(B.Y - A.Y, B.X - A.X), off = Math.Clamp(Traffic.Lane(Math.Min(A.Hw, B.Hw)) * .55 + q.Dodge, -Math.Max(12, A.Hw - 14), Math.Max(12, A.Hw - 14)), X = A.X + (B.X - A.X) * f / l2 + Math.Sin(h2) * off, Y = A.Y + (B.Y - A.Y) * f / l2 - Math.Cos(h2) * off, diff = CarSim.WrapA(Math.Atan2(Y - c.Y, X - c.X) - c.Angle);
        if (Math.Abs(diff) > .9) v = Math.Min(v, 135); return (diff * 2.7, v);
    }

    // ---------------------------------------------------------------- blue lights and sirens
    void Blue(Cop q, bool on)
    {
        int n = !on ? -2 : (int)((t + q.Role * .13) * 9) % 6; if (n == q.Blink) { if (on) q.Glow.LightEnergy = q.Glow.Visible && n is 0 or 2 or 3 or 5 ? 6 : 0; return; } q.Blink = n; bool a = n is 0 or 2, b = n is 3 or 5;   // (two quick on the one side, two on the other)
        for (int i = 0; i < 2; i++) { bool lit = i == 0 ? a : b; q.Lens[i].SetInstanceShaderParameter(gOn, lit ? 1f : 0f); q.Halo[i].Visible = lit; } q.Glow.Visible = on && night > .3f && q.C.Root.Visible; q.Glow.LightEnergy = a || b ? 6 : 0;
    }
    static float[] wail; void Sirens(double dt)
    {
        if (sound == null || !sound.Ready) return; wail ??= Wail(sound.SR); int n = 0; foreach (var q in cops)
        {
            var c = q.C.Sim; var p = Place(c.X, c.Y); bool on = q.Do == Beat.Chase && q.In > 0 && p.g > .02f && (hunted || unseen < 7) && n < 4 && liftT < 0; if (!on) { if (q.Siren != null) { q.Siren.Gone = true; q.Siren = null; } continue; } n++; q.Siren ??= sound.Start(wail); var e = Ears(); double vr = p.d > 1 ? ((c.Vx - e.vx) * (c.X - e.x) + (c.Vy - e.vy) * (c.Y - e.y)) / p.d : 0;
            q.Siren.F = (float)((1 + q.Role * .017) / (1 + Math.Clamp(vr / (343 * 7.5) * .7, -.18, .18))); q.Siren.In = .9f; q.Siren.Tone = 5200 - 4200 * p.far; q.Siren.Vol = p.g * .34f * (car != null && first ? .6f : 1); q.Siren.Pan = p.pan;
        }
    }
    // up and down, up and down, then a while of the quick one. Made up: there's none among the recordings. It goes round without a join
    static float[] Wail(float sr)
    {
        int n = (int)(sr * 7.2f); var d = new float[n]; double F(double s) => s < 4.8 ? 640 + 620 * (.5 - .5 * Math.Cos(s / 2.4 * Math.Tau)) : 640 + 560 * (.5 - .5 * Math.Cos((s - 4.8) / .4 * Math.Tau)); double all = 0; for (int i = 0; i < n; i++) all += F(i / (double)sr) / sr; double k = Math.Round(all) / all, ph = 0; for (int i = 0; i < n; i++) { ph += F(i / (double)sr) / sr * k; double a = ph * Math.Tau; d[i] = (float)(.5 * Math.Sin(a) + .2 * Math.Sin(2 * a + .4) + .16 * Math.Sin(3 * a) + .07 * Math.Sin(5 * a)); } return d;
    }
}
