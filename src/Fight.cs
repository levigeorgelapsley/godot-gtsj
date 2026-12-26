using Godot;
using System;
using System.Collections.Generic;

/// Fighting, and what comes of it. Fists and a shotgun; people who run, and people who don't; cars going into people. Rag.cs is the falling, Blood.cs the blood.
/// Left mouse or RT hits or fires, right mouse or LT aims, Q or RB changes over, R loads. --gore plays a set piece through by itself and says how it went (add --shot and --after for a picture of any frame of it)
public partial class Main
{
    enum Mood { Calm, Flee, Fight, Down, Rise, Dead, Duty }
    partial class Walker { public Mood Mood; public Rag Rag; public double Life = 100, Wits = 45, T, Swing, Hit, Drip, FromX, FromY; public bool Pooled, Hard, Struck; public Transform3D[] Lay; public double LayX, LayH, LayY; }
    // something that's come off somebody
    class Bit { public People.Body B; public Transform3D[] M0, M = new Transform3D[34]; public Vector3 Pivot, Long; public double X, H, Y, T, Bleed; public Vector3 V, Axis; public float W, R; public Quaternion Q = Quaternion.Identity; public bool Rest; }
    readonly List<Bit> bits = new(); Blood blood; double life = 100, hurtT = -99, swingT = 9, fireT = -9, loadT, aimK, stepT, soles; int weapon, shells = 2, swingSide; bool swung, aiming, lmb, rmb; Rag meRag; double meDownT = -99; string saying = ""; double sayAt = -99; Node3D gun; MeshInstance3D flash; OmniLight3D flare; ColorRect dot; Vector3? aimAt; int killed;
    float Rn(double a, double b) => (float)(a + (b - a) * rnd.NextDouble());
    void Say(string s) { saying = s; sayAt = t; }

    void Arm()
    {
        blood = new Blood(world, feel); root.AddChild(blood); gun = new Node3D { Visible = false }; root.AddChild(gun); ShaderMaterial Mat(float r, float g, float b) { var m = new ShaderMaterial { Shader = world.Sh("plain") }; m.SetShaderParameter("col", new Vector4(r, g, b, 1)); m.SetShaderParameter("grain", 0f); return m; } var steel = Mat(.035f, .037f, .042f); var wood = Mat(.05f, .02f, .009f); var brass = Mat(.4f, .28f, .09f);
        void Put(Mesh m, Material a, Vector3 at, Vector3 turn = default) => gun.AddChild(new MeshInstance3D { Mesh = m, MaterialOverride = a, Position = at, Rotation = turn }); var up = new Vector3(0, 0, -Mathf.Pi / 2);   // (x is the way it points, the trigger hand at the middle)
        foreach (float z in new[] { -.42f, .42f }) { Put(new CylinderMesh { TopRadius = .4f, BottomRadius = .43f, Height = 12.5f, RadialSegments = 12 }, steel, new(7.6f, 1.25f, z), up); Put(new CylinderMesh { TopRadius = .28f, BottomRadius = .28f, Height = .1f, RadialSegments = 10 }, Mat(.002f, .002f, .002f), new(13.88f, 1.25f, z), up); } Put(new BoxMesh { Size = new(3, 1.35f, 1.12f) }, steel, new(.4f, .95f, 0)); Put(new BoxMesh { Size = new(5, .75f, 1.2f) }, wood, new(4.3f, .5f, 0)); Put(new BoxMesh { Size = new(3.2f, 1.15f, .95f) }, wood, new(-2.3f, .35f, 0), new(0, 0, .28f)); Put(new BoxMesh { Size = new(4.2f, 2.1f, 1.05f) }, wood, new(-5.3f, -.6f, 0), new(0, 0, .16f)); Put(new TorusMesh { InnerRadius = .45f, OuterRadius = .62f, Rings = 12, RingSegments = 6 }, brass, new(.2f, -.15f, 0), new(Mathf.Pi / 2, 0, 0));
        var fm = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1, .72f, .3f), BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha }; flash = new MeshInstance3D { Mesh = new SphereMesh { Radius = 1.4f, Height = 6, RadialSegments = 10, Rings = 6 }, MaterialOverride = fm, Position = new(16.5f, 1.25f, 0), Rotation = up, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; gun.AddChild(flash); flare = new OmniLight3D { LightColor = new Color(1, .75f, .42f), OmniRange = 14, LightEnergy = 3, Visible = false, Position = new(16, 3, 0) }; gun.AddChild(flare);
        dot = new ColorRect { Color = new Color(1, 1, 1, .8f), Size = new Vector2(4, 4), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore }; dot.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize); AddChild(dot);
    }
    void Change() { weapon ^= 1; loadT = 0; At("tick", px, py, 1); Say(weapon == 1 ? "The auld shotgun" : "Yer own two fists"); }

    // ---------------------------------------------------------------- hitting and firing
    Vector3 Look3() { if (aimAt is { } a) return a; var b = -cam.GlobalTransform.Basis.Z; return b.Normalized(); }
    void Trigger()
    {
        if (car != null || meRag != null || liftT >= 0) return; if (weapon == 0) { if (swingT > .34) { swingT = 0; swung = false; swingSide ^= 1; Whoosh(px, py); } return; } if (loadT > 0 || t - fireT < .32) return; if (shells == 0) { loadT = 1.5; Break(true); return; } shells--; fireT = t; Bang(); if (shells == 0) loadT = 1.7; var way = Look3(); var from = cam.GlobalPosition * U; if (aimAt != null) from = new Vector3((float)px, (float)feel.Ground(px, py) + 24, (float)py); float skip = Math.Max(0, new Vector3((float)px - from.X, 0, (float)py - from.Z).Dot(way)) + 4;
        var got = new Dictionary<Walker, (double n, int[] zones, List<(Vector3 at, int zone)> hits, double far)>(); for (int i = 0; i < 9; i++) { var d = (way + new Vector3(Rn(-1, 1), Rn(-1, 1), Rn(-1, 1)) * .035f).Normalized(); var h = Ray(from + d * skip, d, 1100, out var w, out int zone, out float far); if (w == null) continue; if (!got.TryGetValue(w, out var g)) got[w] = g = (0, new int[9], new(), far); double fall = Math.Clamp(1.25 - far / 420, .12, 1); g.n += 14 * fall * (zone == 0 ? 3.2 : zone == 1 ? 1 : .6); g.zones[zone]++; g.hits.Add((h, zone)); got[w] = g; }
        foreach (var (w, g) in got) { int z = 0; for (int i = 1; i < 9; i++) if (g.zones[i] > g.zones[z]) z = i; Harm(w, g.n, way, 95 + g.zones.Length * 8, g.hits, z == 0 && g.zones[0] >= 4 && g.far < 110 || z > 1 && g.zones[z] >= 3 && g.far < 150 ? z : -1, true); } Fright(px, py, 950, 1); Crime(px, py, .7);
        yaw += Rn(-.012, .012); if (first) gaze = Math.Clamp(gaze - .05, -1.4, 1.35); else pitch = Math.Clamp(pitch - .02, -.5, .9);
    }
    // what a shot meets first. Zones: 0 the head, 1 the body, 2 3 upper arms, 4 5 below the elbow, 6 the thighs, 7 8 below the knee (left, right)
    static readonly (int a, int b, int zone, float r)[] Capsules = { (Rag.SL, Rag.EL, 2, 1.2f), (Rag.SR, Rag.ER, 3, 1.2f), (Rag.EL, Rag.WL, 4, 1.1f), (Rag.ER, Rag.WR, 5, 1.1f), (Rag.HL, Rag.KL, 6, 1.7f), (Rag.HR, Rag.KR, 6, 1.7f), (Rag.KL, Rag.FL, 7, 1.4f), (Rag.KR, Rag.FR, 8, 1.4f) }; readonly Vector3[] pts = new Vector3[13];
    Vector3 Base(Walker w) => w.Rag != null ? new((float)w.Rag.Ax, (float)w.Rag.Ah, (float)w.Rag.Ay) : new((float)w.X, (float)feel.Ground(w.X, w.Y), (float)w.Y);
    Transform3D[] Bones(Walker w) => w.Rag != null ? w.Rag.M : w.Pose ?? w.B.Take();
    Vector3 Ray(Vector3 o, Vector3 d, float reach, out Walker who, out int zone, out float far)
    {
        who = null; zone = 1; far = reach; for (float u = 0; u < reach; u += 5) { var p = o + d * u; double g = feel.Ground(p.X, p.Z); bool stop = p.Y < g || (IsIndoors(p.X, p.Z) ? p.Y > g + 58 || feel.Hits(p.X, p.Z, p.Y - g, 0) : p.Y < g + 70 && feel.Inside(p.X, p.Z, 0)); if (!stop) foreach (var c in sims) { double x = p.X, y = p.Z; if (Math.Abs(c.X - x) < 60 && Math.Abs(c.Y - y) < 60 && p.Y < g + 22 && Feel.PushOut(ref x, ref y, c.X, c.Y, c.Len / 2, c.Wid / 2, c.Angle, 0)) { stop = true; break; } } if (stop) { far = u; break; } }
        foreach (var w in folk)
        {
            if (!w.B.Root.Visible) continue; var b = Base(w); var m = w.Rag != null ? b + w.Rag.Mid : b + Vector3.Up * 15; float along = (m - o).Dot(d); if (along < -20 || along > far + 20 || (o + d * along - m).Length() > 26) continue; if (w.Rag != null) Array.Copy(w.Rag.X, pts, 13); else Rag.Points(Bones(w), pts); var o2 = o - b; var e2 = o2 + d * far;
            void Try(Vector3 a, Vector3 c, float r, int z, ref Walker who2, ref int zone2, ref float far2) { var q = Geometry3D.GetClosestPointsBetweenSegments(o2, e2, a, c); if (q[0].DistanceTo(q[1]) > r) return; float u = Math.Max(0, (q[0] - o2).Length() - r); if (u < far2) { far2 = u; who2 = w; zone2 = z; } }
            if ((w.B.Gone & 1 << 2) == 0) Try(pts[Rag.HD] - Vector3.Up * .1f, pts[Rag.HD] + Vector3.Up * .1f, 2.3f, 0, ref who, ref zone, ref far); Try((pts[0] + pts[1]) / 2, (pts[2] + pts[3]) / 2, 3.3f, 1, ref who, ref zone, ref far); foreach (var (x, y, z, r) in Capsules) Try(pts[x], pts[y], r, z, ref who, ref zone, ref far);
        } return o + d * far;
    }
    static readonly int[] ZoneBone = { Rag.Head, Rag.Chest, Rag.ArL, Rag.ArR, Rag.FoL, Rag.FoR, Rag.Pel, Rag.ShL, Rag.ShR };
    // somebody hurt. way: which way it was going; off: the zone that comes off, or -1
    void Harm(Walker w, double n, Vector3 way, float shove, List<(Vector3 at, int zone)> hits, int off, bool gunshot)
    {
        bool was = w.Mood == Mood.Dead; w.Life -= n; Blow(w.X, w.Y, gunshot); if (!was && off != 0) Cry(w.X, w.Y, gunshot ? .55f : .4f, gunshot ? .7 : .35, .05); w.Wits -= n; w.Hit = .35; w.FromX = px; w.FromY = py; var b = Base(w); var m = Bones(w); int wounds = 0; foreach (var (at, z) in hits) { int bone = z == 1 && at.Y - b.Y < 17 && w.Rag == null ? Rag.Abd : ZoneBone[z]; if (wounds++ < 4) w.B.Wound(m[bone].AffineInverse() * (at - b), gunshot ? Rn(.07, .16) : Rn(.03, .06)); blood.Burst(at.X, at.Y, at.Z, way, gunshot ? 9 : 5, gunshot ? 210 : 90, gunshot ? 45 : 35, gunshot ? 1.25f : .8f); if (gunshot) blood.Burst(at.X, at.Y, at.Z, -way, 2, 70, 30); }
        if (off >= 0) w.Life = Math.Min(w.Life, off is 0 or 2 or 3 ? -20 : w.Life); bool dead = w.Life <= 0; if (dead || w.Wits <= 0 || off >= 0 || gunshot && n > 40 || w.Rag != null)
        {
            var v = new Vector3(way.X, 0, way.Z).Normalized() * shove + Vector3.Up * (gunshot ? 45 : 20); if (w.Rag == null) Fell(w, v, gunshot ? .9f : .6f, 0); else w.Rag.Push(hits.Count > 0 ? Near(w.Rag, hits[0].at) : -1, v * .8f); if (dead) Die(w); else if (w.Mood != Mood.Dead) { w.Mood = Mood.Down; w.T = 3 + rnd.NextDouble() * 3; }
            if (off >= 0) Off(w, off, way); if (hits.Count > 0 && w.Rag != null) w.Rag.Push(Near(w.Rag, hits[0].at), v * .9f);
        }
        else if (w.Mood is Mood.Calm or Mood.Flee) { w.Mood = w.Hard && !gunshot ? Mood.Fight : Mood.Flee; w.T = 12; } if (dead && !was) { killed++; } Blame(w, gunshot, was);
    }
    static int Near(Rag r, Vector3 at) { var q = at - new Vector3((float)r.Ax, (float)r.Ah, (float)r.Ay); int k = 0; for (int i = 1; i < Rag.NP; i++) if (r.X[i].DistanceSquaredTo(q) < r.X[k].DistanceSquaredTo(q)) k = i; return k; }
    void Fell(Walker w, Vector3 v, float spin, float trip) { double g = feel.Ground(w.X, w.Y); w.Rag = new Rag(feel, Bones(w), w.X, g, w.Y, v, spin, trip) { Thump = Thumped }; w.Speed = 0; w.B.Lay(w.Rag.M, w.X, g, w.Y); }
    void Die(Walker w) { if (w.Mood != Mood.Dead) { w.Mood = Mood.Dead; w.T = 0; w.Pooled = false; } }
    void Thumped(Rag r, int i, float v) { At("thud", r.Ax + r.X[i].X, r.Ay + r.X[i].Z, Math.Clamp(v / 700, .15f, .8f), 1, 0, .06); if (v > 210) blood.Burst(r.Ax + r.X[i].X, r.Ah + r.X[i].Y, r.Ay + r.X[i].Z, Vector3.Up, 3, 60, 40, .7f); }
    void Off(Walker w, int zone, Vector3 way)
    {
        People.Part? p = zone switch { 0 => People.Part.Head, 2 => People.Part.ArmL, 3 => People.Part.ArmR, 4 => People.Part.ForeL, 5 => People.Part.ForeR, 7 => People.Part.ShinL, 8 => People.Part.ShinR, _ => null }; if (p is not { } part || w.Rag == null) return; var c = People.Cuts[(int)part]; if ((w.B.Gone & c.bones) != 0) return; w.B.Lose(part); Gore(w.X, w.Y); var M = w.Rag.M; var at = M[c.stays] * c.at; double X = w.Rag.Ax + at.X, H = w.Rag.Ah + at.Y, Y = w.Rag.Ay + at.Z; blood.Burst(X, H, Y, Vector3.Up * .6f + way * .5f, 34, 190, 70, 1.4f);
        if (part == People.Part.Head) { for (int i = 0; i < 13; i++) { var v = way * Rn(30, 190) + new Vector3(Rn(-80, 80), Rn(20, 210), Rn(-80, 80)); blood.Meat(X, H + 2, Y, v.X, v.Y, v.Z, Rn(.35, .95)); } blood.Burst(X, H + 2, Y, way, 30, 280, 90, 1.5f); return; }
        for (int i = 0; i < 4; i++) blood.Meat(X, H, Y, way.X * 90 + Rn(-60, 60), Rn(30, 130), way.Z * 90 + Rn(-60, 60), Rn(.3, .6)); if (people.Free < 6) return; if (bits.Count >= 8) { bits[0].B.Free(); bits.RemoveAt(0); }
        var o = new Bit { B = people.Make(root, w.B.Kind, 0), M0 = (Transform3D[])M.Clone(), Pivot = at, X = X, H = H, Y = Y, V = way * Rn(70, 150) + new Vector3(Rn(-50, 50), Rn(110, 210), Rn(-50, 50)), Axis = new Vector3(Rn(-1, 1), Rn(-1, 1), Rn(-1, 1) + .01f).Normalized(), W = Rn(5, 13), R = 1.1f }; int far = part switch { People.Part.ArmL or People.Part.ForeL => Rag.WL, People.Part.ArmR or People.Part.ForeR => Rag.WR, People.Part.ShinL => Rag.FL, _ => Rag.FR }; o.Long = w.Rag.X[far] - at; o.B.Lose(part, true); bits.Add(o); Show(o);
    }
    void Show(Bit o) { var a = new Transform3D(new Basis(o.Q.Normalized()), Vector3.Zero) * new Transform3D(Basis.Identity, -o.Pivot); for (int i = 0; i < 34; i++) o.M[i] = a * o.M0[i]; o.B.Lay(o.M, o.X, o.H, o.Y); }
    void Bits(float dt)
    {
        for (int k = bits.Count - 1; k >= 0; k--)
        {
            var o = bits[k]; o.T += dt; if (o.T > 180) { o.B.Free(); bits.RemoveAt(k); continue; } if (o.Rest) continue; o.V.Y -= 600 * dt; o.X += o.V.X * dt; o.Y += o.V.Z * dt; o.H += o.V.Y * dt; o.Q = (new Quaternion(o.Axis, o.W * dt) * o.Q).Normalized(); if (feel.Inside(o.X, o.Y, 0)) { o.X -= o.V.X * dt; o.Y -= o.V.Z * dt; o.V.X *= -.3f; o.V.Z *= -.3f; } if ((o.Bleed -= dt) <= 0 && o.T < 1.6) { o.Bleed = .025; blood.Fling(o.X, o.H, o.Y, o.V.X * .6f + Rn(-20, 20), o.V.Y * .5f, o.V.Z * .6f + Rn(-20, 20), Rn(.7, 1.4)); }
            var v = o.Q * o.Long; double f = feel.Ground(o.X, o.Y) + o.R, f2 = feel.Ground(o.X + v.X, o.Y + v.Z) + o.R, low = Math.Max(f - o.H, f2 - o.H - v.Y); if (low > 0) { o.H += low; if (o.V.Y < -70) { At("thud", o.X, o.Y, .35f, 1.4f); o.V = new Vector3(o.V.X * .55f, o.V.Y * -.3f, o.V.Z * .55f); o.W *= -.5f; blood.Ground(Blood.Splat + (k & 3), o.X, o.Y, Rn(4, 7), Rn(0, 6), big: true); } else { o.V.Y = 0; float d = Math.Max(0, 1 - 7 * dt); o.V.X *= d; o.V.Z *= d; o.W = 0; var n = v.Normalized(); var flat = new Vector3(n.X, (float)(f2 - f) / Math.Max(1, v.Length()), n.Z).Normalized(); if (n.Dot(flat) < .9999f && n.Cross(flat).LengthSquared() > 1e-8f) o.Q = (Quaternion.Identity.Slerp(new Quaternion(n, flat), Math.Min(1, dt * 11)) * o.Q).Normalized(); if (n.Dot(flat) > .996f && o.V.Length() < 6) { o.Rest = true; blood.Ground(Blood.Pool, o.X, o.Y, 1.5f, 0, 1, 260, Rn(5, 8), 9, .3f, true); } } } Show(o);
        }
    }

    // ---------------------------------------------------------------- everybody else
    void Fright(double x, double y, double reach, double odds) { if (goreN is > 0 and < 480) return; foreach (var w in folk) if (w.Mood == Mood.Calm && Math.Abs(w.X - x) < reach && Math.Abs(w.Y - y) < reach && rnd.NextDouble() < odds) { w.Mood = Mood.Flee; w.T = 7 + rnd.NextDouble() * 8; w.FromX = x; w.FromY = y; Cry(w.X, w.Y, .5f, .12, .35); } }
    // a car into somebody. True if it did
    bool RunOver(Walker w)
    {
        foreach (var c in sims) { double v = Math.Sqrt(c.Vx * c.Vx + c.Vy * c.Vy); if (v < 75 || w.Law != null && Theirs(c) || Math.Abs(c.X - w.X) > 80 || Math.Abs(c.Y - w.Y) > 80) continue; double x = w.X, y = w.Y; if (!Feel.PushOut(ref x, ref y, c.X, c.Y, c.Len / 2, c.Wid / 2, c.Angle, 4)) continue; if ((w.X - c.X) * c.Vx + (w.Y - c.Y) * c.Vy < 0) continue;
            var way = new Vector3((float)(c.Vx / v), 0, (float)(c.Vy / v)); double n = (v - 60) * .36; w.Life -= n; At("thud", w.X, w.Y, .9f, .7f); if (v > 260) At("bump", w.X, w.Y, .6f, .8f); Cry(w.X, w.Y, .6f, .8, .04); w.FromX = c.X; w.FromY = c.Y; double h = feel.Ground(w.X, w.Y); Fell(w, way * (float)(v * .8) + Vector3.Up * (float)(35 + v * .16), .5f, .55f); int blobs = (int)Math.Min(40, v / 9); blood.Burst(w.X, h + 14, w.Y, way, blobs, (float)v * .7f, 60, 1.2f); var m = w.Rag.M; for (int i = 0; i < Math.Min(4, 1 + (int)(v / 130)); i++) w.B.Wound(i == 0 ? new Vector3(.08f, 1.6f, Rn(-.05, .05)) : new Vector3(.1f, Rn(.6, 1.4), Rn(-.15, .15)), Rn(.08, .2));
            if (v > 430 && rnd.NextDouble() < .5) Off(w, rnd.Next(2) == 0 ? 7 : 8, way); if (w.Life <= 0) { Die(w); if (c == car?.Sim) killed++; } else { w.Mood = Mood.Down; w.T = 3 + rnd.NextDouble() * 4; } c.Vx *= .93; c.Vy *= .93; c.Shake = Math.Max(c.Shake, 3); if (c == car?.Sim) { Fright(w.X, w.Y, 700, .9); Blame(w, false, false); } return true; }
        return false;
    }
    void Upset(Walker w, double dt)
    {
        if (w.Hit > 0) w.Hit -= dt; double g = feel.Ground(w.X, w.Y); if (w.Life < 60 && w.Mood != Mood.Dead && w.Mood != Mood.Down && (w.Drip -= dt) < 0) { w.Drip = .15 + w.Life / 110; blood.Fling(w.X, g + 14, w.Y, Rn(-8, 8), 0, Rn(-8, 8), Rn(.5, 1.1)); }
        switch (w.Mood)
        {
            case Mood.Down or Mood.Dead: if (w.Rag == null) { w.Mood = Mood.Calm; return; } w.T += w.Mood == Mood.Dead ? dt : -dt; if (w.Rag.Update((float)dt, sims)) { var m = w.Rag.Mid; w.X = w.Rag.Ax + m.X; w.Y = w.Rag.Ay + m.Z; w.B.Lay(w.Rag.M, w.Rag.Ax, w.Rag.Ah, w.Rag.Ay); w.Struck = true; }
                if (w.Mood == Mood.Dead) { if (!w.Rag.Awake && !w.Pooled) { w.Pooled = true; blood.Ground(Blood.Pool + rnd.Next(2), w.X + Rn(-3, 3), w.Y + Rn(-3, 3), 3, Rn(0, 6), Rn(.75, 1), 400, Rn(13, 21), 24, .28f, true); } }
                else if (w.T <= 0 && !w.Rag.Awake) { w.Mood = Mood.Rise; w.T = 0; w.Lay = (Transform3D[])w.Rag.M.Clone(); w.LayX = w.Rag.Ax; w.LayH = w.Rag.Ah; w.LayY = w.Rag.Ay; var f = w.Rag.X[Rag.HD] - w.Rag.X[Rag.HL]; w.Face = Math.Atan2(-f.Z, -f.X); w.Rag = null; w.Wits = 35; Push(ref w.X, ref w.Y, 6, true); } break;
            case Mood.Duty: Duty(w, dt); break;
            case Mood.Rise: { w.T += dt / 1.3; w.B.Show(w.X, w.Y, g, w.Face, 0, dt); if (w.T >= 1) { bool missing = (w.B.Gone & (1 << 9 | 1 << 10)) != 0; w.Mood = missing ? Mood.Down : w.Hard && w.Life > 45 ? Mood.Fight : Mood.Flee; w.T = 14; if (missing) { Fell(w, Vector3.Zero, .2f, 0); w.T = 25; w.Life -= 30; if (w.Life <= 0) Die(w); } break; }
                // from how he lay to how he'll stand, each bone by itself, with a dip in the middle where he gets his feet under him
                var to = w.B.Take(); float k = (float)(w.T * w.T * (3 - 2 * w.T)); var by = new Vector3((float)(w.LayX - w.X), (float)(w.LayH - g), (float)(w.LayY - w.Y)); for (int i = 0; i < 34; i++) { var a = w.Lay[i]; float s = to[i].Basis.Column1.Length(), sa = a.Basis.Column1.Length(); var q = a.Basis.Orthonormalized().GetRotationQuaternion().Slerp(to[i].Basis.Orthonormalized().GetRotationQuaternion(), k); var pivot = Rag.PivotOf(i); var p = (a * pivot + by).Lerp(to[i] * pivot, k); var r = new Basis(q).Scaled(Vector3.One * (sa + (s - sa) * k)); to[i] = new Transform3D(r, p - r * pivot); } w.B.Lay(to, w.X, g, w.Y); break; }
            case Mood.Flee: { if ((w.T -= dt) <= 0) { w.Mood = Mood.Calm; w.Wits = Math.Max(w.Wits, 30); break; } Run(w, Away(w, dt), (w.Life < 40 ? 42 : 104) * (w.Hit > 0 ? .3 : 1), dt); w.B.Show(w.X, w.Y, g, w.Face, w.Speed, dt); break; }
            case Mood.Fight: { double dx = px - w.X, dy = py - w.Y, d = Math.Sqrt(dx * dx + dy * dy); if ((w.T -= dt) <= 0 || d > 500 || car != null || meRag != null) { w.Mood = d < 500 && w.Life < 50 ? Mood.Flee : Mood.Calm; w.T = 6; break; } foreach (var o in folk) if (o != w && o.Rag == null && Math.Abs(o.X - w.X) < 13 && Math.Abs(o.Y - w.Y) < 13) { double ex = w.X - o.X, ey = w.Y - o.Y, e = Math.Sqrt(ex * ex + ey * ey); if (e < 13) { if (e < .1) { ex = -dy; ey = dx; e = d + .1; } w.X += ex / e * 34 * dt; w.Y += ey / e * 34 * dt; } } Run(w, d < 30 ? Math.Atan2(dy, dx) : Way(w.Legs, w.X, w.Y, px, py, 6, dt), w.Hit > 0 ? 0 : d > 60 ? 95 : d > 17 ? 45 : 0, dt); if (d <= 17) w.Face += CarSim.WrapA(Math.Atan2(dy, dx) - w.Face) * Math.Min(1, dt * 9); w.B.Show(w.X, w.Y, g, w.Face, w.Speed, dt); w.Swing += dt; if (d < 21 && w.Swing > 1.1 + w.Off % .6 && w.Hit <= 0) { w.Swing = 0; w.Struck = false; }
                if (w.Swing > .14 && !w.Struck) { w.Struck = true; if (d >= 22) Whoosh(w.X, w.Y); if (d < 22) Hurt(4 + rnd.NextDouble() * 5, new Vector3((float)(dx / d), 0, (float)(dy / d)), 60); } var m = w.B.Take(); Boxing(m, w.Face, w.Swing < .3 ? w.Swing / .3 : 1, (int)(t * 1.1) % 2 == 0, 0); w.B.Lay(m, w.X, g, w.Y); break; }
        }
    }
    void Run(Walker w, double to, double speed, double dt) { w.Face += CarSim.WrapA(to - w.Face) * Math.Min(1, dt * 7); w.Speed += (speed - w.Speed) * Math.Min(1, dt * 6); w.X += Math.Cos(w.Face) * w.Speed * dt; w.Y += Math.Sin(w.Face) * w.Speed * dt; Push(ref w.X, ref w.Y, 6, true); }
    // the dead are lifted when he isn't looking, and somebody else comes out for a walk
    void Mended(Walker w) { w.B.Mend(); w.Rag = null; w.Mood = Mood.Calm; w.Life = 100; w.Wits = 45; w.Speed = 0; w.Pooled = false; w.Hit = 0; }

    // ---------------------------------------------------------------- him
    // fists up, and one of them going out. u: how far through the punch, 1 when there's none
    static void Boxing(Transform3D[] m, double face, double u, bool right, double down, float low = 0)
    {
        var f = new Vector3((float)Math.Cos(face), 0, (float)Math.Sin(face)); var r = new Vector3(-f.Z, 0, f.X); var top = (Rag.Joint(m, Rag.ArL, Rag.SL) + Rag.Joint(m, Rag.ArR, Rag.SR)) / 2; float k = u >= 1 ? 0 : (float)Math.Sin(Math.PI * Math.Pow(u, .7)); foreach (int s in new[] { -1, 1 }) { bool hit = s > 0 == right; var guard = top + f * (5.2f + low * .6f) + r * (s * (1.9f + low * .5f)) + Vector3.Down * (1.2f + low); var o = top + f * 11.5f + r * (s * .3f) + Vector3.Up * (float)(1.2 - low * .8 - down * 11); Rag.Reach(m, s > 0, hit ? guard.Lerp(o, k) : guard, Vector3.Down + r * (s * .55f)); Rag.Fist(m, s > 0, 1); }
    }
    void Hands(double dt)
    {
        bool pull = Axis(JoyAxis.TriggerRight) > .4, aim = Axis(JoyAxis.TriggerLeft) > .4 || rmb || aimAt != null; if (pull && !trig || lmb) Trigger(); trig = pull; lmb = false; aiming = aim && weapon == 1; if (loadT > 0 && (loadT -= dt) <= 0) { shells = 2; Break(true); } else if (loadT > 0 && loadT <= 1.15 && loadT + dt > 1.15) Break(false); double g = feel.Ground(px, py); bool armed = weapon == 1, up = armed && (aiming || t - fireT < 1.1); aimK += ((up ? 1 : 0) - aimK) * Math.Min(1, dt * 13); swingT += dt;
        dot.Visible = armed && !args.ContainsKey("shot"); gun.Visible = armed; bool lit = t - fireT < .05; flash.Visible = flare.Visible = lit && armed;
        // wet shoes
        if (blood.Wet(px, py)) soles = 9; if (soles > 0 && Math.Sqrt(pvx * pvx + pvy * pvy) > 8) { stepT += Math.Sqrt(pvx * pvx + pvy * pvy) * dt; if (stepT > 15) { stepT = 0; soles--; int s = (int)soles % 2 * 2 - 1; blood.Ground(Blood.Sole, px - Math.Sin(pface) * s * 1.8, py + Math.Cos(pface) * s * 1.8, 2.5f, pface, 1, 120, cut: (float)(.5 - soles * .04)); } }
        if (!armed && swingT > .9) return; var m = me.Take();
        if (!armed)
        {
            var low = folk.Find(w => w.Rag != null && Math.Abs(w.X - px) < 20 && Math.Abs(w.Y - py) < 20); Boxing(m, pface, swingT / .34, swingSide == 1, low != null ? 1 : 0, first ? 2.6f : 0); if (!swung && swingT > .11) { swung = true; Land(); }
        }
        else
        {
            var way = Look3(); var f = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); var across = new Vector3(f.Z, 0, -f.X); var rest = (f * .55f + across * .75f + Vector3.Down * .6f).Normalized(); way = rest.Lerp(way, (float)aimK).Normalized(); var r = way.Cross(Vector3.Up).Normalized(); var top = (Rag.Joint(m, Rag.ArL, Rag.SL) + Rag.Joint(m, Rag.ArR, Rag.SR)) / 2; float kick = (float)Math.Exp(-(t - fireT) * 11) * 1.6f, k = (float)aimK; double lo = loadT > 0 ? Math.Sin(Math.Min(1, loadT / 1.4) * Math.PI) : 0;
            var at = top + way * ((4.6f - kick + k) * k) + f * (4.4f * (1 - k)) + r * (2.3f * k) - across * (2.6f * (1 - k)) + Vector3.Up * (-5.5f + 5.6f * k); if (first) at += way * (2.6f * k) + r * (1.1f * k) + Vector3.Down * (2.3f * k); var n = r.Cross(way); if (lo > 0) { way = (way + Vector3.Down * (float)lo * .7f).Normalized(); n = r.Cross(way); } Rag.Reach(m, true, at - way * .8f, Vector3.Down + r * .8f); Rag.Reach(m, false, at + way * (4.4f - (float)lo * 3) - n * .5f, Vector3.Down - r * .5f); Rag.Fist(m, true, .85f); Rag.Fist(m, false, .62f); gun.Transform = new Transform3D(new Basis(way, n, r), new Vector3((float)px, (float)g, (float)py) + at);
        } me.Lay(m, px, g, py);
    }
    bool trig;
    void Land()
    {
        Walker best = null; double bd = 24; foreach (var w in folk) { if (!w.B.Root.Visible) continue; double dx = w.X - px, dy = w.Y - py, d = Math.Sqrt(dx * dx + dy * dy); if (d < bd && (d < 7 || Math.Abs(CarSim.WrapA(Math.Atan2(dy, dx) - pface)) < .8)) { bd = d; best = w; } } if (best == null) return; Fright(px, py, 260, .6);
        var way = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); bool down = best.Rag != null, headless = (best.B.Gone & 4) != 0; int zone = headless || rnd.NextDouble() < .3 ? 1 : 0; var b = Base(best); var m = Bones(best); Rag.Points(m, pts); var at = b + (zone == 0 ? pts[Rag.HD] - (down ? Vector3.Zero : way * 1.6f) : (pts[0] + pts[1] + pts[2] + pts[3]) / 4 - (down ? Vector3.Zero : way * 2)); Harm(best, down ? 11 : 9 + rnd.NextDouble() * 6, down ? (way + Vector3.Up * .5f).Normalized() : way, down ? 45 : 75, new() { (at, zone) }, -1, false);
    }
    void Hurt(double n, Vector3 way, float shove) { if (meRag != null) return; life -= n; Blow(px, py, false); Grunt(); hurtT = t; double g = feel.Ground(px, py); blood.Burst(px, g + 22, py, way, 5, 90, 35, .8f); if (life > 0) { px += way.X * shove * .03; py += way.Z * shove * .03; Push(ref px, ref py, 7, true); return; } Floor(way * 90 + Vector3.Up * 40); }
    void Floor(Vector3 v) { double g = feel.Ground(px, py); me.Cut(false); meRag = new Rag(feel, me.Take(), px, g, py, v, .7f, .2f) { Thump = Thumped }; me.Wound(new Vector3(.09f, 1.6f, 0), .1f); meDownT = t; gun.Visible = false; dot.Visible = false; Say("Yer bate, hi"); }
    /// true while he's on the ground
    bool Floored(double dt)
    {
        me.Bleed((float)dt); if (meRag == null) { foreach (var c in sims) { double v = Math.Sqrt(c.Vx * c.Vx + c.Vy * c.Vy), x = px, y = py; if (v > 90 && Feel.PushOut(ref x, ref y, c.X, c.Y, c.Len / 2, c.Wid / 2, c.Angle, 3)) { life -= (v - 60) * .3; hurtT = t; var way = new Vector3((float)(c.Vx / v), 0, (float)(c.Vy / v)); blood.Burst(px, feel.Ground(px, py) + 15, py, way, 14, (float)v * .6f, 50); Floor(way * (float)(v * .8) + Vector3.Up * 60); At("thud", px, py, .9f, .7f); Grunt(); if (life > 0) Say("Mind the road!"); break; } } if (meRag == null) return false; }
        meRag.Update((float)dt, sims); var m = meRag.Mid; px = meRag.Ax + m.X; py = meRag.Ay + m.Z; pvx = pvy = 0; me.Lay(meRag.M, meRag.Ax, meRag.Ah, meRag.Ay); if (t - meDownT < (life > 0 ? 2.6 : 5)) return true; meRag = null; cinit = false; if (life <= 0) { StandBy(px, py); life = 100; me.Mend(); Say("Patched up, and thrown back out on the road"); foreach (var w in folk) if (w.Mood == Mood.Fight) w.Mood = Mood.Calm; } Push(ref px, ref py, 7, true); me.Cut(first); return false;
    }
    void Fights(double dt) { foreach (var w in folk) if (w.Law == null && w.In == null && w.Mood == Mood.Dead && w.T > 45 && (w.T > 240 || alive() < 14) && !Seen(w.X, w.Y)) { Mended(w); w.X = 1e7; } long b0 = System.Diagnostics.Stopwatch.GetTimestamp(); Bits((float)dt); blood.Tick((float)dt); bloodMs += (System.Diagnostics.Stopwatch.GetTimestamp() - b0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; int alive() { int n = 0; foreach (var w in folk) if (w.Law == null && w.In == null && w.Mood != Mood.Dead) n++; return n; } }

    // --brawl: he stands there and three of them go at him, till he is beaten, and is he all right after it?
    int brawlN, blows; double lowest = 100, before = 100; bool wasDown, wasUp;
    void Brawl()
    {
        int f = brawlN++; if (f == 0) for (int i = 0; i < 3; i++) { var w = folk[i]; Mended(w); w.B.Root.Visible = true; w.X = px + Math.Cos(pface + (i - 1) * .7) * 90; w.Y = py + Math.Sin(pface + (i - 1) * .7) * 90; w.Hard = true; w.Mood = Mood.Fight; w.T = 40; } if (f < 1500) for (int i = 0; i < 3; i++) if (folk[i].Mood == Mood.Fight) folk[i].T = 40; if (life < before) blows++; before = life; lowest = Math.Min(lowest, life); if (meRag != null && !wasDown) { wasDown = true; GD.Print($"beaten after {f / 60.0:0.0} s and {blows} blows"); } if (wasDown && meRag == null && !wasUp) { wasUp = true; GD.Print($"up again at {f / 60.0:0.0} s, life {life:0}, in a wall {feel.Inside(px, py, 1)}, people still at him {folk.FindAll(w => w.Mood == Mood.Fight).Count}"); }
        if (f == 1500 && !args.ContainsKey("shot")) { GD.Print(wasUp && !float.IsNaN((float)px) ? "brawl: all as it should be" : $"brawl: WRONG, down {wasDown}, up {wasUp}, life {life:0}, lowest {lowest:0}"); GetTree().Quit(); }
    }
    // --clicks: the mouse and the keys themselves, sent in the way the engine sends them
    int clickN, clickBad; void Clicks()
    {
        void B(MouseButton b, bool on) => Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = b, Pressed = on }); void Tap(Key k) { Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = true }); Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = false }); } void Is(string what, bool ok) { GD.Print($"  {what}: {(ok ? "yes" : "NO")}"); if (!ok) clickBad++; }
        switch (clickN++) { case 6: Input.MouseMode = Input.MouseModeEnum.Visible; break; case 10: B(MouseButton.Left, true); B(MouseButton.Left, false); break; case 14: Is("the first click only takes hold of the mouse", swingT > 5 && Input.MouseMode == Input.MouseModeEnum.Captured); B(MouseButton.Left, true); B(MouseButton.Left, false); break; case 18: Is("a click hits", swingT < .2); Tap(Key.Q); break; case 22: Is("Q brings out the gun", weapon == 1 && gun.Visible); B(MouseButton.Right, true); break; case 40: Is("right button aims", aiming && aimK > .8); B(MouseButton.Left, true); B(MouseButton.Left, false); break; case 44: Is("a click fires", shells == 1); Tap(Key.R); break; case 48: Is("R loads", loadT > 0); break; case 160: Is("loaded", shells == 2 && loadT <= 0); B(MouseButton.Right, false); break; case 164: Is("let go, and he lowers it", !aiming); Tap(Key.Q); break; case 168: Is("Q puts it away", weapon == 0 && !gun.Visible); GD.Print(clickBad == 0 ? "clicks: all as they should be" : $"clicks: {clickBad} WRONG"); GetTree().Quit(); break; }
    }
    // --pile: everybody shot down in front of him at once, over and over, and how long a frame of it takes
    int pileN; System.Diagnostics.Stopwatch pileW; readonly List<double> pileMs = new(); double pileAt, bloodMs, allAround, allStep, allBlood; int pileSaid;
    void Pile()
    {
        int f = pileN++; double fx = Math.Cos(pface), fy = Math.Sin(pface); if (f == 0) { pileW = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < folk.Count; i++) { var w = folk[i]; Mended(w); w.B.Root.Visible = true; double a = 45 + i / 6 * 16, b = (i % 6 - 2.5) * 15; w.X = px + fx * a - fy * b; w.Y = py + fy * a + fx * b; w.Wait = 99; } } double now = pileW.Elapsed.TotalMilliseconds; if (f is > 200 and < 1400) { pileMs.Add(now - pileAt); if (now - pileAt > 40 && pileSaid++ < 12) GD.Print($"  frame {f}: {now - pileAt:0} ms, of it looking round {Rag.AroundMs:0.0}, falling {Rag.StepMs:0.0}, blood {bloodMs:0.0}, drops {blood.Flying}"); } pileAt = now; allAround += Rag.AroundMs; allStep += Rag.StepMs; allBlood += bloodMs; Rag.AroundMs = Rag.StepMs = bloodMs = 0;
        if (f == 230) foreach (var w in folk) Harm(w, 150, new Vector3((float)fx, 0, (float)fy), 120, new() { (Base(w) + Vector3.Up * 18, 1) }, folk.IndexOf(w) % 4 == 0 ? 3 : -1, true); if (f > 230 && f % 90 == 0) foreach (var w in folk) w.Rag?.Push(-1, new Vector3(Rn(-60, 60), 150, Rn(-60, 60))); if (f == 1400) { var l = new List<double>(pileMs); l.Sort(); double sum = 0; foreach (var q in l) sum += q; GD.Print($"pile of {folk.FindAll(w => w.Rag != null).Count}: {sum / l.Count:0.00} ms a frame, one in a hundred over {l[(int)(l.Count * .99)]:0.0}, longest {l[^1]:0.0}; each frame looking round {allAround / f:0.00}, falling {allStep / f:0.00}, blood {allBlood / f:0.00}; bits {bits.Count}, stains {blood.Live}, rows left {people.Free}"); GetTree().Quit(); }
    }

    // ---------------------------------------------------------------- --gore: a set piece, the same every time with --fixed-fps 60
    /// --near=2: a look at one of them from close by
    void Near() { GardaLook(); if (cast == null || !args.TryGetValue("near", out var v)) return; var w = cast[int.Parse(v)]; var at = Base(w) + (w.Rag?.Mid ?? Vector3.Up * 20); double a = args.TryGetValue("round", out var q) ? double.Parse(q) : 2.2, far = args.TryGetValue("far", out var z) ? double.Parse(z) : 34; var from = at + new Vector3((float)(Math.Cos(a) * far), (float)(far * .75), (float)(Math.Sin(a) * far)); cam.LookAtFromPosition(from / U, at / U, Vector3.Up); }
    int goreN; double goreT; Walker[] cast; float worst; int stuck, lost, stray;
    void Gore(double dt)
    {
        goreT += dt; int f = goreN++; double fx = Math.Cos(pface), fy = Math.Sin(pface); void Stand(Walker w, double on, double side) { Mended(w); w.B.Root.Visible = true; w.X = px + fx * on - fy * side; w.Y = py + fy * on + fx * side; w.Face = pface + Math.PI; w.Wait = 99; w.Hard = false; w.Speed = 0; } void At(Walker w, double h) { var b = Base(w) + (w.Rag?.Mid ?? Vector3.Zero); aimAt = new Vector3((float)(b.X - px), (float)(b.Y + (w.Rag == null ? h : 0) - feel.Ground(px, py) - 24), (float)(b.Z - py)).Normalized(); }
        if (f == 0) { cast = folk.GetRange(0, 6).ToArray(); Stand(cast[0], 15, 0); Stand(cast[1], 62, -22); Stand(cast[2], 70, 24); Stand(cast[3], 48, 40); Stand(cast[4], 34, -44); Stand(cast[5], 110, 0); } if (f < 480) foreach (var w in cast) if (w.Mood is Mood.Flee or Mood.Fight) w.Mood = Mood.Calm; if (f < 5) return; string Is(Walker w) => $"{w.Mood}, life {w.Life:0}, {(w.B.Gone != 0 ? "something off, " : "")}{(w.Rag == null ? "up" : w.Rag.Awake ? "falling" : "lying")}";
        if (f < 200 && f % 24 == 6 && cast[0].Rag == null) Trigger(); if (f == 150) GD.Print("punched: " + Is(cast[0])); if (f == 200) { weapon = 1; At(cast[1], 27); } if (f == 215) Trigger(); if (f == 216) GD.Print("shot in the head: " + Is(cast[1])); if (f == 235) At(cast[2], 17); if (f == 245) { Trigger(); GD.Print("shot in the body: " + Is(cast[2])); } if (f == 380) At(cast[3], 6); if (f == 390) { Trigger(); GD.Print("shot in the legs: " + Is(cast[3])); }
        if (f == 440) { aimAt = null; var c = mine.Sim; c.X = cast[4].X - fx * 150; c.Y = cast[4].Y - fy * 150; c.Angle = pface; c.Vx = fx * 420; c.Vy = fy * 420; c.Speed = 420; } if (f is > 440 and < 475) { var c = mine.Sim; c.Vx = fx * 420; c.Vy = fy * 420; c.Speed = 420; } if (f == 480) GD.Print("run over: " + Is(cast[4]));
        foreach (var w in cast) if (w.Rag != null) { float st = w.Rag.Stretch(); if (st > worst + .1f) GD.Print($"  frame {f}: {w.B.Name} stretched {st * 100:0}%, going {w.Rag.Speed:0}"); worst = Math.Max(worst, st); var m = w.Rag.Mid; double g = feel.Ground(w.Rag.Ax + m.X, w.Rag.Ay + m.Z); if (w.Rag.Ah + m.Y < g - 2) lost++; if (float.IsNaN(m.X)) stuck++; foreach (var q in w.Rag.X) if (q.Length() > 44) { stray++; break; } }
        if (args.ContainsKey("tell") && f % 60 == 0) { var w = cast[int.Parse(args["tell"])]; if (w.Rag != null) { var m = w.Rag.Mid; float lo = 1e9f, hi = -1e9f; for (int i = 0; i < 13; i++) { float q = (float)(w.Rag.Ah + w.Rag.X[i].Y - feel.Ground(w.Rag.Ax + w.Rag.X[i].X, w.Rag.Ay + w.Rag.X[i].Z)); lo = Math.Min(lo, q); hi = Math.Max(hi, q); } GD.Print($"  tell {f}: {w.Mood} at {w.X - px:0},{w.Y - py:0} heights {lo:0.0} to {hi:0.0}, awake {w.Rag.Awake}, fell from {m.Length():0} away, shown {w.B.Root.Visible}, size {w.Rag.M[0].Basis.Determinant():0} {w.Rag.M[2].Basis.Determinant():0}, stretch {w.Rag.Stretch():0.00}"); } }
        if (f == 900 && !args.ContainsKey("shot")) { foreach (var w in cast) GD.Print($"  {w.B.Name}: {Is(w)}"); GD.Print($"dead {killed}; bits lying about {bits.Count}; stains {blood.Live}; the most a limb was ever stretched {worst * 100:0}%; frames with somebody under the ground {lost}, gone to nowhere {stuck}, too far from where they are drawn from {stray}; rows left {people.Free}"); GetTree().Quit(); }
    }
}
