using Godot;
using System;
using System.Collections.Generic;

/// Over the border and back with something in the boot: kerosene is cheap in the North, green diesel is dear there. He loads at a yard, drives over whichever road he fancies, and sells at another. The more he carries the slower it goes, and a good bump puts a drum in the sheugh.
/// Customs may be waiting on the Republic's side of a crossing. He hears which one when he loads, so he can go round; and if he meets them he can stop and chance it, slip them something, or not stop. Test: --smuggle
public partial class Car { /// what's in it, in drums, and what he gave for them
    /// Job: it belongs to the job being done; Was: what was in the car before it
    public class Haul { public string What; public int N, Paid; public bool Job; public Haul Was; } public Haul Hold; }
public partial class Main
{
    // ---- what, where, and how much. (Dear: against the usual price on that side. Letterkenny is a long way off, and pays for it)
    record Good(string Said, int North, int South); static readonly Dictionary<string, Good> Goods = new() { ["kero"] = new("kerosene", 30, 50), ["green"] = new("green diesel", 60, 42) };
    record Dealer(string Id, string Sells, string Buys, double Dear, string Who); static readonly Dealer[] Dealers = {
        new("fuels", "kero", "green", 1, "Near Enough Fuels"), new("pyard", "green", "kero", 1, "Packie's cousin"), new("lyard", "green", "kero", 1.1, "The Lifford yard"), new("lkoil", "green", "kero", 2, "Letterkenny Oil") };
    readonly Dictionary<string, double> glut = new(); double smell; int hauls, hauled; int lastCross = -1; double smellT;
    static int Holds(string kind) => kind switch { "polo" or "micra" or "subaru" => 2, "van" => 6, "tractor" => 4, _ => Showroom.Of(kind)?.Load ?? 2 };
    /// a drum of it, there, today
    int Price(string good, Dealer d) { var g = Goods[good]; bool n = d.Id is "fuels" or "boatN"; var r = new Random(days * 31 + d.Id.Length * 7 + good.Length * 1013 + d.Id[0]); double p = (n ? g.North : g.South) * (.92 + .16 * r.NextDouble()); if (good == d.Buys) p *= d.Dear * (1 - glut.GetValueOrDefault(d.Id)); if (d.Id == "fuels" && good == d.Sells && Owns("fuels")) p *= .85; return Math.Max(1, (int)Math.Round(p)); }
    /// what so many would come to if they're sold there: each one lowers the price of the next a little
    int Fetch(string good, Dealer d, int n) { double was = glut.GetValueOrDefault(d.Id), sum = 0; for (int i = 0; i < n; i++) { glut[d.Id] = Math.Min(.6, was + i * .005); sum += Price(good, d); } glut[d.Id] = was; return (int)sum; }

    void SmuggleMake()
    {
        keeps["smuggle"] = (() => FormattableString.Invariant($"{smell:0.0};{hauls};{hauled};{((keptSet ? keptHaul : mine?.Hold is { Job: true } j ? j.Was : mine?.Hold) is { } h ? $"{h.What}:{h.N}:{h.Paid}" : "")}"), s => { var f = s.Split(';'); smell = Math.Clamp(double.Parse(f[0], System.Globalization.CultureInfo.InvariantCulture), 0, 100); hauls = int.Parse(f[1]); hauled = int.Parse(f[2]); var q = f[3].Split(':'); keptHaul = q.Length == 3 && Goods.ContainsKey(q[0]) ? new Car.Haul { What = q[0], N = Math.Clamp(int.Parse(q[1]), 1, 40), Paid = int.Parse(q[2]) } : null; keptSet = true; });
        Crossed += n => { if (car?.Hold == null) return; int at = -1; double bd = 1500; var (x, y) = Street(); for (int i = 0; i < crossings.Count; i++) { double d = Far(crossings[i].X, crossings[i].Y, x, y); if (d < bd) { bd = d; at = i; } } smell = Math.Min(100, smell + (at >= 0 && at == lastCross ? 9 : 5)); lastCross = at; };
    }
    Car.Haul keptHaul; bool keptSet;
    /// loaded, it's a different car: slower away, slower altogether, and it doesn't care to turn
    void Weigh(Car c) { double f = c.Hold == null ? 0 : Math.Min(1, c.Hold.N / (double)Holds(c.Kind.Name)); var s = c.Sim; s.Accel = c.Kind.Accel * (1 - .3 * f); s.MaxSpeed = c.Kind.MaxSpeed * (1 - .14 * f); s.Turn = c.Kind.Turn * (1 - .12 * f); s.Mass = c.Kind.Mass * (1 + .25 * f); Tuned(c); }
    void Unload(Car c) { c.Hold = c.Hold is { Job: true } j ? j.Was : null; Weigh(c); }

    double fillT, loadAll, wasVx, wasVy; Car loadIn, wasCar; Dealer loadAt; int loadWant; string loadWhat;
    string yardSays = "";   // (the one offer that is taken from the wheel with a controller, stopped)
    double wasHX, wasHY;   // (put somewhere else, as when a job's tried again, is not a crash)
    void SmuggleOn(double dt)
    {
        if (!noKeys) { if (keptSet && car != mine && ownShown == owned[ownI]) { keptSet = false; mine.Hold = keptHaul; Weigh(mine); } foreach (string k in new List<string>(glut.Keys)) glut[k] = Math.Max(0, glut[k] - dt / 6000); smell = Math.Max(0, smell - dt / 60); }   // (a hundredth of the price a minute, and one of the smell)
        foreach (var d in drivers) if (d.C.Hold != null) Unload(d.C);   // (somebody else's now)
        if (car != null && car.Hold is { } h)
        {
            var s = car.Sim; if (wasCar == car && Far(s.X, s.Y, wasHX, wasHY) < 40) { double dv = Math.Sqrt((s.Vx - wasVx) * (s.Vx - wasVx) + (s.Vy - wasVy) * (s.Vy - wasVy)); if (dv > 90) { int n = Math.Min(h.N, 1 + (int)((dv - 90) / 120)); h.Paid -= h.Paid * n / h.N; h.N -= n; At("clang", s.X, s.Y, .8f); if (h.N <= 0) { Unload(car); Note("That's the last of it in the sheugh"); CheckOff(); } else { Weigh(car); Note(n == 1 ? $"That's one in the sheugh. {h.N} left" : $"That's {n} in the sheugh. {h.N} left"); } } }
            if (Burnt(car) || car.Ablaze) { Unload(car); Note("There goes the profit"); CheckOff(); }
        }
        wasCar = car; if (car != null) { wasVx = car.Sim.Vx; wasHX = car.Sim.X; wasHY = car.Sim.Y; wasVy = car.Sim.Vy; } if (Mans(car?.Hold != null, pal?.Car?.Hold != null)) CheckOn(dt);
        // filling it, a drum at a time
        if (loadIn != null)
        {
            if (car != loadIn || Math.Abs(car.Sim.Speed) > 25 || stars > 0) { loadIn = null; if (car?.Hold != null) CheckRoll(); return; } fillT -= dt; if (fillT > 0) return; fillT = .28; int each = Price(loadWhat, loadAt); if (loadWant <= 0 || money < each) { loadIn = null; At("latch", px, py, .8f); CheckRoll(); return; }
            Spend(each); car.Hold ??= new Car.Haul { What = loadWhat }; car.Hold.N++; car.Hold.Paid += each; loadWant--; Weigh(car); At("clang", car.Sim.X, car.Sim.Y, .35f, 1.2f); return;
        }
        if (run != null || inRoom != null || car == null || Math.Abs(car.Sim.Speed) > 25) return; foreach (var d in Dealers) { if (!yardAt.TryGetValue(d.Id, out var w)) continue; double far = Far(car.Sim.X, car.Sim.Y, w.x + Math.Cos(w.a) * 70, w.y + Math.Sin(w.a) * 70); if (far > 150) continue; var q = d; Offer(yardSays = stars > 0 ? $"{d.Who}: shut (get rid o' the lights)" : car.Hold?.What == d.Buys ? $"Sell {car.Hold.N} drums o' {Goods[d.Buys].Said}" : "Load her up", far, () => { if (stars > 0) Note("\"Not wi' them blue lights behind ye\""); else Deal(q); }); }
    }
    /// what only the one of them can be at at a time (a load past the customs, a net out): player 1, unless it's player 2 that is and he isn't
    bool Mans(bool me_, bool other) => pal == null || (noKeys ? me_ && !other : me_ || !other);
    void Deal(Dealer d)
    {
        var l = new List<(string words, int price, Action pick)>(); int room = Holds(car.Kind.Name) - (car.Hold?.N ?? 0); if (car.Hold is { } h && h.What == d.Buys) { int all = Fetch(h.What, d, h.N); l.Add(($"Sell all {h.N} for €{all} (ye gave €{h.Paid})", 0, () => Sold(d, all))); }
        if (car.Hold != null && car.Hold.What != d.Sells) l.Add(("\"Empty that first, and then we'll talk\"", 0, null));
        else if (room <= 0) l.Add(("\"She's sittin' on her axles. Away on\"", 0, null));
        else { int each = Price(d.Sells, d); void Row(int n) { if (n > 0 && n <= room) l.Add(($"{n} {(n == 1 ? "drum" : "drums")} o' {Goods[d.Sells].Said}, €{each} a drum", each * n, () => { loadIn = car; loadAt = d; loadWhat = d.Sells; loadWant = n; fillT = .4; })); } Row(room); if (room > 3) Row(room / 2); if (room > 1) Row(1); }
        l.Add(("Who's givin' what for it?", 0, () => { string best = ""; int top = 0; foreach (var o in Dealers) if (o.Buys == d.Sells) { int p = Price(o.Buys, o); if (p > top) { top = p; best = $"{o.Who} is givin' €{p} a drum for {Goods[o.Buys].Said}"; } } Note($"\"{best}. Ye never heard it from me\""); })); Trading(d.Id, l, () => Deal(d)); Menu(d.Who.ToUpperInvariant(), l);
    }
    void Sold(Dealer d, int all)
    {
        var h = car.Hold; glut[d.Id] = Math.Min(.6, glut.GetValueOrDefault(d.Id) + h.N * .005); hauls++; hauled += h.N; int made = all - h.Paid; Unload(car); Earn(all); At("paper", px, py, .9f); CheckOff(); Note(made > 0 ? One(new[] { $"\"Grand stuff.\" That's €{made} clear", $"€{made} to the good, and not a stamp on it", $"\"Same time the morra?\" €{made} clear" }, spareDice) : $"Ye lost €{-made} on that. There's businessmen and there's Dezzie"); KeepNow();
    }

    // ---------------------------------------------------------------- customs
    class Check_ { public Crossing At; public double X, Y, A; public Car C; public Walker[] Men; public Node3D Things; public bool Done, Told, Asked; public double Side; } Check_ check; Kit coneKit; Mesh checkMesh;
    double Odds_(Crossing c) => c.Code <= 2 ? .32 + smell * .006 : .10 + smell * .004;
    /// he's away with a load: is there anybody waiting, and where? He hears of it, whoever he bought it from
    void CheckRoll()
    {
        if (check != null || car?.Hold == null || run != null) return; var (hx, hy) = Street(); var l = new List<Crossing>(crossings); while (l.Count > 0) { int i = spareDice.Next(l.Count); var c = l[i]; l.RemoveAt(i); if (spareDice.NextDouble() >= Odds_(c)) continue; if (CheckPut(c, hx, hy)) { Note($"Word is there's lamps lit on {c.Name.ToLowerInvariant()}. There's other roads"); return; } } Note(One(new[] { "Nobody's seen a customs man all day. Away on", "All quiet on the line, they say", "They're all at a weddin' in Convoy. Away ye go" }, spareDice));
    }
    bool CheckPut(Crossing c, double hx, double hy)
    {
        foreach (double far in new[] { 480.0, 560, 400, 640, 320 })
        {
            var p = Along(c, false, far); if (Far(p.x, p.y, hx, hy) < 900) continue; double hw = traffic.ND[p.at].Hw, ca = Math.Cos(p.a), sa = Math.Sin(p.a); foreach (double side in new[] { 1.0, -1 })
            {
                (double x, double y) O(double v, double u) => (p.x + ca * v - sa * u * side, p.y + sa * v + ca * u * side); bool ok = true; foreach (double v in new[] { -36.0, 0, 36 }) { var q = O(v, hw + 24); ok &= Bare(q.x, q.y, 22) && !feel.Wet(q.x, q.y, 24); } if (!ok) continue;
                var k = new Check_ { At = c, X = p.x, Y = p.y, A = p.a, Side = side }; var at = O(0, hw + 24); k.C = kinds["landy"].Make(root, feel, new Color(.012f, .03f, .11f)); k.C.Kept = true; Add(k.C); SetCar(k.C, at.x, at.y, p.a); k.C.Sim.Player = false;
                k.Men = new Walker[2]; for (int i = 0; i < 2; i++) { var m = O(i == 0 ? 52 : -50, hw + 8); double face = Math.Atan2(p.y - m.y, p.x - m.x); var w = new Walker { B = people.Make(root, gardaKind, spareDice.NextDouble()), Stays = true, X = m.x, Y = m.y, Face = face, StayX = m.x, StayY = m.y, StayFace = face, A = Near(m.x, m.y) }; w.To = traffic.ND[w.A].To[0]; folk.Add(w); k.Men[i] = w; }
                k.Things = new Node3D(); root.AddChild(k.Things); void Stand_(Mesh m, double v, double u, double turn) { var q = O(v, u); k.Things.AddChild(new MeshInstance3D { Mesh = m, MaterialOverride = frontMat, Transform = new Transform3D(new Basis(Vector3.Up, (float)-turn), new Vector3((float)q.x, (float)feel.Ground(q.x, q.y), (float)q.y)), VisibilityRangeEnd = 460 }); }
                foreach (double v in new[] { -86.0, -64, 64, 86 }) Stand_(ConeMesh, v, hw - 3, 0); foreach (double v in new[] { 110.0, -110 }) Stand_(BoardMesh, v, hw + 10, p.a + (v > 0 ? 0 : Math.PI)); check = k; return true;
            }
        }
        return false;
    }
    Mesh coneM, boardM; Mesh ConeMesh { get { if (coneM != null) return coneM; var k = new Kit(); var red = Kit.Of(Stuff.Paint, "e2501c", .3f); var white = Kit.Of(Stuff.Paint, "f2f2ee", .4f); k.Box(0, 0, 0, 8, .8f, 8, Kit.Of(Stuff.Leather, "2a2a2c", .1f)); k.Turned(0, .8f, 0, red, 12, 3.1f, 0, 2.2f, 4.4f); k.Turned(0, .8f, 0, white, 12, 2.2f, 4.4f, 1.4f, 8); k.Turned(0, .8f, 0, red, 12, 1.4f, 8, .6f, 12, 0, 12); return coneM = k.Mesh(); } }
    Mesh BoardMesh { get { if (boardM != null) return boardM; var k = new Kit(); var leg = Kit.Of(Stuff.Metal, "8a8d90", .4f); foreach (int s in new[] { -1, 1 }) { k.Pipe(.6f, leg, 6, new(-4, 0, s * 13), new(1, 30, s * 13)); k.Pipe(.6f, leg, 6, new(6, 0, s * 13), new(1, 30, s * 13)); } k.Box(1.8f, 12, 0, 1.2f, 20, 34, Kit.Of(Stuff.Paint, "14305c", .3f), 0, .3f); k.Card(2.6f, 22, 0, 32, 18, 0, customsArt, .7f, .3f, 6); return boardM = k.Mesh(); } }
    Rect2 customsArt;
    void CheckOff() { if (check == null) return; if (car?.Hold == null) check.Done = true; }
    void CheckGone() { var k = check; check = null; foreach (var w in k.Men) if (folk.Contains(w)) Unstand(w); k.Things.QueueFree(); if (AtWheel(k.C)) { k.C.Kept = false; return; } Clear(k.C, true); Mend(k.C); cars.Remove(k.C); sims.Remove(k.C.Sim); if (knownCar == k.C) knownCar = null; if (cameIn == k.C) cameIn = null; k.C.Root.QueueFree(); }
    void CheckOn(double dt)
    {
        if (check is not { } k) return; var (hx, hy) = Street(); double d = Far(hx, hy, k.X, k.Y); if (d > 1600 && !Seen(k.X, k.Y) && (k.Done || run != null) || d > 400000) { CheckGone(); return; } if (k.Done || car == null || inRoom != null || run != null) return; bool up = k.Men[0].Mood == Mood.Calm || k.Men[1].Mood == Mood.Calm; if (!up) { k.Done = true; return; }
        if (d < 1500 && !k.Told && car.Hold != null) { k.Told = true; Note("Blue lamps ahead. Stop for them, or turn while ye can"); } double v = Math.Abs(car.Sim.Speed), side = (hx - k.X) * Math.Cos(k.A) + (hy - k.Y) * Math.Sin(k.A);
        if (k.Side is 1 or -1 && d < 260) k.Side = side < 0 ? -2 : 2;   // (which side of them he came from)
        if (d < 120 && v < 25 && !k.Asked) { k.Asked = true; car.Sim.Speed = car.Sim.Vx = car.Sim.Vy = 0; Declare(k); return; }
        if (Math.Abs(k.Side) == 2 && d < 420 && (k.Side < 0 ? side > 70 : side < -70)) { k.Done = true; if (car.Hold == null) { Note(v > 60 ? "\"HI! That was a STOP sign!\"" : "\"Away on, Dezzie\""); return; } bool big = car.Kind.Name is "tanker" or "boxlorry"; At("clang", hx, hy, .5f, 1.4f); Note("Straight through them! They're on the radio"); Wanted(big ? 3 : 2); hunted = true; }
        else if (Math.Abs(k.Side) == 2 && d > 700) { k.Side = 1; smell = Math.Min(100, smell + 4); }   // (turned at the sight of them. They wrote that down)
    }
    /// is it found? The fuller it is the likelier, and a van full of drums is hard to miss
    double Found_(Car c) => c.Hold == null ? 0 : Math.Min(.92, .25 + .5 * Math.Min(1, c.Hold.N / (double)Holds(c.Kind.Name)) + (c.Kind.Name is "pickup" or "tractor" ? .15 : 0));
    void Declare(Check_ k)
    {
        if (car.Hold is not { } h) { k.Done = true; Note(One(new[] { "\"Yer brakes are desperate. Away on\"", "\"Anythin' to declare? No? Pity. It's a long shift\"", "\"That's a sandwich. I'm keepin' it\"" }, spareDice)); return; }
        int worth = h.N * 45, slip = 20 + worth / 5; void Look(double p, string none) { if (spareDice.NextDouble() < p) Caught(k); else { k.Done = true; smell = Math.Max(0, smell - 5); Note(none); } }
        Menu("ANYTHIN' TO DECLARE?", new() { ("\"Nothin' but me age\"", 0, () => Look(Found_(car), "\"Aye, right. Away on before I look in the back\"")), ("\"A wee somethin' for yerself\"", slip, () => { Spend(slip); Look(.25, "\"I never seen ye.\" He never did, either"); }), ("\"Holy water. For the parish\"", 0, () => Look(Math.Min(.95, Found_(car) * (spareDice.Next(3) == 0 ? .4 : 1.15)), "\"God bless ye.\" He blessed himself")), ("Put the foot down", 0, () => { k.Asked = true; Note("Away ye go!"); }) });
    }
    void Caught(Check_ k) { var h = car.Hold; int fine = Math.Min(money, h.N * 45 / 4); k.Done = true; Unload(car); if (fine > 0) Earn(-fine); smell = Math.Min(100, smell + 12); Note($"\"Would ye look at that.\" They have the lot, and €{fine} on top"); At("clang", car.Sim.X, car.Sim.Y, .7f); }
}
