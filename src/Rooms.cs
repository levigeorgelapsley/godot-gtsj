using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Inn = Room; // (Main has a Room() of its own)

/// Buildings he can walk into. The insides stand by themselves far north of the map and high above it, a floor and walls of their own, and he is put from the one to the other while the screen is black; so walking,
/// fighting, falling and shooting go in there as they do in the street. RoomSets.cs says which places there are and what's in them, RoomFit.cs is the furniture, RoomFront.cs the doors in the street,
/// RoomFolk.cs who's in, RoomPlay.cs what there is to do, RoomMenu.cs the list he picks from, RoomTest.cs the test (--rooms). Pictures: --in=pub_derry with --shot, or --front=pub_derry for the street before it
public partial class Main
{
    readonly List<Room> rooms = new(); readonly Dictionary<string, Room> roomBy = new(); readonly Dictionary<string, (Node3D node, ShaderMaterial mat)> insideOf = new(); readonly List<OmniLight3D> lamps = new(); ShaderMaterial frontMat, paneMat; Room inRoom; Look.Hour roomHour; ColorRect dim; double dimT = -1; string dimTo; bool dimSwap; int dimHold; double roomSince = -99; const double DimOut = .22, DimIn = .32;

    // ---- for whoever else wants to know
    /// how high the floor in there is
    double RoomFloor => Feel.RoomZ;
    static bool IsIndoors(double x, double y) => y < Feel.RoomY;
    /// where he is as far as the town is concerned: before the door, if he's inside of one
    (double x, double y) Street() { if (car != null) return (car.Sim.X, car.Sim.Y); if (indoors != null && SpotOf(indoors) is { } s) return (s.X, s.Y); return (px, py); }
    /// a place in there to stand: 0 is beside the bar or the counter, then one or two about the floor
    (double x, double y) RoomSpot(string id, int place) { if (!roomBy.TryGetValue(id, out var r)) return SpotOf(id) is { } s ? (s.X, s.Y) : (px, py); var m = r.Marks[place % r.Marks.Count]; return (r.X + m.x, r.Y + m.z); }
    /// somebody who stays at that place in there, whether he's in or not, till Unstand
    Walker StandIn(string id, int kind, int place) { if (!roomBy.TryGetValue(id, out var r)) { var (x, y) = RoomSpot(id, place); return Stand(kind, x, y, 0); } var m = r.Marks[place % r.Marks.Count]; var w = Stand(kind, r.X + m.x, r.Y + m.z, m.face); w.In = id; w.Do = Inn.How.Stand; return w; }
    void Unstand(Walker w) { if (folk.Remove(w)) { w.Lit = 0; lit.Remove(w); w.B.Free(); } }
    /// in through the door of there, wherever he is, or out of where he is: the way the use key does it. now: no fade
    void GoIn(string id, bool now = false) { if (!roomBy.ContainsKey(id)) return; if (now) { Swap(id); return; } if (dimT >= 0 || Waits(true)) return; dimTo = id; dimT = 0; dimSwap = false; At("bump", px, py, .35f, 1.5f); }
    void GoOut(bool now = false) { if (indoors == null) return; if (now) { Swap(null); return; } if (dimT >= 0 || Waits(false)) return; dimTo = null; dimT = 0; dimSwap = false; At("bump", px, py, .35f, 1.5f); }

    Task<Room[]> roomsJob;
    /// the furniture, the stuff it is made of and the shapes of it all are begun on other threads as soon as the game is, and are there when RoomsMake wants them
    void RoomsSoon() { if (roomsJob != null) return; global::Room.Sizing = args.ContainsKey("rooms"); Stuff.Begin(); roomsJob = Task.Run(() => { var made = new Room[Inn.Places.Length]; Parallel.For(0, made.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i => { var r = made[i] = Inn.Make(i); r.K.Ready(); r.G.Ready(); r.Stock(); r.Foot = FootBytes(r); }); return made; }); }
    void RoomsMake()
    {
        var w = System.Diagnostics.Stopwatch.StartNew(); RoomsSoon(); FrontsFind(); roomsJob.Wait(); var made = roomsJob.Result; long put = w.ElapsedMilliseconds; bool look = DisplayServer.GetName() != "headless"; var glass = new ShaderMaterial { Shader = world.Sh("roomglass"), RenderPriority = 2 }; paneMat = glass; int most = 0, tris = 0; var sheet = Stuff.Sheet(); 
        foreach (var r in made)
        {
            r.X = 2000 + r.No * 640; r.Y = Feel.RoomY - 6000; rooms.Add(r); roomBy[r.Id] = r; foreach (var b in r.Blocks) feel.Indoor(new Feel.Box(r.X + b.X, r.Y + b.Z, b.W, b.D, b.A) { Top = b.Top, Low = b.Top < 18 }); var n = new Node3D { Position = new((float)r.X, (float)Feel.RoomZ, (float)r.Y), Visible = false }; root.AddChild(n); var m = new ShaderMaterial { Shader = world.Sh("room") }; m.SetShaderParameter("stuff", sheet); m.SetShaderParameter("box", new Vector4(r.W / 2, r.D / 2, r.H, 1)); m.SetShaderParameter("foot", FootOf(r)); var pane = glass; if (r.K.Photo) { if (look) Photo.Give(m); pane = Tumblers(); Shelves(r, n, m); } insideOf[r.Id] = (n, m); most = Math.Max(most, r.Lamps.Count); tris += r.K.Tris;
            n.AddChild(new MeshInstance3D { Mesh = r.K.Mesh(), MaterialOverride = m }); if (r.G.Any) n.AddChild(new MeshInstance3D { Mesh = r.G.Mesh(), MaterialOverride = pane, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); r.K.Drop(); r.G.Drop();
        }
        for (int i = 0; i < most; i++) { var l = new OmniLight3D { Visible = false, ShadowBias = .06f, ShadowNormalBias = 1.2f, OmniShadowMode = OmniLight3D.ShadowMode.DualParaboloid, OmniAttenuation = 1.1f }; AddChild(l); lamps.Add(l); }
        var c = new CanvasLayer { Layer = -9 }; AddChild(c); dim = new ColorRect { Color = new Color(0, 0, 0, 0), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore }; dim.SetAnchorsPreset(Control.LayoutPreset.FullRect); c.AddChild(dim); FrontsMake(sheet); SignsMake(); MenuMake(); PlayMake(); ClubMake(); VeilKeep(); GD.Print($"signs: {Art.Used} of {Art.T} of the sheet used"); long all = w.ElapsedMilliseconds;
        Art.Draw(this, s => { foreach (var (_, m) in insideOf.Values) m.SetShaderParameter("art", s); frontMat.SetShaderParameter("art", s); }); GD.Print($"rooms: {rooms.Count} places, {tris} triangles, put together in {put} ms and made in {all}");
    }
    // bottles and glasses: every lot of them near to and far off, and all of them once more, roughly, for their shadows
    ShaderMaterial outside;
    void Shelves(Room r, Node3D n, ShaderMaterial m)
    {
        const float U = World.U; void Add(Kit k, Material a, int part) { if (!k.Any) return; var i = new MeshInstance3D { Mesh = k.Mesh(), MaterialOverride = a, CastShadow = part == 2 ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.Off }; if (part == 0) i.VisibilityRangeEnd = global::Room.Close / U; else if (part == 1) i.VisibilityRangeBegin = global::Room.Close / U; n.AddChild(i); k.Drop(); }
        var print = (ShaderMaterial)m.Duplicate(); if (DisplayServer.GetName() != "headless") print.SetShaderParameter("art", GD.Load<Texture2D>("res://textures/pub_prints.jpg")); var hung = Sheet("pub_walls"); var match = Sheet("pub_telly"); outside = Sheet("pub_panes"); var fire = new ShaderMaterial { Shader = world.Sh("pubfire"), RenderPriority = 1 }; fire.SetShaderParameter("wide", global::Room.FlameWide / U); if (DisplayServer.GetName() != "headless") fire.SetShaderParameter("film", GD.Load<Texture2D>("res://textures/pub_fire.jpg")); ShaderMaterial Sheet(string f) { var o = (ShaderMaterial)m.Duplicate(); if (DisplayServer.GetName() != "headless") o.SetShaderParameter("art", GD.Load<Texture2D>($"res://textures/{f}.jpg")); return o; }
        foreach (var (fine, far) in r.Lots) { Add(fine.K, m, 0); Add(far.K, m, 1); Add(fine.Print, print, 0); Add(far.Print, print, 1); Add(fine.Hung, hung, 0); Add(far.Hung, hung, 1); Add(fine.Match, match, 0); Add(far.Match, match, 1); Add(fine.Panes, outside, 0); Add(far.Panes, outside, 1); Add(fine.Flames, fire, 0); Add(far.Flames, fire, 1); Add(fine.G, Tumblers(), 0); Add(far.G, Tumblers(false), 1); Add(fine.Ale, Drink(), 0); Add(far.Ale, Drink(), 1); } if (r.Shades != null) Add(r.Shades.K, m, 2); r.Lots.Clear(); r.Shades = null;
    }
    // glass: what's behind it bent (close to), then what's in it, then its colour, then the light on it
    ShaderMaterial tumblers, tinted, drink; ShaderMaterial Tumblers(bool near = true) { tinted ??= new ShaderMaterial { Shader = world.Sh("pubtint"), RenderPriority = 3, NextPass = new ShaderMaterial { Shader = world.Sh("pubshine"), RenderPriority = 4 } }; return near ? tumblers ??= new ShaderMaterial { Shader = world.Sh("pubglass"), RenderPriority = 1, NextPass = tinted } : tinted; } ShaderMaterial Drink() => drink ??= new ShaderMaterial { Shader = world.Sh("pubdrink"), RenderPriority = 2 };
    // the dark at the foot of things: how near each bit of floor is to something standing on it
    const int FootN = 160; static ImageTexture FootOf(Room r) { var b = r.Foot; var t = ImageTexture.CreateFromImage(Image.CreateFromData(FootN, FootN, false, Image.Format.R8, b)); GC.KeepAlive(b); r.Foot = null; return t; }
    static byte[] FootBytes(Room r)
    {
        const int N = FootN; var b = new byte[N * N]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float x = ((i + .5f) / N - .5f) * r.W, z = ((j + .5f) / N - .5f) * r.D, k = 1; foreach (var o in r.Blocks) { if (o.D > 60 && o.Top > 90 || o.W > 60 && o.Top > 90) continue; float dx = x - o.X, dz = z - o.Z; if (dx * dx + dz * dz > 8000) continue; float c = MathF.Cos(o.A), s = MathF.Sin(o.A), u = Math.Abs(dx * c + dz * s) - o.W / 2, v = Math.Abs(-dx * s + dz * c) - o.D / 2, d = MathF.Sqrt(Math.Max(u, 0) * Math.Max(u, 0) + Math.Max(v, 0) * Math.Max(v, 0)); k *= 1 - (d <= 0 ? .52f : .42f * MathF.Exp(-d / 3.4f)); } b[j * N + i] = (byte)(255 * Math.Clamp(k, .18f, 1)); }
        return b;
    }

    // ---- through the door
    void Swap(string id)
    {
        if (id != null)
        {
            var r = roomBy[id]; var q = r.Spots["door"]; if (inRoom != null) Shut(); px = r.X + q.X; py = r.Y + q.Y; pface = yaw = -Math.PI / 2; for (int k = 0; k < 11 && !feel.Inside(px, py - 5, 6.5); k++) py -= 2; inRoom = r; roomSince = t; var (n, m) = insideOf[id]; n.Visible = true; Crowd(r); for (int i = 0; i < lamps.Count; i++) { bool on = i < r.Lamps.Count; if (!on) { lamps[i].Visible = false; continue; } var p = r.Lamps[i]; var l = lamps[i]; l.Position = new Vector3((float)r.X + p.At.X, (float)Feel.RoomZ + p.At.Y, (float)r.Y + p.At.Z) / U; l.LightColor = p.C.LinearToSrgb().Lerp(Colors.White, r.Pale); l.OmniRange = p.Far; l.ShadowEnabled = p.Shade && tier > 0; l.LightEnergy = Math.Abs(p.E); l.Visible = true; }
            roomHour = null; sun.Visible = false; cam.Far = 90; Lit(); Inside(id); RaidThink();
        }
        else if (inRoom != null) { var s = SpotOf(inRoom.Id); Shut(); px = s.X; py = s.Y; Push(ref px, ref py, 7, true); pface = yaw = s.Face + Math.PI; Inside(null); }
        pvx = pvy = 0; pitch = .2; cinit = false; eyeZ = double.NaN; gaze = 0; me.Show(px, py, feel.Ground(px, py), pface, 0, 0);
    }
    // everything to do with being in there put back as it was. (He may have been carried out of it, too: lifted, or beaten)
    void Shut() { if (inRoom == null) return; me.Root.Visible = true; var r = inRoom; inRoom = null; insideOf[r.Id].node.Visible = false; foreach (var l in lamps) l.Visible = false; sun.Visible = true; cam.Far = 12000; refog = true; PlayStop(); FolkAway(r); }
    // the light in there: no sun, no fog, no lamps of the street; the rest as the day is, so that eyes and blood look the same
    void Lit()
    {
        if (roomHour != null && look.Now == roomHour) return; var r = inRoom; void G(string k, Variant v) => RenderingServer.GlobalShaderParameterSet(k, v); float n = Mathf.Clamp(night, 0, 1); G("g_sky", r.Sky * (1.12f - .3f * n)); G("g_ground", r.Ground * (1.12f - .25f * n)); G("g_night", 0f); var a = Pack.Fs(air.GetProperty("13").GetProperty("G")); Vector4 Q(int i) => new(a[i], a[i + 1], a[i + 2], a[i + 3]);
        G("g_k", new Vector4(0, 0, 0, landK)); look.Now = roomHour = new Look.Hour { Fog = Vector4.Zero, FogAt = new(1e7f, 2e7f, 0, 1), Sun = new(0, 1, 0, 0), Haze = Vector4.Zero, Darks = Q(32), Lights = Q(36), Exposure = r.Kind is "pub" or "guns" or "home" or "bingo" ? 1.85f : 1.45f, Night = n, Bloom = .5f }; var m = insideOf[r.Id].mat; foreach (var o in new[] { m, r.K.Photo ? outside : null }) { o?.SetShaderParameter("day", new Vector3(1.25f, 1.3f, 1.35f).Lerp(new Vector3(.02f, .028f, .05f), n)); o?.SetShaderParameter("dusk", n); }
        for (int i = 0; i < r.Lamps.Count; i++) if (r.Lamps[i].E < 0) { lamps[i].LightEnergy = -r.Lamps[i].E * (1 - n); lamps[i].Visible = n < .98f; }
    }

    void RoomsOn(double dt)
    {
        RoomPics(dt); if (args.ContainsKey("rooms")) RoomsTest(dt); if (args.ContainsKey("club")) ClubTest(dt); if (args.ContainsKey("travel")) TaxiTest(dt); ClubStreet(dt); Fronts(dt); Drink(dt); PlayOn2(dt); VeilOn(dt);
        if (dimT >= 0)
        {
            dimT += dt; if (!dimSwap) { dim.Visible = true; dim.Color = new Color(0, 0, 0, (float)Math.Min(1, dimT / DimOut)); if (dimT >= DimOut + .02) { var rest = dimRest; dimRest = null; if (car != null || meRag != null || liftT >= 0) { } else if (rest != null) rest(); else Swap(dimTo); dimSwap = true; dimHold = 3; dimT = 0; } }
            else if (dimHold > 0) { if (!TaxiWaits(dt)) dimHold--; dimT = 0; } else { dim.Color = new Color(0, 0, 0, (float)Math.Max(0, 1 - dimT / DimIn)); if (dimT >= DimIn) { dimT = -1; dim.Visible = false; } }
        }
        if (inRoom != null && !IsIndoors(px, py)) { Shut(); Inside(null); eyeZ = double.NaN; }
        if (inRoom != null) { Lit(); OutSays(); InThere(dt); ClubOn(dt); if (inRoom != null) Raid(dt); /* (he may just have been put out) */ return; }
        DoorSays();
    }
    void OutSays() { double d = Far(px, py, inRoom.X + inRoom.DoorX, inRoom.Y + inRoom.D / 2 - 6); if (d < 17 && dimT < 0 && play == null) Offer("Out intil the street", d, () => GoOut()); }
    void DoorSays()
    {
        if (car == null && !IsIndoors(px, py)) foreach (var s in spots) { if (!s.Inside || Math.Abs(s.X - px) > 24 || Math.Abs(s.Y - py) > 24) continue; double d = Far(s.X, s.Y, px, py); OfferDoor(s, d); }
    }
    void OfferDoor(Spot s, double d) { if (s.Kind == "club") { if (d < 21 && dimT < 0) ClubDoor(s, d); return; } if (d < 21 && dimT < 0) Offer(s.Id == "home" ? "Go on in home" : "Go intil " + Called(s), d, () => GoIn(s.Id)); }
    static string Called(Spot s) => s.Kind switch { "garda" => "the barracks", "post" => "the post office", "bingo" => "the bingo", "chipper" => "the chipper", "bookies" => "the bookie's", "guns" => "the gun shop", "shop" => "the shop", "club" => "Svetlanas", _ => Title(s.Name) };
    /// true while the screen is going black over him: he stands where he is
    bool RoomHold(double dt) { if (RoomEye(dt)) return true; if (dimT < 0 || dimSwap && dimHold == 0 && dimT > .1) return false; pvx = pvy = 0; me.Show(px, py, feel.Ground(px, py), pface, 0, dt); if (first) Eyes(dt); else Behind(dt); gun.Visible = false; return true; }

    // ---- behind him, in a room: from over his shoulder back, stopping short of walls, whatever stands tall, and the ceiling
    void BehindIn(double dt)
    {
        double g = RoomFloor; if (!cinit) { cinit = true; gx = px; gz = py; gy = g; cd = 40; roomCd = double.NaN; } double k = Math.Min(1, dt * 14), cy = Math.Cos(yaw), sy = Math.Sin(yaw), p = Math.Clamp(pitch, -.4, .62), cp = Math.Cos(p), sp = Math.Sin(p), off = 6.5 + 3 * aimK, most = aiming ? 32 : 54; gx += (px - gx) * k; gz += (py - gz) * k; gy = g; double Y0 = g + 28, top = g + inRoom.H - 5.5;
        // over to his right first, as far as there's room; then back from there
        double o = off; for (double q = 1; q <= off + 3; q++) if (feel.Hits(gx - sy * q, gz + cy * q, 30, 2)) { o = Math.Max(0, q - 3); break; } double X = gx - sy * o, Z = gz + cy * o, far = most; for (double q = 2; q <= most + 3; q += 1.5) { double x = X - cy * cp * q, z = Z - sy * cp * q, h = 28 + sp * q; if (h > inRoom.H - 4 || feel.Hits(x, z, h, 2.6)) { far = Math.Max(5, q - 3.5); break; } }
        if (double.IsNaN(roomCd)) roomCd = far; roomCd += (far - roomCd) * Math.Min(1, dt * (far < roomCd ? 40 : 4)); if (roomCd > far + 2) roomCd = far + 2; double Y = Math.Clamp(Y0 + sp * roomCd, g + 6, top); cam.Position = P(X - cy * cp * roomCd, Y, Z - sy * cp * roomCd); cam.LookAt(P(gx + cy * 60 - sy * off * .8, Y0 - 1 - sp * 40 - (aiming ? 0 : 3), gz + sy * 60 + cy * off * .8)); cam.Fov = (float)(68 - (aiming ? 14 : 0) * aimK); me.Cut(false); me.Root.Visible = roomCd > 17;
    }
    double roomCd;
}
