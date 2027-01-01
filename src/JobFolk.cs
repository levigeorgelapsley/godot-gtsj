using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using Inn = Room;

/// Everybody and every car the jobs need: who stands where with work to give, the ones who'd fight ye, and the cars that are followed, raced, chased and stolen. All of them are among the ordinary folk and cars, so shots, fists and bumpers work on them;
/// whoever isn't wanted any more goes when nobody is looking, and is used again
public partial class Main
{
    /// somebody who fights. Arm: fists, hurl, pistol or shotgun. Full: what life he starts with. Yield: with less than this he's had enough. Goal: a place he'd rather batter than you
    class Foe { public string Name, Arm; public double Full = 60, Yield = 18, Swing = 9, Aim, Rest, Cd, Lit, LookT, Gx, Gy; public bool Out, Clear, Goal, Boss; public int Shots; public MeshInstance3D Stick, Gun, Flash; public Action Hit; }
    partial class Walker { public Foe Foe; public string Who; /// a place to go, how fast (0: nowhere), and how long he's been at it
        public double Tx, Ty, Tv, Tt; public bool Got; public void Go(double x, double y, double v) { if (Tv <= 0) { Tt = 0; Legs.By.Clear(); } Tx = x; Ty = y; Tv = v; Got = false; } }
    enum Drive { Parked, Dander, Dash, Hunt }
    /// a car that a job made. Mode: standing, off for a drive like anybody, going hell for leather to the end of Way, or after him. Quick: how fast at best
    class JobCar { public Car C; public string Name = "the car", Who, Label = ""; public Drive Mode; public double Hp = 100, Vx, Vy, Quick = 500, V = 500, Still, SX, SY, ST, Bumped, Last = -9; public int Skip = 3, Gate, At; public bool There, Loose; public List<int> Way; public Traffic.Driver D; public Cop Mind; }
    readonly List<JobCar> jcars = new(); readonly List<Walker> actors = new(); readonly Dictionary<string, Walker> givers = new(); Mesh hurlMesh, pistolMesh, flashMesh; Material hurlM, pistolM, flashM;
    JobCar JobOf(Car c) { foreach (var q in jcars) if (q.C == c) return q; return null; }
    /// has a job's car somebody at the wheel (not him)
    bool JobDriven(Car c) => PalHas(c) || c.Remote is { Take: false } || c != car && JobOf(c) is { Loose: false, Who: not null } q && q.Hp > 0;

    // ---------------------------------------------------------------- places
    readonly Dictionary<string, (double x, double y)> spotAt = new(); readonly Dictionary<string, (double x, double y, double face)> kerbs = new();
    void JobPlaces()
    {
        foreach (var p in feel.Base.J.GetProperty("places").EnumerateArray()) spotAt[p[0].GetString()] = (p[1].GetDouble(), p[2].GetDouble()); spotAt["start"] = (feel.At[0] + Math.Cos(feel.At[2]) * 130, feel.At[1] + Math.Sin(feel.At[2]) * 130);
        foreach (var (to, from) in new[] { ("pub_stjohnston", "pub"), ("garda", "station"), ("pub_lifford", "lifford"), ("pub_strabane", "strabane") }) if (spotAt.TryGetValue(from, out var q)) spotAt[to] = q;
        foreach (var (k, x, y) in Spots) spotAt[k] = (x, y); foreach (var (k, name) in new[] { ("manor", "MANORCUNNINGHAM"), ("newtown", "NEWTOWNCUNNINGHAM") }) { var v = feel.Towns.Find(q => q.Name == name); if (v != null) spotAt[k] = (v.X, v.Y); } { double a = feel.At[2]; foreach (var (on, side) in new[] { (72.0, 0.0), (72, -5), (90, 0), (60, 0), (90, -8), (110, 0), (110, -8) }) { double x = feel.At[0] + Math.Cos(a) * on - Math.Sin(a) * side, y = feel.At[1] + Math.Sin(a) * on + Math.Cos(a) * side; if (!Bare(x, y, 8) || feel.OnTar(x, y, 0)) continue; kerbs["start"] = (x, y, a + Math.PI); break; } }   // (Bridie: the first thing he sees)
        kerbs["packie"] = (-1662, -11650, .1);   // (before his own front door, not in the field across the road from it)
    }
    /// every place a job sends him
    static readonly string[] Wanted_ = { "start", "post", "bingo", "packie", "chipper", "garda", "hall_killea", "west", "pub_carrigans", "killea", "health", "garage", "oldstation", "liffordgarda", "pub_strabane", "tinnie", "ballindrait", "bapvan", "shed", "quay", "pub_derry", "pub_stjohnston", "church", "shop", "bridie", "green", "chapel", "mart", "bookies", "tinnies", "bridge", "lifford", "courthouse", "dogs", "monreagh", "racers", "station", "foyle", "home", "diamond", "shop_letterkenny", "bookies_letterkenny", "chipper_letterkenny", "pub_letterkenny", "pub_letterkenny2", "cathedral", "poles", "manor", "newtown", "dermies" };
    /// where a job wants him: in the street before the door, and the way he'd look coming out of it. Rooms.cs's own spots come first, and where there is none (or Rooms.cs isn't in yet) a clear bit of footpath in the right town.
    /// AT THE JOIN: nothing to change if the rooms use the ids in JobList.cs (pub_carrigans, post ...). Anything they call otherwise wants a line in JobPlaces
    (double x, double y, double face) JobPlace(string id)
    {
        if (SpotOf(id) is { } s) return (s.X, s.Y, s.Face + Math.PI); if (kerbs.TryGetValue(id, out var k)) return k; if (!spotAt.TryGetValue(id, out var q)) { GD.Print($"jobs: no such place as {id}"); q = spotAt["start"]; } return kerbs[id] = Kerb(q.x, q.y);
    }
    /// where the nth one stands for a job at a place: about the room if it has one he can go into, else about the street before it

    (double x, double y) JobSpot(string id, int n)
    {
        if (SpotOf(id)?.Inside == true && roomBy.TryGetValue(id, out var room) && run?.Now?.In == id) { var m = RoomSpot(id, n); if (n < room.Marks.Count) return m; for (int i = 0; i < 24; i++) { double b = n * 2.1 + i * .8, x = m.x + Math.Cos(b) * (18 + i), y = m.y + Math.Sin(b) * (18 + i); if (!feel.Inside(x, y, 7) && Open(m.x, m.y, x, y)) return (x, y); } return m; }   // (about the floor of the room, for a step that's done in there)
        var p = JobPlace(id); double a = p.face + (n % 5 - 2) * .55, r = 58 + n / 5 * 34 + n % 2 * 20; for (int i = 0; i < 9; i++) { double b = a + (i + 1) / 2 * (i % 2 == 0 ? .5 : -.5), x = p.x + Math.Cos(b) * r, y = p.y + Math.Sin(b) * r; if (Clear(x, y, 9) && !feel.Wet(x, y, 0)) return (x, y); } return (p.x, p.y);
    }
    (double x, double y) To(string id) { var p = JobPlace(id); return (p.x, p.y); }
    /// where to pull up for there: straight out from the door till it's road. (The doors stand back from it, and nobody can drive up the path)
    readonly Dictionary<string, (double x, double y)> pulls = new();
    (double x, double y) PullUp(string id)
    {
        if (pulls.TryGetValue(id, out var had)) return had; var p = JobPlace(id); if (SpotOf(id) != null) for (double v = 0; v < 260; v += 6) { double x = p.x + Math.Cos(p.face) * v, y = p.y + Math.Sin(p.face) * v; if (feel.OnCars(x, y, -10)) return pulls[id] = (x, y); } return pulls[id] = (p.x, p.y);
    }
    /// a clear bit of footpath as near as can be to there, and the way that looks across the road
    (double x, double y, double face) Kerb(double x, double y)
    {
        double bd = 1e18; (double, double, double) best = (x, y, 0); Standing(); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) foreach (int i in traffic.By.At(x + a * 1000, y + b * 1000))
                { var n = traffic.ND[i]; if (n.Code > 3 || n.To.Length == 0 || Far(n.X, n.Y, x, y) > Math.Sqrt(bd) + 200) continue; var m = traffic.ND[n.To[0]]; double h = Math.Atan2(m.Y - n.Y, m.X - n.X); foreach (int s in new[] { -1, 1 }) foreach (double o in new[] { 13.0, 19, 27, 8, 5 }) { double X = n.X + Math.Sin(h) * s * (n.Hw + o), Y = n.Y - Math.Cos(h) * s * (n.Hw + o), d = (X - x) * (X - x) + (Y - y) * (Y - y) + (o < 9 ? 900 : 0) + (n.Code == 3 ? 90000 : 0); if (d >= bd || !Bare(X, Y, o < 9 ? 7.5 : 11) || feel.Wet(X, Y, 20) || feel.OnTar(X, Y, o < 9 ? 0 : 2) || feel.Under(X, Y, 0)) continue; bd = d; best = (X, Y, Math.Atan2(n.Y - Y, n.X - X)); } }
        if (bd > 1e17) { var n = traffic.ND[Near(x, y, 2)]; best = (n.X, n.Y, 0); } return best;
    }
    /// room for a car at the side of the road near there, facing the way that side of the road goes. least: no nearer than that
    (double x, double y, double a) KerbCar(double x, double y, double least = 0)
    {
        double bd = 1e18; (double, double, double) best = default; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) foreach (int i in traffic.By.At(x + a * 1000, y + b * 1000))
                { var n = traffic.ND[i]; if (n.Code > 2 || n.To.Length == 0) continue; var m = traffic.ND[n.To[0]]; double h = Math.Atan2(m.Y - n.Y, m.X - n.X); foreach (int s in new[] { -1, 1 }) { double o = Math.Max(10, n.Hw - 22), X = n.X + Math.Sin(h) * s * o, Y = n.Y - Math.Cos(h) * s * o, d = Far(X, Y, x, y); if (d < least || d >= bd || feel.Inside(X, Y, 24) || feel.Wet(X, Y, 25) || feel.Under(X, Y, 0) || !Bare(X, Y, 24) || Taken(X, Y)) continue; bd = d; best = (X, Y, s > 0 ? h : h + Math.PI); } }
        if (bd < 1e17) return best; var q = traffic.ND[Near(x, y, 2)]; return (q.X, q.Y, 0); bool Taken(double X, double Y) { foreach (var q in jcars) if (Far(q.C.Sim.X, q.C.Sim.Y, X, Y) < 95) return true; foreach (var p in parks) if (Far(p.Sim.X, p.Sim.Y, X, Y) < 95) return true; return mine != null && Far(mine.Sim.X, mine.Sim.Y, X, Y) < 95; }
    }
    /// whatever of the traffic is standing where a car is wanted goes somewhere else
    void Shift(Car c) { foreach (var d in drivers) if (d.C != c && Far(d.C.Sim.X, d.C.Sim.Y, c.Sim.X, c.Sim.Y) < 110) { int i = Ahead(c.Sim.X, c.Sim.Y, 2000); if (i >= 0) traffic.Put(d, i); } for (int k = 0; k < parks.Count; k++) { var p = parks[k]; if (p != c && OnKerb(p) && Far(p.Sim.X, p.Sim.Y, c.Sim.X, c.Sim.Y) < 110) Away(p, k); } }

    // ---------------------------------------------------------------- the ones with work to give
    void CastMake()
    {
        ShaderMaterial M(float r, float g, float b) { var m = new ShaderMaterial { Shader = world.Sh("plain") }; m.SetShaderParameter("col", new Vector4(r, g, b, 1)); m.SetShaderParameter("grain", 0f); return m; } hurlM = M(.42f, .27f, .12f); pistolM = M(.02f, .02f, .024f);
        ArrayMesh Join(params (Vector3 size, Vector3 at, float lean)[] l) { var st = new SurfaceTool(); foreach (var (z, at, lean) in l) { var b = new BoxMesh { Size = z }; st.AppendFrom(b, 0, new Transform3D(new Basis(Vector3.Back, lean), at)); GC.KeepAlive(b); } var o = st.Commit(); GC.KeepAlive(st); return o; }
        hurlMesh = Join((new(.75f, 7.6f, .6f), new(0, -.6f, 0), 0), (new(1.9f, 2.6f, .5f), new(.5f, 4.2f, 0), -.22f), (new(1.2f, .8f, .52f), new(.25f, 2.9f, 0), -.3f), (new(.95f, .5f, .8f), new(0, -4.3f, 0), 0)); pistolMesh = Join((new(4.6f, .95f, .72f), new(2, 1, 0), 0), (new(1, 2.4f, .7f), new(.2f, -.3f, 0), -.2f), (new(1.4f, .3f, .3f), new(1.4f, .1f, 0), 0));
        flashMesh = new SphereMesh { Radius = 1.2f, Height = 4.6f, RadialSegments = 8, Rings = 4 }; flashM = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1, .75f, .35f), BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        foreach (var (id, (_, _, at)) in People_) if (at != null) { var p = CastAt(id); var w = Stand(KindOf(id), p.x, p.y, p.face); w.Who = id; w.B.Size = Young(w) ? .87f : 1; givers[id] = w; }
        // (a few made ahead, so the first fight makes nothing new)
        foreach (int k in new[] { 4, 5, 8, 2, 5, 4 }) { var w = Stand(k, 1e7, 1e7, 0); actors.Add(w); Leave(w, true); } LouMake();
    }
    /// a bit to the side of the door, so as not to be in the way of it
    (double x, double y, double face) CastAt(string id) { if (id == "bridie" && !homeB) return JobPlace("start"); var p = JobPlace(id == "bridie" && homeB ? "bridie" : People_[id].at); foreach (double o in new[] { 26.0, -26, 40, -40, 0 }) { double x = p.x - Math.Sin(p.face) * o, y = p.y + Math.Cos(p.face) * o; if (o == 0 || Bare(x, y, id == "dermie" ? 6 : 9) && !feel.OnTar(x, y, 0) && !feel.Wet(x, y, 0)) return (x, y, p.face); } return p; }
    string Called(string id) => id != null && People_.TryGetValue(id, out var q) ? q.name : "They"; int KindOf(string id) => id != null && people.Named(id) is > 0 and var one ? one : id != null && People_.TryGetValue(id, out var q) ? q.kind : 4;
    bool homeB; void CastOn(double dt)
    {
        var h = Him(); if (homeB != Did("pension")) { homeB = !homeB; var b = givers["bridie"]; (b.StayX, b.StayY, b.StayFace) = CastAt("bridie"); b.X = 1e7; b.B.Root.Visible = false; }   // (she's at home once she has been brought there)
        foreach (var (id, w) in givers)
        {
            bool off = run != null && (run.Men.ContainsKey(id) || run.Aboard.Contains(id) || run.J.Who == id && (run.J.Id == "pension")); off |= id == Lou && (louGone > 0 || leaving.Exists(o => o.Who == Lou && o.In != null)); if (off) { if (w.B.Root.Visible) { w.B.Root.Visible = false; w.X = w.Y = 1e7; } continue; }
            if (!w.B.Root.Visible || w.X > 1e6) { if (Seen(w.StayX, w.StayY) && Far(w.StayX, w.StayY, h.x, h.y) < 900 && run != null) continue; Mended(w); w.B.Root.Visible = true; w.X = w.StayX; w.Y = w.StayY; w.Face = w.StayFace; w.Tv = 0; foreach (var o in leaving) if (o.Who == id && o.Mood == Mood.Calm) { w.X = o.X; w.Y = o.Y; w.Face = o.Face; Leave(o, true); break; } continue; }   // (the one from the job is the same one)
            if (w.Mood == Mood.Dead) { if (w.T > 20 && !Seen(w.X, w.Y)) w.X = 1e7; continue; } if (w.Mood != Mood.Calm) continue; double home = Far(w.X, w.Y, w.StayX, w.StayY); if (id == Lou) { if (home > 14 && !Seen(w.X, w.Y)) { w.X = w.StayX; w.Y = w.StayY; } continue; }   /* (nobody sees him walk) */ if (home > 14 && w.Tv <= 0) { if (!Seen(w.X, w.Y) && !Seen(w.StayX, w.StayY)) { w.X = w.StayX; w.Y = w.StayY; } else w.Go(w.StayX, w.StayY, 60); } if (w.Tv > 0) continue;
            double d = Far(w.X, w.Y, h.x, h.y); w.Face += CarSim.WrapA((d < 170 ? Math.Atan2(h.y - w.Y, h.x - w.X) : w.StayFace) - w.Face) * Math.Min(1, dt * 5);
        }
        LouOn(dt); CastSays();
    }
    void CastSays()
    {
        if (run != null || car != null || indoors != null || meRag != null) return; foreach (var (id, w) in givers)
        {
            double d = Far(w.X, w.Y, px, py); if (d < 46 && w.Mood == Mood.Calm && w.Tv <= 0 && w.B.Root.Visible) { var j = Has(id); string who = Called(id); if (j != null) Offer(j.Side ? $"Ask {who} about the wee job" : $"Talk to {who}", d, () => { if (stars > 0) Speak(who, Pick(Hunted_)); else AsFirst(() => Begin(j)); }); else Offer($"Talk to {who}", d + 10, () => Speak(who, Chat(id))); }
        }
    }
    readonly Dictionary<string, int> chatN = new(); string Chat(string id) { if (!Chats_.TryGetValue(id, out var l)) return "Aye."; int n = chatN.GetValueOrDefault(id); chatN[id] = n + 1; return l[n % l.Length]; }

    // ---------------------------------------------------------------- the ones a job makes
    /// the three teenagers in THE CARRY-OUT, the only ones there are: a bit smaller, and nothing can hurt them (shots go by them, and cars, digs, blasts and fire do nothing)
    static bool Young(Walker w) => w.Who is "caolan" or "fergal" or "oran" or "VEIL";   // (nor Veil (Veil.cs): a grown man, but there's only the one thing that's done to him)
    /// somebody for a job. who: a name out of People_ (JobList.cs), or null with a kind
    Walker Actor(string who, double x, double y, double face, int kind = -1)
    {
        if (kind < 0) kind = KindOf(who); Walker w = actors.Find(q => !q.B.Root.Visible && q.B.Kind == kind); if (w == null) { w = Stand(kind, x, y, face); actors.Add(w); } else Mended(w); w.B.Root.Visible = true; w.Stays = true; w.X = w.StayX = x; w.Y = w.StayY = y; w.Face = w.StayFace = face; w.Tv = 0; w.Got = false; w.Who = who; w.B.Size = Young(w) ? .87f : 1; w.Foe = null; w.Hard = false; w.In = IsIndoors(x, y) ? run?.Now?.In : null; w.Do = Inn.How.Stand; w.Pose = null; Push(ref w.X, ref w.Y, 6, true); if (run != null && who != null) run.Men[who] = w; return w;
    }
    Walker Actor(string who, string place, int n = -1) { if (run != null && run.Men.TryGetValue(who, out var had) && had.B.Root.Visible) return had; var p = JobPlace(place); if (n >= 0) { var q = JobSpot(place, n); return Actor(who, q.x, q.y, p.face + Math.PI); } return Actor(who, p.x - Math.Sin(p.face) * 22, p.y + Math.Cos(p.face) * 22, p.face); }
    /// one that's against him
    Walker Enemy(string name, int kind, string arm, double x, double y, double life = 58, double yield = 18)
    {
        var w = Actor(null, x, y, Math.Atan2(Him().y - y, Him().x - x), kind); w.Life = life; w.Wits = life * .75; w.Hard = true; var f = w.Foe = new Foe { Name = name, Arm = arm, Full = life, Yield = yield, Rest = Dice(.3, 1.6), Cd = Dice(.2, .8) }; w.Off = dice.Next(10);
        if (arm != "fists") { MeshInstance3D Held(Mesh m, Material a) { var o = new MeshInstance3D { Mesh = m, MaterialOverride = a, Visible = false, VisibilityRangeEnd = 110 }; w.B.Root.AddChild(o); return o; } if (arm == "hurl") f.Stick = Held(hurlMesh, hurlM); else { f.Gun = Held(pistolMesh, pistolM); if (arm == "shotgun") f.Gun.Scale = new Vector3(2, 1, 1); f.Flash = Held(flashMesh, flashM); f.Flash.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } } run.Foes.Add(w); return w;
    }
    /// not wanted any more. Gone at once if now, else when nobody's looking
    void Leave(Walker w, bool now = false) { if (w.Foe is { } f) { f.Out = true; f.Stick?.QueueFree(); f.Gun?.QueueFree(); f.Flash?.QueueFree(); f.Stick = f.Gun = f.Flash = null; w.Foe = null; } if (!now && w.B.Root.Visible && Seen(w.X, w.Y) && !(run != null && w.Tv > 0 && car != null && Far(w.X, w.Y, car.Sim.X, car.Sim.Y) < 60)) { if (!leaving.Contains(w)) leaving.Add(w); return; } leaving.Remove(w); w.Who = null; w.In = null; w.Pose = null; Mended(w); w.B.Root.Visible = false; w.Tv = 0; w.X = w.Y = 1e7; }
    readonly List<Walker> leaving = new();
    /// one frame of somebody on an errand, called among the folk. False if he has nowhere to go
    bool Errand(Walker w, double dt)
    {
        if (w.Tv <= 0 || !w.Stays) return false; w.Tt += dt; double d = Far(w.X, w.Y, w.Tx, w.Ty); if (d < 9 || w.Tt > 90) { w.Tv = 0; w.Got = true; return false; } Run(w, d < 22 ? Math.Atan2(w.Ty - w.Y, w.Tx - w.X) : Way(w.Legs, w.X, w.Y, w.Tx, w.Ty, 6, dt), Math.Min(w.Tv, 20 + d * 3), dt); return true;
    }

    // ---------------------------------------------------------------- the ones that fight
    static readonly string[] Enough = { "I'm away home!", "That's ENOUGH! I've a bad back!", "Not the FACE, I've a weddin' on Saturday!", "I was only here for the money!", "Tell me mammy I was brave!", "I resign! D'ye hear me? I RESIGN!" }, Come = { "Here he is! Get HIM!", "Ye're for it now, granda!", "Is that it? Is that ALL they sent?", "Mind his hip, lads! ...No, HIT his hip!" };
    double foeSayT = -99;
    void FoesOn(double dt)
    {
        for (int i = leaving.Count - 1; i >= 0; i--) { var w = leaving[i]; if (!w.B.Root.Visible) { Leave(w, true); continue; } if (w.In != null) { if (indoors != w.In) Leave(w, true); else if (w.Who == Lou) { if (!Seen(w.X, w.Y)) Leave(w, true); } else if (w.Mood == Mood.Calm) w.Mood = Mood.Flee; continue; } if (w.Mood == Mood.Calm && w.Tv <= 0 && !w.Got) { var n = traffic.ND[Road(w.X, w.Y) is var q && q >= 0 ? traffic.ND[q].To[0] : 0]; w.Go(n.X + Dice(-300, 300), n.Y + Dice(-300, 300), 48); } if (!Seen(w.X, w.Y) || w.X > 1e6) Leave(w); }
        if (run == null) return; foreach (var w in run.Foes)
        {
            var f = w.Foe; if (f == null || f.Out) continue; if (w.Mood == Mood.Dead || w.Life <= f.Yield) { f.Out = true; if (f.Stick != null) f.Stick.Visible = false; if (f.Gun != null) f.Gun.Visible = f.Flash.Visible = false; if (w.Mood != Mood.Dead) { if (w.Rag == null) { w.Mood = Mood.Flee; w.T = 25; } w.Hard = false; w.FromX = px; w.FromY = py; if (t - foeSayT > 5) { foeSayT = t; Speak(f.Name, Pick(Enough)); } } continue; }
            if (w.Mood is Mood.Calm or Mood.Flee) { w.Mood = Mood.Fight; w.T = 99; w.FromX = px; w.FromY = py; } if (w.Mood != Mood.Fight && f.Stick != null) f.Stick.Visible = false; if (w.Mood != Mood.Fight && f.Gun != null) f.Gun.Visible = f.Flash.Visible = false; if (f.Boss && run != null) { run.Bar = Math.Max(0, w.Life / f.Full); run.BarName = f.Name.ToUpperInvariant(); run.BarGood = false; }
        }
    }
    int Aiming() { int n = 0; if (run != null) foreach (var w in run.Foes) if (w.Foe is { Aim: > 0, Out: false } && w.Mood == Mood.Fight) n++; return n; }
    /// one frame of one of them: at him with whatever he has, or at what he came to break
    void FoeOn(Walker w, double dt)
    {
        var f = w.Foe; w.Legs.Kerb = false; if (w.In != null ? indoors != w.In : inRoom != null && !f.Goal) { w.Speed = 0; return; } var h = HimFor(w); double dx = h.x - w.X, dy = h.y - w.Y, d = Math.Sqrt(dx * dx + dy * dy), x0 = w.X, y0 = w.Y, to = Math.Atan2(dy, dx); f.Swing += dt; f.Cd -= dt; f.Lit -= dt; f.LookT -= dt; bool gun = f.Gun != null, up = false; double long_ = f.Arm == "shotgun" ? 170 : 380;
        void Still(double a) { if (Over(ref w.Over, ref w.X, ref w.Y, w.B, dt)) return; w.Speed *= Math.Max(0, 1 - dt * 9); w.Face += CarSim.WrapA(a - w.Face) * Math.Min(1, dt * 9); w.X += Math.Cos(w.Face) * w.Speed * dt; w.Y += Math.Sin(w.Face) * w.Speed * dt; Push(ref w.X, ref w.Y, 6, true); }
        void Go(double x, double y, double v) => Run(w, Far(x, y, w.X, w.Y) < 26 ? Math.Atan2(y - w.Y, x - w.X) : Way(w.Legs, w.X, w.Y, x, y, 6, dt), w.Hit > 0 ? v * .2 : v, dt);
        double reach = d; if (car != null) { var c = car.Sim; double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle), lx = Math.Max(0, Math.Abs(dx * ca + dy * sa) - c.Len / 2), ly = Math.Max(0, Math.Abs(-dx * sa + dy * ca) - c.Wid / 2); reach = Math.Sqrt(lx * lx + ly * ly); }
        if (liftT >= 0 || MeDown || veilT > .3) Still(to);
        else if (f.Goal && d > 130) { double e = Far(w.X, w.Y, f.Gx, f.Gy); if (e > 26 + w.Off * 3) Go(f.Gx, f.Gy, 88); else { Still(Math.Atan2(f.Gy - w.Y, f.Gx - w.X)); if (f.Swing > 1.2) { f.Swing = 0; w.Struck = true; Blow(w.X, w.Y, false); f.Hit?.Invoke(); } } }
        else if (gun)
        {
            if (f.LookT < 0) { f.LookT = .25 + w.Off * .01; f.Clear = d < long_ + 130 && Open(w.X, w.Y, h.x, h.y, true); }
            if (f.Aim > 0) { up = true; Still(to); if (f.Cd <= 0 && w.Hit <= 0) { f.Lit = .05; f.Cd = f.Arm == "shotgun" ? 1.5 : Dice(.5, .8); GunShot(w, d, h.v); if (--f.Shots <= 0) { f.Aim = 0; f.Rest = Dice(1.4, 2.8); } } if (!f.Clear) f.Aim = 0; }
            else if (!f.Clear || d > long_) Go(h.x, h.y, 92); else { up = true; f.Rest -= dt; if (d < 90) Run(w, Away(w, dt), 60, dt); else Still(to); if (f.Rest <= 0 && w.Hit <= 0) { if (Aiming() < 2) { f.Aim = 1; f.Shots = f.Arm == "shotgun" ? 1 : 2 + dice.Next(2); f.Cd = .7; } else f.Rest = .4; } }
        }
        else
        {
            if (run != null) foreach (var o in run.Foes) if (o != w && o.Rag == null && Math.Abs(o.X - w.X) < 13 && Math.Abs(o.Y - w.Y) < 13) { double ex = w.X - o.X, ey = w.Y - o.Y, e = Math.Max(.1, Math.Sqrt(ex * ex + ey * ey)); if (e < 13) { w.X += ex / e * 34 * dt; w.Y += ey / e * 34 * dt; } }
            double far = f.Arm == "hurl" ? 21 : 17; if (reach > far) Go(h.x, h.y, reach > 60 ? 98 : 48); else Still(to); if (reach < far + 4 && f.Swing > (f.Boss ? 1 : 1.2) + w.Off * .06 && w.Hit <= 0 && meRag == null) { f.Swing = 0; w.Struck = false; Whoosh(w.X, w.Y); }
        }
        if (w.Rag != null) return; double g = feel.Ground(w.X, w.Y); w.B.Show(w.X, w.Y, g, w.Face, Math.Min(w.Speed, dt > 0 ? Far(w.X, w.Y, x0, y0) / dt + 8 : w.Speed), dt);
        if (f.Swing > .14 && !w.Struck) { w.Struck = true; if (reach < 25 && meRag == null && liftT < 0 && (w.In != null || inRoom == null)) { double n = (f.Arm == "hurl" ? 7 : 3.5) + dice.NextDouble() * 4; if (f.Boss) n *= 1.35; if (car == null) Hurt(n, new Vector3((float)(dx / Math.Max(1, d)), 0, (float)(dy / Math.Max(1, d))), 55); else { At("bump", car.Sim.X, car.Sim.Y, .6f, 1.4f); life = Math.Max(6, life - n * .4); hurtT = t; } } }
        if (gun && !up) { f.Gun.Visible = f.Flash.Visible = false; return; } var m = w.B.Take(); if (up)
        {
            var top = (Rag.Joint(m, Rag.ArL, Rag.SL) + Rag.Joint(m, Rag.ArR, Rag.SR)) / 2; var way = new Vector3((float)dx, (float)(feel.Ground(h.x, h.y) + 17 - g) - top.Y, (float)dy).Normalized(); var r = way.Cross(Vector3.Up).Normalized(); var n = r.Cross(way); var at = top + way * 7.2f + r * 1.2f; Rag.Reach(m, true, at - way * .6f, Vector3.Down + r * .8f); Rag.Reach(m, false, at + way * (f.Arm == "shotgun" ? 4f : .2f) - n * .8f, Vector3.Down - r * .5f); Rag.Fist(m, true, .85f); Rag.Fist(m, false, .8f);
            float k = f.Arm == "shotgun" ? 2.1f : 1; f.Gun.Transform = new Transform3D(new Basis(way * k, n, r), at); f.Gun.Visible = true; f.Flash.Transform = new Transform3D(new Basis(n, way, -r), at + way * (5.5f * k + 1) + n); f.Flash.Visible = f.Lit > 0;
        }
        else { double u = f.Swing < .34 ? f.Swing / .34 : 1; Boxing(m, w.Face, u, f.Stick != null || (int)(t * 1.1) % 2 == 0, 0); if (f.Stick != null) { var a = Rag.Joint(m, Rag.FoR, Rag.WR); var q = new Vector3((float)Math.Cos(w.Face), 0, (float)Math.Sin(w.Face)); var y = (u < 1 ? q + Vector3.Up * (float)(1.5 - 2.6 * u) : q * .5f + Vector3.Up).Normalized(); var z = new Vector3(-q.Z, 0, q.X); f.Stick.Transform = new Transform3D(new Basis(y.Cross(z).Normalized(), y, z), a + y * 3.6f); f.Stick.Visible = true; } }
        w.B.Lay(m, w.X, g + w.B.Up, w.Y);
    }

    // ---------------------------------------------------------------- cars
    /// a car for the job, or the one it has already. By the side of the road near there. who: at the wheel, or null
    JobCar JobMotor(string id, string kind, (double x, double y) near, string name = "the car", string who = null, uint paint = 0, double least = 60)
    {
        if (run.Cars.TryGetValue(id, out var had)) return had; var c = kinds[kind].Make(root, feel, paint != 0 && kind == "micra" ? new Color((paint << 8) | 255).SrgbToLinear() : null); var k = KerbCar(near.x, near.y, least); var q = new JobCar { C = c, Name = name, Who = who, Mind = new Cop { C = c }, Label = name.ToUpperInvariant() }; jcars.Add(q); run.Cars[id] = q; SetCar(c, k.x, k.y, k.a); Add(c); Shift(c); if (who != null) PutIn(c, KindOf(who)); return q;
    }
    /// he's to drive it by road through all of these. False if there is no way
    bool Sent(JobCar q, params (double x, double y)[] by) { var all = new List<int>(); int from = Road(q.C.Sim.X, q.C.Sim.Y); var l = new List<int>(); foreach (var p in by) { int to = Road(p.x, p.y); if (from == to) continue; if (!Seek(from, to, l, 60000)) return false; if (all.Count > 0) l.RemoveAt(0); all.AddRange(l); from = to; } q.Way = all; q.At = 0; q.There = false; q.ST = 0; if (all.Count < 2) return false; q.D = new Traffic.Driver { C = q.C, V0 = q.Quick, Way = new List<int>(all) }; return true; }
    /// turned to face along the way he's to go, on the right side of the road
    void Line(JobCar q, double back = 0, double across = 0) { var a = traffic.ND[q.Way[0]]; var b = traffic.ND[q.Way[1]]; double h = Math.Atan2(b.Y - a.Y, b.X - a.X), o = across == 0 ? Traffic.Lane(a.Hw) : across; SetCar(q.C, a.X - Math.Cos(h) * back + Math.Sin(h) * o, a.Y - Math.Sin(h) * back - Math.Cos(h) * o, h); Shift(q.C); }
    /// what the ones in the jobs' cars do with the pedals (GardaCar.cs asks, for any car with nobody of its own in it)
    Pedals JobDrive(JobCar q, double dt)
    {
        var c = q.C.Sim; if (q.Loose || q.Mode == Drive.Parked || Burnt(q.C) || veilT > .4) return Whoa(c); if (q.Mind.Back > 0 && q.Mode != Drive.Dander) { q.Mind.Back -= dt; return new Pedals { Down = true, DownAmt = 1, Steer = q.Mind.BackS }; }
        if (q.Mode == Drive.Hunt)
        {
            var h = Him(); double d = Far(c.X, c.Y, h.x, h.y); if (MeDown || car == null && d < 120) return Whoa(c); q.Mind.RoadT -= dt; if ((q.Mind.OutT -= dt) <= 0) { q.Mind.OutT = .25; q.Mind.Straight = d < 80 || d < 520 && Open(c.X, c.Y, h.x, h.y, true, 14) && !feel.LowBetween(c.X, c.Y, h.x, h.y, 14, !feel.OnTar(h.x, h.y, 2)); }
            if (q.Mind.Straight && q.Mind.RoadT <= 0) { double lead = Math.Clamp(d / 550, 0, .5), to = Math.Atan2(h.y + h.vy * lead - c.Y, h.x + h.vx * lead - c.X), df = CarSim.WrapA(Clearest(c, to, d) - c.Angle), v = Math.Min(q.Quick, Math.Max(150, h.v + 60 + d * .3)); if (h.v < 40 && d < 110) v = 0; if (Math.Abs(df) > 1) v = Math.Min(v, 140); return Going(q.Mind, c, df * 2.6, v, 12, dt); }
            var (s1, v1) = ByRoad(q.Mind, c, h.x, h.y, q.Quick * 1.1, dt); return Going(q.Mind, c, s1, v1, 30, dt);
        }
        if (q.Way == null || q.There) return Whoa(c); var end = traffic.ND[q.Way[^1]]; if (Far(c.X, c.Y, end.X, end.Y) < 170) { q.There = true; return Whoa(c); }
        if (q.Mode == Drive.Dander) { if (q.D.Way.Count < 2) { q.There = true; return Whoa(c); } return traffic.Drive(q.D, dt, sims, bodies); }
        while (q.At < q.Way.Count - 1 && Far(traffic.ND[q.Way[q.At]].X, traffic.ND[q.Way[q.At]].Y, c.X, c.Y) < 1100) q.At++; var n = traffic.ND[q.Way[q.At]]; var (st, sp) = ByRoad(q.Mind, c, n.X, n.Y, q.V, dt); return Going(q.Mind, c, st, sp, 20, dt);
    }
    void JobCarsOn(double dt)
    {
        CullLoose(false); foreach (var q in jcars)
        {
            var c = q.C.Sim; if (q.Loose) continue; double ax = c.Vx - q.Vx, ay = c.Vy - q.Vy, dv = Math.Sqrt(ax * ax + ay * ay); q.Vx = c.Vx; q.Vy = c.Vy; if (q.Skip > 0) { q.Skip--; dv = 0; }
            // a knock: more of a change in one frame than any engine or brake could make
            if (dv > 55 && t - q.Last > .12) { q.Last = t; q.Bumped = dv; bool him = q.C == car, his = car != null && Far(c.X, c.Y, car.Sim.X, car.Sim.Y) < 95; if (run?.Frail == q) { if (args.ContainsKey("slow")) { string by = "a wall"; double bd = 130; foreach (var o in cars) if (o.Sim != c && Far(o.Sim.X, o.Sim.Y, c.X, c.Y) < bd) { bd = Far(o.Sim.X, o.Sim.Y, c.X, c.Y); by = $"{o.Kind.Name} wid {o.Sim.Wid:0} at {o.Sim.Speed:0}"; } GD.Print($"    knocked {dv:0} at {c.Speed:0}, by {by}, {c.X:0},{c.Y:0}"); } run.V += Math.Clamp((dv - 60) / 700, .02, .6); At("bump", c.X, c.Y, .5f, 1.6f); } if (him) q.Hp -= Math.Max(0, dv - 90) * .035; else if (his) q.Hp -= Math.Clamp((dv - 35) * .13, 2, 30); if (him && q.Hp <= 0 && run != null) { Fail($"Ye've wrecked {q.Name}"); return; } }
            // stuck, and nobody looking (or stuck for far too long): put on a bit along the road
            if (q.Mode is Drive.Dander or Drive.Dash && !q.There && veilT <= 0 && q.Way != null) { q.ST += dt; if (q.ST > 3) { q.Still = Far(c.X, c.Y, q.SX, q.SY) < 60 ? q.Still + q.ST : 0; q.ST = 0; q.SX = c.X; q.SY = c.Y; if (q.Still >= 12 || q.Still >= 6 && !Seen(c.X, c.Y)) { q.Still = 0; int b = 0; double bd = 1e18; for (int i = 0; i < q.Way.Count; i++) { var n = traffic.ND[q.Way[i]]; double d = Far(n.X, n.Y, c.X, c.Y); if (d < bd) { bd = d; b = i; } } b = Math.Min(b + 2, q.Way.Count - 2); var l = q.Way; q.Way = l.GetRange(b, l.Count - b); q.D.Way = new List<int>(q.Way); q.D.Jam = q.D.Stuck = q.D.Back = 0; q.D.To = -1; q.At = 0; Line(q); q.Mind.Way.Clear(); q.Mind.WayT = 0; putOn++; } } }
            if (feel.Wet(c.X, c.Y, -10) && q.C != car) { int i = Road(c.X, c.Y); if (i >= 0) { var n = traffic.ND[i]; SetCar(q.C, n.X, n.Y, c.Angle); } }
        }
    }
    int putOn;
    /// the job's over: its people walk off and its cars stand where they are till he's away, and then they're gone
    void LooseAll() { if (run is { } r) { foreach (var w in r.Men.Values) Leave(w); foreach (var w in r.Foes) Leave(w); } foreach (var w in actors) if (w.B.Root.Visible && !leaving.Contains(w)) Leave(w); foreach (var q in jcars) q.Loose = true; }
    void CullLoose(bool now) { for (int i = jcars.Count - 1; i >= 0; i--) { var q = jcars[i]; if (!q.Loose || q.C == car) continue; var h = Him(); double d = Far(q.C.Sim.X, q.C.Sim.Y, h.x, h.y); if (!now && (d < 700 || Seen(q.C.Sim.X, q.C.Sim.Y) && d < 2600)) continue; jcars.RemoveAt(i); Clear(q.C, true); Mend(q.C); reek.Clean(q.C); drivers.RemoveAll(v => v.C == q.C); cars.Remove(q.C); sims.Remove(q.C.Sim); q.C.Root.QueueFree(); } }
}
