using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// The paper map of the valley, made once from what the game already knows: sheets of about a mile each with the roads and houses in them as shapes for the graphics card. The small map and the big one draw the same sheets
public class MapData
{
    public const float Cell = 12000; public class Sheet { public Rect2 Box; public ArrayMesh Roads, Houses; } public readonly List<Sheet> Sheets = new(); public ArrayMesh Land, Water; public ImageTexture High; public Rect2 All; public bool Done { get; private set; } public string Said = "";
    class Raw { public Vector2[] V, Uv; public Color[] C; public float[] K; public int[] I; } Image high; readonly Feel feel; readonly Traffic traffic; readonly Task work; Raw land, water; readonly List<(Rect2 box, Raw roads, Raw houses)> made = new(); int next = -1;
    // the colours of the printed map: big roads orange, then yellow, then white; tracks a thin white
    static readonly Color[] Roads = { new("f0923a"), new("f6bb4d"), new("fbe08c"), new("fffdf2"), new("fffaf0"), new("f6ecd6"), new("f6ecd6"), new("f6ecd6") }; static readonly Color House = new("5b5045"), Wall = new("8d8374"), Sea = new("8fc4dd"), Shore = new("3f86ad");
    public class Pen { public readonly List<Vector2> V = new(), Uv = new(); public readonly List<Color> C = new(); public readonly List<float> K = new(); public readonly List<int> I = new();
        /// a line with round ends (or square, for a house)
        public void Line(double ax, double ay, double bx, double by, double hw, Color c, bool square = false, double run = 0) { double dx = bx - ax, dy = by - ay, l = Math.Sqrt(dx * dx + dy * dy); if (l < .01) { l = .01; dx = l; dy = 0; } var d = new Vector2((float)(dx / l), (float)(dy / l)); int n = V.Count; for (int i = 0; i < 4; i++) { V.Add(i < 2 ? new((float)ax, (float)ay) : new((float)bx, (float)by)); Uv.Add(new((float)(i < 2 ? -1 - run : 1 + run), i % 2 == 0 ? -1 : 1)); C.Add(c); K.Add(d.X); K.Add(d.Y); K.Add((float)hw); K.Add((float)(square ? -l : l)); } I.Add(n); I.Add(n + 1); I.Add(n + 2); I.Add(n + 1); I.Add(n + 3); I.Add(n + 2); }
        public void Fill(Vector2[] p, int[] t, Color c) { int n = V.Count; foreach (var v in p) { V.Add(v); Uv.Add(Vector2.Zero); C.Add(c); K.Add(0); K.Add(0); K.Add(0); K.Add(0); } foreach (int i in t) I.Add(n + i); }
        internal object Done() => V.Count == 0 ? null : new Raw { V = V.ToArray(), Uv = Uv.ToArray(), C = C.ToArray(), K = K.ToArray(), I = I.ToArray() }; public ArrayMesh Mesh() => Made((Raw)Done()); }
    static ArrayMesh Made(Raw r)
    {
        if (r == null) return null; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = r.V; a[(int)Mesh.ArrayType.TexUV] = r.Uv; a[(int)Mesh.ArrayType.Color] = r.C; a[(int)Mesh.ArrayType.Custom0] = r.K; a[(int)Mesh.ArrayType.Index] = r.I;
        var b = new Rect2(r.V[0], Vector2.Zero); foreach (var v in r.V) b = b.Expand(v); var m = new ArrayMesh(); m.Give(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); m.CustomAabb = new Aabb(b.Position.X - 2000, b.Position.Y - 2000, -1, b.Size.X + 4000, b.Size.Y + 4000, 2); GC.KeepAlive(r.V); return m;
    }
    static Color Coded(Color c, int code) => new(c.R, c.G, c.B, Math.Clamp(code, 0, 7) / 8f);
    readonly double[] border; public MapData(Feel f, Traffic t, double[] line) { feel = f; traffic = t; border = line; All = new Rect2((float)Feel.X0, (float)Feel.Y0, (float)((f.NX - 1) * Feel.Step), (float)((f.NY - 1) * Feel.Step)); work = Task.Run(Work); }
    void Work()
    {
        var w0 = System.Diagnostics.Stopwatch.StartNew(); { var b = new byte[feel.H.Length * 2]; for (int i = 0; i < feel.H.Length; i++) BitConverter.TryWriteBytes(b.AsSpan(i * 2), (Half)feel.H[i]); high = Image.CreateFromData(feel.NX, feel.NY, false, Image.Format.Rh, b); GC.KeepAlive(b); }
        static double[] Ds(System.Text.Json.JsonElement e) { var r = new double[e.GetArrayLength()]; int i = 0; foreach (var v in e.EnumerateArray()) r[i++] = v.GetDouble(); return r; } int bad = 0;
        void Area(Pen p, double[] q, Color c) { int n = q.Length / 2; if (n > 2 && q[0] == q[^2] && q[1] == q[^1]) n--; if (n < 3) return; var v = new Vector2[n]; for (int i = 0; i < n; i++) v[i] = new((float)q[i * 2], (float)q[i * 2 + 1]); var t = Geometry2D.TriangulatePolygon(v); if (t.Length == 0) { bad++; return; } p.Fill(v, t, c); }
        void Rim(Pen p, double[] q, double hw, Color c) { for (int i = 0, j = q.Length - 2; i < q.Length; j = i, i += 2) p.Line(q[j], q[j + 1], q[i], q[i + 1], hw, c); }
        var J = feel.Base.J; var l = new Pen(); Color? Of(int k) => k switch { 1 => new Color("ebd9b4"), 12 or 15 => new Color("e3cfb4"), 3 => new Color("a3c48a"), 2 or 6 or 16 => new Color("c6dba0"), 5 => new Color("c9d8b0"), 7 => new Color("e6dcc6"), 11 or 14 => new Color("c9d0a0"), _ => null }; foreach (int turn in new[] { 0, 1 }) foreach (var e in J.GetProperty("land").EnumerateArray()) { int k = e[0].GetInt32(); if ((k == 1) != (turn == 0) || Of(k) is not Color c) continue; Area(l, Ds(e[1]), c); } land = (Raw)l.Done();
        var s = new Pen(); foreach (var e in J.GetProperty("burns").EnumerateArray()) { var p = Ds(e); for (int i = 4; i + 1 < p.Length; i += 4) s.Line(p[i - 4] * 7.5, p[i - 3] * 7.5, p[i] * 7.5, p[i + 1] * 7.5, 9, Coded(Shore, 3)); } foreach (var e in J.GetProperty("water").EnumerateArray()) { var p = Ds(e.GetProperty("p")); Area(s, p, Sea); foreach (var h in e.GetProperty("holes").EnumerateArray()) { var o = Ds(h); Area(s, o, new Color("cfdca9")); Rim(s, o, 5, Coded(Shore, 2)); } Rim(s, p, 5, Coded(Shore, 2)); } Main.Dashes(s, border, Coded(new Color("a0307a"), 1)); water = (Raw)s.Done();   // (the border, under the roads)
        // roads by the pieces they were laid in; the round of the first two villages is only in the traffic's own list of points
        var roads = new List<(double ax, double ay, double bx, double by, double hw, int code)>[(int)(All.Size.X / Cell) + 1, (int)(All.Size.Y / Cell) + 1]; void Put(double ax, double ay, double bx, double by, double hw, int code) { int i = (int)(((ax + bx) / 2 - Feel.X0) / Cell), j = (int)(((ay + by) / 2 - Feel.Y0) / Cell); if (i >= 0 && j >= 0 && i < roads.GetLength(0) && j < roads.GetLength(1)) (roads[i, j] ??= new()).Add((ax, ay, bx, by, hw, code)); }
        for (double x = Feel.X0 + 250; x < All.End.X; x += 250) for (double y = Feel.Y0 + 250; y < All.End.Y; y += 250) foreach (var r in feel.RoadsBy(x, y)) { var m = (r.a + r.b) / 2; if (Math.Floor(m.X / 250) == Math.Floor(x / 250) && Math.Floor(m.Y / 250) == Math.Floor(y / 250)) Put(r.a.X, r.a.Y, r.b.X, r.b.Y, r.hw, r.code); }
        int lone = 0; for (int i = 0; i < traffic.ND.Count; i++) { var n = traffic.ND[i]; foreach (int j in n.To) { if (j < i) continue; var m = traffic.ND[j]; if (Math.Min(n.Hw, m.Hw) < 82 || feel.OnSide((n.X + m.X) / 2, (n.Y + m.Y) / 2, -20)) continue; lone++; Put(n.X, n.Y, m.X, m.Y, 80, 0); } }
        int R = 0, H = 0; for (int i = 0; i < roads.GetLength(0); i++) for (int j = 0; j < roads.GetLength(1); j++)
            {
                var g = new Pen(); if (roads[i, j] is { } q) { R += q.Count; q.Sort((a, b) => b.code.CompareTo(a.code)); foreach (var r in q) g.Line(r.ax, r.ay, r.bx, r.by, r.hw * .92, Coded(Roads[Math.Clamp(r.code, 0, 7)], r.code)); }
                var h = new Pen(); double x0 = Feel.X0 + i * Cell, y0 = Feel.Y0 + j * Cell; for (double x = Math.Floor(x0 / 400) * 400 + 200; x < x0 + Cell + 400; x += 400) for (double y = Math.Floor(y0 / 400) * 400 + 200; y < y0 + Cell + 400; y += 400) foreach (var b in feel.BoxesBy(x, y)) { if (Math.Floor(b.X / 400) != Math.Floor(x / 400) || Math.Floor(b.Y / 400) != Math.Floor(y / 400) || b.X < x0 || b.X >= x0 + Cell || b.Y < y0 || b.Y >= y0 + Cell) continue; double t = Math.Min(b.W, b.H); H++; double c = Math.Cos(b.A) * b.W / 2, n = Math.Sin(b.A) * b.W / 2; h.Line(b.X - c, b.Y - n, b.X + c, b.Y + n, b.H / 2, t < 20 || b.Low ? Wall : House, true); }
                if (g.V.Count + h.V.Count > 0) made.Add((new Rect2((float)x0, (float)y0, Cell, Cell).Grow(1500), (Raw)g.Done(), (Raw)h.Done()));
            }
        Said = $"map: {R} bits of road ({lone} of them the villages' round), {H} walls and houses, {made.Count} sheets, {bad} shapes that would not fill, in {w0.ElapsedMilliseconds} ms on another thread";
    }
    /// eight sheets a frame, till they're all with the graphics card
    public void Step()
    {
        if (Done || !work.IsCompleted) return; if (work.IsFaulted) { GD.Print("TROUBLE: the map: " + work.Exception); Done = true; return; }
        if (next < 0) { High = ImageTexture.CreateFromImage(high); high = null; Land = Made(land); Water = Made(water); land = water = null; next = 0; return; } for (int k = 0; k < 8 && next < made.Count; k++) { var (b, r, h) = made[next]; made[next++] = default; Sheets.Add(new Sheet { Box = b, Roads = Made(r), Houses = Made(h) }); } if (next < made.Count) return; made.Clear(); Done = true; GD.Print(Said);
    }
}

/// One view of it: what's in the middle, which way is up, and how much of it can be seen
public partial class MapView : Node2D
{
    partial class Coat : Node2D { public readonly List<Mesh> L = new(); public override void _Draw() { foreach (var m in L) DrawMesh(m, null); } }
    partial class Paper : Node2D { public Rect2 R; public Color C = Colors.White; public override void _Draw() => DrawRect(R, C); }
    readonly MapData d; readonly Paper paper; readonly Coat land = new(), water = new(), edges = new(), roads = new(), houses = new(), wayEdge = new(), way = new(); readonly List<ShaderMaterial> all = new(); readonly ShaderMaterial wayIn, wayOut, sheet; bool begun; float uppWas = -1, stepWas; Vector3 discWas = new(-1, -1, -1); long seen; public double Px, Py, Up, Zoom = .1;
    static readonly StringName kUpp = "upp", kAa = "aa", kDisc = "disc", kStep = "step_m", kFrom = "from";
    public MapView(MapData data, World world, bool big)
    {
        d = data; Visible = false; ShaderMaterial M(int pass, string ink = null, float edge = 1.5f, float least = 0) { var m = new ShaderMaterial { Shader = world.Sh("mapink") }; m.SetShaderParameter("pass", pass); if (ink != null) m.SetShaderParameter("ink", new Color(ink)); m.SetShaderParameter("edge", edge); m.SetShaderParameter("least", least); m.SetShaderParameter("sheet", new Vector4(data.All.Position.X, data.All.Position.Y, data.All.End.X, data.All.End.Y)); all.Add(m); return m; }
        sheet = new ShaderMaterial { Shader = world.Sh("mappaper") }; sheet.SetShaderParameter("folds", big ? 1f : 0f); sheet.SetShaderParameter("size", d.All.Size); all.Add(sheet); paper = new Paper { R = d.All, Material = sheet }; if (big) { AddChild(new Paper { R = new Rect2(d.All.Position + Vector2.One * 900, d.All.Size).Grow(2600), C = new Color(0, 0, 0, .3f) }); AddChild(new Paper { R = d.All.Grow(2600), C = new Color("f3ead0") }); AddChild(new Paper { R = d.All.Grow(420), C = Stamp.Ink }); } AddChild(paper);
        land.Material = water.Material = houses.Material = roads.Material = M(1); edges.Material = M(0, "4a3f30", big ? 1.1f : 1.5f); wayEdge.Material = wayOut = M(2, "fffaf0", 2.2f, big ? 3f : 4f); way.Material = wayIn = M(2, "d5382a", 0, big ? 3f : 4f); foreach (var c in new[] { land, water, edges, roads, houses, wayEdge, way }) AddChild(c);
    }
    public void Way(Mesh m) { foreach (var c in new[] { wayEdge, way }) { c.L.Clear(); if (m != null) c.L.Add(m); c.QueueRedraw(); } }
    public void Passed(float run) { wayIn.SetShaderParameter(kFrom, run); wayOut.SetShaderParameter(kFrom, run); }
    /// where a place comes out, in the space the map hangs in
    public Vector2 On(double x, double y) { double c = Math.Cos(Up), s = Math.Sin(Up), X = (x - Px) * Zoom, Y = (y - Py) * Zoom; return Middle + new Vector2((float)(X * c - Y * s), (float)(X * s + Y * c)); } public Vector2 Middle;
    /// and the place under a spot
    public (double x, double y) From(Vector2 v) { double c = Math.Cos(Up), s = Math.Sin(Up), X = (v.X - Middle.X) / Zoom, Y = (v.Y - Middle.Y) / Zoom; return (Px + X * c + Y * s, Py - X * s + Y * c); }
    /// half: how far from the middle can be seen. dot: how many real dots of the screen to one of the display's. window: the round it's seen through, if there is one
    public void Show(float half, float dot, Vector3 window)
    {
        if (!begun) { Visible = d.Done; if (!d.Done) return; begun = true; land.L.Add(d.Land); water.L.Add(d.Water); land.QueueRedraw(); water.QueueRedraw(); sheet.SetShaderParameter("high", d.High); }
        float c = (float)(Math.Cos(Up) * Zoom), s = (float)(Math.Sin(Up) * Zoom); double cx = Px * c - Py * s, cy = Px * s + Py * c; Transform = new Transform2D(new Vector2(c, s), new Vector2(-s, c), new Vector2((float)(Middle.X - cx), (float)(Middle.Y - cy)));
        float upp = (float)(1 / Zoom); if (Math.Abs(upp - uppWas) > uppWas * .002f) { uppWas = upp; foreach (var m in all) { m.SetShaderParameter(kUpp, upp); m.SetShaderParameter(kAa, upp / dot); } houses.Visible = upp < 60; } float step = upp < 9 ? 5 : upp < 60 ? 10 : 25; if (step != stepWas) { stepWas = step; sheet.SetShaderParameter(kStep, step); } if (window != discWas) { discWas = window; foreach (var m in all) m.SetShaderParameter(kDisc, window); }
        // only when a sheet comes into sight or goes out of it are the lists of them made again
        long see = 17; float r = half * upp; var at = new Vector2((float)Px, (float)Py); for (int i = 0; i < d.Sheets.Count; i++) if (Near(d.Sheets[i].Box, at, r)) see = see * 31 + i; if (see == seen) return; seen = see; edges.L.Clear(); roads.L.Clear(); houses.L.Clear();
        foreach (var q in d.Sheets) if (Near(q.Box, at, r)) { if (q.Roads != null) { edges.L.Add(q.Roads); roads.L.Add(q.Roads); } if (q.Houses != null) houses.L.Add(q.Houses); } edges.QueueRedraw(); roads.QueueRedraw(); houses.QueueRedraw();
    }
    static bool Near(in Rect2 b, Vector2 p, float r) { float dx = Math.Max(0, Math.Max(b.Position.X - p.X, p.X - b.End.X)), dy = Math.Max(0, Math.Max(b.Position.Y - p.Y, p.Y - b.End.Y)); return dx * dx + dy * dy < r * r; }
}
