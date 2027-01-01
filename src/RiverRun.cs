using Godot;
using System;
using System.Collections.Generic;

/// Smuggling by water. The Ferryman, on a jetty on the far side, has kerosene and wants green diesel; Packie's nephew, on one on this side, has diesel and wants kerosene. The drums go in the boat, eight at the most, and there's no road, no crossing and no cones between the two of them: only the customs launch (Patrol.cs).
/// A good dunt puts one over the side, and he can put them all over himself if the launch is coming. They float, and can be lifted again. The prices and how badly the customs want him are Smuggle.cs's. Test: --river; --river=FOLDER for pictures
public partial class Main
{
    static readonly Dealer FarMan = new("boatN", "kero", "green", 1.15, "The Ferryman"), NearMan = new("boatS", "green", "kero", 1.15, "Packie's nephew"); const int BoatHolds = 8;
    sealed class Quay { public Dealer D; public Craft At; public double X, Y, A; public Walker W; public int Kind; } readonly List<Quay> quays = new();
    Craft cargoIn, riverFill; string cargoWhat; int cargoN, cargoPaid, riverWant, riverBack; double riverT, customsT = -1, rvx, rvy; Quay riverAt; Craft rWas; readonly List<Node3D> cargoDrawn = new(); string drawnWas = ""; static readonly Dictionary<string, Mesh> drumM = new();
    sealed class Afloat_ { public Node3D N; public double X, Y, Z, T, A; public string What; public int Paid; } readonly List<Afloat_> loose = new();

    void RiverMake()
    {
        // (the boat isn't saved, so what he gave for what was in it is handed back)
        keeps["river"] = (() => (cargoPaid + riverBack).ToString(), s => { foreach (var d in loose) d.N.QueueFree(); loose.Clear(); riverBack = int.Parse(s); cargoN = cargoPaid = 0; cargoIn = null; }); if (jetties.Count < 2) return; var v = feel.Towns.Find(q => q.Name == "ST JOHNSTON"); var c = feel.Towns.Find(q => q.Name == "CARRIGANS");
        int Best(bool north, double x, double y) { int b = -1; double bd = 1e9; for (int i = 0; i < jetties.Count; i++) { var j = jetties[i]; if (North(j.x, j.y) != north || BesideJetty(j) is not { } p || gafferAt is { } G && Far(p.x, p.y, G.x, G.y) < 400) continue; double d = Far(j.x, j.y, x, y); if (d < bd) { bd = d; b = i; } } return b; }
        foreach (var (d, north, t) in new[] { (NearMan, false, c), (FarMan, true, v) }) { int i = Best(north, t.X, t.Y); if (i < 0) continue; var p = BesideJetty(jetties[i]).Value; var q = new Quay { D = d, At = Moored(jetties[i]), X = p.x, Y = p.y, A = p.a, Kind = north ? KindNamed("farmer") : KindNamed("lad") }; q.W = Stand(q.Kind, q.X, q.Y, q.A); quays.Add(q); spots.Add(new Spot { Id = d.Id, Name = d.Who, Kind = "drum", Town = "", X = q.X, Y = q.Y }); double ca = Math.Cos(q.A), sa = Math.Sin(q.A); for (int k = 0; k < 5; k++) { double u = -5 - k % 3 * 9.4 + (k > 2 ? 4.7 : 0), w = 14, x = q.X - ca * u * .3 + sa * (w + k % 3 * 9.2 + (k > 2 ? 4.6 : 0)), y = q.Y - sa * u * .3 - ca * (w + k % 3 * 9.2 + (k > 2 ? 4.6 : 0)); var n = Drum(k == 4 ? d.Buys : d.Sells); n.Position = new((float)x, (float)feel.Ground(q.X, q.Y) - .6f + (k > 2 ? 13.2f : 0), (float)y); root.AddChild(n); } feel.Flag(q.X - 40, q.Y - 40, q.X + 40, q.Y + 40, 26); }
    }
    Craft Moored((double x, double y, double a, double z) j) { Craft b = null; foreach (var c in craft) if (c.Nets && (b == null || Far(c.HomeX, c.HomeY, j.x, j.y) < Far(b.HomeX, b.HomeY, j.x, j.y))) b = c; return b; }
    /// a flat enough bit of bank beside a jetty for somebody to stand on, looking at the water
    (double x, double y, double a)? BesideJetty((double x, double y, double a, double z) J)
    {
        double ca = Math.Cos(J.a), sa = Math.Sin(J.a), best = 1e9; (double x, double y, double a)? at = null; foreach (double back in new[] { 20.0, 36, 52, 70, 90, 115, 145 }) foreach (double side in new[] { 30.0, -30, 46, -46, 64, -64 }) { double x = J.x - ca * back - sa * side, y = J.y - sa * back + ca * side, g = feel.Ground(x, y); if (!Bare(x, y, 24) || feel.Water(x, y, out _) < 14 || feel.OnCars(x, y, 12)) continue; double steep = 0; foreach (var (ox, oy) in new[] { (16, 0), (-16, 0), (0, 16), (0, -16) }) steep = Math.Max(steep, Math.Abs(feel.Ground(x + ox, y + oy) - g)); double bad = steep * 12 + back + Math.Abs(side) * .5; if (bad < best && steep < 9) { best = bad; at = (x, y, Math.Atan2(J.y - y, J.x - x)); } } return at;
    }
    Node3D Drum(string what) { if (!drumM.TryGetValue(what, out var m)) { var f = new Forge(); string hex = what == "kero" ? "#2a5f9e" : "#2f7a3a"; f.Of(hex, .4f).Turned(Vector3.Zero, Vector3.Up, 0, 0, 0, 4.1f, .5f, 4.35f, 4.2f, 4.2f, 4.6f, 4.45f, 5, 4.2f, 8.4f, 4.2f, 8.8f, 4.45f, 9.2f, 4.2f, 12.6f, 4.35f, 13, 4.1f, 12.7f, 3.9f, 12.6f, 0).Of("#c8ccd0", .7f).Turned(new(2.4f, 12.5f, 0), Vector3.Up, 0, .8f, .6f, .8f, .6f, 0); drumM[what] = m = f.Mesh(); } return new MeshInstance3D { Mesh = m, MaterialOverride = gunMat, VisibilityRangeEnd = 420 }; }

    void RiverOn(double dt)
    {
        if (args.ContainsKey("river")) RiverTest(dt); if (riverBack > 0) { money += riverBack; riverBack = 0; Note("The boat's away, but ye got yer money back for the drums"); } if (quays.Count < 2) return; foreach (var q in quays) if (!folk.Contains(q.W) || q.W.Mood == Mood.Dead && Far(q.X, q.Y, px, py) > 1300) { if (folk.Contains(q.W)) Unstand(q.W); q.W = Stand(q.Kind, q.X, q.Y, q.A); }
        var c = pal != null && cargoIn != null && pal.Boat == cargoIn ? pal.Boat : boat; if (cargoN > 0)
        {
            if (cargoIn != c && Far(cargoIn.X, cargoIn.Y, px, py) > 3400) { DrumsGone(); Note("Somebody's come on yer boat. That's the drums away"); }
            // heavy, she's slower; and a dunt puts one over the side
            else if (c == cargoIn) { c.V -= c.V * .22 * cargoN / BoatHolds * dt; if (rWas == c && Math.Sqrt((c.Vx - rvx) * (c.Vx - rvx) + (c.Vy - rvy) * (c.Vy - rvy)) > 62) { Over_(1, false); Note(cargoN == 0 ? "That's the last of it in the river" : $"One over the side. {cargoN} left"); } }
        }
        rWas = c; if (c != null) { rvx = c.Vx; rvy = c.Vy; } Loose(dt); Filling(dt); CargoShow();
        if (customsT > 0 && cargoN > 0 && run == null && (customsT -= dt) <= 0) { if (patrol != null || c != cargoIn || !CustomsOut()) customsT = 8; else customsT = -1; }
        QuaySays(boat);
    }
    void QuaySays(Craft c)
    {
        if (quays.Count < 2) return; if (run != null || riverFill != null || inRoom != null || car != null) return; bool chased = patrol?.Do == Rounds.Chase;
        if (c is { Nets: true } && Math.Abs(c.V) < 70) foreach (var q in quays) { if (Far(c.X, c.Y, q.At.HomeX, q.At.HomeY) > 170 || q.W.Mood != Mood.Calm || q.W.Rag != null) continue; if (net != Net.None && netBoat == c) return; Offer(stars > 0 || chased ? $"{q.D.Who}: \"Get rid o' them first\"" : cargoN > 0 && cargoIn == c && cargoWhat == q.D.Buys ? $"Sell {cargoN} drums o' {Goods[cargoWhat].Said}" : "Load the boat", -.5, () => { if (stars > 0 || chased) Note("\"I don't know ye. Away wi' ye\""); else RiverDeal(q); }); return; }
        if (c != null && c == cargoIn && cargoN > 0 && patrol != null && Far(patrol.C.X, patrol.C.Y, c.X, c.Y) < 1500 && patrol.Do != Rounds.Home) Offer("Put the drums over the side", -.4, () => { Over_(cargoN, true); Note("Over they go. They'll float, if ye come back for them"); });
        if (c == null && !swims) foreach (var q in quays) { double d = Far(q.X, q.Y, px, py); if (d < 46 && q.W.Mood == Mood.Calm && q.W.Rag == null) Offer("Talk to " + (q.D == FarMan ? "the Ferryman" : q.D.Who), d, () => { Chat(q.W, stars > 0 ? "Not wi' them after ye" : $"Bring a boat up to the jetty. {char.ToUpper(Goods[q.D.Sells].Said[0]) + Goods[q.D.Sells].Said[1..]}, €{Price(q.D.Sells, q.D)} a drum", 5); Note(q.D == FarMan ? "He sells kerosene, and buys green diesel. Packie's nephew, by Carrigans, is the other way about" : "He sells green diesel, and buys kerosene. The Ferryman, on the far bank, is the other way about"); }); }
    }
    void RiverDeal(Quay q)
    {
        var d = q.D; var c = boat; var l = new List<(string words, int price, Action pick)>(); bool here = cargoN > 0 && cargoIn == c; if (here && cargoWhat == d.Buys) { int all = Fetch(cargoWhat, d, cargoN); l.Add(($"Sell all {cargoN} for €{all} (ye gave €{cargoPaid})", 0, () => { glut[d.Id] = Math.Min(.6, glut.GetValueOrDefault(d.Id) + cargoN * .005); hauls++; hauled += cargoN; int made = all - cargoPaid; DrumsGone(); Earn(all); At("paper", px, py, .9f); Note(made > 0 ? One(new[] { $"€{made} clear, and not a wheel turned", $"\"Handier than the road.\" €{made} to the good", $"€{made} clear. Ye'll need a bigger boat" }, spareDice) : $"Ye lost €{-made} on that"); KeepNow(); })); }
        int room = BoatHolds - (here ? cargoN : 0); if (bag.Count > 0) l.Add(("\"Not on top o' them fish\"", 0, null)); else if (cargoN > 0 && !here) l.Add(("\"Ye've drums in another boat. See to them first\"", 0, null)); else if (here && cargoWhat != d.Sells) l.Add(("\"Empty that first, and then we'll talk\"", 0, null)); else if (room <= 0) l.Add(("\"She'll be a submarine. Away on\"", 0, null));
        else { int each = Price(d.Sells, d); foreach (int n in new[] { room, room / 2, 1 }) if (n > 0 && !l.Exists(z => z.words.StartsWith(n + " drum"))) l.Add(($"{n} {(n == 1 ? "drum" : "drums")} o' {Goods[d.Sells].Said}, €{each} a drum", each * n, () => { riverFill = c; riverAt = q; riverWant = n; riverT = .4; })); }
        var o = d == FarMan ? NearMan : FarMan; l.Add(("Who's givin' what for it?", 0, () => Note($"\"{o.Who} is givin' €{Price(o.Buys, o)} a drum for {Goods[o.Buys].Said}\""))); Menu(d.Who.ToUpperInvariant(), l);
    }
    void Filling(double dt)
    {
        if (riverFill == null || (riverT -= dt) > 0) return; riverT = .32; var c = riverFill; var d = riverAt.D; int each = Price(d.Sells, d); if (boat != c || Math.Abs(c.V) > 70 || stars > 0 || riverWant <= 0 || money < each) { riverFill = null; if (cargoN > 0) { At("latch", px, py, .8f); bool out_ = spareDice.NextDouble() < .38 + smell * .005; customsT = out_ ? 16 + spareDice.NextDouble() * 22 : -1; smell = Math.Min(100, smell + 4); Note(out_ ? "\"The customs launch was out this mornin'. Mind yerself\"" : "\"Not a lamp on the water. Away on\""); } return; }
        Spend(each); if (cargoN == 0) { cargoIn = c; cargoWhat = d.Sells; cargoPaid = 0; } cargoN++; cargoPaid += each; riverWant--; At("clang", c.X, c.Y, .35f, 1.2f);
    }
    void DrumsGone() { cargoN = cargoPaid = 0; cargoIn = null; customsT = -1; }
    // where each stands in the boat, fore and aft of the wheel, and clear of his feet
    static readonly Vector3[] DrumAt = { new(12, 1, 0), new(-14.5f, 1, 7.4f), new(-14.5f, 1, -7.4f), new(12, 1, 8.8f), new(12, 1, -8.8f), new(25.6f, 1, 0), new(-31, 1, -6), new(-23.4f, 8.2f, 0) };
    void CargoShow() { string s = cargoN == 0 ? "" : cargoWhat + cargoN + "," + craft.IndexOf(cargoIn); if (s == drawnWas) return; drawnWas = s; foreach (var n in cargoDrawn) n.QueueFree(); cargoDrawn.Clear(); for (int i = 0; i < cargoN && i < DrumAt.Length; i++) { var n = Drum(cargoWhat); n.Position = DrumAt[i] + new Vector3(0, cargoIn.Deck - 1, 0); n.Rotation = new(0, i * 1.3f, 0); cargoIn.Root.AddChild(n); cargoDrawn.Add(n); } }

    // ---- over the side
    void Over_(int n, bool put) { var c = cargoIn; for (int i = 0; i < n && cargoN > 0; i++) { int paid = cargoPaid / cargoN; cargoPaid -= paid; cargoN--; double s = i % 2 == 0 ? 1 : -1, x = c.X - Math.Sin(c.A) * s * (25 + i * 2) - Math.Cos(c.A) * (i * 7 - 20), y = c.Y + Math.Cos(c.A) * s * (25 + i * 2) - Math.Sin(c.A) * (i * 7 - 20); var d = Drum(cargoWhat); root.AddChild(d); loose.Add(new Afloat_ { N = d, X = x, Y = y, Z = c.Z, A = spareDice.NextDouble() * 6, What = cargoWhat, Paid = paid }); At("splash", x, y, .6f, .8f, i * .12); Spray(new((float)x, (float)c.Z, (float)y), 5); } if (cargoN == 0) DrumsGone(); }
    void Loose(double dt)
    {
        for (int i = loose.Count - 1; i >= 0; i--)
        {
            var d = loose[i]; d.T += dt; float w = (float)(t + i * 1.7); d.N.Transform = new Transform3D(new Basis(Vector3.Up, (float)d.A + .15f * MathF.Sin(w * .4f)) * new Basis(Vector3.Right, 1.57f) * new Basis(Vector3.Up, .4f * MathF.Sin(w * .7f)), new Vector3((float)d.X, (float)d.Z + .8f + .7f * MathF.Sin(w * 1.4f), (float)d.Y)); bool gone = d.T > 420; if (patrol is { Who: "Customs" } p && Far(p.C.X, p.C.Y, d.X, d.Y) < 60) gone = true;
            if (!gone && d.T > 3 && boat is { Nets: true } c && Math.Abs(c.V) < 120 && patrol?.Do != Rounds.Chase && bag.Count == 0 && Far(c.X, c.Y, d.X, d.Y) < 58 && (cargoN == 0 || cargoIn == c && cargoWhat == d.What && cargoN < BoatHolds)) { if (cargoN == 0) { cargoIn = c; cargoWhat = d.What; cargoPaid = 0; } cargoN++; cargoPaid += d.Paid; At("clang", c.X, c.Y, .4f, 1.1f); Note($"Lifted one back in. That's {cargoN}"); gone = true; } if (gone) { d.N.QueueFree(); loose.RemoveAt(i); }
        }
    }

    // ---- the customs
    /// out they come, to somewhere between him and where he's likely for
    bool CustomsOut() { var c = cargoIn; var to = quays.Find(q => q.D.Buys == cargoWhat); double d = Math.Max(1, Far(c.X, c.Y, to.At.HomeX, to.At.HomeY)), k = Math.Min(.7, 700 / d); return Launch_("Customs", up ? people.Psni : gardaKind, c.X + (to.At.HomeX - c.X) * k, c.Y + (to.At.HomeY - c.Y) * k, new Color("14305c"), () => boat != null && cargoN > 0 && boat == cargoIn, Boarded, () => { smell = Math.Min(100, smell + 5); if (patrol is { Dry: > 7 } && cargoN > 0) { DrumsGone(); Note("They have the drums out o' the boat"); } }); }
    void Boarded()
    {
        var p = patrol; if (cargoN == 0 || boat != cargoIn) { Note(One(new[] { "\"A wet boat and no fish. Funny, that\"", "\"What's that smell? Is that YOU?\"", "\"Nothin'. Again. Away on\"" }, spareDice)); Turned(p, false); return; }
        int n = cargoN, slip = 20 + n * 9; double found = Math.Min(.95, .4 + n * .07); void Look(double odds, string none) { if (spareDice.NextDouble() < odds) { int fine = Math.Min(money, n * 11); DrumsGone(); if (fine > 0) Earn(-fine); smell = Math.Min(100, smell + 12); At("clang", px, py, .7f); Note($"\"Would ye look at that.\" They have the drums, and €{fine} on top"); KeepNow(); } else { smell = Math.Max(0, smell - 5); Note(none); } Turned(p, false); }
        Menu("ANYTHIN' TO DECLARE?", new() { ("\"It's only ballast\"", 0, () => Look(found, "\"Ballast. Right. Mind ye don't sink\"")), ("\"A wee somethin' for yerself\"", slip, () => { if (Spend(slip)) Look(.25, "\"I never seen ye.\" He never did, either"); }), ("Open her up, and go", 0, () => { p.Hail = 3; p.Fled = true; smell = Math.Min(100, smell + 6); Note("Away ye go! The far bank, or anywhere"); }) });
    }
}
