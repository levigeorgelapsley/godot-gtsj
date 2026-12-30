using Godot;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

/// All of the valley: what's near him built in full, a square of the map (2560 units) at a time, by threads of their own, and thrown away once he's well past it; and beyond that hills, far houses and far trees
/// for the whole map, always there. Squares come from data/valley (src/Packer.cs says how they're written)
public partial class Valley : Node3D
{
    public const double Sq = 2560, Near = 4300, Gone = 5500; const float U = World.U; public readonly int NX, NY; readonly World world; readonly Feel feel; readonly (int at, int n)[] index; readonly string dir = OS.HasFeature("template") ? OS.GetExecutablePath().GetBaseDir() + "/data/valley/" : ProjectSettings.GlobalizePath("res://data/valley/");
    sealed class Square { public int K; public Node3D Root; public byte[] Map, Top; public readonly List<IDisposable> Kept = new(); public readonly List<Node3D> Shut = new(); public readonly List<MeshInstance3D> Fine = new(); public bool Lite; public int Tris, Points; }
    readonly Dictionary<int, Square> up = new(); readonly ConcurrentQueue<Square> made = new(); readonly HashSet<int> claimed = new(); volatile int[] want = Array.Empty<int>(); readonly CancellationTokenSource stop = new(); long credit = 1L << 40; public volatile bool Hurry = true;
    readonly byte[] mask, maskTo; readonly ImageTexture maskT; bool fading; readonly ShaderMaterial farHouse, wire, halo; readonly int fieldsNo, fields2, fields3; readonly double seam; public int Loaded => up.Count; public int Tris { get { int t = 0; foreach (var s in up.Values) t += s.Tris; return t; } } public string Trouble = "";
    readonly ConcurrentQueue<Node3D> later = new(); readonly List<Task> jobs = new(); int building; public bool Ready { get; private set; }

    /// which file a square is in: its column's, or the one of the north's own (PackNorth.cs)
    public static string FileOf(string dir, int k, int at) => $"{dir}{(at < 0 ? "n" : "")}{k >> 8:00}.bin";
    public Valley(World w, Feel f)
    {
        world = w; feel = f; using (var r = new BinaryReader(File.OpenRead(dir + "index.bin"))) { NX = r.ReadInt32(); NY = r.ReadInt32(); index = new (int, int)[NX * NY]; for (int i = 0; i < index.Length; i++) index[i] = (r.ReadInt32(), r.ReadInt32()); }
        mask = new byte[NX * NY]; maskTo = new byte[NX * NY]; maskT = ImageTexture.CreateFromImage(Image.CreateFromData(NX, NY, false, Image.Format.R8, mask)); var box = new Vector4((float)Feel.X0, (float)Feel.Y0, (float)(1 / (NX * Sq)), (float)(1 / (NY * Sq))); farHouse = new ShaderMaterial { Shader = w.Sh("farhouse") }; wire = new ShaderMaterial { Shader = w.Sh("wire"), RenderPriority = 1 }; halo = new ShaderMaterial { Shader = w.Sh("halo") };
        foreach (var m in new[] { farHouse, w.Mats[Pack.I(f.Base.J, "fieldsFar")] }) { m.SetShaderParameter("uMask", maskT); m.SetShaderParameter("uBox", box); } foreach (var k in new[] { "fieldsFar", "fieldsFar2", "fieldsFar3" }) if (Pack.I(f.Base.J, k) is var fm && fm > 0) { var mj = w.MatJ[fm].GetProperty("f"); w.Mats[fm].SetShaderParameter("uMine", mj.TryGetProperty("uBox", out var ub) ? new Vector4(ub[0].GetSingle(), ub[1].GetSingle(), ub[2].GetSingle(), ub[3].GetSingle()) : box); w.Mats[fm].SetShaderParameter("uMask", maskT); w.Mats[fm].SetShaderParameter("uBox", box); } seam = Pack.F(f.Base.J, "seam", -1e9f); fieldsNo = Pack.I(f.Base.J, "fields"); fields2 = Pack.I(f.Base.J, "fields2", -1); fields3 = Pack.I(f.Base.J, "fields3", -1); foreach (var q in f.Base.J.GetProperty("big").EnumerateArray()) Big(q);
        Light(); void Do(Action a) { Interlocked.Increment(ref building); jobs.Add(Task.Run(() => { try { a(); } catch (OperationCanceledException) { } catch (Exception e) { Trouble += e; GD.PushError(e.ToString()); } Interlocked.Decrement(ref building); })); } Do(FarLand); Do(FarHouses); Do(FarTrees); TreesInSquares(); for (int i = 0; i < 2; i++) { var w0 = new Thread(Work) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "squares " + i }; workers.Add(w0); w0.Start(); }
    }
    public override void _ExitTree()
    {
        // what the threads ask of the graphics side is done by this thread, so it has to go on answering while it waits for them, or they never finish and the engine is taken away from under them
        stop.Cancel(); var t0 = System.Diagnostics.Stopwatch.StartNew(); while ((workers.Exists(w => w.IsAlive) || jobs.Exists(j => !j.IsCompleted)) && t0.ElapsedMilliseconds < 10000) { RenderingServer.ForceSync(); Thread.Sleep(1); }
        int left = workers.FindAll(w => w.IsAlive).Count + jobs.FindAll(j => !j.IsCompleted).Count; if (left > 0) GD.PrintErr($"closing: {left} threads would not stop"); else GD.Print($"closing: threads stopped in {t0.ElapsedMilliseconds} ms");
        foreach (var s in made) s.Root.Free(); foreach (var s in bin) s.Root.Free(); foreach (var n in later) n.Free(); if (rd == null) return; mapT.TextureRdRid = new Rid(); topT.TextureRdRid = new Rid(); rd.FreeRid(mapR); rd.FreeRid(topR);
    }
    readonly List<Thread> workers = new();
    static double Gap(int k, double x, double y) { double a = Feel.X0 + (k >> 8) * Sq, b = Feel.Y0 + (k & 255) * Sq, dx = Math.Max(Math.Max(a - x, x - a - Sq), 0), dy = Math.Max(Math.Max(b - y, y - b - Sq), 0); return Math.Sqrt(dx * dx + dy * dy); }
    public bool Has(double x, double y) { int i = (int)Math.Floor((x - Feel.X0) / Sq), j = (int)Math.Floor((y - Feel.Y0) / Sq); return up.ContainsKey(i * 256 + j); }
    /// how near the closest square is that ought to be up and isn't
    public double Missing(double x, double y) { double b = 9999; foreach (int k in want) if (!up.ContainsKey(k)) b = Math.Min(b, Gap(k, x, y)); return b; }

    // ---- every frame. x, y: where he is; vx, vy: how he's going, so that what's ahead comes first
    double wx = 1e9, wy = 1e9; readonly List<Square> bin = new();
    public void Follow(double x, double y, double vx, double vy, bool shut)
    {
        if (!Hurry) Interlocked.Exchange(ref credit, Math.Min(Interlocked.Read(ref credit) + 1_500_000, 3_000_000)); while (later.TryDequeue(out var a)) { AddChild(a); if (!Hurry) break; } RenderingServer.GlobalShaderParameterSet(landBox, new Vector4(landX, landY, (float)x, (float)y));
        if (Math.Abs(x - wx) > 120 || Math.Abs(y - wy) > 120)
        {
            wx = x; wy = y; double ax = x + vx * 1.5, ay = y + vy * 1.5; var l = new List<(double, int)>(); int i0 = (int)Math.Floor((x - Feel.X0) / Sq), j0 = (int)Math.Floor((y - Feel.Y0) / Sq); for (int i = i0 - 2; i <= i0 + 2; i++) for (int j = j0 - 2; j <= j0 + 2; j++) if (i >= 0 && j >= 0 && i < NX && j < NY && Gap(i * 256 + j, x, y) <= Near) l.Add((Math.Min(Gap(i * 256 + j, ax, ay), Gap(i * 256 + j, x, y)), i * 256 + j)); l.Sort(); want = l.ConvertAll(q => q.Item2).ToArray(); Beyond(x, y);
            foreach (var s in new List<Square>(up.Values)) if (Gap(s.K, x, y) > Gone) { up.Remove(s.K); lock (claimed) claimed.Remove(s.K); RemoveChild(s.Root); bin.Add(s); if (lite.TryGetValue(s.K, out var q)) q.Root.Visible = true; int m = (s.K & 255) * NX + (s.K >> 8); mask[m] = maskTo[m] = 0; fading = true; }
            NearTrees(x, y);
        }
        else if (treeWait) NearTrees(x, y);
        for (int n = 0; (n < 1 || Hurry) && made.TryDequeue(out var s); n++) { AddChild(s.Root); if (s.Lite) { lite[s.K] = s; s.Root.Visible = !up.ContainsKey(s.K); continue; } if (lite.TryGetValue(s.K, out var q)) q.Root.Visible = false; foreach (var f in s.Fine) f.VisibilityRangeEnd = (detailR + 1900) / U; up[s.K] = s; int m = (s.K & 255) * NX + (s.K >> 8); maskTo[m] = 255; if (Hurry) mask[m] = 255; fading = true; foreach (var d in s.Shut) d.Visible = shut; }
        if (shut != wasShut) { wasShut = shut; SetShut(shut); }
        if (bin.Count > 0) { var s = bin[^1]; if (s.Root.GetChildCount() > 0) { for (int i = 0; i < 12 && s.Root.GetChildCount() > 0; i++) s.Root.GetChild(s.Root.GetChildCount() - 1).Free(); } else if (s.Kept.Count > 0) { for (int i = Math.Max(16, s.Kept.Count / 30); i > 0 && s.Kept.Count > 0; i--) { s.Kept[^1].Dispose(); s.Kept.RemoveAt(s.Kept.Count - 1); } } else { s.Root.Free(); bin.RemoveAt(bin.Count - 1); } }   // (a few things a frame: putting a town away all at once can be felt)
        if (fading) { fading = false; for (int i = 0; i < mask.Length; i++) if (mask[i] != maskTo[i]) { mask[i] = (byte)Math.Min(255, mask[i] + 16); fading = true; } maskT.Update(Image.CreateFromData(NX, NY, false, Image.Format.R8, mask)); } LightAt(x, y);
        if (!Ready && Volatile.Read(ref building) == 0 && later.IsEmpty && want.Length > 0 && Array.TrueForAll(want, k => up.ContainsKey(k) || GivenUp(k) || index[(k >> 8) * NY + (k & 255)].n == 0) && LightDone) { world.Done(); feel.Base.Drop(); GC.Collect(2, GCCollectionMode.Aggressive, true, true); Ready = true; Hurry = false; credit = 0; }
    }
    // ---- further out than the squares that are built in full: their hedges and stone walls alone, the very same ones, so nothing changes when the rest of a square comes up round them
    const int Lite = 1 << 16; readonly Dictionary<int, Square> lite = new(); volatile int[] wantFar = Array.Empty<int>(); double liteR = 9000; float detailR = 760; public int Lites => lite.Count;
    void Beyond(double x, double y)
    {
        int r = (int)(liteR / Sq) + 1, i0 = (int)Math.Floor((x - Feel.X0) / Sq), j0 = (int)Math.Floor((y - Feel.Y0) / Sq); near.Clear(); for (int i = Math.Max(0, i0 - r); i <= Math.Min(NX - 1, i0 + r); i++) for (int j = Math.Max(0, j0 - r); j <= Math.Min(NY - 1, j0 + r); j++) { double g = Gap(i * 256 + j, x, y); if (g <= liteR && g > Near + 100) near.Add((g, i * 256 + j + Lite)); } near.Sort(); wantFar = near.ConvertAll(q => q.Item2).ToArray();
        foreach (var s in new List<Square>(lite.Values)) if (Gap(s.K, x, y) is var g && (g > liteR + 1500 || g < Near - 2500)) { lite.Remove(s.K); lock (claimed) claimed.Remove(s.K + Lite); RemoveChild(s.Root); bin.Add(s); }
    }
    /// how far off things are drawn. q: 0 low to 3 ultra. Read by the shaders as g_far: where round trees give way to flat ones, where the fine leaves on hedges stop, where wires do
    public void Quality(int q)
    {
        treeR = q switch { 0 => 1050, 1 => 1500, 2 => 2700, _ => 3300 }; detailR = q switch { 0 => 760, 1 => 1000, 2 => 1500, _ => 2100 }; liteR = q switch { 0 => 5500, 1 => 9000, 2 => 13000, _ => 18000 }; RenderingServer.GlobalShaderParameterSet("g_far", new Vector4((float)treeR, detailR, q == 0 ? 2000 : 3600, 0)); foreach (var s in up.Values) foreach (var f in s.Fine) f.VisibilityRangeEnd = (detailR + 1900) / U; wx = 1e9;
    }
    static readonly StringName landBox = "g_land_box";
    bool wasShut; public void SetShut(bool v) { foreach (var s in up.Values) foreach (var d in s.Shut) d.Visible = v; }

    // ---- the threads that make squares
    void Work()
    {
        while (!stop.IsCancellationRequested)
        {
            int k = -1; lock (claimed) { foreach (int q in want) if (!claimed.Contains(q)) { k = q; claimed.Add(q); break; } if (k < 0) foreach (int q in wantFar) if (!claimed.Contains(q)) { k = q; claimed.Add(q); break; } } bool lite = k >= Lite; int c0 = k; if (lite) k -= Lite; if (k < 0) { Thread.Sleep(15); continue; } if (index[(k >> 8) * NY + (k & 255)].n == 0) continue;
            var S = new Square { K = k, Lite = lite, Root = new Node3D() }; try { Make(k, S); made.Enqueue(S); }
            catch (OperationCanceledException) { S.Root.Free(); foreach (var d in S.Kept) d.Dispose(); }
            catch (Exception e)
            {
                Trouble += e; GD.PushError($"square {k}: {e}"); S.Root.Free(); foreach (var d in S.Kept) d.Dispose(); Thread.Sleep(500); lock (claimed) { failed[c0] = failed.GetValueOrDefault(c0) + 1; if (failed[c0] < 3) claimed.Remove(c0); }   // (three goes, and then the hole is let be)
            }
        }
    }
    // what goes to the graphics card is handed over by the main thread: so much a frame and no more
    void Pay(int bytes) { while (!Hurry && Interlocked.Read(ref credit) <= 0 && !stop.IsCancellationRequested) Thread.Sleep(2); stop.Token.ThrowIfCancellationRequested(); Interlocked.Add(ref credit, -bytes); }

    ref struct Heap { public ReadOnlySpan<byte> B; public int At; }
    [ThreadStatic] static byte[] room; [ThreadStatic] static byte[] squeezed;
    static int Unzig(int z) => (z >> 1) ^ -(z & 1);
    readonly Dictionary<int, int> failed = new(); bool GivenUp(int k) { lock (claimed) return failed.GetValueOrDefault(k) >= 3; }
    sealed class Lump { public readonly List<Vector3> P = new(), N = new(); public readonly List<Vector2> T = new(); public readonly List<byte> C = new(); public readonly List<int> I = new(); public void Clear() { P.Clear(); N.Clear(); T.Clear(); C.Clear(); I.Clear(); } } [ThreadStatic] static Dictionary<int, Lump> lumps;
    void Make(int k, Square S)
    {
        var (at, n) = index[(k >> 8) * NY + (k & 255)]; if (squeezed == null || squeezed.Length < n) squeezed = new byte[n + n / 4]; using (var f = File.OpenRead(FileOf(dir, k, at))) { f.Position = at < 0 ? -1 - at : at; f.ReadExactly(squeezed, 0, n); } int len = BitConverter.ToInt32(squeezed, 0); if (room == null || room.Length < len) room = new byte[len + len / 4]; if (!BrotliDecoder.TryDecompress(squeezed.AsSpan(4, n - 4), room.AsSpan(0, len), out _)) throw new Exception("brotli");
        int jl = BitConverter.ToInt32(room, 0); using var doc = JsonDocument.Parse(new ReadOnlyMemory<byte>(room, 4, jl)); var J = doc.RootElement; var H = new int[10]; int p = 4 + jl, q = 0, end = 0; foreach (var h in J.GetProperty("heaps").EnumerateArray()) { H[q++] = p; p += h.GetInt32(); } end = p; int texAt = H[9];
        var own = new List<(ShaderMaterial m, JsonElement j)>(); if (!S.Lite) foreach (var m in J.GetProperty("mats").EnumerateArray()) own.Add((world.Mat(m, (h, mips) => { if (h.Length < 2) return null; if (!m.TryGetProperty("tex", out var tl) || !tl.TryGetProperty(h, out var e)) return world.Tex(h, mips); int tn = e.GetProperty("n").GetInt32(); bool webp = Pack.S(e, "t") == "webp"; Pay(Pack.I(e, "w") * Pack.I(e, "h") * Pack.I(e, "d", 1) * (webp ? 4 : Pack.I(e, "ch", 4)) * (Pack.S(e, "t") == "f32" ? 4 : 1) / 3 * (mips ? 4 : 3)); var t = Pack.Make(e, room.AsSpan(texAt + e.GetProperty("at").GetInt32(), tn).ToArray(), mips); S.Kept.Add(t); return t; }), m)); foreach (var o in own) S.Kept.Add(o.m);
        (ShaderMaterial m, JsonElement j) M(JsonElement g) { int i = g.GetProperty("m").GetInt32(); return i < 0 ? own[-i - 1] : (world.Mats[i], world.MatJ[i]); }
        // the ground: the heights every 80, and a skirt so there's no daylight between it and the coarse land beyond
        if (!S.Lite) Put(S, Ground(k), world.Mats[fields3 >= 0 && Packer.InNorth(Feel.X0 + ((k >> 8) + .5) * Sq, Feel.Y0 + ((k & 255) + .5) * Sq) ? fields3 : Feel.X0 + (k >> 8) * Sq < seam ? fields2 : fieldsNo], new Vector3((float)(Feel.X0 + ((k >> 8) + 0.5) * Sq), 0, (float)(Feel.Y0 + ((k & 255) + 0.5) * Sq)), false);
        // (of a far square: all its hedges in one lump and all its walls in another, so there are only two things to draw)
        var mid = new Vector3((float)(Feel.X0 + ((k >> 8) + 0.5) * Sq), 0, (float)(Feel.Y0 + ((k & 255) + 0.5) * Sq)); if (S.Lite) { lumps ??= new(); foreach (var l in lumps.Values) l.Clear(); } Lump One(int mi, JsonElement g) { int key = mi | (g.TryGetProperty("uk", out _) ? 1 << 16 : 0) | (g.TryGetProperty("cs", out var c) && c.GetInt32() > 0 ? 1 << 17 : 0); return lumps.TryGetValue(key, out var l) ? l : lumps[key] = new Lump(); }
        foreach (var g in J.GetProperty("meshes").EnumerateArray())
        {
            if (S.Lite) { int mi = g.GetProperty("m").GetInt32(); bool hedge = mi >= 0 && Pack.S(world.MatJ[mi], "kind") is "hedge" or "stone"; Shape(g, H, default, !hedge, S, hedge ? One(mi, g) : null, hedge ? V3(g.GetProperty("o")) - mid : default); continue; }
            var (m, j) = M(g); bool door = g.TryGetProperty("door", out _), skip = Fuss(j, door); var mesh = Shape(g, H, j, skip, S); if (skip) continue; var i = Put(S, mesh, m, V3(g.GetProperty("o")), Pack.B(j, "cast")); if (Pack.S(j, "kind") == "detail") { i.VisibilityRangeEnd = (detailR + 1900) / U; S.Fine.Add(i); } if (door && Pack.S(j, "map").Length > 1 && Pack.S(j, "sort") == "Lambert" && Pack.S(j, "glowMap").Length < 2) S.Shut.Add(i);
        }
        if (S.Lite) { foreach (var (key, l) in lumps) if (l.I.Count > 0) { var A = new Godot.Collections.Array(); A.Resize((int)Mesh.ArrayType.Max); A[(int)Mesh.ArrayType.Vertex] = l.P.ToArray(); A[(int)Mesh.ArrayType.Normal] = l.N.ToArray(); A[(int)Mesh.ArrayType.Index] = l.I.ToArray(); long f = 0; if (l.T.Count > 0) A[(int)Mesh.ArrayType.TexUV] = l.T.ToArray(); if (l.C.Count > 0) { A[(int)Mesh.ArrayType.Custom0] = l.C.ToArray(); f = (long)Mesh.ArrayCustomFormat.RgbaHalf << (int)Mesh.ArrayFormat.FormatCustom0Shift; } Pay(l.P.Count * 32 + l.I.Count * 4); var me = new ArrayMesh(); me.Give(Mesh.PrimitiveType.Triangles, A, null, null, (Mesh.ArrayFormat)f); S.Kept.Add(me); Put(S, me, world.Mats[key & 0xffff], mid, false); } return; }
        foreach (var g in J.GetProperty("many").EnumerateArray())
        {
            var (m, j) = M(g); var mesh = Shape(g, H, j, false, S); int c = g.GetProperty("count").GetInt32(); var o = V3(g.GetProperty("o")); var x = new float[c * 12]; Buffer.BlockCopy(room, H[8], x, 0, c * 48); H[8] += c * 48; float[] col = null; if (g.TryGetProperty("col", out _)) { col = new float[c * 3]; Buffer.BlockCopy(room, H[8], col, 0, c * 12); H[8] += c * 12; } if (Fuss(j, false)) continue;
            for (int i = 0; i < c; i++) for (int r = 0; r < 3; r++) x[i * 12 + r * 4 + 3] += x[i * 12 + r * 4] * o.X + x[i * 12 + r * 4 + 1] * o.Y + x[i * 12 + r * 4 + 2] * o.Z;   // (the shape's own middle)
            if (col == null) { Pay(c * 48); PutMany(S.Root, S.Kept, mesh, m, x, c, false, Pack.B(j, "cast")); continue; }
            for (int i = 0; i < c; i++) { var mm = (ShaderMaterial)m.Duplicate(); S.Kept.Add(mm); var c0 = (Vector4)mm.GetShaderParameter("col"); mm.SetShaderParameter("col", new Vector4(c0.X * col[i * 3], c0.Y * col[i * 3 + 1], c0.Z * col[i * 3 + 2], c0.W)); var one = Put(S, mesh, mm, Vector3.Zero, Pack.B(j, "cast")); one.Transform = Rows(x, i * 12); }
        }
        foreach (var l in J.GetProperty("lines").EnumerateArray()) { int c = l.GetInt32(); var f = new float[c]; Buffer.BlockCopy(room, H[8], f, 0, c * 4); H[8] += c * 4; if (c < 6) continue; var o = new Vector3(f[0], f[1], f[2]); var P = new Vector3[c / 3]; for (int i = 0; i < P.Length; i++) P[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]) - o; Pay(c * 4); var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P; var me = new ArrayMesh(); me.Give(Mesh.PrimitiveType.Lines, a); S.Kept.Add(me); Put(S, me, wire, o, false).VisibilityRangeEnd = (3600 + 1900) / U; }
        if (J.TryGetProperty("lamps", out var la) && la.GetArrayLength() > 0) { var ls = new List<Vector3>(); foreach (var l in la.EnumerateArray()) { var v = V3(l); if (!feel.Wet(v.X, v.Z, -5) && !feel.Under(v.X, v.Z, 0)) ls.Add(v); } int c = ls.Count, i = 0; var x = new float[c * 12]; foreach (var v in ls) { int o = i++ * 12; x[o] = x[o + 5] = x[o + 10] = 1; x[o + 3] = v.X; x[o + 7] = v.Y - 3; x[o + 11] = v.Z; } var qm = new QuadMesh { Size = Vector2.One * 2 }; S.Kept.Add(qm); if (c > 0) PutMany(S.Root, S.Kept, qm, halo, x, c, false, false); }
        // the light's pictures, which are last in their heap
        if (J.TryGetProperty("map", out var mp)) { var has = new List<bool>(); foreach (var e in mp.EnumerateArray()) has.Add(e.GetInt32() == 1); foreach (var e in J.GetProperty("top").EnumerateArray()) has.Add(e.GetInt32() == 1); int from = end - has.FindAll(v => v).Count * LN * LN; for (int c = 0; c < 6; c++) { if (!has[c]) continue; int w = c < 4 ? 4 : 2; var to = c < 4 ? S.Map ??= new byte[LN * LN * 4] : S.Top ??= new byte[LN * LN * 2]; int o = c < 4 ? c : c - 4; for (int y = 0; y < LN; y++) { byte v = 0; for (int x = 0; x < LN; x++, o += w) to[o] = v += room[from++]; } } }
    }
    /// the glow round lamps that aren't in any square: the bridge's (Craigavon.cs)
    public void Glow(List<Vector3> at) { if (at.Count == 0) return; var x = new float[at.Count * 12]; int o = 0; foreach (var v in at) { x[o] = x[o + 5] = x[o + 10] = 1; x[o + 3] = v.X; x[o + 7] = v.Y; x[o + 11] = v.Z; o += 12; } PutMany(this, null, new QuadMesh { Size = Vector2.One * 2 }, halo, x, at.Count, false, false); }
    // the marks that say "in here", which the game puts up itself
    static bool Fuss(JsonElement m, bool door) { float ro = Pack.F(m, "ro"); if (Pack.B(m, "once")) return false; return ro == 3 || ro == 36 || door && (Pack.F(m, "see", 1) < 1 || ro >= 2 || Pack.S(m, "sort") == "Basic" && Pack.S(m, "map").Length < 2); }
    static Vector3 V3(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle());
    static Transform3D Rows(float[] m, int o) => new(new Vector3(m[o], m[o + 4], m[o + 8]), new Vector3(m[o + 1], m[o + 5], m[o + 9]), new Vector3(m[o + 2], m[o + 6], m[o + 10]), new Vector3(m[o + 3], m[o + 7], m[o + 11]));
    static MeshInstance3D Put(Square S, Mesh m, Material mat, Vector3 at, bool cast) { var i = new MeshInstance3D { Mesh = m, MaterialOverride = mat, Position = at, CastShadow = cast ? GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off }; S.Root.AddChild(i); return i; }
    static MultiMeshInstance3D PutMany(Node to, List<IDisposable> kept, Mesh m, Material mat, float[] buf, int n, bool custom, bool cast) { var q = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = custom, Mesh = m, InstanceCount = n, Buffer = buf }; kept?.Add(q); var o = new MultiMeshInstance3D { Multimesh = q, MaterialOverride = mat, CastShadow = cast ? GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off }; to?.AddChild(o); return o; }

    // a shape out of the heaps. (Its numbers have to be stepped past even if it isn't wanted)
    ArrayMesh Shape(JsonElement g, int[] H, JsonElement mat, bool skip, Square S, Lump into = null, Vector3 off = default)
    {
        int n = g.GetProperty("n").GetInt32(), m = g.GetProperty("i").GetInt32(), cs = g.TryGetProperty("cs", out var ce) ? ce.GetInt32() : 0; bool uv = g.TryGetProperty("uk", out var uk), wide = g.TryGetProperty("w", out _); float k = g.GetProperty("k").GetSingle(); int a0 = H[0], a1 = H[1], a2 = H[2], a3 = H[3], a4 = H[4], a5 = H[5], a6 = H[6], a7 = H[7]; H[0] += n * 3; H[1] += n * 3; H[2] += n * 3; if (uv) { H[3] += n * 2; H[4] += n * 2; } H[5] += n * cs; H[6] += m; H[7] += wide ? m * 2 : m; if (skip) return null; var b = room;
        Vector3? cvAt = g.TryGetProperty("o", out var go) && City.SpareBy(V3(go), 2600) ? V3(go) : null; var P = new Vector3[n]; var N = new Vector3[n]; for (int a = 0; a < 3; a++) { int w = 0; sbyte v = 0; for (int i = 0; i < n; i++) { w = (short)(w + Unzig(b[a0++] | b[a1++] << 8)); P[i][a] = w * k; v += (sbyte)b[a2++]; N[i][a] = v; } } for (int i = 0; i < n; i++) N[i] = N[i].LengthSquared() < 1 ? Vector3.Up : N[i].Normalized();
        var I = new int[m]; int top = 0; for (int i = 0; i < m; i++) { int d = b[a6++] | b[a7++] << 8; if (wide) d |= b[a7++] << 16; int v = top - d + 1; if (v >= top) top = v + 1; I[i] = v; } for (int i = 0; i + 2 < m; i += 3) (I[i + 1], I[i + 2]) = (I[i + 2], I[i + 1]);
        if (cvAt is { } cv && P.Length > 0) { var l = new List<int>(m); for (int i = 0; i + 2 < m; i += 3) if (!City.Spare(P[I[i]] + cv, P[I[i + 1]] + cv, P[I[i + 2]] + cv)) { l.Add(I[i]); l.Add(I[i + 1]); l.Add(I[i + 2]); } if (l.Count < m) I = l.ToArray(); if (I.Length == 0) I = new[] { 0, 0, 0 }; }
        if (into != null) { int b0 = into.P.Count; foreach (var v in P) into.P.Add(v + off); into.N.AddRange(N); foreach (int i in I) into.I.Add(b0 + i); }
        var A = into != null ? null : new Godot.Collections.Array(); A?.Resize((int)Mesh.ArrayType.Max); if (A != null) { A[(int)Mesh.ArrayType.Vertex] = P; A[(int)Mesh.ArrayType.Normal] = N; A[(int)Mesh.ArrayType.Index] = I; } long f = 0; int cost = n * 16 + m * (n < 65536 ? 2 : 4);
        if (uv) { float u0 = uk[0].GetSingle(), v0 = uk[1].GetSingle(); int ud = g.GetProperty("ud").GetInt32(); float su = uk[2].GetSingle() * ud, sv = uk[3].GetSingle() * ud; var T = new Vector2[n]; int w = 0; for (int i = 0; i < n; i++) { w = (short)(w + Unzig(b[a3++] | b[a4++] << 8)); T[i].X = u0 + (ushort)w * su; } w = 0; for (int i = 0; i < n; i++) { w = (short)(w + Unzig(b[a3++] | b[a4++] << 8)); T[i].Y = v0 + (ushort)w * sv; } if (into != null) into.T.AddRange(T); else A[(int)Mesh.ArrayType.TexUV] = T; cost += n * 8; }
        if (cs > 0) { float cm = g.GetProperty("cm").GetSingle(); var lut = new ushort[256]; for (int i = 0; i < 256; i++) lut[i] = BitConverter.HalfToUInt16Bits((Half)(i / 255f * (i / 255f) * cm)); var C = new byte[n * 8]; var c = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, ushort>(C.AsSpan()); for (int a = 0; a < cs; a++) { byte v = 0; for (int i = 0; i < n; i++) c[i * 4 + a] = lut[v += b[a5++]]; } if (into != null) into.C.AddRange(C); else A[(int)Mesh.ArrayType.Custom0] = C; f |= (long)Mesh.ArrayCustomFormat.RgbaHalf << (int)Mesh.ArrayFormat.FormatCustom0Shift; cost += n * 8; }
        if (into != null) return null; S.Tris += m / 3; S.Points += n; Pay(cost); var me = new ArrayMesh(); me.Give(Mesh.PrimitiveType.Triangles, A, null, null, (Mesh.ArrayFormat)f); S.Kept.Add(me); return me;
    }
    static Vector3 Norm(float l, float r, float u, float d, float w) => new Vector3((l - r) / w, 1, (u - d) / w).Normalized();
    static int[] gix; ArrayMesh Ground(int k)
    {
        const int N = 32, V = N + 1; int ci = (k >> 8) * N, cj = (k & 255) * N, nx = feel.NX, ny = feel.NY; var H = feel.H; var P = new Vector3[V * V + V * 4]; var Q = new Vector3[P.Length]; for (int j = 0; j < V; j++) for (int i = 0; i < V; i++) { int x = ci + i, y = cj + j, q = y * nx + x; P[j * V + i] = new((i - N / 2) * 80, H[q], (j - N / 2) * 80); Q[j * V + i] = Norm(H[x > 0 ? q - 1 : q], H[x < nx - 1 ? q + 1 : q], H[y > 0 ? q - nx : q], H[y < ny - 1 ? q + nx : q], 160); }
        for (int e = 0; e < 4; e++) for (int i = 0; i < V; i++) { int s = e == 0 ? i : e == 1 ? N * V + i : e == 2 ? i * V : i * V + N, d = V * V + e * V + i; P[d] = P[s] - new Vector3(0, 70, 0); Q[d] = Q[s]; } return Sheet(P, Q, gix ??= Topo(N, 1), null);
    }
    // the corners of a sheet of n by n, every s-th line, with its skirt. Cut the way the ground is
    static int[] Topo(int n, int s)
    {
        int V = n + 1; var l = new List<int>(); int At(int i, int j) => j * V + i; for (int j = 0; j < n; j += s) for (int i = 0; i < n; i += s) { l.AddRange(new[] { At(i, j), At(i + s, j), At(i + s, j + s), At(i, j), At(i + s, j + s), At(i, j + s) }); }
        for (int e = 0; e < 4; e++) for (int i = 0; i < n; i += s) { int F(int q) => e == 0 ? At(q, 0) : e == 1 ? At(q, n) : e == 2 ? At(0, q) : At(n, q); int a = F(i), b = F(i + s), c = V * V + e * V + i, d = c + s; if (e == 1 || e == 2) l.AddRange(new[] { a, b, c, b, d, c }); else l.AddRange(new[] { a, c, b, b, c, d }); } return l.ToArray();
    }
    static ArrayMesh Sheet(Vector3[] P, Vector3[] N, int[] I, Godot.Collections.Dictionary lods) { var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P; a[(int)Mesh.ArrayType.Normal] = N; a[(int)Mesh.ArrayType.Index] = I; var m = new ArrayMesh(); m.Give(Mesh.PrimitiveType.Triangles, a, null, lods); return m; }

    // ---- the far country
    void Later(Node3D n) => later.Enqueue(n);
    void Big(JsonElement q)
    {
        int mi = q.GetProperty("mat").GetInt32(); var j = world.MatJ[mi]; if (Fuss(j, false)) return; var b = feel.Base; var p = b.Floats(q.GetProperty("p")); var n = b.Floats(q.GetProperty("n")); float k = q.GetProperty("k").GetSingle(); for (int i = 0; i < p.Length; i++) p[i] *= k; float[] uv = null; if (Pack.Has(q, "uv")) { uv = b.Floats(q.GetProperty("uv")); var u = Pack.Fs(q.GetProperty("uk")); for (int i = 0; i < uv.Length; i++) uv[i] = u[i & 1] + uv[i] * u[2 + (i & 1)]; }
        AddChild(new MeshInstance3D { Mesh = World.Lump(p, n, 3, uv, null, 0, b.Ints(q.GetProperty("i"))), MaterialOverride = world.Mats[mi], Position = V3(q.GetProperty("o")), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    void FarLand()
    {
        const int N = 64, V = N + 1; var ix = Topo(N, 1); var lods = new Godot.Collections.Dictionary { { 7f, Topo(N, 2) }, { 20f, Topo(N, 4) }, { 46f, Topo(N, 8) } }; var mat = world.Mats[Pack.I(feel.Base.J, "fieldsFar")]; var mat2 = fields2 < 0 ? mat : world.Mats[Pack.I(feel.Base.J, "fieldsFar2")]; var mat3 = fields3 < 0 ? null : world.Mats[Pack.I(feel.Base.J, "fieldsFar3")]; /* (the north's picture of the fields goes a bit past its block, and is the same as the old ones there) */ bool Third(double X, double Y, double w) => mat3 != null && X >= -68480 && X + w <= 21120 && Y >= Feel.Y0 && Y + w <= -23040; var l = new List<(double, double, double)>(); int A = (int)Math.Ceiling((feel.NX - 1) * 80 / 51200.0), B = (int)Math.Ceiling((feel.NY - 1) * 80 / 51200.0); for (int i = 0; i < A * 5; i++) for (int j = 0; j < B * 5; j++) l.Add((Feel.X0 + i * 10240, Feel.Y0 + j * 10240, 10240)); for (int i = -1; i <= A; i++) for (int j = -1; j <= B; j++) if (i < 0 || i >= A || j < 0 || j >= B) l.Add((Feel.X0 + i * 51200, Feel.Y0 + j * 51200, 51200));
        double Hi(double x, double y) { bool off = x < Feel.X0 || y < Feel.Y0 || x > Feel.X0 + (feel.NX - 1) * 80 || y > Feel.Y0 + (feel.NY - 1) * 80; double h = feel.Land(x, y); if (off) return h; double d = feel.Water(x, y, out double z); return d < 60 && d > -900 ? Math.Min(h, z - (d < 0 ? 24 : 3)) : h; }
        Parallel.ForEach(l, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = stop.Token }, t => { var (X, Y, w) = t; double st = w / N; var hs = new float[V * V]; for (int j = 0; j < V; j++) for (int i = 0; i < V; i++) hs[j * V + i] = (float)Hi(X + i * st, Y + j * st); var P = new Vector3[V * V + V * 4]; var Q = new Vector3[P.Length]; for (int j = 0; j < V; j++) for (int i = 0; i < V; i++) { int q = j * V + i; P[q] = new((float)(i * st - w / 2), hs[q], (float)(j * st - w / 2)); Q[q] = Norm(hs[i > 0 ? q - 1 : q], hs[i < N ? q + 1 : q], hs[j > 0 ? q - V : q], hs[j < N ? q + V : q], (float)(2 * st)); }
            for (int e = 0; e < 4; e++) for (int i = 0; i < V; i++) { int s = e == 0 ? i : e == 1 ? N * V + i : e == 2 ? i * V : i * V + N, d = V * V + e * V + i; P[d] = P[s] - new Vector3(0, 160, 0); Q[d] = Q[s]; }
            Later(new MeshInstance3D { Mesh = Sheet(P, Q, ix, w > 20000 ? null : lods), MaterialOverride = Third(X, Y, w) ? mat3 : X < seam ? mat2 : mat, Position = new Vector3((float)(X + w / 2), 0, (float)(Y + w / 2)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); });
    }
    // the houses far off (game/farhouses.js), worked out here once. Ones that are built properly near by fold away in the shader
    void FarHouses()
    {
        var p = feel.Base; Parallel.ForEach(p.J.GetProperty("many").EnumerateArray(), new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = stop.Token }, q =>
        {
            float[] pos = p.Floats(q.GetProperty("pos")), part = p.Floats(q.GetProperty("part")), nor = p.Floats(q.GetProperty("nor")), M = p.Floats(q.GetProperty("m")), W = p.Floats(q.GetProperty("aWall")), R = p.Floats(q.GetProperty("aRoof")), A = p.Floats(q.GetProperty("aMore")); int n = q.GetProperty("n").GetInt32(), vs = part.Length; var P = new List<float>(); var N = new List<float>(); var C = new List<float>(); var F = new List<float>(); var T = new List<float>(); var mid = Rows(M, 0).Origin;
            for (int i = 0; i < n; i++)
            {
                int w = i * 4; var X = Rows(M, i * 12); X.Origin -= mid; var sz = new Vector3(X.Basis.X.Length(), X.Basis.Y.Length(), X.Basis.Z.Length()); float ri = W[w + 3], hip = R[w + 3]; var t = new Vector3[3]; var c = new float[12]; var fx = new float[12];
                for (int k = 0; k + 2 < vs; k += 3)
                {
                    Array.Clear(fx); for (int j = 0; j < 3; j++)
                    {
                        int o = (k + j) * 3; var a = new Vector3(pos[o], pos[o + 1], pos[o + 2]); float pt = part[k + j]; var col = new Vector3(W[w], W[w + 1], W[w + 2]); var r = a;
                        if (pt > 1.7f) { col *= 0.85f; float hc = sz.Y + ri; r = A[w] > 9e4f ? Vector3.Zero : new Vector3((A[w] + a.X * 6) / sz.X, (hc - 14 + a.Y * 31) / sz.Y, a.Z * 5 / sz.Z); }
                        else { r.Y = Math.Min(a.Y, 1) + Math.Max(a.Y - 1, 0) * ri / sz.Y; if (a.Y > 1.5f) r.X *= 1 - 2 * hip / sz.X; if (pt > 0.7f) { if (pt < 1.2f || hip > 0) col = new Vector3(R[w], R[w + 1], R[w + 2]); if (pt < 1.2f && a.Y < 1.5f) { r.X *= 1 + 4 / sz.X; r.Z *= 1 + 6.4f / sz.Z; } } else { fx[j * 4] = (a.X + 0.5f) * sz.X; fx[j * 4 + 1] = a.Y * sz.Y - 8; fx[j * 4 + 2] = sz.X; fx[j * 4 + 3] = Math.Abs(nor[o]) > 0.5f ? 0 : A[w + 2]; } }
                        t[j] = X * r; c[j * 4] = col.X; c[j * 4 + 1] = col.Y; c[j * 4 + 2] = col.Z;
                    }
                    var nn = (t[1] - t[0]).Cross(t[2] - t[0]); if (nn.LengthSquared() < 1e-6f) continue; nn = nn.Normalized(); foreach (var a in t) { P.Add(a.X); P.Add(a.Y); P.Add(a.Z); N.Add(nn.X); N.Add(nn.Y); N.Add(nn.Z); T.Add(A[w + 1]); T.Add(A[w + 3]); } C.AddRange(c); F.AddRange(fx);
                }
            }
            if (P.Count > 0) Later(new MeshInstance3D { Mesh = World.Lump(P.ToArray(), N.ToArray(), 3, T.ToArray(), C.ToArray(), 4, null, F.ToArray(), 4), MaterialOverride = farHouse, Position = mid, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        });
    }

    // ---- trees: flat ones for all of the map, four squares to a lump, and proper ones round him
    readonly Dictionary<int, List<int>> treesIn = new(); readonly Dictionary<int, (Node3D n, List<IDisposable> kept)> nearTrees = new(); Mesh[] treeMesh; ShaderMaterial[] treeMat; float[][] treeBox;
    ArrayMesh OfBase(JsonElement g)
    {
        var b = feel.Base; var p = b.Floats(g.GetProperty("p")); float k = g.GetProperty("k").GetSingle(); var o = V3(g.GetProperty("o")); for (int i = 0; i < p.Length; i++) p[i] = p[i] * k + o[i % 3]; var uv = b.Floats(g.GetProperty("uv")); var u = Pack.Fs(g.GetProperty("uk")); for (int i = 0; i < uv.Length; i++) uv[i] = u[i & 1] + uv[i] * u[2 + (i & 1)]; float[] c = null; int cs = 0; if (Pack.Has(g, "c")) { c = b.Floats(g.GetProperty("c")); cs = g.GetProperty("cs").GetInt32(); float cm = g.GetProperty("cm").GetSingle(); for (int i = 0; i < c.Length; i++) c[i] = c[i] / 255 * (c[i] / 255) * cm; } return World.Lump(p, b.Floats(g.GetProperty("n")), 3, uv, c, cs, b.Ints(g.GetProperty("i")));
    }
    void TreesInSquares()
    {
        var t = feel.Base.J.GetProperty("trees"); var ms = new List<Mesh>(); var mt = new List<ShaderMaterial>(); var bx = new List<float[]>(); foreach (var s in t.GetProperty("sorts").EnumerateArray()) { ms.Add(OfBase(s.GetProperty("g"))); mt.Add(world.Mats[s.GetProperty("mat").GetInt32()]); } foreach (var b in t.GetProperty("box").EnumerateArray()) bx.Add(Pack.Fs(b)); treeMesh = ms.ToArray(); treeMat = mt.ToArray(); treeBox = bx.ToArray();
        for (int i = 0; i < feel.Trees; i++) { int k = (int)Math.Floor((feel.TreeData[i * 10] - Feel.X0) / Sq) * 256 + (int)Math.Floor((feel.TreeData[i * 10 + 2] - Feel.Y0) / Sq); if (!treesIn.TryGetValue(k, out var l)) treesIn[k] = l = new(); l.Add(i); }
    }
    readonly List<(double, int)> near = new(); bool treeWait; double treeR = 1050;
    void NearTrees(double x, double y)
    {
        foreach (var k in new List<int>(nearTrees.Keys)) if (Gap(k, x, y) > treeR + 500) { var q = nearTrees[k]; q.n.Free(); foreach (var d in q.kept) d.Dispose(); nearTrees.Remove(k); } var D = feel.TreeData;
        int todo = Ready ? 1 : 99; treeWait = false; near.Clear(); foreach (var k in treesIn.Keys) if (!nearTrees.ContainsKey(k) && Gap(k, x, y) is var g && g <= treeR + 200) near.Add((g, k)); near.Sort(); foreach (var (_, k) in near) { if (todo-- == 0) { treeWait = true; break; } var l = treesIn[k]; var n = new Node3D(); var kept = new List<IDisposable>(); for (int s = 0; s < treeMesh.Length; s++) { var of = l.FindAll(i => (int)D[i * 10 + 5] == s); if (of.Count == 0) continue; var b = new float[of.Count * 16]; int o = 0; foreach (int i in of) { int d = i * 10; float r = D[d + 3], c = r * MathF.Cos(D[d + 6]), e = r * MathF.Sin(D[d + 6]); b[o] = c; b[o + 2] = e; b[o + 3] = D[d]; b[o + 5] = r * D[d + 4]; b[o + 7] = D[d + 1]; b[o + 8] = -e; b[o + 10] = c; b[o + 11] = D[d + 2]; b[o + 12] = D[d + 7]; b[o + 13] = D[d + 8]; b[o + 14] = D[d + 9]; o += 16; } PutMany(n, kept, treeMesh[s], treeMat[s], b, of.Count, true, true); } AddChild(n); nearTrees[k] = (n, kept); }
    }
    void FarTrees()
    {
        var f = feel.Base.J.GetProperty("trees").GetProperty("far"); var mesh = OfBase(f.GetProperty("g")); var mat = world.Mats[f.GetProperty("mat").GetInt32()]; mat.SetShaderParameter("cell", 0.125f); var by = new Dictionary<int, List<int>>(); var D = feel.TreeData; var box = new List<float[]>(); foreach (var b in feel.Base.J.GetProperty("trees").GetProperty("box").EnumerateArray()) box.Add(Pack.Fs(b)); for (int i = 0; i < feel.Trees; i++) { int k = (int)Math.Floor((D[i * 10] - Feel.X0) / 5120) * 256 + (int)Math.Floor((D[i * 10 + 2] - Feel.Y0) / 5120); if (!by.TryGetValue(k, out var l)) by[k] = l = new(); l.Add(i); }
        foreach (var l in by.Values) { stop.Token.ThrowIfCancellationRequested(); var b = new float[l.Count * 16]; int o = 0; foreach (int i in l) { int d = i * 10, s = (int)D[d + 5]; b[o] = b[o + 10] = box[s][0] * D[d + 3]; b[o + 5] = box[s][1] * D[d + 3] * D[d + 4]; b[o + 3] = D[d]; b[o + 7] = D[d + 1]; b[o + 11] = D[d + 2]; b[o + 12] = D[d + 7]; b[o + 13] = D[d + 8]; b[o + 14] = D[d + 9]; b[o + 15] = s; o += 16; } var m = PutMany(null, null, mesh, mat, b, l.Count, true, false); Later(m); }
    }

    // ---- the parish's own light, seen from above (shaders/light.gdshaderinc): two pictures that wrap round, four squares by four, and each square's piece is put in as he comes near it
    const int LN = 512; RenderingDevice rd; Rid mapR, topR; readonly Texture2Drd mapT = new(), topT = new(); readonly int[] slot = new int[16]; float landX, landY; ImageTexture landT; public float LandK; bool LightDone;
    static RDTextureFormat Fmt(bool four, int size) => new() { Width = (uint)size, Height = (uint)size, Format = four ? RenderingDevice.DataFormat.R8G8B8A8Unorm : RenderingDevice.DataFormat.R8G8Unorm, UsageBits = RenderingDevice.TextureUsageBits.SamplingBit | RenderingDevice.TextureUsageBits.CanCopyFromBit | RenderingDevice.TextureUsageBits.CanCopyToBit | RenderingDevice.TextureUsageBits.CanUpdateBit };
    /// what a square in the country is made of
    public void Tell(System.Action<string> say) { foreach (int k in new[] { 5 * 256 + 20, 8 * 256 + 25 }) { var (at, n) = index[(k >> 8) * NY + (k & 255)]; if (n == 0) continue; var sq = new byte[n]; using (var f = File.OpenRead(FileOf(dir, k, at))) { f.Position = at < 0 ? -1 - at : at; f.ReadExactly(sq, 0, n); } var r = new byte[BitConverter.ToInt32(sq, 0)]; BrotliDecoder.TryDecompress(sq.AsSpan(4), r, out _); int jl = BitConverter.ToInt32(r, 0); var J = JsonDocument.Parse(new ReadOnlyMemory<byte>(r, 4, jl)).RootElement; say($"square {k}: {r.Length} bytes"); foreach (var g in J.GetProperty("meshes").EnumerateArray()) say("  mesh " + g + " :: " + (g.GetProperty("m").GetInt32() is var i && i < 0 ? "own " + J.GetProperty("mats")[-i - 1].ToString()[..200] : world.MatJ[i].ToString()[..100])); foreach (var g in J.GetProperty("many").EnumerateArray()) say("  many " + g); } }
    void Light()
    {
        int n = Math.Max(feel.NX, feel.NY); var b = new byte[n * n * 4]; for (int j = 0; j < feel.NY; j++) Buffer.BlockCopy(feel.H, j * feel.NX * 4, b, j * n * 4, feel.NX * 4); landT = ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rf, b)); LandK = 1 / (n * 80f); landX = (float)Feel.X0 - 40; landY = (float)Feel.Y0 - 40; RenderingServer.GlobalShaderParameterSet("g_land", landT);
        Array.Fill(slot, -1); rd = RenderingServer.GetRenderingDevice(); if (rd == null) return; mapR = Hold.Texture(rd, Fmt(true, 2048), new byte[2048 * 2048 * 4]); topR = Hold.Texture(rd, Fmt(false, 2048), new byte[2048 * 2048 * 2]); mapT.TextureRdRid = mapR; topT.TextureRdRid = topR; RenderingServer.GlobalShaderParameterSet("g_map", mapT); RenderingServer.GlobalShaderParameterSet("g_top", topT);
    }
    static readonly byte[] none4 = new byte[LN * LN * 4], none2 = new byte[LN * LN * 2];
    void LightAt(double x, double y)
    {
        LightDone = true; if (rd == null) return; int i0 = (int)Math.Floor((x - Feel.X0) / Sq - 1.5), j0 = (int)Math.Floor((y - Feel.Y0) / Sq - 1.5); int left = Hurry ? 16 : 1;
        for (int i = i0; i < i0 + 4; i++) for (int j = j0; j < j0 + 4; j++)
        {
            // (where in the picture a place goes: its own number of dots east and south, wrapped)
            int tx = (int)((((Feel.X0 + i * Sq) / 5) % 2048 + 2048) % 2048), ty = (int)((((Feel.Y0 + j * Sq) / 5) % 2048 + 2048) % 2048), s = tx / LN * 4 + ty / LN, k = i * 256 + j; bool on = i >= 0 && j >= 0 && i < NX && j < NY; Square q = null; if (on) up.TryGetValue(k, out q); int to = q != null ? k : -2; if (slot[s] == to) continue; if (left-- <= 0) { LightDone = false; return; } slot[s] = to;
            void Copy(byte[] d, bool four, Rid into) { var t = Hold.Texture(rd, Fmt(four, LN), d); for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) { int w = Math.Min(LN, 2048 - tx), h = Math.Min(LN, 2048 - ty), sx = a * w, sy = b * h, sw = a == 0 ? w : LN - w, sh = b == 0 ? h : LN - h; if (sw > 0 && sh > 0) rd.TextureCopy(t, into, new Vector3(sx, sy, 0), new Vector3((tx + sx) % 2048, (ty + sy) % 2048, 0), new Vector3(sw, sh, 1), 0, 0, 0, 0); } rd.FreeRid(t); } Copy(q?.Map ?? none4, true, mapR); Copy(q?.Top ?? none2, false, topR);
        }
    }
}
