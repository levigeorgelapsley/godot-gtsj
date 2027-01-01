using Godot;
using System;
using System.Collections.Generic;

/// The people in the cars. Every car has a list of who is in it (Car.In), wherever it is; those near enough to be made out through the glass are given one of a pool of bodies, sat down by a row of the picture the walks are in (SeatPose.cs), and the car carries them.
/// Who is at the wheel follows from what the rest of the game says: him, a driver in the traffic, or a crew of guards. SeatsOut.cs is what happens when they are dragged, shot, frightened or knocked out of it.
/// Tests: --seats plays it all through and says how it went. --seatpic=SORT,TURN,UP,FAR[,ROW] is a picture of one from close by (add --shot). --noseats: nobody in any of them, to time it without
public class Rider
{
    public int Kind, Seat; public double Life = 100, Off; /// put there by a job (or he is Dezzie himself): not thrown out, frightened or hurt
    public bool Put, Me, Dead; /// player 2, or sat in there by him
    public readonly bool Two = Piece.Two; public Main.InSeat At; public float Look, LookTo, Phase; public double LookT; public List<(Vector3 at, float to)> Wounds;
}
public partial class Car
{
    public readonly List<Rider> In = new(); /// a job's own car: never tidied away
    public bool Kept; /// on fire: they are out of it, and won't be back
    public bool Ablaze; /// his driver, while he isn't at the wheel but may be again
    public Traffic.Driver Held; /// goes up when it gets other people, so whoever was in it before knows it isn't his any more
    public int Crew; internal Traffic.Driver Has; internal double WasX = 1e9, WasY, WasVx, WasVy, Stun, FastT = -9, V0, Drift, Lone, Honk, SlowT, Cross = -9; internal bool HadOne;
    public Rider SeatOf(int i) { foreach (var r in In) if (r.Seat == i) return r; return null; }
    public Rider Driver => SeatOf(0) is { Dead: false } r ? r : null;
}
public partial class Main
{
    // where the middle of his hips goes, and how big he can be under that roof. The seats: the driver's, the one beside it, two behind
    record struct Place3(Vector3 Hip, Vector3 Side, Vector3 Back, float Size, float BackSize, int Seats, int Shown);
    static readonly Dictionary<string, Place3> Seating = new()
    {
        ["polo"] = new(new(-3.4f, 13.8f, 6.2f), new(-3.8f, 13.8f, -6.2f), new(-16.2f, 13.4f, 5.6f), .80f, .74f, 4, 4), ["micra"] = new(new(-2.8f, 14.2f, 5.8f), new(-3.1f, 14.2f, -5.8f), new(-13.6f, 14, 5.2f), .82f, .76f, 4, 4),
        ["subaru"] = new(new(-2.4f, 12.1f, 6.1f), new(-2.8f, 12.1f, -6.1f), new(-13.4f, 11.8f, 5.4f), .75f, .70f, 4, 4), ["van"] = new(new(.8f, 16.6f, 6.1f), new(.6f, 17, -6.0f), new(-20, 15, 5), .92f, .9f, 4, 2), ["tractor"] = new(new(-16, 29.2f, 0), default, default, .80f, 0, 1, 1)
    };
    static Place3 Room(Car c) { if (Seating.TryGetValue(c.Kind.Name, out var p)) return p; if (Showroom.Of(c.Kind.Name) is { } f) return Seating[c.Kind.Name] = new(f.Hip, f.Side, f.Back, f.Size, f.BackSize, f.Seats, f.Shown); return Seating["polo"]; } static (Vector3 at, float size) Chair(Car c, int seat) { var p = Room(c); return seat switch { 0 => (p.Hip, p.Size), 1 => (p.Side, p.Size), 2 => (p.Back, p.BackSize), _ => (new Vector3(p.Back.X, p.Back.Y, -p.Back.Z), p.BackSize) }; }

    public class InSeat { public Node3D At = new(); internal People.Body B; internal MeshInstance3D Wheel; internal Rider Of; internal Car In; internal uint Lay = 1; }
    readonly List<InSeat> satAll = new(); readonly Stack<InSeat> satFree = new(); const float SatFar = 118; readonly Random seatDice = new(77); readonly Dictionary<string, int> kindNo = new(); Mesh wheelMesh; ShaderMaterial wheelMat; int seatI, seatFrame;
    int NamedKind(string n) => kindNo.GetValueOrDefault(n, 1);
    InSeat NewSat() { var s = new InSeat { B = people.Make(null, 1, 0) }; s.At.AddChild(s.B.Root); s.Wheel = new MeshInstance3D { Mesh = wheelMesh, MaterialOverride = wheelMat, Position = People.Hub, Basis = People.Tilt, VisibilityRangeEnd = 45, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; s.At.AddChild(s.Wheel); s.B.InCar(SatFar); satAll.Add(s); return s; }

    void SeatsMake()
    {
        for (int i = people.All - 1; i >= 0; i--) kindNo[people.NameOf(i)] = i;
        wheelMat = new ShaderMaterial { Shader = world.Sh("plain") }; wheelMat.SetShaderParameter("col", new Vector4(.02f, .02f, .022f, 1)); wheelMat.SetShaderParameter("grain", 0f); var st = new SurfaceTool(); void Part(Mesh m, Vector3 at, Vector3 turn = default) => st.AppendFrom(m, 0, new Transform3D(Basis.FromEuler(turn), at)); float R = People.Rim;
        Part(new TorusMesh { InnerRadius = R - .28f, OuterRadius = R + .28f, Rings = 26, RingSegments = 7 }, default); Part(new CylinderMesh { TopRadius = .9f, BottomRadius = 1.1f, Height = .7f, RadialSegments = 10, Rings = 1 }, default); foreach (float a in new[] { 1.45f, -1.45f, Mathf.Pi }) Part(new BoxMesh { Size = new(R, .25f, .7f) }, new(MathF.Cos(a) * R / 2, -.1f, MathF.Sin(a) * R / 2), new(0, -a, 0)); Part(new CylinderMesh { TopRadius = .5f, BottomRadius = .5f, Height = 5, RadialSegments = 7, Rings = 1 }, new(0, -2.8f, 0)); wheelMesh = st.Commit();
        for (int i = 0; i < 26; i++) satFree.Push(NewSat()); for (int i = 0; i < MostExes; i++) NewEx(); SeatsPicMake(); CarLit += OnFire; CarBlown += c => Blown(c, wrecks.TryGetValue(c, out var k) && k.His);
    }
    public override void _Notification(int what) { if (what == NotificationWMWindowFocusOut || what == NotificationApplicationFocusOut) rmb = false; if (what == NotificationPredelete) foreach (var s in satAll) if (GodotObject.IsInstanceValid(s.At) && s.At.GetParent() == null) s.At.Free(); if (what == NotificationPredelete) foreach (var c in cabins.Values) if (GodotObject.IsInstanceValid(c) && c.GetParent() == null) c.Free(); }

    // ---------------------------------------------------------------- who is in which
    static readonly string[] AnyDriver = { "man", "woman", "granny", "man", "woman", "lad", "farmer", "man", "priest", "woman" }, VanDriver = { "man", "lad", "man", "woman", "farmer" }, AnyPassenger = { "woman", "granny", "man", "lad", "woman", "farmer", "man" };
    int Other(string[] l, double x, double y) { string n = l[seatDice.Next(l.Length)]; int k = Local(x, y, seatDice, s => s == n); return k > 0 ? k : NamedKind(n); }
    Rider Seat(Car c, int seat, int kind) { var r = new Rider { Kind = kind, Seat = seat, Off = seatDice.NextDouble(), Phase = (float)seatDice.NextDouble() }; c.In.Add(r); return r; }
    void Leave(Car c, Rider r) { c.In.Remove(r); Unsit(r); }
    void Clear(Car c, bool all = false) { for (int i = c.In.Count - 1; i >= 0; i--) if (all || !c.In[i].Put) Leave(c, c.In[i]); }
    /// new people in a car out of the traffic
    void Fresh(Car c, Traffic.Driver d)
    {
        Clear(c); c.Crew++; c.Held = null; c.Ablaze = false; c.Stun = 0; c.Lone = 0; c.SlowT = 0; if (c.FastT > -1) { c.FastT = -9; if (d != null) d.V0 = c.V0; } string n = c.Kind.Name; if (c.SeatOf(0) == null) Seat(c, 0, n == "tractor" ? NamedKind("farmer") : Other(n == "van" ? VanDriver : AnyDriver, c.Sim.X, c.Sim.Y)); int room = Room(c).Shown; if (room < 2 || seatDice.NextDouble() > (n == "van" ? .35 : .45)) return;
        double q = seatDice.NextDouble(); int more = q < .66 ? 1 : q < .88 ? 2 : 3; for (int i = 1; i <= more && i < room; i++) if (c.SeatOf(i) == null) Seat(c, i, Other(AnyPassenger, c.Sim.X, c.Sim.Y));
    }
    /// somebody gets into a car as a passenger (kind: which of the people), and out again. False if there is no room. In a car that is neither his nor anybody's (a job's own), the first of them drives it
    bool PutIn(Car c, int kind) { if (c == null) return false; int n = Room(c).Seats; for (int i = c != car && c != mine && c.Has == null && c.Held == null && CopOf(c) == null ? 0 : 1; i < n; i++) if (c.SeatOf(i) == null) { Seat(c, i, kind).Put = true; At("bump", c.Sim.X, c.Sim.Y, .35f, 1.4f); return true; } return false; }
    void TakeOut(Car c, int kind) { if (c == null) return; for (int i = c.In.Count - 1; i >= 0; i--) if (c.In[i].Put && c.In[i].Kind == kind) { Leave(c, c.In[i]); At("bump", c.Sim.X, c.Sim.Y, .35f, 1.4f); return; } }
    int Aboard(Car c) { int n = 0; foreach (var r in c.In) if (!r.Dead && !r.Put && !r.Me) n++; return n; }

    // what the rest of the game says is so, put into the seats
    void Whose(Car c, Cop q, double dt)
    {
        if (JackAt(c) is { Step: not Go.Out }) { c.WasX = c.Sim.X; c.WasY = c.Sim.Y; c.HadOne = true; return; }   // (he's at it: Jack.cs says who's in it)
        var s = c.Sim; bool moved = Math.Abs(s.X - c.WasX) + Math.Abs(s.Y - c.WasY) > 420; c.WasX = s.X; c.WasY = s.Y;
        if (AtWheel(c)) { var me = c.SeatOf(0); if (me is not { Me: true }) { if (me != null) Leave(c, me); Seat(c, 0, 0).Me = true; } for (int i = c.In.Count - 1; i >= 0; i--) { var r = c.In[i]; if (r.Me || r.Put) continue; if (r.Dead) Tip(c, r); else Leave(c, r); } c.Held = null; c.Stun = 0; return; }
        if (c.SeatOf(0) is { Me: true } was) Leave(c, was);
        if (q != null)
        {
            if (moved || q.Do == Beat.Off) { Clear(c, true); c.Ablaze = false; } int want = q.Do is Beat.Taken or Beat.Off ? 0 : q.In, n = Aboard(c); while (n > want) { Rider last = null; foreach (var r in c.In) if (!r.Dead && !r.Put && (last == null || r.Seat > last.Seat)) last = r; Leave(c, last); n--; }
            while (n < want) { int i = 0; while (i < 3 && c.SeatOf(i) is { Dead: false }) i++; if (c.SeatOf(i) is { } dead) { Leave(c, dead); Tip(c, dead); } Seat(c, i, q.F == psni ? people.Psni : gardaKind); n++; }   // (one of them got in where the other was shot: he's left on the road)
        }
        else if (c.Has != null) { if (c.Driver == null || moved && c.HadOne) { Fresh(c, c.Has); c.HadOne = true; c.WasVx = s.Vx; c.WasVy = s.Vy; } }
        c.HadOne = true;
    }

    // ---------------------------------------------------------------- shown
    void Unsit(Rider r) { if (r.At == null) return; var s = r.At; r.At = null; s.Of = null; s.In = null; s.At.GetParent()?.RemoveChild(s.At); if (r.Wounds != null) s.B.Mend(); satFree.Push(s); }
    void Sit(Car c, Rider r)
    {
        var s = satFree.Count > 0 ? satFree.Pop() : NewSat(); r.At = s; s.Of = r; s.In = c; s.B.Become(r.Kind); if (r.Kind == 0 || s.B.Wine) s.B.Jumper(r.Kind == 0 && r.Two); s.B.InCar(r.Me ? 400 : SatNow, glassK); var (at, size) = Chair(c, r.Seat); s.At.Transform = new Transform3D(Basis.FromScale(Vector3.One * size), at); s.Wheel.Visible = r.Seat == 0; c.Body.AddChild(s.At); if (r.Wounds != null) foreach (var (w, to) in r.Wounds) s.B.Wound(w, to); Posed(c, r, 0);
    }
    void Posed(Car c, Rider r, double dt)
    {
        var b = r.At.B; if (r.Wounds != null) b.Bleed((float)dt); if (seatPicRow >= 0 && r.Seat == 0) { b.Sit(seatPicRow, 1, 0, seatPicRow, 0); return; }
        if (r.Dead) { b.Sit(r.Seat == 0 ? People.SlumpD : People.SlumpP, 1, 0, People.SlumpP, 0); return; }
        // a look about now and then
        if ((r.LookT -= dt) < 0) { r.LookT = 1.2 + seatDice.NextDouble() * (r.LookTo == 0 ? 6 : 1.4); r.LookTo = r.LookTo != 0 || seatDice.NextDouble() < .35 ? 0 : seatDice.Next(2) * 2 - 1; } r.Look = Mathf.MoveToward(r.Look, r.LookTo, (float)dt * 2.6f); bool scared = c.FastT > t || c.Stun > 0;
        if (r.Seat == 0)
        {
            float st = (float)Math.Clamp(c.Sim.Steer, -1, 1), u = .4f * (st + 1); r.Phase += (u - r.Phase) * (float)Math.Min(1, dt * 9); float k = Mathf.SmoothStep(0, 1, Math.Abs(r.Look)) * (1 - Math.Abs(st)); int to = r.Look < 0 ? People.LookR : People.LookL; if (c.Cross > t && c.Stun <= 0) { to = People.Fist; k = (float)Math.Min(1, (c.Cross - t) * 4) * (.8f + .2f * MathF.Sin((float)t * 17)); } if (c.Stun > 0) { to = People.SlumpD; k = (float)Math.Min(1, c.Stun * 1.2); } b.Sit(People.AtWheel, 5, Math.Clamp(r.Phase, 0, .7999f), to, k * (c.Stun > 0 ? .8f : 1)); r.At.Wheel.Basis = People.Tilt * new Basis(Vector3.Up, -(r.Phase / .4f - 1) * 1.05f);
        }
        else { double w = (t * .035 + r.Off * 4) % 4; int a = (int)w; float f = Mathf.SmoothStep(0, 1, Mathf.Clamp((float)(w - a - .93) / .07f, 0, 1)); if (scared && !r.Put) b.Sit(People.Duck, 1, 0, People.Duck, 0); else b.Sit(People.Ride + a, 1, 0, People.Ride + (a + 1) % 4, f); }
    }
    void SeatsOn(double dt)
    {
        if (!ready || args.ContainsKey("noseats")) return; seatFrame++; var eye = cam.GlobalPosition * U; double far = SatNow * U, far2 = far * far, eye2 = (double)SatFar * U * SatFar * U * 1.1; foreach (var c in cars) c.Has = null; foreach (var d in drivers) d.C.Has = d;
        for (int i = 0; i < cars.Count; i++)
        {
            var c = cars[i]; Whose(c, CopOf(c), dt); Knocks(c, dt); double dx = c.Sim.X - eye.X, dy = c.Sim.Y - eye.Z, d2 = dx * dx + dy * dy; bool near = c.Root.Visible && d2 < (AtWheel(c) ? 1e9 : c.In.Count > 0 && c.In[0].At != null ? far2 * 1.05 : far2) && (AtWheel(c) || d2 < eye2 || InGlass(c.Sim.X, c.Sim.Y)); int shown = Room(c).Shown;
            foreach (var r in c.In) { bool eyes = r.Me && (c == pal?.Car ? pal.First : first && c == car), on = near && r.Seat < shown && !(eyes && pal == null); if (on != (r.At != null)) { if (on) Sit(c, r); else Unsit(r); } if (on) { uint lay = !eyes ? 1 : c == pal.Car ? 1u << 10 : 1u << 11; if (r.At.Lay != lay) Layered(r.At.At, r.At.Lay = lay); }   /* (out of his own sight, and not the other one's) */ if (on && (d2 < 300 * 300 || (seatFrame + i) % 5 == 0)) Posed(c, r, d2 < 300 * 300 ? dt : dt * 5); }
        }
        foreach (var s in satAll) if (s.Of != null && !s.In.Root.Visible) Unsit(s.Of);
        SeatsOut(dt); DoorsStep(dt); if (args.ContainsKey("seats")) SeatsTest(dt); if (args.ContainsKey("seatpic")) SeatsPic();
    }
    /// nobody at the wheel, nor anybody who'll be back to it
    bool Empty(Car c) => !AtWheel(c) && !Jacked(c) && c.SeatOf(0) == null && CopOf(c) is not { Do: not Beat.Taken };

    // ---------------------------------------------------------------- a look at them
    // --seatpic=SORT,TURN,UP,FAR[,ROW[,WHO]] stands one in the road, full, and looks at it from there (add --shot=FILE.png). More than one with ; between them: all on one sheet, three across. --bare: without the car, --alone: only the driver, --steer=1, --zoom=.5 how much of the middle of each is kept
    int seatPicRow = -1, picI, picT; string[] seatPics, seatPic; Car picCar; Image picSheet; void SeatsPicMake() { if (args.TryGetValue("seatpic", out var v)) { seatPics = v.Split(';'); PicNext(0); } }
    static float SeatNum(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); float PicF(int i) => SeatNum(seatPic[i]);
    void PicNext(int i) { picI = i; picT = 0; seatPic = seatPics[i].Split(','); seatPicRow = seatPic.Length > 4 ? int.Parse(seatPic[4]) : -1; if (picCar != null) { Clear(picCar, true); picCar.Root.Visible = false; cars.Remove(picCar); sims.Remove(picCar.Sim); picCar = null; } }
    void SeatsPic()
    {
        if (picCar == null)
        {
            bool cop = seatPic[0] is "garda" or "psni" or "psnivan", his = seatPic[0] == "his"; int i = Road(px + 150, py); var n = traffic.ND[i]; var m = traffic.ND[n.To[0]]; double a = Math.Atan2(m.Y - n.Y, m.X - n.X); foreach (var c in cars) if (Far(c.Sim.X, c.Sim.Y, n.X, n.Y) < 700) c.Sim.X += 1500; gardaOff = true;
            if (cop) { var q = cops[seatPic[0] switch { "psni" => Gardai, "psnivan" => Gardai + 2, _ => 0 }]; q.Do = Beat.Block; q.In = 2; Show(q, true); picCar = q.C; } else if (his) { picCar = mine; if (!cars.Contains(mine)) Add(mine); mine.Root.Visible = true; if (car == null) GetIn(mine); if (!args.ContainsKey("alone")) PutIn(mine, 3); }
            else { picCar = kinds[seatPic[0]].Make(root, feel, new Color(.35f, .02f, .03f)); picCar.Kept = true; Add(picCar); Seat(picCar, 0, seatPic.Length > 5 ? int.Parse(seatPic[5]) : seatPic[0] == "tractor" ? NamedKind("farmer") : 1 + picI % (people.Kinds - 1)); if (!args.ContainsKey("alone")) for (int k = 1; k < Room(picCar).Shown; k++) Seat(picCar, k, 1 + (k * 3 + picI) % (people.Kinds - 1)); foreach (var r in picCar.In) r.Off = r.Seat * .25; }
            var s = picCar.Sim; s.X = n.X; s.Y = n.Y; s.Angle = a; picCar.WasX = s.X; picCar.WasY = s.Y; if (args.ContainsKey("bare")) foreach (var b in picCar.Bits) b.Visible = false;
        }
        picCar.Sim.Speed = picCar.Sim.Vx = picCar.Sim.Vy = 0; if (args.TryGetValue("steer", out var st)) picCar.Sim.Steer = SeatNum(st); if (args.ContainsKey("open")) { Opens(picCar, 1, 1); Opens(picCar, -1, 1); picCar.Doors(.4); }
    }
    // (after the game's own cameras have had their say)
    void SeatsLook()
    {
        if (picCar == null) return; var c = picCar.Sim; double a = c.Angle + PicF(1); float h = picCar.Kind.Name == "tractor" ? 32 : picCar.Kind.Name == "van" ? 23 : 19; var at = new Vector3((float)c.X, (float)feel.Ground(c.X, c.Y) + h, (float)c.Y); cam.LookAtFromPosition((at + new Vector3((float)Math.Cos(a) * PicF(3), PicF(2), (float)Math.Sin(a) * PicF(3))) / U, at / U, Vector3.Up); cam.Fov = 45;
        if (seatPics.Length < 2) return; shotAt = 9999; if (++picT < (picI == 0 ? 60 : 14)) return; var im = GetViewport().GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); int w = im.GetWidth(), H = im.GetHeight(), cw = (int)(w * SeatNum(args.GetValueOrDefault("zoom", ".6"))), ch = cw * 9 / 16; im = im.GetRegion(new Rect2I((w - cw) / 2, Math.Max(0, (H - ch) / 2), cw, ch)); im.Resize(640, 360, Image.Interpolation.Lanczos); picSheet ??= Image.CreateEmpty(1920, 360 * ((seatPics.Length + 2) / 3), false, Image.Format.Rgb8); picSheet.BlitRect(im, new Rect2I(0, 0, 640, 360), new Vector2I(picI % 3 * 640, picI / 3 * 360)); if (picI + 1 < seatPics.Length) PicNext(picI + 1); else { picSheet.SavePng(args["shot"]); GetTree().Quit(); seatPics = new[] { "" }; }
    }
}
