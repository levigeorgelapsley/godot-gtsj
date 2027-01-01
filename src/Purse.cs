using Godot;
using System;
using System.Collections.Generic;

/// What makes the money matter: what it costs him to be lifted or killed, the cars that are his, and Wee Hughie, who buys, sells, sprays and minds them.
/// Lifted: 40 a star of the worst he had, never over three tenths of what he has; at three stars and up they keep the gun in his hand, and sell it back at any Garda station. Killed: the hospital takes a tenth. Never in the middle of a job: trying it again is free.
/// The first car is always his, for nothing. Test: --purse
public partial class Main
{
    // ---- losing
    double played, pensionAt = -1e9; int worstStars, tillsDay = -1, tillsN; bool dyingInJob; readonly List<(string id, int rounds)> held = new(); string lostSay = "";
    /// they have him: what it costs. Called as he's lifted
    void Fined()
    {
        lostSay = ""; if (run != null || dyingInJob) return; int s = Math.Max(stars, worstStars), n = Math.Min(40 * s, money * 3 / 10); if (n > 0) { Earn(-n); lostSay = $"The fine was €{n}"; }
        if (s >= 3 && weapon > 0 && arms[weapon].Id != "hurl") { int own = 0; for (int i = 1; i < Gid.All; i++) if (has[i] && arms[i].Id != "hurl") own++; if (own > 1) { int i = weapon; held.RemoveAll(h => h.id == arms[i].Id); held.Add((arms[i].Id, loaded[i] + spare[i])); has[i] = false; loaded[i] = spare[i] = 0; weapon = 0; loadT = 0; lostSay += (lostSay == "" ? "They" : ", and they") + $" kept {arms[i].Name.ToLowerInvariant()}"; } }
        worstStars = 0;
    }
    /// dead, and patched up again
    void Hospital() { int n = Math.Min(money, Math.Clamp(money / 10, 15, 400)); if (dyingInJob || n <= 0) { Say("Patched up, and thrown back out on the road"); return; } Earn(-n); Say($"Patched up, and thrown back out on the road. The hospital wanted €{n}"); }
    void GunsBack(List<(string words, int price, Action pick)> l) { foreach (var (id, rounds) in held.ToArray()) { int i = GunNo(id); if (i < 0) continue; int cost = Math.Max(10, arms[i].Price * 4 / 10); l.Add(Buy($"Yer own {arms[i].Name.ToLowerInvariant().Replace("the ", "")}, out o' the evidence room", cost, () => { held.RemoveAll(h => h.id == id); GiveGun(id, rounds); Chat(barman, AtBlitmans ? "Sign here. Yer REAL name, Dezzie" : "Sign here. Not yer real name", 3); }, "garda")); } }
    /// one till is a lark. Two in the one day, and they're waiting on him
    void TillDone() { if (tillsDay != days) { tillsDay = days; tillsN = 0; } if (++tillsN > 1) Crime(px, py, 1); }

    // ---- the cars that are his
    partial class Owned { public string Kind; public uint Paint; public bool Burnt; }
    readonly List<Owned> owned = new(); int ownI; Owned ownShown; Car cameIn; int soldDay = -1; readonly List<string> sold = new(); const int Shed = 6;
    static readonly Dictionary<string, (string said, int value)> First5 = new() { ["micra"] = ("the wee car", 300), ["polo"] = ("the hatchback", 400), ["van"] = ("the post van", 500), ["tractor"] = ("the tractor", 700), ["subaru"] = ("the rally car", 800) };
    static string CarSaid(string kind) => First5.TryGetValue(kind, out var f) ? f.said : Showroom.Of(kind)?.Said ?? "the car"; static int Worth(string kind) => First5.TryGetValue(kind, out var f) ? f.value : Showroom.Of(kind)?.Value ?? 200;
    static readonly (string name, uint paint)[] Sprays = { ("Fire engine red", 0xb3202c), ("County blue", 0x1d56a8), ("Bog green", 0x2c5a40), ("Wedding white", 0xe8e6de), ("Funeral black", 0x1b1d20), ("Whin yellow", 0xe3b21c), ("Sure it's only primer", 0x8a8f96), ("Hen party pink", 0xe0559a) };
    Car OwnMake(Owned o) { var c = kinds[o.Kind].Make(root, feel, o.Paint != 0 ? new Color((o.Paint << 8) | 255).SrgbToLinear() : null); Dress(c, o); return c; }
    /// the one he has out goes in, and this one comes out where it stood, or there
    void Bring(int i, (double x, double y, double a)? at = null)
    {
        i = Math.Clamp(i, 0, owned.Count - 1); if (car == mine) return; if (pal != null && (pal.Car == mine || pal.His.ride == mine || pal.His.jack?.C == mine)) { PalSwap(); try { JackStop(); if (ride != null) RideOut(true); if (car != null) { car.Sim.Speed = car.Sim.Vx = car.Sim.Vy = 0; PalOut(); } } finally { PalSwap(); } }   /* (the other one's sitting in it: out he gets) */ var o = owned[i]; ownI = i; ownShown = o; var old = mine; var s = old.Sim; var c = OwnMake(o); c.Sim.Player = true; Clear(old, true); Mend(old); if (knownCar == old) knownCar = null; if (cameIn == old) cameIn = null; int k = cars.IndexOf(old), j = sims.IndexOf(s); if (k >= 0) cars[k] = c; else cars.Add(c); if (j >= 0) sims[j] = c.Sim; else sims.Add(c.Sim); mine = c; if (old.Hold is { } h && !Burnt(old)) { int n = Math.Min(h.N, Holds(o.Kind)); c.Hold = new Car.Haul { What = h.What, N = n, Paid = h.Paid * n / h.N, Job = h.Job, Was = h.Was }; Weigh(c); if (n < h.N) Note($"There was only room for {n} o' the drums"); } old.Root.QueueFree(); var p = at ?? (s.X, s.Y, s.Angle); SetCar(c, p.x, p.y, p.a);
    }
    void OwnRead(string s)
    {
        var f = s.Split(' ', StringSplitOptions.RemoveEmptyEntries); var l = new List<Owned>(); for (int i = 1; i < f.Length; i++) { var q = f[i].Split(':'); if (q.Length == 3 && kinds.ContainsKey(q[0])) l.Add(new Owned { Kind = q[0], Paint = uint.Parse(q[1]), Burnt = q[2] == "1" }); } if (l.Count == 0) l.Add(new Owned { Kind = args.GetValueOrDefault("mine", "polo") }); owned.Clear(); owned.AddRange(l); ownI = f.Length > 0 ? Math.Clamp(int.Parse(f[0]), 0, l.Count - 1) : 0; if (owned[ownI].Burnt) ownI = 0;
    }
    void PurseMake()
    {
        owned.Add(new Owned { Kind = args.GetValueOrDefault("mine", "polo"), Paint = args.TryGetValue("sprayed", out var sp) ? Convert.ToUInt32(sp, 16) : 0 }); ownShown = owned[0];
        keeps["cars"] = (() => ownI + string.Concat(owned.ConvertAll(o => $" {o.Kind}:{o.Paint}:{(o.Burnt ? 1 : 0)}")), OwnRead);
        keeps["purse"] = (() => FormattableString.Invariant($"{played:0};{pensionAt:0};{string.Join(",", held.ConvertAll(h => h.id + ":" + h.rounds))}"), s => { var f = s.Split(';'); var I = System.Globalization.CultureInfo.InvariantCulture; played = double.Parse(f[0], I); pensionAt = double.Parse(f[1], I); held.Clear(); foreach (var q in f[2].Split(',', StringSplitOptions.RemoveEmptyEntries)) { var h = q.Split(':'); if (GunNo(h[0]) > 0) held.Add((h[0], int.Parse(h[1]))); } });
    }

    // ---- Wee Hughie, before his garage
    Walker hughie; double hughieT, sunkT;
    void PurseOn(double dt)
    {
        played += dt; if (stars > 0) worstStars = Math.Max(worstStars, stars); else if (liftT < 0 && meRag == null) worstStars = 0;
        if (life <= 0 && run != null) dyingInJob = true; else if (life > 0 && liftT < 0) dyingInJob = false; if (car != null) cameIn = car;
        // (read back from the save, or everything put back as it was the first day)
        if (ownShown != owned[ownI] && car != mine) Bring(ownI);
        // burnt out, and he's away from it: what's left goes to Hughie, and he has the oul' one again
        if (ownI > 0 && car != mine && wrecks.TryGetValue(mine, out var w) && w.Dead > 12 && w.Unseen > 8) { var o = owned[ownI]; o.Burnt = true; var h = JobPlace("home"); Bring(0, KerbCar(h.x, h.y)); Note($"Hughie has what's left o' {CarSaid(o.Kind)}. Yer own one's outside the house"); }
        // at the bottom of the river, and he's away from it: somebody pulls it out, and it's outside the house
        if (car == mine || Burnt(mine) || !Sunk(mine)) sunkT = 0; else if ((sunkT = Seen(mine.Sim.X, mine.Sim.Y) || Far(mine.Sim.X, mine.Sim.Y, px, py) < 300 ? 0 : sunkT + dt) > 8) { sunkT = 0; var home = JobPlace("home"); var kerb = KerbCar(home.x, home.y); SetCar(mine, kerb.x, kerb.y, kerb.a); Note("They pulled yer car out o' the river. It's outside the house, drippin'"); }
        if (args.ContainsKey("jobs")) return; var g = JobPlace("garage"); var (hx, hy) = Street(); double d = Far(hx, hy, g.x, g.y); hughieT -= dt;
        if (hughie == null) { if (hughieT <= 0 && d < 1500 && (d > 300 || !Seen(g.x, g.y)) && run == null && indoors == null) HughieOut(YardSpot("garage")); } else if (d > 2100 || run != null || hughie.Mood == Mood.Dead && d > 700) { Unstand(hughie); hughie = null; hughieT = 4; }
        if (car != null || run != null || inRoom != null || hughie == null || hughie.Mood != Mood.Calm) return; HomeAgain(hughie, dt); HughieSays();
    }
    void HughieSays()
    {
        if (car != null || run != null || inRoom != null || hughie == null || hughie.Mood != Mood.Calm) return; double n = Far(px, py, hughie.X, hughie.Y); if (n < 34) Offer(stars > 0 ? "Hughie's shut (get rid o' the guards)" : "See Hughie about a car", n, () => { if (stars > 0) Note("\"Not wi' THEM after ye! Come back when ye're quiet\""); else Yard(); });
    }
    void HughieOut((double x, double y, double face) g) { hughie = new Walker { B = people.Make(root, 4, spareDice.NextDouble()), Stays = true, X = g.x, Y = g.y, Face = g.face, StayX = g.x, StayY = g.y, StayFace = g.face, A = Near(g.x, g.y) }; hughie.To = traffic.ND[hughie.A].To[0]; folk.Add(hughie); }
    /// the three he's after the day: half of what they're worth, not a fifth. The same three all day
    string[] Board() { var l = new List<string>(); foreach (var k in kinds.Keys) if (k is not ("asu" or "lorry")) l.Add(k); l.Sort(string.CompareOrdinal); var r = new Random(9176 + days * 7919); var o = new string[3]; for (int i = 0; i < 3; i++) { int j = r.Next(l.Count); o[i] = l[j]; l.RemoveAt(j); } return o; }
    int Offered(Car c) { if (soldDay != days) { soldDay = days; sold.Clear(); } if (CopOf(c) != null) return 300; string k = c.Kind.Name; int n = Worth(k) * (Array.IndexOf(Board(), k) >= 0 ? 5 : Owns("garage") ? 3 : 2) / 10; return Math.Max(5, sold.Contains(k) ? n / 2 : n); }
    /// what he cameIn in, if it's here, isn't his, and isn't some job's
    Car Hot() { var g = JobPlace("garage"); return cameIn != null && cameIn != mine && cameIn != car && !PalHas(cameIn) && cars.Contains(cameIn) && !Burnt(cameIn) && !cameIn.Ablaze && !cameIn.Kept && JobOf(cameIn) == null && Far(cameIn.Sim.X, cameIn.Sim.Y, g.x, g.y) < 420 ? cameIn : null; }
    void SellHot(Car c)
    {
        int n = Offered(c); string k = c.Kind.Name; Clear(c, true); if (CopOf(c) is { } q) Off(q); else if (parks.IndexOf(c) is >= 0 and var pk) { /* (one of the parked ones goes back among them, to be at some other kerb another day) */ if (knownCar == c) knownCar = null; sold.Add(k); lifted.Remove(c); if (alarmed == c) alarmed = null; c.Hold = null; Weigh(c); Away(c, pk); } else { if (knownCar == c) knownCar = null; sold.Add(k); int i = Ahead(px, py, 2000); c.Sim.Player = false; if (i >= 0) { var v = new Traffic.Driver { C = c, V0 = k == "tractor" ? 110 : Showroom.Of(k)?.V0 is > 0 and var z ? z : 190 }; Another(v); traffic.Put(v, i); drivers.Add(v); } }
        cameIn = null; Earn(n); At("paper", px, py, .9f); Note(One(new[] { $"\"€{n}. I never seen it, and I never seen you\"", $"\"€{n}. It'll be in bits by teatime\"", $"\"€{n}, and I'm robbin' meself\"" }, spareDice));
    }
    void Yard()
    {
        if (ownI > 0 && car != mine && Burnt(mine)) { owned[ownI].Burnt = true; Bring(0, YardKerb()); }   // (burnt out just now: he can't sell it whole)
        var l = new List<(string words, int price, Action pick)>(); if (Hot() is { } c) { int n = Offered(c); l.Add(($"Sell {(CopOf(c) != null ? "the GARDA CAR. God" : CarSaid(c.Kind.Name))}: he'll give ye €{n}", 0, () => SellHot(c))); }
        l.Add(("What are ye after the day?", 0, () => { var b = Board(); Note($"\"Half price for these: {CarSaid(b[0])}, {CarSaid(b[1])}, or {CarSaid(b[2])}. A fifth for the rest\""); })); l.Add(("Buy a car", 0, BuyCar)); l.Add(($"Yer own cars ({owned.Count})", 0, MyCars)); var o = owned[ownI]; if (Showroom.From.ContainsKey(o.Kind)) l.Add(($"Spray {CarSaid(o.Kind)}", 0, Spray)); Trading("garage", l, Yard); Menu("HUGHIE'S", l);
    }
    (double x, double y, double a) YardKerb() { var g = JobPlace("garage"); return KerbCar(g.x, g.y, 40); }
    void BuyCar()
    {
        var l = new List<(string words, int price, Action pick)>(); if (owned.Count >= Shed) { Note("\"The shed's full. Sell me one first\""); return; } var k = new List<string>(kinds.Keys); k.RemoveAll(x => x is "asu" or "lorry"); k.Sort((a, b) => Worth(a).CompareTo(Worth(b)));
        foreach (var x in k) l.Add(Buy(char.ToUpperInvariant(CarSaid(x)[0]) + CarSaid(x)[1..], Worth(x), () => { owned.Add(new Owned { Kind = x }); Bring(owned.Count - 1, YardKerb()); Note($"\"She's yours. {One(new[] { "One careful owner, and then the rest o' them", "Don't open the boot", "The noise is normal", "Brakes is extra" }, spareDice)}\""); KeepNow(); })); Menu("HUGHIE'S: ALL LEGAL, NEARLY", l);
    }
    void MyCars()
    {
        var l = new List<(string words, int price, Action pick)>(); for (int j = 0; j < owned.Count; j++) { int i = j; var o = owned[i]; string n = char.ToUpperInvariant(CarSaid(o.Kind)[0]) + CarSaid(o.Kind)[1..]; if (o.Burnt) l.Add(Buy(n + ": put back together", Worth(o.Kind) / 4, () => { o.Burnt = false; Bring(i, YardKerb()); KeepNow(); })); else l.Add((i == ownI ? n + ": bring it round here" : n + ": take it out", 0, () => Bring(i, YardKerb()))); }
        if (ownI > 0) { var o = owned[ownI]; int v = Worth(o.Kind) / 2; l.Add(($"Sell him {CarSaid(o.Kind)}: €{v}", 0, () => { int was = ownI; Bring(0, YardKerb()); owned.RemoveAt(was); Earn(v); KeepNow(); })); } Menu("YER OWN CARS", l);
    }
    void Spray() { var l = new List<(string words, int price, Action pick)>(); foreach (var (name, paint) in Sprays) l.Add(Buy(name, Owns("garage") ? 0 : 60, () => { owned[ownI].Paint = paint; bool known = knownCar == mine; Bring(ownI, YardKerb()); if (known) knownCar = null; Synth(Sound.Wave.Hiss, 5000, 3000, 1.2f, .12f, px, py); Note("\"Don't lean on it till Thursday\""); KeepNow(); })); Menu("A TIN O' PAINT AND A BRUSH", l); }
}
