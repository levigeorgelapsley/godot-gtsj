using Godot;
using System;
using System.Collections.Generic;

/// Salmon, out of the Foyle, at night, with a net, and no licence. He gets the net from the Gaffer on the jetty road at St Johnston, takes a boat, and goes across the river with the net running out behind him. Then he sits quiet while the corks go under one after another, hauls it in over the back, and brings the fish to the Gaffer.
/// They lie thickest where they're seen leaping, and a place that's fished hard has none for a while. By night there's three times as many. The bailiffs (Patrol.cs) hear about it, more so the more he's been at it: they may take the net, or him. Test: --poach; --poach=FOLDER for pictures
public partial class Main
{
    const double Gap_ = 8.5; const int Corks = 58; enum Net { None, Paying, Out, Hauling } Net net; bool hasNet, everNet; readonly List<Vector3> corks = new(); readonly List<(int at, int lb)> hung = new(); readonly float[] tug = new float[Corks + 1];
    readonly List<int> bag = new(); double bagAge, wary, fishStock = 1, netT, biteT, haulT, bailT = -1, haulLook; int landed, bestLb; Craft netBoat; readonly Random fishDice = new(1983);
    MultiMeshInstance3D corkM, ropeM; static ArrayMesh salmonM; readonly List<(double x, double y, double z)> shoals = new(); (double x, double y, double a)? gafferAt; Walker gaffer; readonly List<Node3D> deckFish = new(); int deckN = -1; Craft deckIn;
    sealed class Leap { public Node3D N; public double T = 9, X, Y, Z, A, Up; } readonly Leap[] leaps = new Leap[3]; double leapT = 2;

    void PoachMake()
    {
        keeps["poach"] = (() => FormattableString.Invariant($"{(hasNet ? 1 : 0)};{(everNet ? 1 : 0)};{wary:0.0};{landed};{bestLb};{bagAge:0};{string.Join(",", bag)}"), s => { var f = s.Split(';'); var I = System.Globalization.CultureInfo.InvariantCulture; hasNet = f[0] == "1"; everNet = f[1] == "1"; wary = Math.Clamp(double.Parse(f[2], I), 0, 100); landed = int.Parse(f[3]); bestLb = int.Parse(f[4]); bagAge = double.Parse(f[5], I); bag.Clear(); foreach (var q in f[6].Split(',', StringSplitOptions.RemoveEmptyEntries)) bag.Add(Math.Clamp(int.Parse(q), 1, 60)); });
        if (jetties.Count == 0) return; var rn = new Random(7);
        // where the salmon lie: two places off each jetty, in deep water
        foreach (var j in jetties) for (int n = 0, tries = 0; n < 2 && tries < 60; tries++) { double a = rn.NextDouble() * Math.Tau, r = 260 + rn.NextDouble() * 900, x = j.x + Math.Cos(a) * r, y = j.y + Math.Sin(a) * r; double w = feel.Water(x, y, out double z); if (w > -70 || Math.Abs(z) > 1 || Depth(x, y, out _) < 18 || shoals.Exists(q => Far(q.x, q.y, x, y) < 500)) continue; shoals.Add((x, y, z)); n++; }
        // and where the Gaffer stands: up from the jetty nearest St Johnston, with his boxes
        var v = feel.Towns.Find(q => q.Name == "ST JOHNSTON"); var J = jetties[0]; foreach (var j in jetties) if (Far(j.x, j.y, v.X, v.Y) < Far(J.x, J.y, v.X, v.Y)) J = j; double ca = Math.Cos(J.a), sa = Math.Sin(J.a); double best = 1e9; foreach (double back in new[] { 20.0, 36, 52, 70, 90, 115, 145 }) foreach (double side in new[] { 30.0, -30, 46, -46, 64, -64 }) { double x = J.x - ca * back - sa * side, y = J.y - sa * back + ca * side, g = feel.Ground(x, y); if (!Bare(x, y, 24) || feel.Water(x, y, out _) < 14 || feel.OnCars(x, y, 12)) continue; double steep = 0; foreach (var (ox, oy) in new[] { (16, 0), (-16, 0), (0, 16), (0, -16) }) steep = Math.Max(steep, Math.Abs(feel.Ground(x + ox, y + oy) - g)); double bad = steep * 12 + back + Math.Abs(side) * .5; if (bad < best && steep < 9) { best = bad; gafferAt = (x, y, Math.Atan2(J.y - y, J.x - x)); } }
        if (gafferAt is { } G) { spots.Add(new Spot { Id = "gaffer", Name = "The Gaffer", Kind = "fish", Town = "St Johnston", X = G.x, Y = G.y }); FishBoxes(G); GafferIn(); }
        MultiMeshInstance3D Many(Mesh m, Color c) { var i = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = m, InstanceCount = Corks + 1, VisibleInstanceCount = 0 }, MaterialOverride = new StandardMaterial3D { AlbedoColor = c, Roughness = .7f }, ExtraCullMargin = 200 }; root.AddChild(i); return i; } corkM = Many(new SphereMesh { Radius = 1.7f, Height = 2.6f, RadialSegments = 10, Rings = 5 }, new Color("e07a34")); ropeM = Many(new CylinderMesh { TopRadius = .28f, BottomRadius = .28f, Height = 1, RadialSegments = 5, Rings = 1 }, new Color("b9ad8c")); for (int i = 0; i < leaps.Length; i++) { var n = Salmon(); n.Visible = false; root.AddChild(n); leaps[i] = new Leap { N = n }; }
    }
    int KindNamed(params string[] names) { int o = 1; foreach (string n in names) for (int i = 1; i < people.All; i++) { var b = people.Make(root, i, 0); bool ok = b.Name == n; b.Free(); if (ok) return i; } return o; }
    void GafferIn() { var G = gafferAt.Value; gaffer = Stand(gafferKind = gafferKind == 0 ? KindNamed("farmer", "man") : gafferKind, G.x, G.y, G.a); } int gafferKind;
    void FishBoxes((double x, double y, double a) G)
    {
        double ca = Math.Cos(G.a), sa = Math.Sin(G.a), x = G.x + sa * 15 - ca * 5, y = G.y - ca * 15 - sa * 5; var n = new Node3D { Transform = new Transform3D(new Basis(Vector3.Up, (float)-G.a), new Vector3((float)x, (float)feel.Ground(x, y), (float)y)) }; root.AddChild(n); var f = new Forge(); void Crate(float h, float at, string hex, bool ice) { f.Of(hex, .3f).Box(at - 7, h, at + 7, h + .8f, 9, .2f); foreach (int s in new[] { -1, 1 }) f.Box(at - 7, h, at + 7, h + 5.4f, .5f, .15f, s * 9).Box(at + s * 7 - .5f, h, at + s * 7 + .5f, h + 5.4f, 9, .15f); if (ice) f.Of("#e4eef2", .6f).Box(at - 6.4f, h + .8f, at + 6.4f, h + 3.6f, 8.4f, .6f); } Crate(0, 0, "#2b6fb0", false); Crate(5.4f, .6f, "#2b6fb0", false); Crate(10.8f, -.4f, "#d8d2c0", true); Crate(0, -17, "#2b6fb0", true); Put_(n, f);
        for (int i = 0; i < 4; i++) { var s = Salmon(); bool low = i > 2; s.Transform = new Transform3D(new Basis(Vector3.Up, 1.57f + (i - 1) * .08f) * new Basis(Vector3.Right, 1.5f), new Vector3(low ? -17 : -4 + i * 3.6f, low ? 4.9f : 15.3f, low ? 0 : (i - 1) * .5f)); n.AddChild(s); } feel.Flag(x - 24, y - 24, x + 24, y + 24, 20);
    }
    // a salmon, and a good one: half a man long. Its nose is towards +x
    static Node3D Salmon() => new MeshInstance3D { Mesh = salmonM ??= SalmonMesh(), MaterialOverride = salmonMat ??= new StandardMaterial3D { VertexColorUseAsAlbedo = true, Metallic = .35f, Roughness = .32f, MetallicSpecular = .7f }, VisibilityRangeEnd = 160 }; static StandardMaterial3D salmonMat;
    static ArrayMesh SalmonMesh()
    {
        const int M = 14; var s = new (float x, float h, float w, float y)[] { (7.4f, .12f, .1f, 0), (7f, .55f, .4f, 0), (6, 1.05f, .72f, .02f), (4.6f, 1.5f, .95f, .05f), (2.4f, 1.85f, 1.08f, .05f), (0, 1.9f, 1.05f, 0), (-2.4f, 1.55f, .84f, 0), (-4.4f, 1f, .52f, 0), (-5.8f, .62f, .28f, 0), (-6.5f, .6f, .16f, 0) }; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); var dark = new Color(.10f, .14f, .17f); var side = new Color(.62f, .67f, .70f); var pale = new Color(.90f, .90f, .87f); var rn = new Random(4);
        Color Tint(float a, int i) { float u = MathF.Sin(a); var c = u > .35f ? side.Lerp(dark, Math.Min(1, (u - .35f) * 2.2f)) : pale.Lerp(side, Math.Clamp((u + .7f) * 1.1f, 0, 1)); if (u is > .15f and < .75f && rn.Next(4) == 0) c = c.Lerp(new Color(.05f, .06f, .07f), .6f); return i < 2 ? c.Lerp(dark, .35f) : c; } var P = new Vector3[s.Length, M]; var C = new Color[s.Length, M]; for (int i = 0; i < s.Length; i++) for (int k = 0; k < M; k++) { float a = k * MathF.Tau / M; P[i, k] = new(s[i].x, s[i].y + MathF.Sin(a) * s[i].h, MathF.Cos(a) * s[i].w); C[i, k] = Tint(a, i); }
        Vector3 N(int i, int k) { float a = k * MathF.Tau / M; return new Vector3(0, MathF.Sin(a) * s[i].w, MathF.Cos(a) * s[i].h).Normalized(); } void V(int i, int k) { k %= M; st.SetColor(C[i, k]); st.SetNormal(N(i, k)); st.AddVertex(P[i, k]); } for (int i = 0; i + 1 < s.Length; i++) for (int k = 0; k < M; k++) { V(i, k); V(i + 1, k + 1); V(i, k + 1); V(i, k); V(i + 1, k); V(i + 1, k + 1); }
        // fins and a tail: thin, and seen from both sides
        void Fin(Color c, params Vector3[] q) { for (int i = 1; i + 1 < q.Length; i++) { var n = (q[i] - q[0]).Cross(q[i + 1] - q[0]).Normalized(); foreach (int g in new[] { 1, -1 }) { st.SetColor(c); st.SetNormal(n * g); st.AddVertex(q[0]); st.AddVertex(g > 0 ? q[i] : q[i + 1]); st.AddVertex(g > 0 ? q[i + 1] : q[i]); } } } var fin = new Color(.16f, .20f, .22f); Fin(fin, new(-6.2f, 0, 0), new(-6.4f, .6f, 0), new(-9.2f, 2.5f, 0), new(-8.5f, .9f, 0), new(-8.2f, 0, 0), new(-8.5f, -.9f, 0), new(-9.2f, -2.5f, 0), new(-6.4f, -.6f, 0)); Fin(fin, new(1.4f, 1.7f, 0), new(.4f, 3.3f, 0), new(-1, 2.8f, 0), new(-1.4f, 1.6f, 0)); Fin(fin, new(-4, 1, 0), new(-4.8f, 1.7f, 0), new(-5, .8f, 0)); Fin(fin, new(-3, -1.3f, 0), new(-4.2f, -2.5f, 0), new(-4.6f, -.9f, 0)); foreach (int z in new[] { -1, 1 }) { Fin(fin, new(4.2f, -.7f, z * .85f), new(2.4f, -1.9f, z * 1.9f), new(3, -.9f, z * 1)); st.SetNormal(new(0, 0, z)); st.SetColor(new Color(.02f, .02f, .02f)); for (int k = 0; k < 6; k++) { float a = k * MathF.Tau / 6, b = (k + 1) * MathF.Tau / 6; Vector3 E(float q) => new(6.1f + MathF.Cos(q) * .2f, .3f + MathF.Sin(q) * .2f, z * .72f); st.AddVertex(new(6.1f, .3f, z * .74f)); st.AddVertex(z > 0 ? E(b) : E(a)); st.AddVertex(z > 0 ? E(a) : E(b)); } }
        return st.Commit();
    }

    // ---- how good it is just now, just there
    bool FishNight => hour is > 20.5 or < 5.5; double FishHour => FishNight ? 1 : hour is > 18 or < 8 ? .65 : .33;
    double LieBy(double x, double y) { double d = 1e9; foreach (var l in shoals) d = Math.Min(d, Far(l.x, l.y, x, y)); return d; }
    /// how much of the net is any use: squares of river it goes through, so a heap of it in the one place catches nothing
    readonly HashSet<(int, int)> netSq = new(); double NetGood() { netSq.Clear(); double lie = 1e9; foreach (var c in corks) { netSq.Add(((int)Math.Floor(c.X / 16), (int)Math.Floor(c.Z / 16))); lie = Math.Min(lie, LieBy(c.X, c.Z)); } return Math.Min(1, netSq.Count / 34.0) * (lie < 380 ? 1.8 : 1); }
    static (double x, double y) Stern(Craft c) => (c.X - Math.Cos(c.A) * c.Len * .52, c.Y - Math.Sin(c.A) * c.Len * .52);

    void PoachOn(double dt)
    {
        if (args.ContainsKey("poach")) PoachTest(dt); if (jetties.Count == 0) return; wary = Math.Max(0, wary - dt / 45); fishStock = Math.Min(1, fishStock + dt / 1100); if (bag.Count > 0) { double was = bagAge; bagAge += dt; if (was < 1440 && bagAge >= 1440) Note("Them salmon'll not keep for ever. The Gaffer'll notice"); } PatrolOn(dt); BailiffsOn(); Leaping(dt); GafferOn(); NetOn(dt); DeckFish(); NetShow(dt);
    }
    void NetOn(double dt)
    {
        var c = boat; bool still = c != null && Math.Abs(c.V) < 70;
        switch (net)
        {
            case Net.None: if (c == null || run != null || patrol?.Do == Rounds.Chase) return; if (hasNet && still && Depth(c.X, c.Y, out _) > 11 && !jetties.Exists(j => Far(j.x, j.y, c.X, c.Y) < 190)) { if (!c.Nets) Offer($"Get off (ye can't net off {(c.Ski ? "a jet ski" : "a rowing boat")})", .5, Ashore); else Offer("Shoot the net", 0, () => { net = Net.Paying; netBoat = c; corks.Clear(); hung.Clear(); Array.Clear(tug); At("splash", c.X, c.Y, .4f, 1.3f); Note("Go on across the river. It'll run out behind ye"); }); } return;
            case Net.Paying:
                if (c != netBoat) { NetSet(); return; } var (sx, sy) = Stern(c); var last = corks.Count > 0 ? corks[^1] : default; double d = corks.Count > 0 ? Far(last.X, last.Z, sx, sy) : 99; if (corks.Count == 0) corks.Add(new((float)sx, (float)c.Z, (float)sy)); else while (d > Gap_ && corks.Count <= Corks) { double k = Gap_ / d; last = new((float)(last.X + (sx - last.X) * k), (float)c.Z, (float)(last.Z + (sy - last.Z) * k)); corks.Add(last); d = Far(last.X, last.Z, sx, sy); if (corks.Count % 3 == 0) At("splash", sx, sy, .12f, 1.8f); }
                if (corks.Count > Corks) { corks.RemoveAt(corks.Count - 1); NetSet(); } else if (corks.Count > 14) Offer("That's enough net", 0, NetSet); break;
            case Net.Out:
                netT += dt; Bites(dt); if (netT > 420 && hung.Count > 0 && fishDice.NextDouble() < dt / 40) { hung.RemoveAt(fishDice.Next(hung.Count)); Note("There's a seal at yer net. He's leavin' ye the heads"); }
                var h = Him(); double near = c != null ? Math.Min(FarOf(corks[0], c), FarOf(corks[^1], c)) : 1e9; if (c != null && c.Nets && still && near < 95) Offer(hung.Count > 0 ? "Haul the net" : "Haul the net (nothin' in it yet)", 0, () => { if (FarOf(corks[0], c) < FarOf(corks[^1], c)) { corks.Reverse(); for (int i = 0; i < hung.Count; i++) hung[i] = (corks.Count - 1 - hung[i].at, hung[i].lb); Array.Clear(tug); } net = Net.Hauling; netBoat = c; haulT = .3; }); if (Far(h.x, h.y, corks[0].X, corks[0].Z) > 3600) { net = Net.None; corks.Clear(); hung.Clear(); hasNet = false; Note("That net's away. Somebody'll have a grand time wi' it"); } break;
            case Net.Hauling: if (c != netBoat || Math.Abs(c.V) > 95) { net = Net.Out; return; } Offer("Leave the rest of it out", 0, () => net = Net.Out); Bites(dt); Haul_(c, dt); break;
        }
        // word gets out
        if (bailT > 0 && (net is Net.Out or Net.Hauling || bag.Count > 0) && run == null && (bailT -= dt) <= 0) { bailT = -1; Bailiffs(); }
    }
    static double FarOf(Vector3 v, Craft c) { var (x, y) = Stern(c); return Far(v.X, v.Z, x, y); }
    void NetSet()
    {
        if (corks.Count < 6) { net = Net.None; corks.Clear(); return; } net = Net.Out; netT = 0; biteT = 3; bool lie = corks.Exists(q => LieBy(q.X, q.Z) < 380); Note(fishStock < .45 ? "That's her out. But this water's been hard fished" : lie ? "That's her out, and right where they lie. Now whisht" : FishNight ? "That's her out. Engine off, and wait" : "That's her out. Ye'd do better in the dark"); double p = .5 + wary * .0045; bailT = patrol == null && fishDice.NextDouble() < p ? 22 + fishDice.NextDouble() * 75 * (1 - wary / 160) : -1;
    }
    void Bites(double dt)
    {
        if (hung.Count >= 16 || (biteT -= dt) > 0) return; double rate = .17 * NetGood() * FishHour * Math.Max(.08, fishStock); biteT = Math.Min(40, -Math.Log(1 - fishDice.NextDouble() * .98) / Math.Max(.004, rate)) + .8; if (netT < 4) return; int at = fishDice.Next(1, Math.Max(2, corks.Count - 1)); if (Depth(corks[at].X, corks[at].Z, out _) < 9 || hung.Exists(q => q.at == at)) return; double r = fishDice.NextDouble(); int lb = fishDice.Next(40) == 0 ? 25 + fishDice.Next(14) : 4 + (int)(Math.Pow(r, 1.9) * 17); hung.Add((at, lb)); fishStock = Math.Max(0, fishStock - .035); tug[at] = 1.6f; At("splash", corks[at].X, corks[at].Z, .3f + lb * .015f, 1.25f); Spray(corks[at], 5 + lb / 4);
    }
    void Spray(Vector3 at, int n) { for (int i = 0; i < n; i++) reek.Smoke(at + new Vector3(Rn(-3, 3), 1, Rn(-3, 3)), new(Rn(-16, 16), Rn(22, 52), Rn(-16, 16)), .8f, Rn(2, 5), .6f, new Color(.84f, .89f, .92f, .34f), -90, 1); }
    // hand over hand: the boat goes back along it as it comes in
    void Haul_(Craft c, double dt)
    {
        var (sx, sy) = Stern(c); var e = corks[^1]; double d = Far(e.X, e.Z, sx, sy); c.V *= Math.Max(0, 1 - dt * 2.5); if (d > 6) { double k = Math.Min(d - 5, 46 * dt) / d; double nx = c.X + (e.X - sx) * k, ny = c.Y + (e.Z - sy) * k; if (feel.Water(nx, ny, out _) < -14) { c.X = nx; c.Y = ny; } else { d = 0; } } haulLook = t; if ((haulT -= dt) > 0 || d > 30) return; haulT = .15; int at = corks.Count - 1, i = hung.FindIndex(q => q.at >= at); corks.RemoveAt(at); if (at % 4 == 0) At("splash", sx, sy, .10f, 1.7f);
        if (i >= 0) { int lb = hung[i].lb; hung.RemoveAt(i); if (bag.Count == 0) bagAge = 0; bag.Add(lb); landed++; haulT = .75; At("slap", sx, sy, .8f, .8f); Spray(e, 8); if (lb > bestLb) { bool big = bestLb > 0 && lb >= 20; bestLb = lb; if (big) Banner(lb + " LB", "THE BIGGEST YET"); } if (lb >= 25) Note($"Mother o' God. {lb} pound if it's an ounce"); else if (bag.Count == 1) Note($"A {lb} pounder. That's the first"); }
        if (corks.Count == 0) { net = Net.None; hung.Clear(); bailT = bailT > 0 ? Math.Min(bailT, 30) : -1; Note(bag.Count == 0 ? "Not a one. There's nights like that" : $"{bag.Count} salmon in the boat, {Weight()} pound o' them. The Gaffer'll be waitin'"); KeepNow(); }
    }
    int Weight() { int n = 0; foreach (int q in bag) n += q; return n; }

    // ---- what's seen of it
    void NetShow(double dt)
    {
        int n = net == Net.None ? 0 : corks.Count; var cm = corkM.Multimesh; var rm = ropeM.Multimesh; if (n == 0) { if (cm.VisibleInstanceCount != 0) cm.VisibleInstanceCount = rm.VisibleInstanceCount = 0; return; } Vector3 was = default; int ropes = 0;
        for (int i = 0; i < n && i <= Corks; i++) { tug[i] = Math.Max(0, tug[i] - (float)dt * .5f); bool on = false; foreach (var q in hung) if (q.at == i) { on = true; break; } if (on && fishDice.NextDouble() < dt * .12) { tug[i] = 1; At("splash", corks[i].X, corks[i].Z, .16f, 1.4f); Spray(corks[i], 3); } float pull = on ? .55f + Math.Min(1, tug[i]) * MathF.Abs(MathF.Sin((float)t * 13 + i)) * 1.6f : 0; var at = corks[i] + new Vector3(0, .9f + .55f * MathF.Sin((float)t * 1.5f + i * .7f) - pull, 0); cm.SetInstanceTransform(i, new Transform3D(Basis.Identity, at)); if (i > 0) Rope(ropes++, was, at); was = at; }
        if (net is Net.Paying or Net.Hauling && boat == netBoat && ropes <= Corks) Rope(ropes++, was, boat.Root.Transform * new Vector3(-37.4f, 10, 5.5f)); cm.VisibleInstanceCount = Math.Min(n, Corks + 1); rm.VisibleInstanceCount = Math.Min(ropes, Corks + 1); void Rope(int k, Vector3 a, Vector3 b) { var v = b - a; float l = v.Length(); if (l < .01f || k > Corks) return; v /= l; var s = v.Cross(Math.Abs(v.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized(); rm.SetInstanceTransform(k, new Transform3D(new Basis(s, v * l, s.Cross(v)), (a + b) / 2 - new Vector3(0, .25f, 0))); }
    }
    // the ones he has, laid out in the boat he's in: between the seat at the back and where he stands
    void DeckFish()
    {
        int n = boat is { Nets: true } ? Math.Min(15, bag.Count) : 0; if (n == deckN && deckIn == boat) return; foreach (var q in deckFish) q.QueueFree(); deckFish.Clear(); deckN = n; deckIn = boat; for (int i = 0; i < n; i++) { var s = Salmon(); int k = i % 5; float big = Math.Clamp(.62f + bag[bag.Count - n + i] * .022f, .65f, 1.25f); s.Transform = new Transform3D(new Basis(Vector3.Up, 1.57f + ((i * 37) % 11 - 5) * .05f + (i % 2 == 0 ? 0 : MathF.PI)) * new Basis(Vector3.Right, 1.5f) * Basis.Identity.Scaled(Vector3.One * big), new Vector3(-20.4f + k * 1.9f + i / 5 * .5f, boat.Deck + 1.1f + i / 5 * 1.7f, ((i * 53) % 7 - 3) * .5f)); boat.Root.AddChild(s); deckFish.Add(s); }
    }
    /// after he's been put at the wheel: hauling, he's at the back of it instead, pulling
    void AtTheNet(double dt)
    {
        if (net != Net.Hauling || boat != netBoat || boat == null) return; var c = boat; var T = c.Root.Transform; var foot = T * new Vector3(-8.5f, c.Deck, 0); var f = -T.Basis.X.Normalized(); var r = -T.Basis.Z.Normalized(); var up = T.Basis.Y.Normalized(); me.Show(foot.X, foot.Z, foot.Y, c.A + Math.PI, 0, dt); var m = me.Take(); float q = (float)t * 5.2f; Limbs.Stoop(m, f, .42f + .10f * MathF.Sin(q * 2), 2.6f, 2.6f); foreach (bool right in new[] { false, true }) { int s = right ? 1 : -1; float a = MathF.Sin(q + (right ? 0 : MathF.PI)); var g = f * (10.5f + 4.2f * a) + up * (15.2f - 1.6f * a) + r * s * 1.3f; Rag.Reach(m, right, g, -up + r * s * .8f); Rag.Fist(m, right, .85f); } me.Lay(m, foot.X, foot.Y, foot.Z);
    }
    // one up out of the water now and then where they lie, so he can see where to put the net
    void Leaping(double dt)
    {
        if (inRoom == null && (leapT -= dt) <= 0) { leapT = 1.6 + fishDice.NextDouble() * 4; (double x, double y, double z) b = default; double bd = 1500; foreach (var l in shoals) { double d = Far(l.x, l.y, cam.Position.X * U, cam.Position.Z * U) * (.6 + fishDice.NextDouble()); if (d < bd) { bd = d; b = l; } } var L = Array.Find(leaps, q => q.T > 1.3); if (bd < 1500 && L != null && fishDice.NextDouble() < .25 + .75 * fishStock) { double a = fishDice.NextDouble() * Math.Tau, r = fishDice.NextDouble() * 130; L.X = b.x + Math.Cos(a) * r; L.Y = b.y + Math.Sin(a) * r; L.Z = b.z; L.A = fishDice.NextDouble() * Math.Tau; L.T = 0; L.Up = 15 + fishDice.NextDouble() * 13; if (feel.Water(L.X, L.Y, out _) > -25 || Far(L.X, L.Y, boat?.X ?? px, boat?.Y ?? py) < 80) { L.T = 9; leapT = .3; } else { At("splash", L.X, L.Y, .3f, 1.5f); Spray(new((float)L.X, (float)L.Z, (float)L.Y), 5); } } }
        foreach (var L in leaps) { if (L.T > 1.2) { L.N.Visible = false; continue; } double was = L.T; L.T += dt; const double Long = .95; double k = L.T / Long, h = 4 * L.Up * k * (1 - k) - 2, on = (k - .5) * 30; if (was < Long && L.T >= Long) { At("splash", L.X, L.Y, .5f, 1.2f); Spray(new((float)(L.X + Math.Cos(L.A) * 15), (float)L.Z, (float)(L.Y + Math.Sin(L.A) * 15)), 9); } L.N.Visible = L.T < Long; if (L.N.Visible) L.N.Transform = new Transform3D(new Basis(Vector3.Up, (float)-L.A) * new Basis(Vector3.Back, (float)Math.Atan2(4 * L.Up * (1 - 2 * k), 30)) * new Basis(Vector3.Right, (float)(Math.Sin(L.T * 21) * .5)), new Vector3((float)(L.X + Math.Cos(L.A) * on), (float)(L.Z + h), (float)(L.Y + Math.Sin(L.A) * on))); }
    }

    // ---- the Gaffer
    double FishPrice => 2.1 * (1 - glut.GetValueOrDefault("salmon")) * (bagAge < 1440 ? 1 : bagAge < 2880 ? .5 : .12);
    /// what they'd all come to: each one brings down the next
    int FishWorth(List<int> l) { double was = glut.GetValueOrDefault("salmon"), sum = 0; for (int i = 0; i < l.Count; i++) { glut["salmon"] = Math.Min(.55, was + i * .012); sum += l[i] * FishPrice; } glut["salmon"] = was; return (int)Math.Round(sum); }
    void GafferOn()
    {
        if (gafferAt is not { } G) return; double d = Far(G.x, G.y, px, py); if (gaffer == null || !folk.Contains(gaffer) || gaffer.Mood == Mood.Dead && d > 1300) { if (gaffer != null && folk.Contains(gaffer)) Unstand(gaffer); GafferIn(); return; }
        if (car != null || boat != null || swims || inRoom != null || d > 46 || gaffer.Mood != Mood.Calm || gaffer.Rag != null) return; Offer(stars > 0 ? "The Gaffer's sayin' nothin' (get rid o' the guards)" : bag.Count > 0 ? $"Sell the Gaffer {bag.Count} salmon" : "Talk to the Gaffer", d, () => { if (stars > 0) { Chat(gaffer, "Never seen ye before in me life", 3); return; } Gaffer(); });
    }
    void Gaffer()
    {
        var l = new List<(string words, int price, Action pick)>(); if (bag.Count > 0) { int all = FishWorth(bag); var sold = new List<int>(bag); l.Add(($"Sell {(bag.Count == 1 ? "it" : $"all {bag.Count}")}, {Weight()} lb, for €{all}", 0, () => { glut["salmon"] = Math.Min(.55, glut.GetValueOrDefault("salmon") + sold.Count * .012); bool old = bagAge >= 1440; bag.Clear(); bagAge = 0; Earn(all); At("paper", px, py, .9f); wary = Math.Min(100, wary + 2); Chat(gaffer, old ? "I've smelt worse. Not often" : One(new[] { "Farmed, if anybody asks", "The hotel'll have them by breakfast", "Beautiful. They fell off a river" }, spareDice), 4); KeepNow(); })); }
        if (!everNet) l.Add(("\"Any work goin'?\"", 0, () => { everNet = hasNet = true; Banner("A SALMON NET", "OUT OF THE BACK OF A SHED"); Note("Take a boat out in the dark, shoot the net across the river, and bring him what's in it. Mind the bailiffs"); KeepNow(); })); else if (!hasNet && net == Net.None) l.Add(("Another net", 45, () => { if (!Spend(45)) return; hasNet = true; Chat(gaffer, "Don't be losin' this one", 3); KeepNow(); }));
        l.Add(("Where are they lyin'?", 0, () => Chat(gaffer, fishStock < .45 ? "Ye've it fished out. Leave it a while" : FishNight ? "Watch for them leapin'. Net's to go there" : "Watch where they leap. And wait for dark", 5))); l.Add(("Are the bailiffs about?", 0, () => Chat(gaffer, wary > 55 ? "About? They've yer picture on the wall" : wary > 25 ? "They were askin' whose boat that is" : "Quiet enough. That's when they come", 5))); if (landed > 0) l.Add(($"Yer best: {bestLb} lb. Landed so far: {landed}", 0, null)); Menu("THE GAFFER", l);
    }

    // ---- the bailiffs
    bool NetNear(double x, double y, double r) => net != Net.None && corks.Exists(q => Far(q.X, q.Z, x, y) < r);
    bool Fishing => boat != null && (net is Net.Paying or Net.Hauling || NetNear(boat.X, boat.Y, 420) || bag.Count > 0) || swims && bag.Count > 0 || boat != null && FishNight; int bailKind;
    void Bailiffs(bool sure = false) { if (patrol != null) return; if (bailKind == 0) bailKind = people.Psni; double x = px, y = py; if (corks.Count > 0) { var q = corks[corks.Count / 2]; x = q.X; y = q.Z; if (!sure && fishDice.NextDouble() < .3) { x += fishDice.Next(-300, 300); y += fishDice.Next(-300, 300); } } Launch_("The bailiffs", bailKind, x, y, new Color("1d6b4a"), () => Fishing, Stopped, () => wary = Math.Min(100, wary + 5)); }
    void BailiffsOn()
    {
        // going by the net with nobody at it, they lift it
        if (patrol is { Do: Rounds.Beat or Rounds.Home } p && net == Net.Out && NetNear(p.C.X, p.C.Y, 80) && (boat == null || !NetNear(boat.X, boat.Y, 60))) { net = Net.None; corks.Clear(); hung.Clear(); hasNet = false; wary = Math.Min(100, wary + 4); p.Do = Rounds.Beat; p.Search = 9; At("splash", p.C.X, p.C.Y, .4f); if (Far(p.C.X, p.C.Y, px, py) < 1600) Note("They've lifted yer net, and all that was in it. Now they're lookin' for you"); }
    }
    void Stopped()
    {
        var p = patrol; int n = bag.Count; bool out_ = net != Net.None && NetNear(boat?.X ?? px, boat?.Y ?? py, 420); if (n == 0 && !out_) { Note(One(new[] { "\"Out for the air, are ye? At this hour?\"", "\"Nothin' in it. That's what worries me\"", "\"Away home, Dezzie. We've our eye on ye\"" }, spareDice)); Turned(p, false); return; }
        void Try(double odds, string none) { if (spareDice.NextDouble() < odds) Nabbed(p); else { Note(none); Turned(p, false); } } int slip = 25 + n * 6; var l = new List<(string words, int price, Action pick)> { ("\"What salmon?\"", 0, () => Try(Math.Min(.95, .45 + n * .05 + (out_ ? .25 : 0)), "\"It's the dark. I seen nothin'.\" He seen everythin'")), ("\"Somethin' for the bailiffs' ball\"", slip, () => { if (!Spend(slip)) return; Try(.2, "\"Very generous. It's a small ball\""); }) };
        if (n >= 3) l.Add(("\"Take the big one home wi' ye\"", 0, () => { int big = bag.IndexOf(Biggest()); int lb = bag[big]; bag.RemoveAt(big); Try(lb >= 12 ? .15 : .45, $"{lb} pound of salmon, and never a word") ; })); l.Add(("Open her up, and go", 0, () => { p.Hail = 3; p.Fled = true; wary = Math.Min(100, wary + 6); Note("Away ye go! Get ashore, or get clear o' them"); })); Menu("THE BAILIFFS", l);
    }
    int Biggest() { int b = 0; foreach (int q in bag) b = Math.Max(b, q); return b; }
    void Nabbed(Patrol p) { int n = bag.Count, fine = Math.Min(money, 30 + n * 9); bag.Clear(); bagAge = 0; net = Net.None; corks.Clear(); hung.Clear(); hasNet = false; if (fine > 0) Earn(-fine); wary = Math.Min(100, wary + 15); At("latch", px, py, .8f); Note(n > 0 ? $"They have the net, the {(n == 1 ? "salmon" : $"{n} salmon")}, and €{fine} off ye" : $"They have the net, and €{fine} off ye"); Turned(p, false); KeepNow(); }
}
