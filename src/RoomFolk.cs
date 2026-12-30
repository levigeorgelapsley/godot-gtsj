using Godot;
using System;
using System.Collections.Generic;
using Inn = Room; // (Main has a Room() of its own)

/// Who's in: whoever serves, and customers sat, stood and leaning, more of them of an evening. They're put there when he comes in and away again when he goes.
/// They sup, they talk, and when the shooting starts they run for the door, all but the one behind the counter, who might have something to say about it
public partial class Main
{
    partial class Walker { /// which place he is inside of (null: out of doors)
        public string In; public Inn.How Do; public float High; public Node3D Held; public double Sip, SipT, LineT, Nerve, GunT, HandsUp; public bool Staff, Robbed; public Transform3D[] Pose, Kept; public int Shift; public MeshInstance3D Arm; }
    readonly List<Walker> crowd = new(); Walker barman; double lineT = 4, murmurT; readonly Dictionary<string, double> shutTill = new(); Mesh pintMesh, mugMesh; ShaderMaterial heldMat;
    /// true if there's nobody to serve him (dead, run away, or fighting)
    bool NoStaff => barman == null || barman.Mood != Mood.Calm || barman.Nerve > 0;

    int KindOf(params string[] names) { foreach (var n in names) for (int i = 1; i < people.Kinds; i++) if (people.NameOf(i) == n) return i; return 1; }
    // (nobody in uniform sits in a pub. Not in uniform)
    /// somebody for a crowd in there: whoever lives round about (Mix.cs)
    int InRoom(string id, Random d) { var s = SpotOf(id); int k = s == null ? 0 : Local(s.X, s.Y, d); return k > 0 ? k : Anybody(d); }
    int Anybody(Random r) { for (int k = 0; k < 9; k++) { int i = r.Next(1, people.Kinds); if (i != gardaKind && people.NameOf(i) != "garda") return i; } return 1; }
    // (1 granny, 2 farmer, 3 and 9 women, 4 and 8 men, 5 lad, 7 priest)
    static readonly Dictionary<string, (string name, int kind)> Servers = new() { ["pub_stjohnston"] = ("FRANCIE", 2), ["pub_carrigans"] = ("OUL' PACKIE", 8), ["pub_lifford"] = ("SKIPPER ROSE", 1), ["pub_strabane"] = ("BIG EAMON", 4), ["pub_derry"] = ("GUNNER McGLINCHEY", 2), ["chipper"] = ("MAIREAD", 3), ["chipper_derry"] = ("TONY CODD", 5), ["shop"] = ("MISS HARRIGAN", 1), ["shop_strabane"] = ("WEE GERRY", 5), ["post"] = ("NUALA", 9), ["bingo"] = ("CONCEPTA", 1), ["bookies"] = ("HOPELESS SENIOR", 8), ["bookies_derry"] = ("SURE THING SHEILA", 3), ["pub_letterkenny"] = ("DEACON DOYLE", 8), ["pub_letterkenny2"] = ("HILLY MARGE", 1), ["chipper_letterkenny"] = ("SALTY SEAMUS", 2), ["shop_letterkenny"] = ("BRENDA BITS", 3), ["bookies_letterkenny"] = ("NEARLY NOEL", 5), ["guns"] = ("BARNEY BANG", 2), ["club_letterkenny"] = ("MILENA", 9) };
    /// how they take to a gun: scared (hands up, and down behind the counter), fists (over the counter at him), gun (has one of his own under it)
    static string Temper(string id) => id switch { "pub_carrigans" or "pub_derry" or "guns" or "club_letterkenny" => "gun", "pub_strabane" or "chipper" or "chipper_derry" or "pub_stjohnston" => "fists", _ => "scared" };

    void Crowd(Room r)
    {
        Walker Put(int kind, float x, float z, float face, Inn.How how) { var w = new Walker { B = people.Make(root, kind, rnd2.NextDouble()), Stays = true, In = r.Id, Do = how, X = r.X + x, Y = r.Y + z, Face = face, StayX = r.X + x, StayY = r.Y + z, StayFace = face, A = 0, Hard = rnd2.NextDouble() < .35, SipT = rnd2.NextDouble() * 9, LineT = rnd2.NextDouble() * 10, Off = rnd2.NextDouble() * 9 }; w.To = traffic.ND[0].To.Length > 0 ? traffic.ND[0].To[0] : 0; folk.Add(w); crowd.Add(w); return w; }
        barman = null; lineT = 2.5; if (r.Spots.TryGetValue("staff", out var s)) { var (n, k) = Servers.GetValueOrDefault(r.Id, ("SERGEANT BISCUIT", 1)); barman = Put(r.Kind == "garda" ? gardaKind : 1 + (k - 1) % (people.Kinds - 1), s.X, s.Y, 0, Inn.How.Serve); if (barman.B.Name == "garda" && r.Kind != "garda") { barman.B.Free(); barman.B = people.Make(root, Anybody(new Random(r.No)), .3); } barman.Staff = true; barman.Who = n; barman.Hard = true; barman.Life = 130; barman.Wits = 70; barman.LineT = 1.2; if (r.Kind == "club" && people.House.Count > 2) barman.B.Become(people.House[2]); }
        if (r.Kind == "garda" && r.Spots.TryGetValue("staff2", out var s2)) { var g = Put(gardaKind, s2.X, s2.Y, HalfPi, Inn.How.Stand); g.Who = "GARDA TURNIP"; g.Hard = true; }
        // the bell on the door has hardly stopped and they're all looking at him
        double hr = hour, busy = r.Kind switch { "pub" => hr > 18 || hr < 1.5 ? .95 : hr > 12 ? .5 : .28, "bingo" => hr > 17 && hr < 23 ? .95 : .5, "club" => hr > 20 || hr < 4 ? .95 : hr > 15 ? .5 : .25, "chipper" => hr > 17 || hr < 2 ? 1 : .6, "home" => 0, _ => hr is > 8 and < 19 ? .8 : .35 }; var d = new Random(r.No * 77 + (int)hour + days * 24); int most = r.Kind is "pub" or "bingo" or "club" ? 15 : 5, had = 0; var order = new List<Inn.Seat>(r.Seats); for (int i = order.Count - 1; i > 0; i--) { int j = d.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); } var door = r.Spots["door"];
        foreach (var q in order)
        {
            if (had >= most * busy) break; if (d.NextDouble() > busy + .15 || new Vector2(q.X, q.Z).DistanceTo(door) < 20) continue; bool taken = false; foreach (var o in folk) if (o.In == r.Id && Math.Abs(o.X - r.X - q.X) < 9 && Math.Abs(o.Y - r.Y - q.Z) < 9) taken = true; if (taken) continue; had++; var w = Put(r.Kind == "club" ? Grown(d) : InRoom(r.Id, d), q.X, q.Z, q.Face, q.Do); w.High = q.High; if (q.Drink && r.Kind is "pub" or "bingo" or "club" && d.NextDouble() < (r.Kind is "pub" or "club" ? .85 : .4)) Hand(w, r.Kind is "pub" or "club" ? 0 : 1);
        }
        if (r.Kind == "club") ClubFolk(r, Put);
        foreach (var w in crowd) { w.B.Show(w.X, w.Y, Feel.RoomZ, w.Face, 0, .016); Stance(w, 0); }
    }
    const float HalfPi = MathF.PI / 2; int days;
    void Hand(Walker w, int what)
    {
        if (pintMesh == null) { var a = new Kit(); a.Turned(0, 0, 0, Kit.Of(0, "160a05", .8f), 10, .66f, 0, .86f, 2.7f); a.Turned(0, 2.7f, 0, Kit.Of(0, "f2e4c0", .2f), 10, .87f, 0, .9f, .45f, 0, .48f); pintMesh = a.Mesh(); var b = new Kit(); b.Turned(0, 0, 0, Kit.Of(0, "f0ead8", .7f), 10, .8f, 0, 1.05f, .3f, 1.05f, 2.2f, .9f, 2.2f, .85f, 1.7f, 0, 1.7f); mugMesh = b.Mesh(); heldMat = new ShaderMaterial { Shader = world.Sh("room") }; heldMat.SetShaderParameter("stuff", Stuff.Sheet()); heldMat.SetShaderParameter("box", new Vector4(1e4f, 1e4f, 1e4f, 1)); }
        w.Held = new MeshInstance3D { Mesh = what == 0 ? pintMesh : mugMesh, MaterialOverride = heldMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 30 }; w.B.Root.AddChild(w.Held);
        if (what != 0 || inRoom?.K.Photo != true) return; if (realPint == null) { global::Room.Lot Lot(bool fine) { var q = new global::Room.Lot { Fine = fine }; global::Room.RealPint(q, 0, 0, 0, .9f, false); return q; } var a = Lot(true); var b = Lot(false); realPint = new[] { a.K.Mesh(), b.K.Mesh() }; realGlass = new[] { a.G.Mesh(), b.G.Mesh() }; realMat = new ShaderMaterial { Shader = world.Sh("room") }; realMat.SetShaderParameter("stuff", Stuff.Sheet()); realMat.SetShaderParameter("box", new Vector4(1e4f, 1e4f, 1e4f, 1)); if (DisplayServer.GetName() != "headless") Photo.Give(realMat); }
        ((MeshInstance3D)w.Held).Mesh = null; for (int i = 0; i < 4; i++) w.Held.AddChild(new MeshInstance3D { Mesh = i < 2 ? realPint[i] : realGlass[i - 2], MaterialOverride = i < 2 ? realMat : Tumblers(i == 2), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeBegin = i % 2 * 4, VisibilityRangeEnd = i % 2 == 0 ? 4 : 30 });
    }
    Mesh[] realPint, realGlass; ShaderMaterial realMat;
    // off home, all of them; but whoever was put there by a job stays as he was, and the guards come out after him
    void FolkAway(Room r)
    {
        foreach (var w in crowd) if (folk.Remove(w)) { w.Lit = 0; lit.Remove(w); w.B.Free(); } crowd.Clear(); folkGone.Clear(); barman = null; foreach (var w in folk) if (w.In == r.Id && w.Law == null && w.Foe == null && w.Mood != Mood.Dead) { Mended(w); w.Pose = null; w.X = w.StayX; w.Y = w.StayY; w.Face = w.StayFace; w.B.Root.Visible = true; } LawOut(r); chats.Clear();
    }

    // ---- how they sit, stand and sup: bones put where they're wanted. All of it measured from where he stands, floor at 0
    static void Swing(Transform3D[] m, Vector3 at, Quaternion q, int a, int b = -1, int c = -1, int d = -1) { var t = new Transform3D(new Basis(q), at - new Basis(q) * at); void One(int i) { if (i >= 0) m[i] = t * m[i]; } One(a); One(b); One(c); One(d); }
    static void Bend(Transform3D[] m, bool right, Vector3 knee, Vector3 foot)
    {
        int th = right ? Rag.ThR : Rag.ThL, sh = right ? Rag.ShR : Rag.ShL, ft = right ? Rag.FtR : Rag.FtL, toe = right ? 27 : 26, H = right ? Rag.HR : Rag.HL, Kn = right ? Rag.KR : Rag.KL, F = right ? Rag.FR : Rag.FL; var h = Rag.Joint(m, th, H); var k = Rag.Joint(m, th, Kn); var a = Rag.Joint(m, sh, F); float l1 = h.DistanceTo(k), l2 = k.DistanceTo(a);
        var K1 = h + (knee - h).Normalized() * l1; var q1 = new Quaternion((k - h).Normalized(), (K1 - h).Normalized()); m[th] = new Transform3D(new Basis(q1), h - new Basis(q1) * h) * m[th]; var A1 = K1 + (foot - K1).Normalized() * l2; var q2 = new Quaternion((a - k).Normalized(), (A1 - K1).Normalized()); m[sh] = new Transform3D(new Basis(q2), K1 - new Basis(q2) * k) * m[sh]; var go = new Transform3D(Basis.Identity, A1 - a); m[ft] = go * m[ft]; m[toe] = go * m[toe];
    }
    static readonly int[] Upper = { 1, 2, 3, 4, 5, 6, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 28, 29, 30, 31 };
    /// sat on something that high (or crouched, if it's low): hands go to on, a height over the floor in front of him
    void Sat(Transform3D[] m, double face, float high, float lean, float turn)
    {
        var f = new Vector3((float)Math.Cos(face), 0, (float)Math.Sin(face)); var r = new Vector3(-f.Z, 0, f.X); var hip = (Rag.Joint(m, Rag.Pel, Rag.HL) + Rag.Joint(m, Rag.Pel, Rag.HR)) / 2; var by = Vector3.Up * (high + 1.9f - hip.Y); for (int i = 0; i < 34; i++) m[i].Origin += by; hip += by; var q = new Quaternion(r, -lean) * new Quaternion(Vector3.Up, turn); var t = new Transform3D(new Basis(q), hip - new Basis(q) * hip); foreach (int i in Upper) m[i] = t * m[i];
        foreach (int s in new[] { -1, 1 }) { var h = Rag.Joint(m, Rag.Pel, s > 0 ? Rag.HR : Rag.HL); if (high < 5) Bend(m, s > 0, h + f * 7 + Vector3.Up * 4 + r * s * 2, h + f * 3 + Vector3.Down * 20 + r * s); else { float drop = Math.Max(0, high - 9.4f); var knee = h + f * 8 + r * (s * 1.5f) + Vector3.Down * (.4f + drop * .32f); Bend(m, s > 0, knee, new Vector3(knee.X, 0, knee.Z) - f * (drop > 1 ? 2.4f : -.4f) + r * (s * .4f) + Vector3.Up * (drop > 1 ? 3.5f : 0)); } }
    }
    // the pose of whoever isn't just stood there. False: nothing to be done
    bool Stance(Walker w, double dt)
    {
        bool sit = w.Do == Inn.How.Sit && w.Mood == Mood.Calm, up = w.HandsUp > 0; if (!sit && !up && w.Held == null && w.Do != Inn.How.Lean && w.Nerve <= 0) { w.Pose = null; return false; }
        var m = w.B.Take(w.Kept ??= new Transform3D[34]); var f = new Vector3((float)Math.Cos(w.Face), 0, (float)Math.Sin(w.Face)); var r = new Vector3(-f.Z, 0, f.X); float talk = (float)Math.Sin(t * 1.3 + w.Off * 7), slow = (float)Math.Sin(t * .37 + w.Off * 3); w.SipT -= dt; if (w.SipT < -2.2) w.SipT = 5 + rnd2.NextDouble() * 12; float sip = w.SipT < 0 && w.Held != null && !up ? (float)Math.Sin(Math.Clamp(-w.SipT / 2.2, 0, 1) * Math.PI) : 0; sip = Math.Min(1, sip * 1.7f); float high = w.High;
        if (sit) Sat(m, w.Face, w.High, (w.High > 12 ? .16f : .1f) - sip * .1f, slow * .16f); else if (w.Nerve > 0 && !up) Sat(m, w.Face, 3.2f, .5f, 0);
        if (up) foreach (int s in new[] { -1, 1 }) { var a = Rag.Joint(m, s > 0 ? Rag.ArR : Rag.ArL, s > 0 ? Rag.SR : Rag.SL); Rag.Reach(m, s > 0, a + Vector3.Up * (8 + talk * .4f) + r * (s * 3.6f) + f * 1.4f, r * s); }
        else if (w.Nerve > 0) foreach (int s in new[] { -1, 1 }) { var h = Rag.Joint(m, Rag.Head, Rag.HD); Rag.Reach(m, s > 0, h + Vector3.Up * 1.4f + r * (s * 2.2f), r * s); }
        else
        {
            // a table or a counter before him: his arms rest on it, unless he's on a chair by himself
            float top = w.Do == Inn.How.Lean ? 20.6f : w.High > 12 ? 20.6f : 13.8f; bool bar = w.High > 12 || w.Do == Inn.How.Lean; var mid = (Rag.Joint(m, Rag.ArL, Rag.SL) + Rag.Joint(m, Rag.ArR, Rag.SR)) / 2; float reach = bar ? 6.6f : sit ? 6.4f : 4.6f, y = sit || bar ? top : 17.5f; if (!sit && !bar) y += slow * .3f; var lh = new Vector3(mid.X, y, mid.Z) + f * reach - r * (2.6f + slow * .3f); if (sit && !bar && w.Held == null) { lh = new Vector3(mid.X, w.High + 3.4f, mid.Z) + f * 5.6f - r * 2; } if (sit || bar) Rag.Reach(m, false, lh + Vector3.Up * Math.Max(0, talk) * (w.LineT < 1.8 ? 2.4f : .2f), Vector3.Down - r);
            if (w.Held != null)
            {
                var head = Rag.Joint(m, Rag.Head, Rag.HD); var rest = new Vector3(mid.X, y + (sit || bar ? .4f : 0), mid.Z) + f * reach + r * 2.6f; var lip = head + f * 2.9f + Vector3.Down * 2.6f + r * .6f; var to = rest.Lerp(lip, sip); Rag.Reach(m, true, to, Vector3.Down + r); Rag.Fist(m, true, .62f); var hand = Rag.Joint(m, Rag.FoR, Rag.WR); var el = Rag.Joint(m, Rag.ArR, Rag.ER); var on = (hand - el).Normalized(); var tilt = new Basis(r, sip * 1.05f); w.Held.Transform = new Transform3D(tilt, hand + on * 1.5f - r * .9f + f * .6f + tilt * new Vector3(0, -1.6f, 0)); w.Held.Visible = true;
            }
            else if (sit && !bar) Rag.Reach(m, true, new Vector3(mid.X, w.High + 3.4f, mid.Z) + f * 5.6f + r * 2, Vector3.Down + r); else if (bar) Rag.Reach(m, true, new Vector3(mid.X, top, mid.Z) + f * reach + r * 2.4f, Vector3.Down + r);
        }
        w.Pose = m; w.B.Lay(m, w.X, Feel.RoomZ, w.Y); return true;
    }

    // ---- one of them, for a frame. False: he's up to something Fight.cs sees to (down, dead, fighting)
    bool RoomFolk(Walker w, double dt)
    {
        if (w.Law != null) return false; if (inRoom == null || w.In != inRoom.Id) { if (w.Mood == Mood.Flee) w.Mood = Mood.Calm; return true; } w.LineT -= dt; if (w.Hit > 0) w.Hit -= dt; if (w.HandsUp > 0) w.HandsUp -= dt; if (w.Mood is not (Mood.Calm or Mood.Flee)) { if (w.Held != null) w.Held.Visible = false; if (w.Arm != null) w.Arm.Visible = false; w.Pose = null; return false; }
        double d = Far(w.X, w.Y, px, py); if (w.Staff) { Serve(w, d, dt); return true; }
        if (w == clubIn && w.Mood == Mood.Flee && w.Life > 45) w.Mood = Mood.Calm;   // (it would take more than that to shift the man on the door)
        if (w.Mood == Mood.Flee)
        {
            // out, by the door, the whole lot of them
            if (w.Held != null) { At("tick", w.X, w.Y, .8f, .6f); w.Held.QueueFree(); w.Held = null; } w.Pose = null; w.T = 9; var q = inRoom.Spots["door"]; double tx = inRoom.X + q.X, ty = inRoom.Y + q.Y; if (Far(w.X, w.Y, tx, ty) < 15) { w.B.Root.Visible = false; w.Stays = true; if (crowd.Contains(w)) folkGone.Add(w); return true; } Run(w, Way(w.Legs, w.X, w.Y, tx, ty, 6, dt), w.Hit > 0 ? 40 : 98 + w.Off * 2, dt); w.B.Show(w.X, w.Y, Feel.RoomZ, w.Face, w.Speed, dt); return true;
        }
        if (Jig(w, dt)) return true; w.Speed = 0; if (Far(w.X, w.Y, w.StayX, w.StayY) > 5) { if (crowd.Contains(w) && w != clubIn && w != clubStair) { w.Mood = Mood.Flee; return true; } Run(w, Way(w.Legs, w.X, w.Y, w.StayX, w.StayY, 6, dt), 50, dt); w.B.Show(w.X, w.Y, Feel.RoomZ, w.Face, w.Speed, dt); return true; }
        double to = w.StayFace; if (w.Do != Inn.How.Sit && d < 46) to = Math.Atan2(py - w.Y, px - w.X); w.X = w.StayX; w.Y = w.StayY; w.Face += CarSim.WrapA(to - w.Face) * Math.Min(1, dt * 3); w.B.Show(w.X, w.Y, Feel.RoomZ, w.Face, 0, dt); Stance(w, dt); return true;
    }
    readonly List<Walker> folkGone = new();

    // whoever serves: to and fro behind the counter, and over to him when he comes up to it
    void Serve(Walker w, double d, double dt)
    {
        var r = inRoom; Vector2 a = r.Spots["staff"], b = r.Spots.GetValueOrDefault("staff2", a); string how = run != null && hush ? "scared" : Temper(r.Id); if (w.Mood == Mood.Flee) { w.Mood = Mood.Calm; if (how == "scared") w.Nerve = 14; else if (how == "gun") { if (w.GunT <= 0) w.GunT = 1.6; } else { w.Mood = Mood.Fight; w.T = 60; w.Pose = null; Chat(w, How[Manner(r)].back, 3); return; } }
        if (w.Nerve > 0) { w.Nerve -= dt; if (GunOut && aiming && d < 160) w.Nerve = Math.Max(w.Nerve, 3); w.Speed = 0; w.B.Show(w.X, w.Y, Feel.RoomZ, w.Face, 0, dt); Stance(w, dt); return; }
        double tx = w.X, ty = w.Y, face = w.StayFace; var ab = b - a; float u = 0, l = Math.Max(1, ab.Length()); bool near = false; var h = new Vector2((float)(px - r.X), (float)(py - r.Y)); if (l > 2) { u = Math.Clamp((h - a).Dot(ab) / (l * l), 0, 1); } var by = a + ab * u; if (h.DistanceTo(by) < 58 || w.GunT > 0) near = true; if (!near) { if ((w.SipT -= dt) < 0) { w.SipT = 3 + rnd2.NextDouble() * 6; w.Shift = rnd2.Next(4); } u = w.Shift / 3f; by = a + ab * u; } tx = r.X + by.X; ty = r.Y + by.Y;
        double dx = tx - w.X, dy = ty - w.Y, e = Math.Sqrt(dx * dx + dy * dy); if (w.HandsUp > 0) e = 0; if (e > 1.5) { double v = Math.Min(e * 4, near ? 60 : 34); w.Speed += (v - w.Speed) * Math.Min(1, dt * 8); w.X += dx / e * Math.Min(e, w.Speed * dt); w.Y += dy / e * Math.Min(e, w.Speed * dt); face = near && e < 9 ? Math.Atan2(py - w.Y, px - w.X) : Math.Atan2(dy, dx); } else { w.Speed = 0; face = near || w.HandsUp > 0 ? Math.Atan2(py - w.Y, px - w.X) : Turned(a, b, r) + (w.Shift % 2 == 0 ? Math.PI : 0); }
        w.Face += CarSim.WrapA(face - w.Face) * Math.Min(1, dt * 6); w.B.Show(w.X, w.Y, Feel.RoomZ, w.Face, w.Speed, dt); if (w.GunT > 0) { Under(w, d, dt); return; } Stance(w, dt); if (near && d < 60 && w.LineT < 0 && w.HandsUp <= 0 && stars == 0 && play == null) { w.LineT = 14 + rnd2.NextDouble() * 8; Chat(w, Greet(r), 3.4); }
    }
    // which way the counter looks from behind it
    static double Turned(Vector2 a, Vector2 b, Room r) { var m = (a + b) / 2; return Math.Abs(b.X - a.X) > Math.Abs(b.Y - a.Y) ? HalfPi : m.X > 0 ? Math.PI : 0; }
    // the one that was under the counter
    void Under(Walker w, double d, double dt)
    {
        if (w.Arm == null) { var k = new Kit(); var st = Kit.Of(Stuff.Metal, "2a2c30", .7f); var wd = Kit.Of(Stuff.Wood, "7a3f1c", .6f); foreach (float z in new[] { -.42f, .42f }) { k.Tip(1.2f, 1.2f, z, Vector3.Back, -HalfPi); k.Turned(0, 0, 0, st, 8, .42f, 0, .4f, 11); k.Back(); } k.Box(.4f, .4f, 0, 3, 1.3f, 1.1f, st); k.Box(4.2f, .2f, 0, 5, .8f, 1.2f, wd); k.Tip(-1, .4f, 0, Vector3.Back, .22f); k.Box(-3, -1.2f, 0, 6.4f, 1.9f, 1, wd); k.Back(); if (heldMat == null) { heldMat = new ShaderMaterial { Shader = world.Sh("room") }; heldMat.SetShaderParameter("stuff", Stuff.Sheet()); heldMat.SetShaderParameter("box", new Vector4(1e4f, 1e4f, 1e4f, 1)); } w.Arm = new MeshInstance3D { Mesh = k.Mesh(), MaterialOverride = heldMat }; w.B.Root.AddChild(w.Arm); Chat(w, "Right! RIGHT! Ye asked for it!", 2.6); w.Shift = 0; }
        var m = w.B.Take(w.Kept ??= new Transform3D[34]); var top = (Rag.Joint(m, Rag.ArL, Rag.SL) + Rag.Joint(m, Rag.ArR, Rag.SR)) / 2; var way = (new Vector3((float)(px - w.X), 17 - top.Y, (float)(py - w.Y))).Normalized(); var rt = way.Cross(Vector3.Up).Normalized(); var n = rt.Cross(way); var at = top + way * 4.6f + rt * 1.9f; Rag.Reach(m, true, at - way * .8f, Vector3.Down + rt * .8f); Rag.Reach(m, false, at + way * 4 - n * .5f, Vector3.Down - rt * .5f); Rag.Fist(m, true, .85f); Rag.Fist(m, false, .65f); w.Arm.Visible = true; w.Arm.Transform = new Transform3D(new Basis(way, n, rt), at); w.Pose = m; w.B.Lay(m, w.X, Feel.RoomZ, w.Y);
        if (MeDown || liftT >= 0) return; if ((w.GunT -= dt) > .02) return; w.GunT = 1.9 + rnd2.NextDouble() * .7; if (d > 260) return; w.Shift++; Synth(Sound.Wave.Hiss, 9000, 500, .09f, 1, w.X, w.Y); Synth(Sound.Wave.Hiss, 2600, 120, .5f, .7f, w.X, w.Y); Synth(Sound.Wave.Sine, 130, 32, .42f, .8f, w.X, w.Y);
        // (he fires over his own counter: only what's higher than that is in the way)
        bool clear = true; for (double q = 14; q < d - 6; q += 5) if (feel.Hits(w.X + way.X * q, w.Y + way.Z * q, 21, 0)) { clear = false; break; } double v = Math.Sqrt(pvx * pvx + pvy * pvy); if (clear && rnd2.NextDouble() < Math.Clamp(.85 - d / 420 - v / 420, .15, .85)) Hurt(16 + rnd2.NextDouble() * 12, way, 60); else { At("tick", px, py, .7f, .7f); blood.Ground(Blood.Dots, px + way.X * 14, py + way.Z * 14, 5, rnd2.NextDouble() * 6); }
    }

    // ---- the lot of them, once a frame
    void InThere(double dt)
    {
        foreach (var w in folkGone) { folk.Remove(w); crowd.Remove(w); w.B.Free(); if (w == barman) barman = null; } folkGone.Clear(); if (barman != null && (barman.Mood == Mood.Dead || !barman.B.Root.Visible)) { }
        // somebody dead or a gun going off, and there's no more talk
        bool quiet = false; foreach (var w in crowd) if (w.Mood != Mood.Calm) quiet = true; var r = inRoom; if (!quiet && crowd.Count > 0 && (lineT -= dt) < 0) { lineT = 5 + rnd2.NextDouble() * 7; Walker best = null; for (int i = 0; i < 6; i++) { var w = crowd[rnd2.Next(crowd.Count)]; if (!w.Staff && Far(w.X, w.Y, px, py) < 105) { best = w; break; } } if (best != null) { best.LineT = 3; Chat(best, Gossip(r), 3.6); } }
        if ((murmurT -= dt) < 0 && sound != null) { murmurT = .16 + rnd2.NextDouble() * .5; Mutter(r, quiet); }
        foreach (var o in r.Things) { double d = Far(r.X + o.X, r.Y + o.Z, px, py); if (d > o.Near || play != null || dimT >= 0) continue; if (Needs(o.Do) && NoStaff) { if (o.Do != "garda" && d < o.Near * .8) OfferTill(r, d); continue; } if (o.Do == "darts" && !crowd.Exists(w => w.Mood == Mood.Calm)) continue; if (Aimed() != null) continue; OfferDo(o.Words, o.Do, d); }
        Threat(dt);
    }
    // (by themselves, so that a thing he's nowhere near costs nothing)
    void OfferDo(string words, string act, double d) => Offer(char.ToUpperInvariant(words[0]) + words[1..], d, () => Does(act)); void OfferTill(Room r, double d) => Offer(TillLeft(r) ? "Empty the till" : "Ye've cleaned it out", d, () => Grab(r));
    static bool Needs(string act) => act is "bar" or "chips" or "shop" or "post" or "bets" or "guns" or "garda" or "bingo";
    // voices in the next booth, glasses, the fire, the fryer: made up as they go
    void Mutter(Room r, bool quiet)
    {
        int n = crowd.Count; var k = rnd2; double x = r.X + (k.NextDouble() - .5) * r.W * .8, y = r.Y + (k.NextDouble() - .5) * r.D * .8; if (!quiet && n > 2 && k.NextDouble() < Math.Min(.9, n * .09)) { double f = (k.Next(3) == 0 ? 210 : 125) * (.85 + k.NextDouble() * .35); for (int i = 0, m = 2 + k.Next(4); i < m; i++) { float a = (float)(f * (.85 + k.NextDouble() * .4)); Synth(Sound.Wave.Band, a * 3.1f, a * 2.6f, .13f, .055f, x, y, i * .15 + k.NextDouble() * .04); Synth(Sound.Wave.Saw, a, a * .9f, .12f, .006f, x, y, i * .15); } }
        if (r.Kind is "pub" or "club" && k.NextDouble() < .1) { Synth(Sound.Wave.Sine, 2600 + k.Next(900), 2300, .16f, .02f, x, y); Synth(Sound.Wave.Sine, 4100, 3900, .1f, .012f, x, y); } if (r.Kind is "pub" or "home" && k.NextDouble() < .5) Synth(Sound.Wave.Hiss, 3200, 900, .03f, .05f, r.X, r.Y - r.D * .3); if (r.Kind == "chipper") Synth(Sound.Wave.Hiss, 5200, 4200, .5f, .02f, r.X, r.Y - r.D / 2);
    }

    // ---------------------------------------------------------------- what they say (Talk.cs writes it over their heads)
    static T One<T>(T[] l, Random r) => l[r.Next(l.Length)];
    string Greet(Room r) => One(r.Kind switch
    {
        "pub" => new[] { "What'll it be, Dezzie?", "Yer tab's the length o' the Foyle", "Ah. It's yerself. God help us", "Wipe yer feet. The floor's cleaner than ye", "Usual? The usual bein' trouble", "No singin'. I mean it this time", "Stout's off. So's the milk. What'll ye have?" }, "chipper" => new[] { "Salt? Vinegar? Bail?", "Six euro for chips. Don't start", "Ye want it battered? Everything's battered", "Mind the counter, it's hotter than the chips", "We're out o' fish. We've plenty o' batter" }, "shop" => new[] { "Ye break it, ye bought it, ye robbed it", "The cardigans are lookin' at ye", "Is it milk or mischief?", "I've me eye on ye, Dezzie", "That's not a library, put it back" },
        "post" => new[] { "Position closed. Oh. It's you", "Is it the pension again?", "Take a ticket. We're on four", "Yer letter to the Department came back. Laughin'" }, "bookies" => new[] { "Pension Day's a certainty. For last", "Have a flutter, Dezzie. What's the worst?", "We don't take spuds", "The favourite's lame. Ye heard nothin'" }, "guns" => new[] { "It's for the crows, isn't it? Say it's for the crows", "Not in here. And not at me", "Licence? What's that when it's at home?", "It was a sheep the last time, Dezzie" },
        "club" => new[] { "Dezzie. You have money today, or only the cap?", "We are respectable house. Mostly the front of it", "Drink first. Then sit. Then drink", "The turnip is not for eating", "You look like bad news. Sit, sit", "In my village they would name goat after you" },
        "garda" => new[] { "Well, well, well. Handin' yerself in?", "Ye can't park there. Nor stand there", "Is it a crime ye want to report, or do?", "Don't touch the biscuits. They're evidence" }, _ => new[] { "Eyes down, Dezzie", "Five euro a book. And no dabbin' Fr. Brian", "Sit where I can see ye" }
    }, rnd2);
    string Gossip(Room r) => One(r.Kind switch
    {
        "club" => new[] { "If anybody asks, I was at the bingo", "I only came in for the toilet. In March", "Is that the priest? ...Naw. ...Is it?", "She sings like a robin. A big robin. Wi' a smoker's cough", "The wife thinks I'm lambin'", "Forty euro for a pickle and I'd pay it again", "Don't look round. It's yer cousin", "Teo lifted a man wi' the one finger. I seen it. I was the man", "I've been up that stair. I was fixin' the boiler" },
        "pub" => new[] { "Is that Dezzie? Hide me wallet", "I seen a bullock drivin' a micra. Swear to God", "The bridge is out. The bridge was never in", "He paid for a pint! Ring the paper!", "That's not a dog, that's me cousin", "I was barred from here afore it was built", "Best stout this side o' the door", "She left me for a man wi' a better hedge", "They say he robbed the post office in his slippers", "Hurlin's not on. It's only a man hittin' a wasp", "I'd one pint. The one, eleven times", "Me knee says rain. Me other knee's a liar", "Ye couldn't swing a cat in here. We tried", "The County Council came out to look at the hole. It's a grand hole" },
        "bingo" => new[] { "Shush! I only need the one!", "She's three books. THREE. And him not cold", "That dabber's loaded", "Bridget wins every week. Every. Week", "Was that legs eleven or was it me hip?" }, "chipper" => new[] { "I've been here since Tuesday", "Is that a chip or a finger?", "Extra vinegar on the vinegar", "I ordered in 1998" }, "post" => new[] { "I only came in for a stamp. That was March", "He's skippin' the queue! ...There's no queue", "The parcel's tickin'" }, "bookies" => new[] { "Come on, ye three-legged slipper!", "I'd me house on that. It's a small house", "Home By Tuesday came in on the Thursday", "I'm only up forty. Down. I'm down" }, "guns" => new[] { "I'm only here for the wellies", "Is that one for ducks or for in-laws?" }, "garda" => new[] { "Somebody stole me gate. And then me field", "I'm here to report himself there. He knows why" }, _ => new[] { "These beans are older than me", "Is there a cheaper cheap one?", "Who moved the turnips?" }
    }, rnd2);
}
