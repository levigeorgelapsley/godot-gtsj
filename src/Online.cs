using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

/// Playing online: one player is the host, the rest join him by typing in where he is. Everything goes through the host.
/// The host's people and traffic are the ones everybody near him sees: his game runs them, and says 15 times a second where they are. A joiner who goes well away from him gets his own people and traffic back, for the game only fills the streets round one man, and that man is the host (guest: whether we're going by the host's just now).
/// Everybody runs his own Dezzie, police, jobs, money and saved game. Whoever is hurt is told so, and takes it off himself; the host's people are hurt by the host's game, when it's asked to.
/// Somebody else's person or car is an ordinary Walker or Car with a Remote on it, which says where it ought to be. Folk() and the traffic leave those alone and call RemoteWalk and RemoteDrive.
/// Over the internet: the host can have his router asked to open a way in (UPnP), and is shown another code for that. Only when he says so, and it's shut again when he stops.
/// Nothing that comes in is trusted: it's measured, and anybody who sends nonsense is put off.
/// The host is shown a join code to give out, which is only his address in fewer letters. With the game stopped: O to be the host (or stop), I to join. On a controller the top button and the bottom one, and the address is picked out letter by letter. Or --host, --join=ADDRESS, --name=NAME. Test: --online (OnlineTest.cs)
internal sealed class Remote
{
    /// Owner 0: one of the host's crowd, Id says which. Otherwise that player's own
    public int Id, Owner; public bool Player => Owner != 0; /// may it be driven away
    public bool Take; public bool Burnt, Alight, Swim, Aim; public double X, Y, Z, Face, Speed, Vx, Vy, Steer, Heard, HitT = -99, SaidT = -99; public float Pitch; public int Weapon, GunIs = -1; public Vector3 Push; public Transform3D[] M; public MeshInstance3D Gun;
}
public partial class Car { internal Remote Remote; /// what colour it was made, if it was given one
    internal Color? Paint; }

/// where one player is, and what he's in: sent 20 times a second
internal struct Bearing
{
    public const byte Hid = 1, Driving = 2, Floored = 4, OnWater = 8, Aiming = 16; public const byte Painted = 1, OnFire = 2, BurntOut = 4, Brakes = 8;
    public byte Flags, Weapon, Shots; public float X, Y, Z, Face, Speed, Pitch; public bool HasCar; public byte Kind, CarFlags, R, G, B; public float Cx, Cy, Cz, Ca, Cvx, Cvy, Steer;
    public readonly bool Is(byte f) => (Flags & f) != 0; public readonly bool CarIs(byte f) => (CarFlags & f) != 0;
    /// a number that is one, and not a mad one
    public static float Num(BinaryReader r, float most = 1e6f) { float v = r.ReadSingle(); if (!float.IsFinite(v) || Math.Abs(v) > most) throw new InvalidDataException("a number that can't be right"); return v; }
    public readonly void Write(BinaryWriter w)
    {
        w.Write(Flags); w.Write(Weapon); w.Write(Shots); w.Write(X); w.Write(Y); w.Write(Z); w.Write(Face); w.Write(Speed); w.Write(Pitch); w.Write(HasCar); if (!HasCar) return;
        w.Write(Kind); w.Write(CarFlags); w.Write(R); w.Write(G); w.Write(B); w.Write(Cx); w.Write(Cy); w.Write(Cz); w.Write(Ca); w.Write(Cvx); w.Write(Cvy); w.Write(Steer);
    }
    public static Bearing Read(BinaryReader r)
    {
        var b = new Bearing { Flags = r.ReadByte(), Weapon = r.ReadByte(), Shots = r.ReadByte(), X = Num(r), Y = Num(r), Z = Num(r), Face = Num(r, 100), Speed = Num(r, 5000), Pitch = Num(r, 1.01f), HasCar = r.ReadBoolean() }; if (!b.HasCar) return b;
        b.Kind = r.ReadByte(); b.CarFlags = r.ReadByte(); b.R = r.ReadByte(); b.G = r.ReadByte(); b.B = r.ReadByte(); b.Cx = Num(r); b.Cy = Num(r); b.Cz = Num(r); b.Ca = Num(r, 100); b.Cvx = Num(r, 5000); b.Cvy = Num(r, 5000); b.Steer = Num(r, 2); return b;
    }
}

public partial class Main
{
    partial class Walker { public Remote Remote; }
    const int LinkPort = 24680, LinkMost = 7, LinkWords = 1; const double Together = 2000, Parted = 2800, LinkReach = 3000;   // (LinkWords: put it up whenever what's sent changes)
    enum Word : byte { Hello = 1, Welcome, No, Player, Folk, Cars, Hurt, CarHurt, Took, Gone, Hour }
    /// one of the other players
    class Mate { public int Id; public string Name = "Dezzie"; public bool Seen; public Bearing At; public double Heard, Bucket = 30; public Walker W; public Car C; }
    /// held off the keys and the sticks: his map or a menu is up, and the game can't stop for it with others in it. And: the people and traffic about are the host's
    static bool deaf, guest;
    ENetMultiplayerPeer link; bool hosting, joined, linkHello, linkAsked, linkTyping; string linkAt = "", linkSaid = ""; double linkT, linkJoinT, linkMeT, linkCrowdT, linkHourT; int linkTags; readonly Dictionary<int, Mate> mates = new(); readonly Dictionary<int, double> linkNew = new();
    readonly Dictionary<int, Walker> farFolk = new(); readonly Dictionary<int, Car> farCars = new(); readonly Dictionary<int, double> tookAt = new(); readonly Stack<Walker> folkBy = new(); readonly Dictionary<(string, Color?), Stack<Car>> carsBy = new(); readonly Dictionary<Walker, int> folkTag = new(); readonly Dictionary<Car, int> carTag = new(); string[] linkKinds; Car linkCar; Piece linkP, tagP;
    bool Online => link != null && (hosting || joined);

    void LinkMake()
    {
        linkKinds = new List<string>(kinds.Keys).ToArray(); Array.Sort(linkKinds, StringComparer.Ordinal); guest = deaf = false;
        linkP = new Piece { On = LinkCard, Visible = false }; front.AddChild(linkP); tagP = new Piece { On = LinkTags, Visible = false }; face.AddChild(tagP); SplitMake();
    }

    // ---------------------------------------------------------------- starting and stopping
    /// here: only for this PC (Split.cs), so nobody else can knock and Windows has nothing to ask about
    bool LinkHost(int port = LinkPort, bool here = false)
    {
        if (link != null) return false; var l = new ENetMultiplayerPeer(); if (here) l.SetBindIP("127.0.0.1"); var e = l.CreateServer(port, LinkMost); if (e != Error.Ok) { linkSaid = $"Couldn't be the host ({e}). Is there another one on this PC?"; return false; }
        link = l; hosting = true; linkSaid = ""; linkMine = null; linkPort = port; l.PeerConnected += id => linkNew[(int)id] = linkT; l.PeerDisconnected += id => { linkNew.Remove((int)id); MateGone((int)id, true); }; return true;
    }
    /// a join code, ADDRESS or ADDRESS:PORT
    bool LinkJoin(string where)
    {
        if (link != null) return false; where = (where ?? "").Trim(); int port = LinkPort; string at = where; if (IsCode(where, out string led)) { if (led == null) { linkSaid = "That code's not right. Have another look at it"; return false; } at = led; }
        int c = where.LastIndexOf(':'); if (c > 0 && where.IndexOf(':') == c) { if (!int.TryParse(where[(c + 1)..], out port) || port is < 1 or > 65535) { linkSaid = "That's no port"; return false; } at = where[..c]; }
        if (at == "") { linkSaid = "Join who? Type in the code off their screen"; return false; } var l = new ENetMultiplayerPeer(); var e = l.CreateClient(at, port); if (e != Error.Ok) { linkSaid = $"Couldn't make out \"{at}\" ({e})"; return false; }
        link = l; hosting = joined = linkHello = false; linkJoinT = linkT; linkAt = where; linkSaid = ""; return true;
    }
    void LinkEnd(string why)
    {
        if (link == null) return; var l = link; link = null; hosting = joined = linkHello = false; deaf = false; LinkShutOut(); foreach (int id in new List<int>(mates.Keys)) MateGone(id, false); LinkGuest(false); linkNew.Clear(); tookAt.Clear(); folkTag.Clear(); carTag.Clear(); linkCar = null; l.Close(); linkSaid = why; if (why != "") Note(why); if (Second) GetTree().Quit(); else SplitEnd(null);
    }
    // ---------------------------------------------------------------- over the internet: his router asked to let the others in
    // Everything asked of the router goes on another thread, for it can be seconds answering, and one thing after another, so that a way opened late is still shut after. Off, asking, open, or it wouldn't
    enum WayIn { Off, Asking, Open, No } WayIn linkOut; string linkOutAt, linkOutSaid = ""; int linkPort = LinkPort; double linkOutT; bool linkOutAsked; Task<(string at, string why)> linkAsks; Task linkRouter = Task.CompletedTask; Upnp router; bool routerOpen;   // (the last two are the other thread's)
    const int OutFor = 3600, OutAgain = 1500;   // (seconds: if the game falls over the router shuts it by itself, so it has to be asked again now and then)
    Task<T> AskRouter<T>(Func<T> what) { var was = linkRouter; var k = Task.Run(async () => { await was.ConfigureAwait(false); return what(); }); linkRouter = k; return k; }
    void LinkOutKey() { if (!hosting || splitAlone || linkOut == WayIn.Asking) return; if (linkOut == WayIn.Open) { LinkShutOut(); return; } linkOut = WayIn.Asking; LinkAskOut(); }
    void LinkAskOut() { linkOutAsked = true; linkOutT = linkT; int port = linkPort; linkAsks = AskRouter(() => RouterOpens(port)); }
    void LinkShutOut() { linkOut = WayIn.Off; linkOutAt = null; linkOutSaid = ""; linkAsks = null; if (!linkOutAsked) return; linkOutAsked = false; int port = linkPort; AskRouter(() => RouterShuts(port)); }
    /// what the router said, once it has; and asking it again before it forgets
    void LinkOutOn()
    {
        if (linkAsks is { IsCompleted: true } k)
        {
            linkAsks = null; var (at, why) = k.IsCompletedSuccessfully ? k.Result : (null, "Yer router gave no sense of an answer"); linkOutAt = at; linkOutSaid = why ?? ""; var was = linkOut; linkOut = at != null ? WayIn.Open : WayIn.No; if (at == null && was == WayIn.Open) { int port = linkPort; AskRouter(() => RouterShuts(port)); } if (at == null) Note(was == WayIn.Open ? "The way in over the internet is shut" : why); else if (was != WayIn.Open) Note("They can get in over the internet now");
        }
        if (linkOut == WayIn.Open && linkAsks == null && linkT - linkOutT > OutAgain) LinkAskOut();
    }
    /// (on the other thread) the address the rest of the world has for him, or why not
    (string at, string why) RouterOpens(int port)
    {
        try
        {
            if (router == null) { var u = new Upnp(); if (u.Discover(2500) != 0 || u.GetGateway() is not { } g || !g.IsValidGateway()) return (null, "Yer router won't do it when it's asked. Tailscale would, or lettin' the port in by hand"); router = u; }
            string at = router.QueryExternalAddress(); if (string.IsNullOrEmpty(at)) { Lose(); return (null, "Yer router doesn't know its own address. Is the internet on?"); } if (!OutThere(at)) return (null, "Yer internet company has ye sharin' an address, so it can't be done. Tailscale would do it");
            int e = router.AddPortMapping(port, port, "Grand Theft St Johnston", "UDP", OutFor); if (e != 0) e = router.AddPortMapping(port, port, "Grand Theft St Johnston", "UDP", 0);   // (some will only open it for good: it's shut when he stops, all the same)
            if (e != 0) { Lose(); return (null, $"Yer router said no ({e}). Tailscale would do it, or lettin' the port in by hand"); } routerOpen = true; return (at, null);
        }
        catch (Exception x) { GD.Print($"online: the router ({x.Message})"); Lose(); return (null, "Yer router gave no sense of an answer"); }
        void Lose() { if (!routerOpen) router = null; }   // (looked for afresh the next time; but if there's a way open on it, it's kept to be told to shut it)
    }
    /// (on the other thread) only ever what was opened here
    bool RouterShuts(int port) { try { if (routerOpen && router != null) { int e = router.DeletePortMapping(port, "UDP"); if (e != 0) GD.Print($"online: the router wouldn't shut port {port} ({e})"); } } catch (Exception x) { GD.Print($"online: the router ({x.Message})"); } routerOpen = false; router = null; return true; }
    /// an address anybody can get to, and not one that's only good inside somebody's own network
    static bool OutThere(string at)
    {
        var f = (at ?? "").Split('.'); var a = new byte[4]; if (f.Length != 4) return false; for (int i = 0; i < 4; i++) if (!byte.TryParse(f[i], out a[i])) return false;
        return !(a[0] is 0 or 10 or 127 or >= 224 || a[0] == 100 && a[1] is >= 64 and < 128 || a[0] == 169 && a[1] == 254 || a[0] == 172 && a[1] is >= 16 and < 32 || a[0] == 192 && a[1] == 168 || a[0] == 192 && a[1] == 0 && a[2] == 0);
    }
    /// the game's shutting: nobody left on the line, and no way left open. It waits for the router, but not for ever
    void LinkClose() { if (halves == Halves.Loading && splitPid > 0 && OS.IsProcessRunning(splitPid)) OS.Kill(splitPid); link?.Close(); LinkShutOut(); try { linkRouter.Wait(6000); } catch (AggregateException) { } }
    void MateGone(int id, bool tell)
    {
        if (!mates.Remove(id, out var m)) return; if (m.W != null) { m.W.Remote.Gun?.QueueFree(); Unstand(m.W); } if (m.C != null) CarAway(m.C); if (tell && link != null) Note($"{m.Name} is away"); if (hosting) foreach (int to in mates.Keys) LinkSend(to, Said(Word.Gone, w => w.Write(id)), true);
    }

    // ---------------------------------------------------------------- what's sent
    static byte[] Said(Word what, Action<BinaryWriter> put) { using var m = new MemoryStream(); using var w = new BinaryWriter(m, Encoding.UTF8); w.Write((byte)what); put(w); w.Flush(); return m.ToArray(); }
    void LinkSend(int to, byte[] b, bool sure) { if (link == null || link.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected) return; link.SetTargetPeer(to); link.TransferMode = sure ? MultiplayerPeer.TransferModeEnum.Reliable : MultiplayerPeer.TransferModeEnum.UnreliableOrdered; link.PutPacket(b); }
    static short Turned_(double a) => (short)(Math.IEEERemainder(a, Math.Tau) / Math.PI * 32000); static double Turned_(short a) => a / 32000.0 * Math.PI; static short Whole_(double v) => (short)Math.Clamp(v, -32000, 32000);
    static (byte r, byte g, byte b) Tin_(Color? c) { if (c is not { } k) return (0, 0, 0); k = k.LinearToSrgb(); return ((byte)k.R8, (byte)k.G8, (byte)k.B8); } static Color? Tin_(bool painted, byte r, byte g, byte b) => painted ? Color.Color8(r, g, b).SrgbToLinear() : null;
    /// only what's plain to read, and not much of it
    static string NameOnly(string s) { var o = new StringBuilder(); foreach (char c in s ?? "") if (o.Length < 16 && (char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'' or '_')) o.Append(c); string n = o.ToString().Trim(); return n == "" ? "Dezzie" : n; }

    /// himself, and the car he's in or was last in
    Bearing Mine2()
    {
        var (sx, sy) = Street(); bool inside = inRoom != null || liftT >= 0 || car == null && IsIndoors(px, py); var b = new Bearing { X = (float)sx, Y = (float)sy, Weapon = (byte)weapon, Shots = (byte)fired, Face = (float)Math.IEEERemainder(pface, Math.Tau), Pitch = Math.Clamp(Look3().Y, -1, 1) }; if (inside) b.Flags |= Bearing.Hid;
        if (car != null) b.Flags |= Bearing.Driving; else { b.Z = inside ? 0 : (float)Footing(px, py); b.Speed = (float)Math.Min(400, Math.Sqrt(pvx * pvx + pvy * pvy)); if (boat != null) b.Speed = 0; if (meRag != null) b.Flags |= Bearing.Floored; if (boat != null || swims) b.Flags |= Bearing.OnWater; if (aiming || t - fireT < .8 && fireT > 0) b.Flags |= Bearing.Aiming; }
        if (car != null) linkCar = car; else if (linkCar == null || linkCar.Remote != null || !cars.Contains(linkCar) || !linkCar.Root.Visible || drivers.Exists(d => d.C == linkCar)) linkCar = mine;
        if (linkCar != null && linkCar.Remote == null && linkCar.Root.Visible && Math.Abs(linkCar.Sim.X) < 9e5)
        {
            var s = linkCar.Sim; b.HasCar = true; b.Kind = (byte)Math.Max(0, Array.IndexOf(linkKinds, linkCar.Kind.Name)); if (linkCar.Paint != null) { b.CarFlags |= Bearing.Painted; (b.R, b.G, b.B) = Tin_(linkCar.Paint); } if (Alight(linkCar)) b.CarFlags |= Bearing.OnFire; if (Burnt(linkCar)) b.CarFlags |= Bearing.BurntOut; if (s.Braking) b.CarFlags |= Bearing.Brakes;
            b.Cx = (float)s.X; b.Cy = (float)s.Y; b.Cz = (float)High_(s); b.Ca = (float)Math.IEEERemainder(s.Angle, Math.Tau); b.Cvx = (float)Math.Clamp(s.Vx, -4000, 4000); b.Cvy = (float)Math.Clamp(s.Vy, -4000, 4000); b.Steer = (float)Math.Clamp(s.Steer, -1.5, 1.5);
        }
        return b;
    }
    double High_(CarSim s) { using var at = Feel.From(s.High); return feel.Ground(s.X, s.Y); }

    /// the host's people and traffic, to one of them: as much as is near him, in bits small enough to go in one piece
    void SendCrowd(int to, double x, double y)
    {
        var l = new List<byte[]>(); void Out_(Word what, int most) { for (int i = 0; i < l.Count; i += most) { int n = Math.Min(most, l.Count - i), i0 = i; LinkSend(to, Said(what, w => { w.Write((byte)n); for (int j = 0; j < n; j++) w.Write(l[i0 + j]); }), false); } l.Clear(); }
        byte[] One(Action<BinaryWriter> put) { using var m = new MemoryStream(); using var w = new BinaryWriter(m); put(w); w.Flush(); return m.ToArray(); }
        foreach (var w in folk)
        {
            if (w.Remote != null || !w.B.Root.Visible || w.Glass || w.B.Kind <= 0 || Math.Abs(w.X - x) > LinkReach || Math.Abs(w.Y - y) > LinkReach || IsIndoors(w.X, w.Y)) continue; if (!folkTag.TryGetValue(w, out int tag)) folkTag[w] = tag = ++linkTags;
            double g; using (Feel.From(w.Lev.Z)) g = feel.Ground(w.X, w.Y); int how = w.Mood == Mood.Dead ? 2 : w.Rag != null ? 1 : 0; l.Add(One(q => { q.Write(tag); q.Write((ushort)w.B.Kind); q.Write((byte)how); q.Write((float)w.X); q.Write((float)w.Y); q.Write((float)g); q.Write(Turned_(w.Face)); q.Write((byte)Math.Clamp(w.Speed, 0, 255)); }));
        }
        Out_(Word.Folk, 50);
        foreach (var c in cars)
        {
            var s = c.Sim; if (c.Remote != null || c == linkCar || c == car || !c.Root.Visible || Math.Abs(s.X - x) > LinkReach || Math.Abs(s.Y - y) > LinkReach) continue; if (!carTag.TryGetValue(c, out int tag)) carTag[c] = tag = ++linkTags; var (r, g, b) = Tin_(c.Paint); int kind = Array.IndexOf(linkKinds, c.Kind.Name), who = c.SeatOf(0) is { Me: false } d ? d.Kind : 0; if (kind < 0) continue; double h = High_(s);
            int f = (c.Paint != null ? 1 : 0) | (Free_(c) ? 2 : 0) | (s.Braking ? 4 : 0) | (Alight(c) ? 8 : 0) | (Burnt(c) ? 16 : 0); l.Add(One(q => { q.Write(tag); q.Write((byte)kind); q.Write((byte)f); q.Write(r); q.Write(g); q.Write(b); q.Write((ushort)Math.Max(0, who)); q.Write((float)s.X); q.Write((float)s.Y); q.Write((float)h); q.Write(Turned_(s.Angle)); q.Write(Whole_(s.Vx)); q.Write(Whole_(s.Vy)); q.Write((sbyte)Math.Clamp(s.Steer * 100, -120, 120)); }));
        }
        Out_(Word.Cars, 34);
    }
    /// one of the host's that nobody else has a claim on: a joiner may take it
    bool Free_(Car c) => c != car && c != mine && c != linkCar && c.Remote == null && !c.Kept && jack?.C != c && CopOf(c) == null && JobOf(c) == null && !Burnt(c) && !Alight(c) && !c.In.Exists(r => r.Put || r.Me);

    // ---------------------------------------------------------------- every frame, whether the game's stopped or not, and before anything goes through the people or the cars
    void LinkOn(double raw)
    {
        linkT += raw; if (!ready) return; SplitOn(); LinkShow(); if (!linkAsked) { linkAsked = true; if (args.ContainsKey("host")) LinkHost(); else if (args.TryGetValue("join", out var to)) LinkJoin(to); if (linkSaid != "") Note(linkSaid); } if (link == null) return;
        if (link.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Disconnected) { LinkEnd(joined ? "The host is away" : "Nobody answered there"); return; }
        link.Poll(); for (int n = 0; link != null && n < 600 && link.GetAvailablePacketCount() > 0; n++)
        {
            int from = link.GetPacketPeer(); var b = link.GetPacket(); if (b == null || b.Length is 0 or > 2000) { if (hosting) PutOff(from, null); continue; }
            try { if (hosting) HostHears(from, b); else if (from == 1) GuestHears(b); } catch (Exception e) when (e is IOException or InvalidDataException or FormatException or ArgumentException) { GD.Print($"online: something that made no sense ({e.Message})"); if (hosting) PutOff(from, null); }
        }
        LinkOutOn(); if (link == null) return; var st = link.GetConnectionStatus(); if (st == MultiplayerPeer.ConnectionStatus.Disconnected) { LinkEnd(joined ? "The host is away" : "Nobody answered there"); return; }
        if (hosting) { foreach (var (id, at) in new List<KeyValuePair<int, double>>(linkNew)) if (linkT - at > 6) PutOff(id, null); }   // (on the line, and never said who he was)
        else if (!joined) { if (linkT - linkJoinT > 12) { LinkEnd("Nobody answered there"); return; } if (st == MultiplayerPeer.ConnectionStatus.Connected && !linkHello) { linkHello = true; LinkSend(1, Said(Word.Hello, w => { w.Write(LinkWords); w.Write(Mine_); w.Write(NameOnly(args.GetValueOrDefault("name", "Dezzie"))); }), true); } return; }
        foreach (var m in mates.Values) m.Bucket = Math.Min(30, m.Bucket + raw * 30);
        if (linkT - linkMeT > .05) { linkMeT = linkT; var me2 = Mine2(); var b = Said(Word.Player, w => { w.Write(1); me2.Write(w); }); if (hosting) foreach (int to in mates.Keys) LinkSend(to, b, false); else LinkSend(1, b, false); }
        if (hosting)
        {
            if (linkT - linkCrowdT > 1 / 15.0) { linkCrowdT = linkT; var h = Him(); foreach (var m in mates.Values) if (m.Seen && Far(h.x, h.y, m.At.X, m.At.Y) < Parted + 400) SendCrowd(m.Id, m.At.X, m.At.Y); }
            if (linkT - linkHourT > 1) { linkHourT = linkT; foreach (int to in mates.Keys) LinkSend(to, Said(Word.Hour, w => w.Write((float)hour)), false); if (folkTag.Count > 2000) folkTag.Clear(); if (carTag.Count > 2000) carTag.Clear(); }
        }
        else
        {
            var h = Him(); if (mates.TryGetValue(1, out var host) && host.Seen) { double d = Far(h.x, h.y, host.At.X, host.At.Y); if (!guest && d < Together) LinkGuest(true); else if (guest && d > Parted) LinkGuest(false); }
            foreach (var (id, w) in new List<KeyValuePair<int, Walker>>(farFolk)) if (linkT - w.Remote.Heard > 1.5) { farFolk.Remove(id); WalkerAway(w); } foreach (var (id, c) in new List<KeyValuePair<int, Car>>(farCars)) if (linkT - c.Remote.Heard > 1.5) { farCars.Remove(id); CarAway(c); }
        }
        // somebody nothing has been heard of for a while isn't left standing there
        foreach (var m in mates.Values) if (m.Seen && linkT - m.Heard > 5) { m.Seen = false; if (m.W != null) { if (m.W.Rag != null) Mended(m.W); if (m.W.Remote.Gun != null) m.W.Remote.Gun.Visible = false; m.W.B.Root.Visible = false; m.W.X = m.W.Y = 1e7; } if (m.C != null) { CarAway(m.C); m.C = null; } }
    }
    void PutOff(int id, string why) { if (link == null || !hosting) return; if (why != null) LinkSend(id, Said(Word.No, w => w.Write(why)), true); linkNew.Remove(id); MateGone(id, true); link.DisconnectPeer(id); }

    // ---------------------------------------------------------------- the host is told something
    void HostHears(int from, byte[] b)
    {
        using var r = new BinaryReader(new MemoryStream(b, false), Encoding.UTF8); var what = (Word)r.ReadByte();
        if (what == Word.Hello)
        {
            if (mates.ContainsKey(from)) return; int words = r.ReadInt32(); string ver = r.ReadString(), name = NameOnly(r.ReadString()); if (words != LinkWords || ver != Mine_) { PutOffKindly(from, $"The host has v{Mine_}. Ye need the same one"); return; } if (mates.Count >= LinkMost) { PutOffKindly(from, "It's full"); return; }
            linkNew.Remove(from); string n0 = name; for (int i = 2; Taken(name); i++) name = $"{n0} {i}"; bool Taken(string s) { if (s == MyName) return true; foreach (var q in mates.Values) if (q.Name == s) return true; return false; }
            var m2 = new Mate { Id = from, Name = name, Heard = linkT }; LinkSend(from, Said(Word.Welcome, w => { w.Write(from); w.Write(1); w.Write(MyName); }), true); foreach (var q in mates.Values) { LinkSend(from, Said(Word.Welcome, w => { w.Write(from); w.Write(q.Id); w.Write(q.Name); }), true); LinkSend(q.Id, Said(Word.Welcome, w => { w.Write(q.Id); w.Write(from); w.Write(name); }), true); }
            mates[from] = m2; Note($"{name} is in"); return;
        }
        if (!mates.TryGetValue(from, out var m)) return;
        switch (what)
        {
            case Word.Player: { r.ReadInt32(); var at = Bearing.Read(r); MateAt(m, at); var on = Said(Word.Player, w => { w.Write(from); at.Write(w); }); foreach (int to in mates.Keys) if (to != from) LinkSend(to, on, false); break; }
            case Word.Hurt: { var h = Blow_.Read(r); if (!Spend_(m)) break; if (h.Owner == 0) CrowdHurt(m, h); else if (h.Owner == 1) HimHurt(h); else if (h.Owner != from && mates.ContainsKey(h.Owner)) LinkSend(h.Owner, Said(Word.Hurt, h.Write), true); break; }
            case Word.CarHurt: { int owner = r.ReadInt32(), id = r.ReadInt32(); float n = Math.Clamp(Bearing.Num(r), 0, 200); if (!Spend_(m)) break; if (owner == 0) { foreach (var (c, tag) in carTag) if (tag == id && cars.Contains(c) && c.Remote == null && c != car && JobOf(c) == null && Far(c.Sim.X, c.Sim.Y, m.At.X, m.At.Y) < 1800) { CarShot(c, OverIt(c), n, false); break; } } else if (owner == 1) HisCarHurt(n); else if (owner != from && mates.ContainsKey(owner)) LinkSend(owner, Said(Word.CarHurt, w => { w.Write(owner); w.Write(id); w.Write(n); }), true); break; }
            case Word.Took: { int id = r.ReadInt32(); Car got = null; foreach (var (c, tag) in carTag) if (tag == id) got = c; if (got != null && cars.Contains(got) && Free_(got) && Far(got.Sim.X, got.Sim.Y, m.At.X, m.At.Y) < 700) CarHome(got); break; }
            default: throw new InvalidDataException("no such word");
        }
    }
    /// so many knocks a second from each of them, and no more
    static bool Spend_(Mate m) { if (m.Bucket < 1) return false; m.Bucket--; return true; }
    string MyName => NameOnly(args.GetValueOrDefault("name", "Dezzie"));
    // told why first; the six seconds he has to say who he is then puts him off, if he hasn't gone of himself
    void PutOffKindly(int id, string why) => LinkSend(id, Said(Word.No, w => w.Write(why)), true);
    Vector3 OverIt(Car c) => c.Root.Position + Vector3.Up * 12;
    /// it's gone with a joiner: put by like one that's gone home for the night (Quiet.cs), till there's room for it on the road again
    void CarHome(Car c)
    {
        Clear(c, true); Mend(c); c.Held = null; c.HadOne = false; c.Stun = 0; var d = drivers.Find(q => q.C == c); if (d == null) { d = new Traffic.Driver { C = c, V0 = c.Kind.Name == "tractor" ? 110 : 200 }; traffic.Put(d, Near(c.Sim.X, c.Sim.Y)); drivers.Add(d); }
        d.Home = true; c.Root.Visible = false; c.Sim.X = 1e7 + drivers.IndexOf(d) * 400; c.Sim.Y = 1e7; c.Sim.Vx = c.Sim.Vy = c.Sim.Speed = 0;
    }

    // ---------------------------------------------------------------- a joiner is told something
    void GuestHears(byte[] b)
    {
        using var r = new BinaryReader(new MemoryStream(b, false), Encoding.UTF8); var what = (Word)r.ReadByte();
        if (what == Word.No) { LinkEnd(CutTo(r.ReadString(), 70)); return; }
        if (what == Word.Welcome) { r.ReadInt32(); int id = r.ReadInt32(); string name = NameOnly(r.ReadString()); if (mates.Count >= LinkMost || mates.ContainsKey(id)) return; mates[id] = new Mate { Id = id, Name = name, Heard = linkT }; if (id == 1) { joined = true; if (paused) { paused = false; MouseIs = Input.MouseModeEnum.Captured; } Note($"Ye're in with {name}"); } else Note($"{name} is in"); return; }
        if (!joined) return;
        switch (what)
        {
            case Word.Player: { int id = r.ReadInt32(); var at = Bearing.Read(r); if (mates.TryGetValue(id, out var m)) MateAt(m, at); break; }
            case Word.Gone: MateGone(r.ReadInt32(), true); break;
            case Word.Hour: { double h = Bearing.Num(r, 24); if (h >= 0 && h < 24 && Math.Abs(h - hour) > .02) hour = h; break; }
            case Word.Hurt: HimHurt(Blow_.Read(r)); break;
            case Word.CarHurt: { r.ReadInt32(); r.ReadInt32(); HisCarHurt(Math.Clamp(Bearing.Num(r), 0, 200)); break; }
            case Word.Folk: if (guest) for (int n = r.ReadByte(); n > 0; n--) FolkAt(r); break;
            case Word.Cars: if (guest) for (int n = r.ReadByte(); n > 0; n--) CarAt(r); break;
            default: throw new InvalidDataException("no such word");
        }
    }
    static string CutTo(string s, int n) => s.Length > n ? s[..n] : s;
    void FolkAt(BinaryReader r)
    {
        int id = r.ReadInt32(), kind = r.ReadUInt16(), how = r.ReadByte(); double x = Bearing.Num(r), y = Bearing.Num(r), z = Bearing.Num(r), a = Turned_(r.ReadInt16()), v = r.ReadByte(); if (kind < 1 || kind >= people.All) throw new InvalidDataException("nobody like that");
        if (!farFolk.TryGetValue(id, out var w))
        {
            if (farFolk.Count >= 250) return; if (folkBy.Count > 0) { w = folkBy.Pop(); w.B.Become(kind); } else w = new Walker { B = people.Make(root, kind, rnd2.NextDouble()), Stays = true, StayX = 1e7, StayY = 1e7 };
            w.Remote = new Remote { Id = id }; w.X = x; w.Y = y; w.Face = a; w.Speed = v; w.Lev.Set(x, y, z); w.B.Root.Visible = true; w.B.Show(x, y, z, a, v, .016); folk.Add(w); farFolk[id] = w;
        }
        var q = w.Remote; if (w.B.Kind != kind) { if (w.Rag != null) Mended(w); w.B.Become(kind); } q.X = x; q.Y = y; q.Z = z; q.Face = a; q.Speed = v; q.Vx = Math.Cos(a) * v; q.Vy = Math.Sin(a) * v; q.Heard = linkT; if (w.Rag == null) w.Lev.Set(x, y, z); Floors(w, how);
    }
    /// on the ground, or dead, or up again: his own game does the falling
    void Floors(Walker w, int how)
    {
        var q = w.Remote; bool his = t - q.HitT < 2; if (how > 0 && w.Rag == null) { using var lev = Feel.From(w.Lev.At(feel, w.X, w.Y)); w.Mood = how == 2 ? Mood.Dead : Mood.Down; w.Pooled = false; if (his && how == 2 && !q.Player) killed++; Fell(w, his ? q.Push : new Vector3(Rn(-30, 30), 20, Rn(-30, 30)), .6f, .4f); }
        else if (how == 2 && w.Mood != Mood.Dead) { w.Rag.Dying(false); w.Mood = Mood.Dead; w.Pooled = false; if (his && !q.Player) killed++; } else if (how == 0 && w.Rag != null) { Mended(w); w.X = q.X; w.Y = q.Y; w.Lev.Set(q.X, q.Y, q.Z); }
    }
    void CarAt(BinaryReader r)
    {
        int id = r.ReadInt32(), kind = r.ReadByte(), f = r.ReadByte(); byte cr = r.ReadByte(), cg = r.ReadByte(), cb = r.ReadByte(); int who = r.ReadUInt16(); double x = Bearing.Num(r), y = Bearing.Num(r), z = Bearing.Num(r), a = Turned_(r.ReadInt16()), vx = r.ReadInt16(), vy = r.ReadInt16(), st = r.ReadSByte() / 100.0; if (kind >= linkKinds.Length || who >= people.All) throw new InvalidDataException("no such car");
        if (tookAt.TryGetValue(id, out double took)) { if (linkT - took < 4) return; tookAt.Remove(id); }   // (his now: what was on the way before the host heard)
        if (farCars.TryGetValue(id, out var c) && c.Kind.Name != linkKinds[kind]) { farCars.Remove(id); CarAway(c); c = null; } bool fresh = c == null; if (fresh) { if (farCars.Count >= 150) return; c = CarOut(linkKinds[kind], Tin_((f & 1) != 0, cr, cg, cb), new Remote { Id = id }); farCars[id] = c; }
        c.Remote.Take = (f & 2) != 0; CarTo(c, x, y, z, a, vx, vy, st, (f & 4) != 0, (f & 8) != 0, (f & 16) != 0, fresh); Rider_(c, who);
    }

    // ---------------------------------------------------------------- another player's own man and car
    void MateAt(Mate m, Bearing b)
    {
        m.Heard = linkT; bool first_ = !m.Seen; byte shots = (byte)(b.Shots - m.At.Shots); m.Seen = true; m.At = b;
        if (m.W == null) { m.W = Stand(0, b.X, b.Y, b.Face); m.W.StayX = m.W.StayY = 1e7; m.W.Remote = new Remote { Id = m.Id, Owner = m.Id }; }
        var w = m.W; var q = w.Remote; bool shown = !b.Is(Bearing.Hid) && !b.Is(Bearing.Driving); if (!shown) { if (w.Rag != null) Mended(w); w.B.Root.Visible = false; w.X = w.Y = 1e7; if (q.Gun != null) q.Gun.Visible = false; }
        else
        {
            if (!w.B.Root.Visible || w.X > 9e6) { w.X = b.X; w.Y = b.Y; w.Face = b.Face; w.B.Root.Visible = true; w.Lev.Set(b.X, b.Y, b.Z); w.B.Show(b.X, b.Y, b.Z, b.Face, 0, .016); } q.X = b.X; q.Y = b.Y; q.Z = b.Z; q.Face = b.Face; q.Speed = Math.Max(0, b.Speed); q.Vx = Math.Cos(b.Face) * q.Speed; q.Vy = Math.Sin(b.Face) * q.Speed; q.Heard = linkT; q.Swim = b.Is(Bearing.OnWater); q.Aim = b.Is(Bearing.Aiming); q.Pitch = b.Pitch; q.Weapon = b.Weapon < arms.Length ? b.Weapon : 0;
            if (w.Rag == null) w.Lev.Set(b.X, b.Y, b.Z); Floors(w, b.Is(Bearing.Floored) ? 1 : 0);
        }
        if (!b.HasCar || b.Kind >= linkKinds.Length) { if (m.C != null) { CarAway(m.C); m.C = null; } }
        else
        {
            var paint = Tin_(b.CarIs(Bearing.Painted), b.R, b.G, b.B); if (m.C != null && (m.C.Kind.Name != linkKinds[b.Kind] || m.C.Paint != paint)) { CarAway(m.C); m.C = null; } bool fresh = m.C == null; m.C ??= CarOut(linkKinds[b.Kind], paint, new Remote { Id = m.Id, Owner = m.Id });
            CarTo(m.C, b.Cx, b.Cy, b.Cz, b.Ca, b.Cvx, b.Cvy, b.Steer, b.CarIs(Bearing.Brakes), b.CarIs(Bearing.OnFire), b.CarIs(Bearing.BurntOut), fresh); if (!b.Is(Bearing.Driving)) Clear(m.C, true); else if (m.C.SeatOf(0) == null) Seat(m.C, 0, 0).Put = true;
        }
        // a shot let off: heard by all, and the host's people run from it
        if (!first_ && shots is > 0 and < 20 && b.Weapon > 0 && b.Weapon < arms.Length && arms[b.Weapon].Grip is Grip.Long or Grip.Short && !b.Is(Bearing.Hid))
        {
            var a = arms[b.Weapon]; double x = b.Is(Bearing.Driving) ? b.Cx : b.X, y = b.Is(Bearing.Driving) ? b.Cy : b.Y; Report(a, x, y); var way = new Vector3((float)Math.Cos(b.Face), b.Pitch, (float)Math.Sin(b.Face)).Normalized(); Flash(new Vector3((float)x, (float)feel.Ground(x, y) + 23, (float)y) + way * 14, way, .8f); if (!guest) Fright(x, y, a.Loud, 1);
        }
    }

    // ---------------------------------------------------------------- one out, and one put by
    Car CarOut(string kind, Color? paint, Remote q)
    {
        Car c = carsBy.TryGetValue((kind, paint), out var l) && l.Count > 0 ? l.Pop() : kinds[kind].Make(root, feel, paint); c.Remote = q; c.Kept = true; c.Root.Visible = true; c.Has = null; c.Held = null; c.HadOne = false; c.Stun = 0; c.FastT = -9; foreach (var b in c.Bits) b.SetInstanceShaderParameter(gBurnt, 0f); Add(c); return c;
    }
    void CarAway(Car c)
    {
        if (jack?.C == c) JackStop(); Clear(c, true); Mend(c); cars.Remove(c); sims.Remove(c.Sim); var key = (c.Kind.Name, c.Paint); if (!carsBy.TryGetValue(key, out var l)) carsBy[key] = l = new(); l.Push(c); c.Remote = null; c.Root.Visible = false; c.Sim.X = c.Sim.Y = 1e7; c.Sim.Vx = c.Sim.Vy = c.Sim.Speed = 0;
    }
    void WalkerAway(Walker w) { Mended(w); folk.Remove(w); w.Lit = 0; lit.Remove(w); w.B.Root.Visible = false; w.X = w.Y = 1e7; w.Remote = null; folkBy.Push(w); }
    void Rider_(Car c, int who) { if (who <= 0) { if (c.In.Count > 0) Clear(c, true); return; } if (c.SeatOf(0) is { } r) { if (r.Kind == who) return; Leave(c, r); } Seat(c, 0, who).Put = true; }
    void CarTo(Car c, double x, double y, double z, double a, double vx, double vy, double steer, bool brakes, bool alight, bool burnt, bool fresh)
    {
        var q = c.Remote; q.X = x; q.Y = y; q.Z = z; q.Face = a; q.Vx = vx; q.Vy = vy; q.Steer = steer; q.Heard = linkT; q.Alight = alight && !burnt; c.Sim.Braking = brakes; c.Sim.Lev.Set(x, y, z); if (fresh) { c.Sim.X = x; c.Sim.Y = y; c.Sim.Angle = a; c.Sim.Steer = steer; }
        if (burnt == q.Burnt) return; q.Burnt = burnt; foreach (var b in c.Bits) b.SetInstanceShaderParameter(gBurnt, burnt ? 1f : 0f); if (burnt && !fresh) Boom(x, z + 12, y, 135, 150, false, c);   // (everybody's game does the bang, and to himself whatever it does to him)
    }
    /// whose people and traffic: the host's, or his own again
    void LinkGuest(bool on)
    {
        if (guest == on) return; guest = on; if (!on) { foreach (var w in farFolk.Values) WalkerAway(w); farFolk.Clear(); foreach (var c in farCars.Values) CarAway(c); farCars.Clear(); return; }
        foreach (var d in drivers) if (!d.Home && Loose(d)) { var c = d.C.Sim; d.Home = true; d.C.Root.Visible = false; c.X = 1e7 + drivers.IndexOf(d) * 400; c.Y = 1e7; c.Vx = c.Vy = c.Speed = 0; }
        foreach (var w in folk) if (Comes(w)) { Mended(w); w.B.Root.Visible = false; w.X = w.Y = 1e7; }
    }

    // ---------------------------------------------------------------- where they are by now. Called where everybody else's walking and driving is done
    void RemoteWalk(Walker w, double dt)
    {
        var q = w.Remote; if (q.Gun != null) q.Gun.Visible = w.Rag == null; if (w.Rag != null) { w.T = 1; Upset(w, dt); return; }   // (T is held, so he doesn't get up or get tidied away till he's said to)
        w.Mood = Mood.Calm; w.Life = 100; if (linkT - q.Heard < .4) { q.X += q.Vx * dt; q.Y += q.Vy * dt; } double k = 1 - Math.Exp(-12 * dt); if (Far(w.X, w.Y, q.X, q.Y) > 120) { w.X = q.X; w.Y = q.Y; w.Lev.Set(q.X, q.Y, q.Z); } else { w.X += (q.X - w.X) * k; w.Y += (q.Y - w.Y) * k; }
        w.Face += Math.IEEERemainder(q.Face - w.Face, Math.Tau) * k; w.Speed += (q.Speed - w.Speed) * k; double g = q.Swim ? q.Z : feel.Ground(w.X, w.Y); w.B.Show(w.X, w.Y, g, w.Face, q.Swim ? 0 : w.Speed, dt); if (q.Player) { RemoteGun(w, g); return; }
        // his own car into one of the host's people: the host's game knocks them down, and his own police hear of it
        if (car?.Sim is { } c && t - q.SaidT > 2 && Math.Abs(c.X - w.X) < 80 && Math.Abs(c.Y - w.Y) < 80) { double v = Math.Sqrt(c.Vx * c.Vx + c.Vy * c.Vy), x = w.X, y = w.Y; if (v > 75 && (w.X - c.X) * c.Vx + (w.Y - c.Y) * c.Vy > 0 && Feel.PushOut(ref x, ref y, c.X, c.Y, c.Len / 2, c.Wid / 2, c.Angle, 4)) { q.SaidT = q.HitT = t; q.Push = new Vector3((float)c.Vx * .8f, (float)(35 + v * .16), (float)c.Vy * .8f); At("thud", w.X, w.Y, .9f, .7f); Crime(w.X, w.Y, v > 330 ? 2.8 : .8); } }
    }
    // what he has in his hands: held up if he's aiming it, down by him if not
    void RemoteGun(Walker w, double g)
    {
        var q = w.Remote; var a = arms[q.Weapon]; if (q.GunIs != q.Weapon) { q.GunIs = q.Weapon; q.Gun?.QueueFree(); q.Gun = null; if (a.Mesh != null) { q.Gun = new MeshInstance3D { Mesh = a.Mesh, MaterialOverride = gunMat }; root.AddChild(q.Gun); if (a.Part != null) q.Gun.AddChild(new MeshInstance3D { Mesh = a.Part, MaterialOverride = gunMat, Position = a.Hinge }); } }
        if (q.Gun == null) return; var m = w.B.Take(q.M ??= new Transform3D[34]); var f = new Vector3((float)Math.Cos(w.Face), 0, (float)Math.Sin(w.Face)); var r = new Vector3(-f.Z, 0, f.X); var up = Vector3.Up; var top = (Rag.Joint(m, Rag.ArL, Rag.SL) + Rag.Joint(m, Rag.ArR, Rag.SR)) / 2; bool aim = q.Aim && a.Grip is Grip.Long or Grip.Short && q.Aim, two = a.Grip == Grip.Long;
        var way = aim ? (f * MathF.Sqrt(Math.Max(.05f, 1 - q.Pitch * q.Pitch)) + up * q.Pitch).Normalized() : two ? (f * .55f - r * .75f - up * .6f).Normalized() : a.Grip == Grip.Swing ? (up * .86f - f * .52f + r * .08f).Normalized() : (f * .72f - up * .7f).Normalized(); var side = way.Cross(up).Normalized(); var n = side.Cross(way).Normalized();
        var at = aim ? top + way * (two ? 4.6f : 8) + side * 1.6f : two ? top + f * 4.4f + r * 2.6f - up * 5.5f : a.Grip == Grip.Swing ? top + r * 2.5f + f * 3.9f - up * 4.6f : top + r * 3.9f + f * 2.1f - up * 8.4f; Rag.Reach(m, true, at - way * .8f - n * .5f, -up + r * .8f); Rag.Fist(m, true, .85f); if (two || aim) { Rag.Reach(m, false, two ? at + way * a.Off.X + n * (a.Off.Y - .5f) : at - way * .6f - n * .9f, -up - r * .5f); Rag.Fist(m, false, .62f); }
        w.B.Lay(m, w.X, g + w.B.Up, w.Y); q.Gun.Transform = new Transform3D(new Basis(way, n, side), new Vector3((float)w.X, (float)(g + w.B.Up), (float)w.Y) + at);
    }
    void RemoteDrive(Car c, double dt)
    {
        var q = c.Remote; var s = c.Sim; if (linkT - q.Heard < .4) { q.X += q.Vx * dt; q.Y += q.Vy * dt; } double k = 1 - Math.Exp(-12 * dt); if (Far(s.X, s.Y, q.X, q.Y) > 220) { s.X = q.X; s.Y = q.Y; s.Angle = q.Face; } else { s.X += (q.X - s.X) * k; s.Y += (q.Y - s.Y) * k; } s.Angle += Math.IEEERemainder(q.Face - s.Angle, Math.Tau) * k; s.Vx = q.Vx; s.Vy = q.Vy; s.Speed = s.Vx * Math.Cos(s.Angle) + s.Vy * Math.Sin(s.Angle); s.Steer += (q.Steer - s.Steer) * k;
        if (q.Alight && rnd2.NextDouble() < dt * 20) { var at = OverIt(c); reek.Smoke(at, new Vector3(Rn(-8, 8), 40, Rn(-8, 8)), 6, 26, 2, cBlack); reek.Flame(at, 9, 16, 1, .3f); }
    }

    // ---------------------------------------------------------------- hurting one another
    /// a dig or a shot, on its way to whoever it's for. Owner 0: one of the host's crowd
    struct Blow_
    {
        public int Owner, Id; public float N, Shove; public Vector3 Way; public int Off; public bool Gun; public readonly void Write(BinaryWriter w) { w.Write(Owner); w.Write(Id); w.Write(N); w.Write(Shove); w.Write(Way.X); w.Write(Way.Y); w.Write(Way.Z); w.Write((sbyte)Off); w.Write(Gun); }
        public static Blow_ Read(BinaryReader r) { var b = new Blow_ { Owner = r.ReadInt32(), Id = r.ReadInt32(), N = Math.Clamp(Bearing.Num(r), 0, 500), Shove = Math.Clamp(Bearing.Num(r), 0, 400), Way = new Vector3(Bearing.Num(r, 10), Bearing.Num(r, 10), Bearing.Num(r, 10)), Off = r.ReadSByte(), Gun = r.ReadBoolean() }; b.Way = b.Way.LengthSquared() < 1e-4f ? Vector3.Right : b.Way.Normalized(); if (b.Off is < -1 or > 8 or 1 or 6) b.Off = -1; return b; }
    }
    /// he has hurt somebody who isn't his to hurt (Harm in Fight.cs comes here)
    void RemoteHurt(Walker w, double n, Vector3 way, float shove, List<(Vector3 at, int zone)> hits, int off, bool gun)
    {
        for (int i = 0; i < hits.Count && i < 4; i++) blood.Burst(hits[i].at.X, hits[i].at.Y, hits[i].at.Z, way, gun ? 9 : 5, gun ? 210 : 90, 40); Blow(w.X, w.Y, gun); if (!blamed || !Online) return;   // (a bang that wasn't his doing: each game sees to its own)
        var q = w.Remote; q.HitT = t; q.Push = new Vector3(way.X, 0, way.Z).Normalized() * shove + Vector3.Up * (gun ? 45 : 20); var b = new Blow_ { Owner = q.Owner, Id = q.Id, N = (float)n, Shove = shove, Way = way, Off = off, Gun = gun }; LinkSend(hosting ? q.Owner : 1, Said(Word.Hurt, b.Write), true); if (w.Mood != Mood.Dead && t - q.SaidT > 1.5) { q.SaidT = t; Crime(w.X, w.Y, gun ? 1.9 : .8); }
    }
    void RemoteCarHurt(Car c, double n, bool his) { if (!his || !Online) return; var q = c.Remote; LinkSend(hosting ? q.Owner : 1, Said(Word.CarHurt, w => { w.Write(q.Owner); w.Write(q.Id); w.Write((float)n); }), true); if (t - q.SaidT > 3) { q.SaidT = t; Crime(c.Sim.X, c.Sim.Y, .7); } }
    /// one of the host's people, hurt by a joiner. The host's police don't hold it against the host
    void CrowdHurt(Mate m, Blow_ h)
    {
        Walker w = null; foreach (var (q, tag) in folkTag) if (tag == h.Id) w = q; if (w == null || w.Remote != null || !folk.Contains(w) || !w.B.Root.Visible || w.Who != null || w.Staff || Far(w.X, w.Y, m.At.X, m.At.Y) > 1800) return;   // (nor can he shoot whoever the host has a job with)
        using var lev = Feel.From(w.Lev.At(feel, w.X, w.Y)); blamed = false; Harm(w, h.N, h.Way, h.Shove, new() { (Base(w) + (w.Rag?.Mid ?? Vector3.Up * 16), 1) }, h.Off, h.Gun); blamed = true; w.FromX = m.At.X; w.FromY = m.At.Y; if (w.Mood == Mood.Fight && w.Law == null) { w.Mood = Mood.Flee; w.T = 12; }
    }
    void HimHurt(Blow_ h) { if (car != null || inRoom != null || liftT >= 0 || meRag != null || life <= 0) return; Hurt(Math.Min(h.N, 150), h.Way, Math.Min(h.Shove, 200)); }
    void HisCarHurt(double n) { if (linkCar is { Remote: null } c && cars.Contains(c)) CarShot(c, OverIt(c), n, false); }

    /// he's getting into one of the host's cars: it's his from now on, and the host is told to put it by. (Climb and InOut call it, whatever car it is)
    void RemoteTake(Car c)
    {
        if (c?.Remote is not { Player: false, Take: true } q) return; farCars.Remove(q.Id); tookAt[q.Id] = linkT; LinkSend(1, Said(Word.Took, w => w.Write(q.Id)), true); c.Remote = null; c.Kept = false; if (c.SeatOf(0) is not { } r) return;
        // whoever's driving it is one of ours too, so he can be put out of it like any other
        r.Put = false; var s = c.Sim; var (x, y, a, vx, vy, v, z) = (s.X, s.Y, s.Angle, s.Vx, s.Vy, s.Speed, s.Lev.Z); var d = new Traffic.Driver { C = c, V0 = c.Kind.Name == "tractor" ? 110 : 180 }; traffic.Put(d, Near(x, y)); (s.X, s.Y, s.Angle, s.Vx, s.Vy, s.Speed) = (x, y, a, vx, vy, v); s.Lev.Set(x, y, z); c.V0 = d.V0; c.Has = d; c.HadOne = true; c.WasX = x; c.WasY = y; c.WasVx = vx; c.WasVy = vy; drivers.Add(d);
    }

    // ---------------------------------------------------------------- what's seen of it, and the keys
    /// with the game stopped. True: it's been dealt with
    bool LinkKey(InputEvent e)
    {
        if (e is not InputEventKey k) return false; if (k.PhysicalKeycode == Key.F11) return false; if (!k.Pressed) return linkTyping; var c = k.PhysicalKeycode;
        if (linkTyping)
        {
            void Put(char q) { if (linkAt.Length < 60 && (char.IsAsciiLetterOrDigit(q) || q is '.' or ':' or '-')) linkAt += q; }
            if (c == Key.Escape) linkTyping = false; else if (c is Key.Enter or Key.KpEnter) { linkTyping = false; LinkJoin(linkAt); } else if (c == Key.Backspace) { if (linkAt.Length > 0) linkAt = linkAt[..^1]; } else if (k.CtrlPressed && c == Key.V) { foreach (char q in DisplayServer.ClipboardGet().Trim()) Put(q); } else if (k.Unicode is > 32 and < 127) Put((char)k.Unicode); return true;
        }
        if (k.Echo || jobBook) return false; if (halves == Halves.Asking) { if (c is Key.Escape or Key.K) halves = Halves.Off; return true; } if (c == Key.K && !Second && (link == null || hosting)) { SplitKey(); return true; } if (c == Key.O) { LinkHostKey(); return true; } if (c == Key.I && link == null) { LinkAsk(); return true; } if (c == Key.I && hosting) { LinkOutKey(); return true; } return false;
    }
    // the address on a controller: a board of letters, gone round with the cross or the left stick
    const int LinkCols = 13; static readonly string[] linkBoard = { "1234567890.:-", "abcdefghijklm", "nopqrstuvwxyz" }; int linkCol, linkRow; (int x, int y) linkHeld; double linkNext;
    void LinkStep(int dx, int dy) { linkCol = (linkCol + dx + LinkCols) % LinkCols; linkRow = (linkRow + dy + linkBoard.Length) % linkBoard.Length; }
    /// with the game stopped. True: it's been dealt with
    bool LinkPad(JoyButton b)
    {
        if (!paused || bigOpen || jobBook) return false;
        if (linkTyping)
        {
            switch (b)
            {
                case JoyButton.DpadLeft: LinkStep(-1, 0); break; case JoyButton.DpadRight: LinkStep(1, 0); break; case JoyButton.DpadUp: LinkStep(0, -1); break; case JoyButton.DpadDown: LinkStep(0, 1); break;
                case JoyButton.A: if (linkAt.Length < 60) linkAt += linkBoard[linkRow][linkCol]; break; case JoyButton.X: if (linkAt.Length > 0) linkAt = linkAt[..^1]; break;
                case JoyButton.Start: linkTyping = false; LinkJoin(linkAt); break; case JoyButton.B: linkTyping = false; break;
            }
            return true;   // (and nothing else on it does anything till he's done: Back would have shut the game)
        }
        if (halves == Halves.Asking) { if (b == JoyButton.A) SplitGo(pad); else if (b == JoyButton.B) halves = Halves.Off; return true; } if (b == JoyButton.B && !Second && (link == null || hosting)) { SplitKey(); return true; }
        if (b == JoyButton.Y) { LinkHostKey(); return true; } if (b == JoyButton.A && link == null) { LinkAsk(); return true; } if (b == JoyButton.A && hosting) { LinkOutKey(); return true; } return false;
    }
    void LinkHostKey() { if (link == null) LinkHost(); else LinkEnd(hosting ? "Nobody's playin' with ye now" : "Ye left"); }
    void LinkAsk() { linkTyping = true; linkSaid = ""; linkCol = linkRow = 0; linkHeld = (0, 0); }
    // held over, it goes on by itself. The first step of the cross is LinkPad's, so a quick tap is never missed
    void LinkHold()
    {
        if (!linkTyping || pad < 0) { linkHeld = (0, 0); return; } bool D(JoyButton b) => Input.IsJoyButtonPressed(pad, b); int x = (D(JoyButton.DpadRight) ? 1 : 0) - (D(JoyButton.DpadLeft) ? 1 : 0), y = (D(JoyButton.DpadDown) ? 1 : 0) - (D(JoyButton.DpadUp) ? 1 : 0); bool stick = x == 0 && y == 0;
        if (stick) { double sx = Input.GetJoyAxis(pad, JoyAxis.LeftX), sy = Input.GetJoyAxis(pad, JoyAxis.LeftY); if (Math.Abs(sx) > .55 || Math.Abs(sy) > .55) { if (Math.Abs(sx) >= Math.Abs(sy)) x = Math.Sign(sx); else y = Math.Sign(sy); } }
        if (x == 0 && y == 0) { linkHeld = (0, 0); return; } if (linkHeld != (x, y)) { linkHeld = (x, y); linkNext = linkT + .35; if (stick) LinkStep(x, y); } else if (linkT > linkNext) { linkNext = linkT + .1; LinkStep(x, y); }
    }
    /// where the others could find him: his own addresses on whatever nets he's on, the likeliest first, each with its code. (Only shown to him)
    string linkMine; string Addresses()
    {
        if (linkMine != null) return linkMine; var l = new List<string>(); foreach (string s in IP.GetLocalAddresses()) if (JoinCode(s) != null && !s.StartsWith("127.") && !s.StartsWith("169.254.") && !l.Contains(s)) l.Add(s);
        static int Late(string s) => s.StartsWith("192.168.") ? 0 : s.StartsWith("10.") ? 1 : Tail(s) ? 2 : 3; static bool Tail(string s) { var f = s.Split('.'); return f[0] == "100" && int.Parse(f[1]) is >= 64 and < 128; }
        l.Sort((a, b) => Late(a) != Late(b) ? Late(a).CompareTo(Late(b)) : string.CompareOrdinal(a, b)); if (l.Count > 3) l.RemoveRange(3, l.Count - 3); return linkMine = l.Count == 0 ? "none: this PC isn't on any network" : string.Join("   or   ", l.ConvertAll(s => $"{JoinCode(s)} ({(Tail(s) ? "Tailscale" : s)})"));
    }
    // ---------------------------------------------------------------- join codes: the host's address in eight letters, the last of it a check on the rest. Nobody else is asked anything, so it gets ye no further than the address would
    const string CodeLetters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";   // (no I, L, O or U: they're taken for something else)
    static byte CodeCheck(byte[] a) => (byte)(a[0] * 3 + a[1] * 7 + a[2] * 13 + a[3] * 29 + 90);
    /// 192.168.1.20 as XXXX-XXXX. Null if it's no address of that kind
    static string JoinCode(string at)
    {
        var f = (at ?? "").Split('.'); var a = new byte[4]; if (f.Length != 4) return null; for (int i = 0; i < 4; i++) if (!byte.TryParse(f[i], out a[i])) return null;
        ulong v = 0; foreach (byte b in a) v = v << 8 | b; v = v << 8 | CodeCheck(a); var o = new StringBuilder(); for (int i = 7; i >= 0; i--) { o.Append(CodeLetters[(int)(v >> i * 5 & 31)]); if (i == 4) o.Append('-'); } return o.ToString();
    }
    /// is it a code at all, and not an address or a PC's name (a name that long can be given with its port), and where it leads: null if it's been taken down wrong
    static bool IsCode(string s, out string at)
    {
        at = null; s = (s ?? "").Replace("-", "").Replace(" ", "").ToUpperInvariant().Replace('O', '0').Replace('I', '1').Replace('L', '1'); if (s.Length != 8 || s.Contains('.') || s.Contains(':')) return false;
        ulong v = 0; foreach (char c in s) { int k = CodeLetters.IndexOf(c); if (k < 0) return true; v = v << 5 | (uint)k; } var a = new[] { (byte)(v >> 32), (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8) }; if ((byte)v == CodeCheck(a)) at = $"{a[0]}.{a[1]}.{a[2]}.{a[3]}"; return true;
    }
    void LinkShow()
    {
        if (!paused) linkTyping = false; LinkHold(); linkP.Visible = hud.Visible && paused && !bigOpen && !jobBook; if (linkP.Visible) { linkP.Position = new(page.X / 2 - 720, Math.Max(10, Math.Min(page.Y / 2 + 322, page.Y - 226) - (linkTyping && byPad ? 170 : hosting ? 46 : 0))); linkP.Say(HashCode.Combine(link != null, hosting, joined, linkTyping, linkAt, linkSaid, mates.Count, HashCode.Combine((int)(ui * 2) % 2, byPad, pad, linkCol, linkRow, linkOut, linkOutAt, HashCode.Combine(linkOutSaid, halves, splitAlone)))); }
        tagP.Visible = mates.Count > 0; if (tagP.Visible) tagP.QueueRedraw();
    }
    void LinkCard(Piece p)
    {
        const float w = 1440; bool board = linkTyping && byPad; float h = board ? 274 : hosting ? 150 : 104; string host = byPad ? top : "O", join = byPad ? bottom : "I", split = byPad ? right : "K"; p.Plate(new Rect2(4, 5, w, h), new Color(0, 0, 0, .3f), 11); p.Plate(new Rect2(0, 0, w, h), Stamp.Paper, 11, 3, Stamp.Ink); float x = 22; void K_(string k, string s, float y = 36) { x += p.Key(k, x, y, 38) + 12; x += p.Text(Piece.Bold, s, x, y + 9, 26, Stamp.Ink) + 40; } void Under_2(string s) => p.Text(Piece.Plain, s, 22, 86, 24, Stamp.Ink);
        if (halves == Halves.Asking) { x += p.Text(Piece.Bold, "Player 2:", x, 45, 26, Stamp.Red) + 16; K_(byPad ? bottom : "A", "on yer own controller"); K_(byPad ? right : "Esc", "Never mind"); Under_2("Player 1 has the keyboard and mouse, or the other controller. It's the game twice over, so it wants a good PC"); return; }
        if (linkTyping) { x += p.Text(Piece.Bold, "Their code?", x, 45, 26, Stamp.Ink) + 16; p.Plate(new Rect2(x, 14, 560, 44), Colors.White, 6, 2, Stamp.Ink); p.Text(Piece.Bold, linkAt + ((int)(ui * 2) % 2 == 0 ? "|" : ""), x + 12, 45, 26, Stamp.Ink);
            if (board)
            {
                const float cw = 1396f / LinkCols, ch = 48; for (int r = 0; r < linkBoard.Length; r++) for (int c = 0; c < LinkCols; c++) { bool on = r == linkRow && c == linkCol; float cx = 22 + c * cw, cy = 72 + r * ch; p.Plate(new Rect2(cx + 3, cy + 2, cw - 6, ch - 4), on ? Stamp.Whin : Colors.White, 6, on ? 3 : 1, Stamp.Ink); p.Text(Piece.Bold, linkBoard[r][c].ToString(), cx + cw / 2, cy + 34, 28, Stamp.Ink, .5f); }
                x = 22; K_(bottom, "Put it in", 244); K_(left, "Rub one out", 244); K_(start, "Join them", 244); K_(right, "Never mind", 244); return;
            }
            x += 590; K_("Enter", "Join them"); K_("Esc", "Never mind"); Under_2("The join code off the host's screen, or their address. Ctrl+V puts in one ye've copied"); return; }
        if (link == null) { x += p.Text(Piece.Bold, "PLAY ONLINE", x, 45, 26, Stamp.Red) + 34; K_(host, "Be the host"); K_(join, "Join somebody"); K_(split, "Split screen"); Under_2(linkSaid != "" ? linkSaid : "One of ye's the host. The rest join, on the same version of the game"); return; }
        if (hosting) { x += p.Text(Piece.Bold, mates.Count == 0 ? "Ye're the host. Nobody's in yet" : $"Ye're the host. In with ye: {Names()}", x, 45, 26, Stamp.Ink) + 34; K_(host, "Stop it"); K_(split, halves == Halves.Off ? "Split screen" : "End split screen");
            if (splitAlone) { Under_2(halves == Halves.Loading ? "Player 2's half is on its way. Give it a minute" : "Player 2's money and jobs are kept by themselves, for the next time"); p.Text(Piece.Plain, "Only this PC can get in. For others to join as well: stop it, be the host, and split the screen after", 22, 128, 24, Stamp.Ink); return; }
            Under_2($"Join code in the one house:  {Addresses()}"); x = 22;
            if (linkOut == WayIn.Asking) p.Text(Piece.Plain, "Askin' yer router to let them in...", 22, 128, 24, Stamp.Ink); else if (linkOut == WayIn.Open) { x += p.Text(Piece.Bold, $"Join code over the internet:  {JoinCode(linkOutAt)}", x, 128, 26, Stamp.Ink) + 34; K_(join, "Shut it", 119); } else { K_(join, linkOut == WayIn.No ? "Try again" : "Let them in over the internet", 119); p.Text(Piece.Plain, linkOut == WayIn.No ? linkOutSaid : "It opens a way in on yer router, and shuts it when ye stop", x - 14, 128, 24, Stamp.Ink); } return; }
        x += p.Text(Piece.Bold, joined ? $"In with {Names()}" : $"Knockin' at {linkAt}...", x, 45, 26, Stamp.Ink) + 34; K_(host, "Leave"); Under_2("Yer jobs, money and stars are yer own. The people about are the host's, when ye're near them");
    }
    string Names() { var l = new List<string>(); foreach (var m in mates.Values) l.Add(m.Name); return CutTo(string.Join(", ", l), 42); }
    (double x, double y) MateIs(Mate m) => m.At.Is(Bearing.Driving) && m.C != null ? (m.C.Sim.X, m.C.Sim.Y) : m.W is { X: < 9e6 } w ? (w.X, w.Y) : (m.At.X, m.At.Y);
    // a name over each head, and a dot for each on the small map
    void LinkTags(Piece p)
    {
        foreach (var m in mates.Values)
        {
            if (!m.Seen) continue; var (x, y) = MateIs(m); var q = mini.On(x, y) - Hub; float most = MR - 10; if (q.Length() > most) q *= most / q.Length(); q += Hub; p.DrawCircle(q, 9, Stamp.Ink); p.DrawCircle(q, 6, Stamp.Leaf); if (m.At.Is(Bearing.Hid) || inRoom != null) continue;
            var h = Him(); if (Far(h.x, h.y, x, y) > 1500) continue; var at = P(x, (m.At.Is(Bearing.Driving) ? m.At.Cz : m.At.Z) + 42, y); if (cam.IsPositionBehind(at)) continue; var s = cam.UnprojectPosition(at) / scale; float w = Piece.Wide(Piece.Bold, m.Name, 20) + 18; p.Plate(new Rect2(s.X - w / 2, s.Y - 26, w, 28), new Color(Stamp.Ink, .72f), 7); p.Text(Piece.Bold, m.Name, s.X, s.Y - 5, 20, Stamp.Cream, .5f);
        }
    }
    void LinkBig(Piece p) { foreach (var m in mates.Values) { if (!m.Seen) continue; var (x, y) = MateIs(m); var q = bigMap.On(x, y); p.DrawCircle(q, 13, Stamp.Ink); p.DrawCircle(q, 9, Stamp.Leaf); p.Text(Piece.Bold, m.Name, q.X, q.Y - 18, 21, Stamp.Ink, .5f, 6, new Color(1, .98f, .9f, .92f)); } }
}
