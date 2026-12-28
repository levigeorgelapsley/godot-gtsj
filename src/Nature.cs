using Godot;
using System;
using System.Collections.Generic;

/// Sorts of people, and their nerve. Everybody in the street is some sort of person, with so much courage, so much temper and so much nose for other people's business; one thing happening gets a different answer out of each, each in his own time.
/// Fright (Fight.cs) sends them here instead of making the whole street run. For the rest of the game: Startle(somebody, where, what, how bad, how far it carries), KinOf(somebody), Busy(somebody)
public partial class Main
{
    /// Day and Night: how common they are. Grit: how much it takes to shift them. Bile: how ready they are to hit back. Nosy, Pace (of a walk), and what's in the pocket in euro
    record Kin(string Id, string Name, string Body, int Day, int Night, double Grit, double Bile, double Nosy, double Pace, int Cash);
    static readonly Kin[] Kins = {
        new("granny", "Granny", "granny", 10, 1, 45, .5, .8, .8, 15), new("messages", "Shopper", "woman", 14, 4, 25, .15, .5, 1, 30), new("suit", "Suit", "man", 8, 2, 20, .1, .2, 1.2, 60), new("farmer", "Farmer", "farmer", 10, 3, 60, .5, .3, .85, 45), new("lad", "Young lad", "lad", 10, 16, 40, .55, .6, 1.05, 10), new("hardman", "Hard man", "man", 3, 8, 85, .95, .1, 1, 35),
        new("coward", "Nervous man", "man", 6, 3, 5, 0, .2, 1.1, 40), new("drunk", "Drunk", "man farmer woman", 2, 18, 70, .4, .4, .6, 5), new("tourist", "Tourist", "man woman", 6, 1, 15, 0, 1, .7, 120), new("preacher", "Priest", "priest", 3, 1, 75, .05, .6, .8, 10), new("gossip", "Gossip", "woman granny", 8, 2, 30, .2, 1, .8, 20), new("nightout", "Out for the night", "woman lad", 0, 20, 35, .35, .5, .9, 25) };
    /// what somebody is doing about it. Look: stands and stares; Gawk: comes over for a better look; Back: backs off, facing it; Off: walks away quickly; Cower: down, hands over the head; Hands: up in the air; Near: wanders over to it; Bless: says a word over the dead; Square: squares up to him
    enum Act { None, Look, Gawk, Back, Off, Cower, Hands, Near, Bless, Square }
    partial class Walker { public Kin Kin; public int KinBody = -1, Pocket; public double Grit, Bile, Fear, FearT = -99, Felt, FeltAt = -1, FeltX, FeltY, ActT, PoseK, Sore, HeldT, MarkT = -99; public string What = ""; public Act Act, PoseIs; public bool Snaps, Bolts; public MeshInstance3D Prop; }
    readonly Random kinDice = new(107); bool natureOff; double natureT; Walker mark; const int MostGawk = 4; const double Fists = 260;

    // (these measure other things: how they walk, how they fall, how long it takes. --nonature: by itself, to see whether it is to blame)
    void NatureMake() { foreach (string s in new[] { "nonature", "pile", "fall", "clicks", "play", "drive", "folk" }) natureOff |= args.ContainsKey(s); }
    // ---------------------------------------------------------------- who they are
    Kin KinOf(Walker w) { if (w.Kin == null || w.KinBody != w.B.Kind) Natured(w, false); return w.Kin; }
    static bool Suits(Kin k, string body) => Array.IndexOf(k.Body.Split(' '), body) >= 0;
    Kin AnyKin(string body) { int sum = 0; foreach (var k in Kins) if (body == null || Suits(k, body)) sum += Late ? k.Night : k.Day; int q = kinDice.Next(Math.Max(1, sum)); foreach (var k in Kins) if (body == null || Suits(k, body)) { q -= Late ? k.Night : k.Day; if (q < 0) return k; } return Kins[body == "priest" ? 9 : 6]; }
    /// given a nature to go with the body he has. fresh: he's only starting out, so his temper and the way he walks go with it
    void Natured(Walker w, bool fresh, Kin k = null)
    {
        k ??= AnyKin(BodyOf(w)); w.Kin = k; w.KinBody = w.B.Kind; double V() => .8 + .4 * kinDice.NextDouble(); w.Grit = k.Grit * V(); w.Bile = k.Bile * V(); w.Pocket = Math.Max(1, (int)(k.Cash * (.5 + kinDice.NextDouble()))); w.Sore = w.Fear = 0; w.Bumps = 0; Unmind(w); if (!fresh) return; w.Hard = kinDice.NextDouble() < w.Bile; w.Want = (26 + 14 * kinDice.NextDouble()) * k.Pace;
    }
    /// somebody else comes out for a walk: whoever would be about at that hour
    void Reborn(Walker w) { Unidle(w); if (natureOff) return; var k = AnyKin(null); int n = 0, to = -1; /* (nobody the spit of somebody else that's about, if it can be helped) */ var about = new HashSet<int>(); foreach (var o in folk) if (o != w && o.B.Root.Visible && o.X < 9e6) about.Add(o.B.Kind); for (int go = 0; go < 2 && to < 0; go++) for (int i = 1; i < people.Kinds; i++) if (i != gardaKind && (go > 0 || !about.Contains(i)) && people.NameOf(i) is var s && !s.StartsWith("garda") && Suits(k, BodyNamed(s)) && kinDice.Next(++n) == 0) to = i; if (to < 0) return; w.B.Become(to); Natured(w, true, k); }
    static string BodyNamed(string n) { foreach (var s in Bodies6) if (n.StartsWith(s)) return s; return "man"; }

    // ---------------------------------------------------------------- something happens
    /// it has happened at x, y, and that's how much there is of it for that reach. It's half as bad if there's a house in the way. He thinks about it for a moment first
    void Startle(Walker w, double x, double y, string what, double strength, double reach)
    {
        if (natureOff || goreN is > 0 and < 480 || !Plain(w) || w.Stays || !Upright(w) || w.Mood != Mood.Calm) return; double d = Far(w.X, w.Y, x, y); if (d >= reach) return; double f = strength * (1 - d / reach * (d / reach)); if (!Open(x, y, w.X, w.Y)) f *= .5;
        w.Fear *= Math.Exp(-(t - w.FearT) / 4); w.FearT = t; w.Fear = Math.Max(f, w.Fear) + .35 * Math.Min(f, w.Fear); if (w.FeltAt < 0) { w.FeltAt = t + .1 + .6 * kinDice.NextDouble(); w.Felt = 0; } if (w.Fear <= w.Felt) return; w.Felt = w.Fear; w.FeltX = x; w.FeltY = y; w.What = what;
    }
    /// somebody has died there
    void Witnessed(Walker dead) { foreach (var w in folk) if (w != dead) Startle(w, dead.X, dead.Y, "body", 85, 420); }
    /// he has been hit, or shot at and lived
    void Stung(Walker w) { if (!Plain(w) || w.Mood == Mood.Dead) return; w.Sore = Math.Min(3, w.Sore + 1); if (w.Rag == null) Quip(w, w.Mood == Mood.Fight ? "brave" : "hit", w.Mood == Mood.Fight ? .9 : .6); }
    int Gawkers() { int n = 0; foreach (var w in folk) if (w.Act == Act.Gawk) n++; return n; }
    void Do_(Walker w, Act a, double secs) { w.Act = a; w.ActT = secs; w.Bolts = false; w.Snaps = false; w.Ga = -2; }
    void Unmind(Walker w) { if (w.Idle != null) Unidle(w); if (w.Act == Act.None && w.FeltAt < 0 && w.PoseK <= 0) return; if (w.Act != Act.None) w.Ga = -2; w.Act = Act.None; w.FeltAt = -1; w.PoseK = 0; w.Pose = null; w.Bolts = false; if (w.Prop != null) w.Prop.Visible = false; }
    void Bolt(Walker w, double secs) { double x = w.FeltX, y = w.FeltY; Unmind(w); w.Mood = Mood.Flee; w.T = secs; w.FromX = x; w.FromY = y; }
    // his moment's thought is over: what's he going to do?
    void Decide(Walker w)
    {
        var k = KinOf(w); w.FeltAt = -1; double r() => kinDice.NextDouble(); bool sore = w.Sore > .5, shot = w.What is "shot" or "blast", big = shot || w.What is "body" or "aimed"; double felt = w.Felt, u = felt / Math.Max(1, w.Grit * (sore ? .5 : 1)), d = Far(w.X, w.Y, w.FeltX, w.FeltY); if (w.Act is Act.Hands || w.Act == Act.Cower && w.ActT > 1) return;
        if (k.Id == "drunk" && felt < 60) { if (u < .15) return; Do_(w, Act.Near, 5 + r() * 4); Quip(w, w.What, .7); return; }
        if (k.Id == "preacher" && w.What == "body" && u < 1.8) { Do_(w, Act.Bless, 11); return; }
        if (u < .4 * (1 - .4 * k.Nosy)) { if (felt > 7) Quip(w, w.What, .12); return; } if (w.Act == Act.Off && u < 1.8) return;
        if (u < 1 || k.Id == "tourist" && u < 1.8 && w.What != "jump")
        {
            if (w.Act is Act.Look or Act.Gawk) { w.ActT = Math.Max(w.ActT, 2.5); return; } bool snaps = k.Id == "tourist" || k.Nosy >= .5 && r() < .4; if (k.Nosy > .5 && w.What is not ("gun" or "jump") && Gawkers() < MostGawk && r() < k.Nosy) { Do_(w, Act.Gawk, 8 + r() * 5); Quip(w, r() < .5 ? "gawk" : w.What, .7); } else { Do_(w, Act.Look, 2 + r() * 2.4); Quip(w, w.What, .5); } w.Snaps = snaps; return;
        }
        if (u < 1.8)
        {
            if (r() < w.Bile * .6 && !shot && w.What is not ("gun" or "body") && car == null && d < 220) { Do_(w, Act.Square, 6); Quip(w, "brave", .9); return; }
            Do_(w, Act.Back, 1.3 + r()); Quip(w, sore ? "again" : w.What, .55); return;
        }
        if (k.Grit >= 75 && d > 120) { Do_(w, Act.Off, 5 + r() * 3); Quip(w, w.What, .5); return; }
        if (big && r() < k.Id switch { "granny" => .6, "coward" => .5, _ => .3 }) { Do_(w, Act.Cower, 5 + r() * 4); Quip(w, "cower", .6); Cry(w.X, w.Y, .4f, .1, .2); return; }
        Bolt(w, 7 + r() * 8); Quip(w, sore ? "again" : "flee", .4); Cry(w.X, w.Y, .5f, .12, .2);
    }

    // ---------------------------------------------------------------- doing it. Called for everybody, every frame, before anything else is asked of them. True: that's him seen to
    bool Minded(Walker w, double dt)
    {
        if (w.Mood != Mood.Calm || !Plain(w) || w.Rag != null) { Unmind(w); if (w.Prop is { Visible: true }) w.Prop.Visible = false; return false; } if (w.Prop is { Visible: true } && w.Act == Act.None && w.Idle == null) w.Prop.Visible = false;
        if (w.FeltAt >= 0 && t >= w.FeltAt) { Decide(w); if (w.Mood != Mood.Calm) return false; } if (w.Act == Act.None) { if (w.Speed > 5 && !w.Stays && w.Kin?.Id == "drunk") w.Face += Math.Sin(t * 1.3 + w.Off * 3) * 2.2 * dt; return false; }
        w.ActT -= dt; var h = Him(); double x = w.FeltX, y = w.FeltY, d = Far(w.X, w.Y, x, y), to = Math.Atan2(y - w.Y, x - w.X), pace = w.Kin?.Pace ?? 1; bool back = false;
        void Stand(double face, double turn = 7) { w.Speed *= Math.Max(0, 1 - dt * 9); w.Face += CarSim.WrapA(face - w.Face) * Math.Min(1, dt * turn); Room(w, dt, out _); Push(ref w.X, ref w.Y, 6, true); } void Go(double gx, double gy, double v) => Run(w, Way(w.Legs, w.X, w.Y, gx, gy, 6, dt), v, dt);
        // facing it, and away from it: as far as there's ground behind him
        void Rear(double from, double v) { w.Face += CarSim.WrapA(from - w.Face) * Math.Min(1, dt * 7); double c = Math.Cos(from), s = Math.Sin(from); if (Math.Abs(CarSim.WrapA(from - w.Face)) > 1.2 || !Clear(w.X - c * 14, w.Y - s * 14, 6) || feel.Wet(w.X - c * 14, w.Y - s * 14, 0)) { w.Speed *= Math.Max(0, 1 - dt * 9); return; } w.Speed += (v - w.Speed) * Math.Min(1, dt * 6); w.X -= c * w.Speed * dt; w.Y -= s * w.Speed * dt; Push(ref w.X, ref w.Y, 6, true); back = true; }
        switch (w.Act)
        {
            case Act.Look: Stand(to); break;
            // (never nearer than that to what it is, nor in his road)
            case Act.Gawk: { double hd = Far(w.X, w.Y, h.x, h.y); if (hd < 58) Rear(Math.Atan2(h.y - w.Y, h.x - w.X), 40); else if (d > 100) Go(x, y, 58 * pace); else if (d < 66) Rear(to, 30); else Stand(to); break; }
            case Act.Back: if (w.ActT <= 0) { Do_(w, Act.Off, 4 + kinDice.NextDouble() * 3); w.FromX = x; w.FromY = y; } else Rear(to, 34); break;
            case Act.Off: w.FromX = x; w.FromY = y; Run(w, Away(w, dt), 68 * pace, dt); break;
            case Act.Cower: Stand(to + Math.PI, 5); w.Bolts = true; break;
            case Act.Hands: Stand(Math.Atan2(h.y - w.Y, h.x - w.X), 10); w.Bolts = true; break;
            case Act.Near: if (d > 36) Run(w, Way(w.Legs, w.X, w.Y, x, y, 6, dt) + Math.Sin(t * 1.9 + w.Off) * .5, 34, dt); else Stand(to, 3); break;
            case Act.Bless: if (d > 17) Go(x, y, 46); else { if (!w.Snaps) { w.Snaps = true; w.ActT = 5; Quip(w, "bless", 1); } Stand(to); } break;
            case Act.Square: { double hx = h.x - w.X, hy = h.y - w.Y, hd = Math.Sqrt(hx * hx + hy * hy); if (hd > 260 || car != null) w.ActT = 0; if (hd > 26) Go(h.x, h.y, 64); else Stand(Math.Atan2(hy, hx)); break; }
        }
        if (w.ActT <= 0 && w.Act != Act.None && w.PoseK <= .01) { if (w.Bolts) { if (w.Act == Act.Hands) { w.FeltX = h.x; w.FeltY = h.y; Quip(w, "spared", .6); } Bolt(w, 6 + kinDice.NextDouble() * 5); return false; } Unmind(w); w.Wait = .3; }
        w.B.Show(w.X, w.Y, feel.Ground(w.X, w.Y), w.Face, w.Speed, dt, back); Posing(w, dt); return true;
    }

    // ---------------------------------------------------------------- how it looks: down with the hands over the head, up with them, a phone held out, a hand raised over the dead, fists
    readonly Transform3D[] poseM = new Transform3D[34]; Mesh phoneMesh; ShaderMaterial propMat;
    void Posing(Walker w, double dt)
    {
        var want = w.ActT > 0 && (w.Act is Act.Cower or Act.Hands || w.Act == Act.Square && w.Speed < 30 || w.Act == Act.Bless && w.Snaps || w.Snaps && w.Act is Act.Look or Act.Gawk && w.Snaps && w.Speed < 12) ? w.Act == Act.Look ? Act.Gawk : w.Act : Act.None; if (want != Act.None && w.PoseK <= 0) w.PoseIs = want; w.PoseK = Mathf.MoveToward(w.PoseK, want == w.PoseIs && want != Act.None ? 1 : 0, dt / (w.PoseIs == Act.Cower ? .42 : .26)); bool phone = false;
        if (w.PoseK <= 0 || people.Free < 10 || Far(w.X, w.Y, cam.GlobalPosition.X * U, cam.GlobalPosition.Z * U) > 1600) { w.Pose = null; if (w.Prop != null) w.Prop.Visible = false; return; }
        var m = w.B.Take(w.Kept ??= new Transform3D[34]); Array.Copy(m, poseM, 34); var p = poseM; var f = new Vector3((float)Math.Cos(w.Face), 0, (float)Math.Sin(w.Face)); var r = new Vector3(-f.Z, 0, f.X); float shake = (float)Math.Sin(t * 23 + w.Off * 7) * .12f, slow = (float)Math.Sin(t * 1.3 + w.Off * 7);
        switch (w.PoseIs)
        {
            case Act.Cower: Sat(p, w.Face, 3.2f, .62f, 0); foreach (int s in new[] { -1, 1 }) { var head = Rag.Joint(p, Rag.Head, Rag.HD); Rag.Reach(p, s > 0, head + Vector3.Up * (1.5f + shake) - f * .4f + r * (s * 1.3f), r * s + f * .7f); } break;
            case Act.Hands: foreach (int s in new[] { -1, 1 }) { var a = Rag.Joint(p, s > 0 ? Rag.ArR : Rag.ArL, s > 0 ? Rag.SR : Rag.SL); Rag.Reach(p, s > 0, a + Vector3.Up * (7.4f + slow * .3f + shake) + r * (s * 3.4f) + f * 1.2f, r * s); } break;
            case Act.Gawk: { var head = Rag.Joint(p, Rag.Head, Rag.HD); var at = head + f * 5.6f + Vector3.Up * (.2f + slow * .15f); foreach (int s in new[] { -1, 1 }) { Rag.Reach(p, s > 0, at + r * (s * .95f) - Vector3.Up * .5f, Vector3.Down + r * (s * .5f)); Rag.Fist(p, s > 0, .5f); } phone = w.PoseK > .5; if (phone) { var q = Holds(w); q.Mesh = phoneMesh; q.Transform = new Transform3D(new Basis(f, Vector3.Up, r), at + Vector3.Up * .5f + f * .5f); q.Visible = true; } if (phone && (int)((t + w.Off) / 2.3) != (int)((t - dt + w.Off) / 2.3)) At("tick", w.X, w.Y, .5f, 1.7f); break; }
            case Act.Bless: { var a = Rag.Joint(p, Rag.ArR, Rag.SR); Rag.Reach(p, true, a + f * 5.2f + Vector3.Up * (1.4f + (float)Math.Sin(t * 2.4) * 1.3f) + r * ((float)Math.Cos(t * 1.2) * 1.5f), Vector3.Down + r); break; }
            case Act.Square: Boxing(p, w.Face, 1, true, 0); break;
        }
        if (!phone && w.Prop != null) w.Prop.Visible = false; Melded(m, p, (float)(w.PoseK * w.PoseK * (3 - 2 * w.PoseK))); w.Pose = m; w.B.Lay(m, w.X, feel.Ground(w.X, w.Y), w.Y);
    }
    // so far from the one to the other, each bone by itself about its own joint; left in the first
    static void Melded(Transform3D[] a, Transform3D[] b, float k) { if (k >= 1) { Array.Copy(b, a, 34); return; } for (int i = 0; i < 34; i++) { float s = a[i].Basis.Column1.Length(); var q = a[i].Basis.Orthonormalized().GetRotationQuaternion().Slerp(b[i].Basis.Orthonormalized().GetRotationQuaternion(), k); var j = Rag.PivotOf(i); var at = (a[i] * j).Lerp(b[i] * j, k); var B = new Basis(q).Scaled(Vector3.One * s); a[i] = new Transform3D(B, at - B * j); } }
    // the phone
    MeshInstance3D Holds(Walker w)
    {
        if (propMat == null) { propMat = new ShaderMaterial { Shader = world.Sh("room") }; propMat.SetShaderParameter("stuff", Stuff.Sheet()); propMat.SetShaderParameter("box", new Vector4(1e4f, 1e4f, 1e4f, 1)); var a = new Kit(); a.Box(0, 0, 0, .22f, 2.5f, 1.25f, Kit.Of(Stuff.Metal, "15161a", .6f)); phoneMesh = a.Mesh(); }
        if (w.Prop == null || !GodotObject.IsInstanceValid(w.Prop)) { w.Prop = new MeshInstance3D { Mesh = phoneMesh, MaterialOverride = propMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 60, Visible = false }; w.B.Root.AddChild(w.Prop); } return w.Prop;
    }
    // ---- fighting him (Fight.cs asks): how hard that sort hits. (A granny swings the arm with the handbag on it: Fight.cs)
    double Weighs(Walker w) { if (!Plain(w)) return 1; Quip(w, "brave", .5); return BodyOf(w) == "granny" ? .45 : KinOf(w).Id switch { "hardman" => 1.5, "drunk" => .7, _ => 1 }; }

    // ---------------------------------------------------------------- every frame
    void NatureOn(double dt)
    {
        if (args.ContainsKey("nature")) NatureTest(dt); if (natureOff || inRoom != null || liftT >= 0) { mark = null; return; } bool foot = car == null && meRag == null; Pointed(foot, dt); if ((natureT -= dt) > 0) return; natureT = .12; var h = Him(); bool shows = foot && GunOut;
        foreach (var w in folk)
        {
            if (w.Sore > 0) w.Sore = Math.Max(0, w.Sore - .12 / 120); if (!Plain(w) || w.Stays || !Upright(w) || w.Mood != Mood.Calm) continue; double dx = w.X - h.x, dy = w.Y - h.y; if (Math.Abs(dx) > 600 || Math.Abs(dy) > 600) continue; double d = Math.Sqrt(dx * dx + dy * dy);
            // a gun in his hand, and somebody looking his way; or somebody he has hurt before
            if (d < 170 && t - w.MarkT > 11 && (Math.Cos(Math.Atan2(-dy, -dx) - w.Face) > -.1 || d < 45)) { if (shows) { w.MarkT = t; Startle(w, h.x, h.y, "gun", 25, 200); } else if (w.Sore >= .5 && d < 90 && foot) { w.MarkT = t; Startle(w, h.x, h.y, "again", 24, 140); } }
            // his car, close by and not slowing
            if (car != null && h.v > 150 && t - w.SawT > 6) { double on = (dx * h.vx + dy * h.vy) / h.v, off = Math.Abs(-dx * h.vy + dy * h.vx) / h.v; if (on > -10 && on < 40 + h.v * .3 && off < 45) { w.SawT = t; Startle(w, h.x, h.y, "jump", 28 + h.v * .03, 260); } }
            if (t - w.SawT > 20) foreach (var o in folk) if (o.Mood == Mood.Dead && o.Rag != null && Math.Abs(o.X - w.X) < 130 && Math.Abs(o.Y - w.Y) < 130 && o.B.Root.Visible) { w.SawT = t; Startle(w, o.X, o.Y, "body", 30, 170); break; }
        }
    }
    // whoever he has it pointed at: hands up, and what's in the pocket if he keeps it on them and comes close enough to take it
    void Pointed(bool foot, double dt)
    {
        mark = null; if (!foot || !GunOut || !aiming) return; double bd = 9; foreach (var w in folk) { if (!Plain(w) || w.Stays || !Upright(w) || w.Mood != Mood.Calm) continue; double dx = w.X - px, dy = w.Y - py, d = Math.Sqrt(dx * dx + dy * dy); if (d > 140 || d < 1) continue; double a = Math.Abs(CarSim.WrapA(Math.Atan2(dy, dx) - yaw)); if (a < Math.Max(.13, 9 / d) && a + d * .002 < bd && Open(px, py, w.X, w.Y)) { bd = a + d * .002; mark = w; } }
        if (mark is not { } m) return; m.FeltX = px; m.FeltY = py; if (m.Act != Act.Hands) { if (m.Act == Act.Off) return; if ((m.HeldT += dt) < .22) return; m.HeldT = 0; if (KinOf(m).Id == "hardman" && kinDice.NextDouble() < .35) { Unmind(m); m.Mood = Mood.Fight; m.T = 14; Quip(m, "brave", 1); return; } m.FeltAt = -1; Do_(m, Act.Hands, 1.3); m.MarkT = t; Quip(m, KinOf(m).Id == "preacher" ? "gun" : "aimed", .95); Crime(m.X, m.Y, .5); }
        m.ActT = 1.3; m.HeldT += dt; double far = Far(px, py, m.X, m.Y); if (m.HeldT < 1.5 || far > 50) return; if (m.Pocket > 0) Fleece(m, far);
    }
    void Fleece(Walker w, double far) => Offer(BodyOf(w) is "granny" or "woman" ? "Take what she has" : "Take what he has", far, () => Fleeced(w));   // (by itself, or there'd be something to tidy up every frame he has a gun out)
    void Fleeced(Walker w) { if (w.Pocket <= 0 || w.Mood != Mood.Calm) return; int n = w.Pocket; w.Pocket = 0; w.Sore = Math.Min(3, w.Sore + 1); Earn(n); Crime(w.X, w.Y, 1.6); w.QuipT = -99; w.FeltX = px; w.FeltY = py; Bolt(w, 10); Quip(w, "robbed", 1); }
}
