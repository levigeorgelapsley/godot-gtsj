using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

/// The people, out of data/people.gz. The bones of every step are in one picture, so a person is three shapes (near, middling, far) and a couple of numbers
public partial class People
{
    internal record struct Clip(int Row, int N, float Secs, float V); internal class Kind { public Vector3[] Skin; public string Name; public Mesh[] Lod = new Mesh[3]; public Clip Stand, Walk, Run; public int Sit; /* how tall, against the way he was made (Cast.cs) */ public float Tall = 1; /* has something in the right hand (Cast.cs) */ public bool Bag; /* a guard's shape in the PSNI's colours */ public bool Green; /* Cast.cs, CastMore.cs */ public bool African, Robed; } readonly List<Kind> kinds = new(); ShaderMaterial mat; /* the ones to pick somebody out of at random; the PSNI's officer comes after them, and is never one of them */ public int Kinds => Psni; /// the nth sort of young fella there is
    public int Lad(int n) { var l = new List<int>(); for (int i = 0; i < kinds.Count; i++) if (kinds[i].Name == "lad") l.Add(i); return l.Count == 0 ? 5 : l[n % l.Count]; } public int All => kinds.Count; public int Psni { get; private set; } static readonly StringName forceN = "force"; public string NameOf(int k) => kinds[k].Name;
    static Mesh Shape(Pack p, JsonElement g)
    {
        float[] P = p.Floats(g.GetProperty("p")), Q = p.Floats(g.GetProperty("nor")), T = p.Floats(g.GetProperty("uv")), W = p.Floats(g.GetProperty("bw")); int n = P.Length / 3; var V = shapeV = new Vector3[n]; var N = new Vector3[n]; var U = new Vector2[n]; var C = new Color[n]; for (int i = 0; i < n; i++) { V[i] = new(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); N[i] = new Vector3(Q[i * 4], Q[i * 4 + 1], Q[i * 4 + 2]).Normalized(); U[i] = new(T[i * 2], T[i * 2 + 1]); C[i] = new(W[i * 4] / 255, W[i * 4 + 1] / 255, W[i * 4 + 2] / 255, W[i * 4 + 3] / 255); }
        var I = p.Ints(g.GetProperty("i")); for (int i = 0; i + 2 < I.Length; i += 3) (I[i + 1], I[i + 2]) = (I[i + 2], I[i + 1]); return Shape(V, N, U, C, I, p.Bytes(g.GetProperty("col")), p.Floats(g.GetProperty("det")), p.Bytes(g.GetProperty("mt")), p.Bytes(g.GetProperty("bi")));
    }
    // what each of the ones made here is made of, so that where he's shot needn't be asked of the graphics card in the middle of it
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Mesh, Vector3[]> made = new(); static void Skins(List<Kind> l) { foreach (var k in l) if (k.Skin == null && k.Lod[1] != null) k.Skin = made.TryGetValue(k.Lod[1], out var v) ? v : (k.Lod[1] as ArrayMesh)?.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array(); }
    static Mesh Shape(Vector3[] V, Vector3[] N, Vector2[] U, Color[] C, int[] I, byte[] col, float[] det, byte[] mt, byte[] bi)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = V; a[(int)Mesh.ArrayType.Normal] = N; a[(int)Mesh.ArrayType.TexUV] = U; a[(int)Mesh.ArrayType.Color] = C; a[(int)Mesh.ArrayType.Index] = I;
        a[(int)Mesh.ArrayType.Custom0] = col; a[(int)Mesh.ArrayType.Custom1] = det; a[(int)Mesh.ArrayType.Custom2] = mt; a[(int)Mesh.ArrayType.Custom3] = bi;
        long f = (long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom0Shift | (long)Mesh.ArrayCustomFormat.RgFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift | (long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom2Shift | (long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom3Shift;
        var m = new ArrayMesh { CustomAabb = new Aabb(new Vector3(-45, -45, -45), new Vector3(90, 95, 90)) }; m.Give(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)f); made.Add(m, V); return m;
    }
    public People(World w)
    {
        var p = Pack.Open("people.gz"); int tw = Pack.I(p.J, "TW"), row = 0; var all = new List<byte>();
        foreach (var o in p.J.GetProperty("who").EnumerateArray())
        {
            var k = new Kind { Name = Pack.S(o, "kind") }; int l = 0; foreach (var g in o.GetProperty("lod").EnumerateArray()) { k.Lod[l++] = Shape(p, g); if (l == 2) k.Skin = shapeV; } var cl = o.GetProperty("clips");
            Clip One(string s) { var c = cl.GetProperty(s); int n = Pack.I(c, "n"); all.AddRange(p.Bytes(c.GetProperty("d"), 2)); var q = new Clip(row, n, Pack.F(c, "secs"), Pack.F(c, "v")); row += n; return q; } k.Stand = One("stand"); k.Walk = One("walk"); k.Run = One("run"); kinds.Add(k);
        }
        // the same bones where the processor can get at them; and rows of a second picture for whoever is moved by hand: fighting, falling, dead
        Sits(all, ref row, tw);   // (sat in a car: Seats.cs)
        Casting((p.Tex(Pack.I(p.J, "map")) as Texture2D)?.GetImage(), all, ref row, tw); kinds[3].African = true; Psni = kinds.Count; { var g = kinds.Find(k => k.Name == "garda") ?? kinds[^1]; kinds.Add(new Kind { Name = "psni", Lod = g.Lod, Stand = g.Stand, Walk = g.Walk, Run = g.Run, Sit = g.Sit, Green = true }); } Ras(); foreach (var k in house) { House.Add(kinds.Count); kinds.Add(k); } kinds.AddRange(lone); BlitmanMake(); Skins(kinds);
        half = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Half>(all.ToArray()).ToArray(); TW = tw; hand = new float[tw * 4 * Rows]; for (int i = Rows - 1; i >= 0; i--) free.Push(i); byHand = ImageTexture.CreateFromImage(Image.CreateFromData(tw, Rows, false, Image.Format.Rgbaf, new byte[hand.Length * 4]));
        mat = new ShaderMaterial { Shader = w.Sh("person") }; mat.SetShaderParameter("by_hand", byHand); meat = new ShaderMaterial { Shader = w.Sh("meat") }; stump ??= Blood.Stump(); neck ??= Blood.Stump(true); insides ??= Blood.Insides();   /* (now, and not at the first shot) */ mat.SetShaderParameter("bones", ImageTexture.CreateFromImage(Image.CreateFromData(tw, row, false, Image.Format.Rgbah, all.ToArray()))); mat.SetShaderParameter("map", p.Tex(Pack.I(p.J, "map"))); mat.SetShaderParameter("cloth", p.Tex(Pack.I(p.J, "cloth"))); mat.SetShaderParameter("face", p.Tex(Pack.I(p.J, "face")));
    }
    const int Rows = 80; readonly Half[] half; readonly int TW; readonly float[] hand; readonly Stack<int> free = new(); readonly ImageTexture byHand; bool changed; readonly Material meat; static ArrayMesh stump, neck, insides; static Vector3[] shapeV;
    /// once a frame, after everybody has moved
    public void Send() { if (!changed) return; changed = false; var b = sent ??= new byte[hand.Length * 4]; Buffer.BlockCopy(hand, 0, b, 0, b.Length); using var i = Image.CreateFromData(TW, Rows, false, Image.Format.Rgbaf, b); byHand.Update(i); } byte[] sent;
    public int Free => free.Count;
    // which bones go with a limb that comes off, where it comes off (as he was made: metres, standing), which way that end looks, how thick, and what it was joined to
    public enum Part { Head, ArmL, ArmR, ForeL, ForeR, ShinL, ShinR }
    internal static readonly (int bones, int bone, int stays, Vector3 at, Vector3 way, float r)[] Cuts = { (Of(2, 28, 29, 30, 31), 2, 15, new(-.018f, 1.51f, 0), Vector3.Up, .062f), (Of(3, 5, 18, 20, 22, 24), 3, 1, new(-.004f, 1.36f, -.2f), new(0, -1, -.35f), .066f), (Of(4, 6, 19, 21, 23, 25), 4, 1, new(-.004f, 1.36f, .2f), new(0, -1, .35f), .066f), (Of(5, 18, 20, 22, 24), 5, 3, new(0, 1.12f, -.19f), Vector3.Down, .046f), (Of(6, 19, 21, 23, 25), 6, 4, new(0, 1.12f, .19f), Vector3.Down, .046f), (Of(9, 11, 26), 9, 7, new(.004f, .5f, -.094f), Vector3.Down, .06f), (Of(10, 12, 27), 10, 8, new(.004f, .5f, .094f), Vector3.Down, .06f) };
    static int Of(params int[] b) { int m = 0; foreach (int i in b) m |= 1 << i; return m; }
    public partial class Body
    {
        // ---- moved by hand
        internal People Of; int row = -1, wounds; Vector4 la, lb; readonly Vector4[] wound = new Vector4[4]; readonly float[] grow = new float[4]; static readonly StringName[] woundN = { "wound_a", "wound_b", "wound_c", "wound_d" }; static readonly StringName goneN = "gone", onlyN = "only"; readonly List<(MeshInstance3D m, int bone, Vector3 at, Vector3 way, float r)> caps = new(); public int Gone { get; private set; }
        /// where every bone is now, measured from where he stands, the way the world lies
        public Transform3D[] Take(Transform3D[] into = null)
        {
            var o = into ?? new Transform3D[34]; int tw = Of.TW; var h = Of.half; float fa = la.Z * la.Y, fb = lb.Z * lb.Y; int na = Math.Max(1, (int)la.Y), nb = Math.Max(1, (int)lb.Y); Span<int> rows = stackalloc int[] { (int)la.X + (int)fa % na, (int)la.X + ((int)fa + 1) % na, (int)lb.X + (int)fb % nb, (int)lb.X + ((int)fb + 1) % nb }; float mb = lb.W, ta = fa - (int)fa, tb = fb - (int)fb; Span<float> w = stackalloc float[] { (1 - ta) * (1 - mb), ta * (1 - mb), (1 - tb) * mb, tb * mb }; var turn = way; Span<float> v = stackalloc float[12];
            for (int b = 0; b < 34; b++) { v.Clear(); for (int j = 0; j < 4; j++) if (w[j] > 0) { int at = (rows[j] * tw + b * 3) * 4; for (int k = 0; k < 12; k++) v[k] += (float)h[at + k] * w[j]; } o[b] = new Transform3D(turn * new Basis(new Vector3(v[0], v[4], v[8]), new Vector3(v[1], v[5], v[9]), new Vector3(v[2], v[6], v[10])), turn * new Vector3(v[3], v[7], v[11])); } return o;
        }
        /// his bones put where they are told, measured from at. False if there is no room for another
        public bool Lay(Transform3D[] m, double x, double h, double y)
        {
            if (row < 0) { if (Of.free.Count == 0) return false; row = Of.free.Pop(); for (int k = 34 * 12; k < Of.TW * 4; k++) Of.hand[row * Of.TW * 4 + k] = (float)Of.half[K.Stand.Row * Of.TW * 4 + k]; var a = new Vector4(row, 0, 0, 0); foreach (var q in M) if (q != null) { q.SetInstanceShaderParameter(clipA, a); q.SetInstanceShaderParameter(clipB, a); } }
            int o = row * Of.TW * 4; var f = Of.hand; for (int b = 0; b < 34; b++, o += 12) { var t = m[b]; var B = t.Basis; f[o] = B.Column0.X; f[o + 1] = B.Column1.X; f[o + 2] = B.Column2.X; f[o + 3] = t.Origin.X; f[o + 4] = B.Column0.Y; f[o + 5] = B.Column1.Y; f[o + 6] = B.Column2.Y; f[o + 7] = t.Origin.Y; f[o + 8] = B.Column0.Z; f[o + 9] = B.Column1.Z; f[o + 10] = B.Column2.Z; f[o + 11] = t.Origin.Z; } Of.changed = true;
            Root.Transform = new Transform3D(Basis.Identity, new Vector3((float)x, (float)h, (float)y)); foreach (var c in caps) { var t = m[c.bone]; var up = (t.Basis * c.way).Normalized(); var side = (Math.Abs(up.Y) < .9f ? up.Cross(Vector3.Up) : up.Cross(Vector3.Right)).Normalized(); float s = t.Basis.Column1.Length() * c.r; c.m.Transform = new Transform3D(new Basis(side * s, up * s, side.Cross(up) * s), t * c.at); } return true;
        }
        Basis way = Basis.Identity;   // (the way he was last shown facing: laid by hand, the body itself isn't turned)
        void Drop() { if (row >= 0) { Of.free.Push(row); row = -1; } }
        /// something has come off him: he goes without it. Or this is the something, and the rest of him goes
        public void Lose(Part p, bool only = false)
        {
            var c = Cuts[(int)p]; if (only) foreach (var m in M) m?.SetInstanceShaderParameter(onlyN, c.bones); else { Gone |= c.bones; foreach (var m in M) m?.SetInstanceShaderParameter(goneN, Gone); }
            var cap = new MeshInstance3D { Mesh = p == Part.Head ? neck ??= Blood.Stump(true) : stump ??= Blood.Stump(), MaterialOverride = Of.meat }; Root.AddChild(cap); caps.Add((cap, only ? c.bone : c.stays, c.at, only ? -c.way : c.way, c.r));
        }
        /// a wound at a spot on a bone (as he was made), that soaks out to so wide
        public void Wound(Vector3 at, float to) { int k = wounds++ % 4; wound[k] = new Vector4(at.X, at.Y, at.Z, .03f); grow[k] = to; }
        /// a hole so wide (in m, as he was made) where something going that way went in, and another where it came out if it did. The whole part of the number the shader has is the hole, in 4 mm; what's over is how far it has soaked
        public void Shot(Vector3 at, Vector3 way, float to, float hole, float through = 0)
        {
            way = way.Normalized(); void One(Vector3 from, float h, float soak) { int k = wounds++ % 4; var v = Skin(from); wound[k] = new Vector4(v.X, v.Y, v.Z, .03f + MathF.Round(h / .004f)); grow[k] = MathF.Round(h / .004f) + Math.Min(.9f, soak); } One(at - way * .12f, hole, to); if (through > 0) One(at + way * .14f, through, to * 1.25f);
        }
        // the nearest of his skin (or his clothes) to there
        Vector3 Skin(Vector3 p) { var a = K.Skin ??= (K.Lod[1] as ArrayMesh)?.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array() ?? Array.Empty<Vector3>(); var v = p; float d = 1e9f; foreach (var q in a) { float e = q.DistanceSquaredTo(p); if (e < d) { d = e; v = q; } } return v; }
        /// his insides, out at the front of his belly
        public void Spill() { var cap = new MeshInstance3D { Mesh = insides ??= Blood.Insides(), MaterialOverride = Of.meat }; Root.AddChild(cap); caps.Add((cap, Rag.Abd, Skin(new Vector3(.4f, 1.08f, 0)) - new Vector3(.012f, 0, 0), Vector3.Right, .085f)); }
        internal int Wounds => wounds; internal int Holes { get { int n = 0; foreach (var g in grow) if (g >= 1) n++; return n; } }

        public void Bleed(float dt) { for (int k = 0; k < 4; k++) if (wound[k].W < grow[k]) { wound[k].W = Math.Min(grow[k], wound[k].W + dt * (grow[k] - wound[k].W + .02f) * .8f); foreach (var m in M) m?.SetInstanceShaderParameter(woundN[k], wound[k]); } }
        /// good as new
        public void Mend() { Drop(); Gone = 0; wounds = 0; foreach (var c in caps) c.m.QueueFree(); caps.Clear(); for (int k = 0; k < 4; k++) { wound[k] = default; grow[k] = 0; } foreach (var m in M) if (m != null) { m.SetInstanceShaderParameter(goneN, 0); m.SetInstanceShaderParameter(onlyN, 0); foreach (var n in woundN) m.SetInstanceShaderParameter(n, Vector4.Zero); } }
        public void Free() { Drop(); Root.QueueFree(); } public int Kind; public string Name => K.Name; public bool Bag => K.Bag;
        static readonly StringName clipA = "clip_a", clipB = "clip_b";   // (made once: a new one each time is something to tidy up, thousands a second)
        public Node3D Root = new(); internal Kind K; internal MeshInstance3D[] M = new MeshInstance3D[3]; double stand, step;
        /// how far off the ground he is, this frame only: going over a wall (Lows.cs)
        public double Lift;
        /// what that was when he was last shown: for whoever lays his bones by hand after
        public double Up;
        /// how fast he's going says what his legs do
        public void Show(double x, double y, double z, double face, double speed, double dt, bool back = false)
        {
            Root.Transform = new Transform3D(way = new Basis(Vector3.Up, (float)-face).Scaled(Vector3.One * K.Tall * Size), new Vector3((float)x, (float)(z + Lift), (float)y)); Up = Lift; Lift = 0; stand = (stand + dt / K.Stand.Secs) % 1; double lw = K.Walk.V * K.Walk.Secs, lr = K.Run.V * K.Run.Secs, t = Math.Clamp((speed - K.Walk.V) / (K.Run.V - K.Walk.V), 0, 1); step = (step + (back ? -1 : 1) * dt * speed / (lw + (lr - lw) * t)) % 1; if (step < 0) step++; bool slow = speed < K.Walk.V;
            var A = slow ? K.Stand : K.Walk; var B = slow ? K.Walk : K.Run; var a = new Vector4(A.Row, A.N, (float)(slow ? stand : step), 0); var b = new Vector4(B.Row, B.N, (float)step, (float)(slow ? Math.Clamp(speed / 24, 0, 1) : t)); Drop(); la = a; lb = b; foreach (var m in M) if (m != null) { m.SetInstanceShaderParameter(clipA, a); m.SetInstanceShaderParameter(clipB, b); }
        }
        /// how far through a step he is, how high his eyes are, and the head off him so he can see past it (his shadow keeps it)
        public double Step => step; /// the plainer shapes that many times further off than by eye: he's being looked at down a scope (Glass.cs)
        public void Reach(float k) { if (M[1] == null) return; for (int i = 0; i < 3; i++) { M[i].VisibilityRangeBegin = Ats[i] * k; M[i].VisibilityRangeEnd = Ats[i + 1] * k; } }
        public float Size = 1; public double Eye = 24.2; public void Cut(bool on) { foreach (var m in M) m?.SetInstanceShaderParameter("headless", on ? Wine ? 5f : 1f : 0f); }
        internal void Start(double q) { stand = q; step = q * 7 % 1; }
    }
    /// the three sorts of the Ra, after everybody who's picked at random: each walks and stands as the man he was made from (tools/ra.py)
    public int Ra { get; private set; }
    void Ras()
    {
        using var r = new System.IO.BinaryReader(new System.IO.BufferedStream(new System.IO.Compression.GZipStream(new System.IO.MemoryStream(Godot.FileAccess.GetFileAsBytes("res://data/ra.gz")), System.IO.Compression.CompressionMode.Decompress), 1 << 16)); Ra = kinds.Count;
        for (int left = r.ReadInt32(); left > 0; left--)
        {
            string name = r.ReadString(); var o = kinds.Find(k => k.Name == name); var k = new Kind { Name = name, Stand = o.Stand, Walk = o.Walk, Run = o.Run, Sit = o.Sit }; kinds.Add(k);
            for (int l = 0; l < 3; l++)
            {
                int n = r.ReadInt32(), c = r.ReadInt32(); float[] F(int q) { var v = new float[q]; Buffer.BlockCopy(r.ReadBytes(q * 4), 0, v, 0, q * 4); return v; } var p = F(n * 3); var no = F(n * 3); var det = F(n * 2); var col = r.ReadBytes(n * 4); var mt = r.ReadBytes(n * 4); var bi = r.ReadBytes(n * 4); var bw = r.ReadBytes(n * 4); var I = new int[c]; Buffer.BlockCopy(r.ReadBytes(c * 4), 0, I, 0, c * 4); for (int i = 0; i + 2 < c; i += 3) (I[i + 1], I[i + 2]) = (I[i + 2], I[i + 1]);
                var V = new Vector3[n]; var N = new Vector3[n]; var U = new Vector2[n]; var W = new Color[n]; for (int i = 0; i < n; i++) { V[i] = new(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]); N[i] = new(no[i * 3], no[i * 3 + 1], no[i * 3 + 2]); W[i] = new(bw[i * 4] / 255f, bw[i * 4 + 1] / 255f, bw[i * 4 + 2] / 255f, bw[i * 4 + 3] / 255f); } k.Lod[l] = Shape(V, N, U, W, I, col, det, mt, bi);
            }
        }
    }
    /// which of the Ra it is: 0 to 2 for which corner, and the one with the good balaclava (Ra.cs)
    public partial class Body { /// player 2's jumper is the colour of wine, so that the two of them can be told apart
        public bool Wine; public void Jumper(bool wine) { if (wine == Wine) return; Wine = wine; foreach (var m in M) m?.SetInstanceShaderParameter(forceN, wine ? -1f : K.Green ? 1f : 0f); } }
    public static void Masked(Body b, int corner, bool flag = false) { foreach (var m in b.M) m?.SetInstanceShaderParameter(forceN, 2 + corner * .2f + (flag ? 1 : 0)); }
    static readonly float[] Ats = { 0, 45, 150, 0 };
    public Body Make(Node3D to, int kind, double start)
    {
        var b = new Body { K = kinds[kind], Of = this, Kind = kind }; b.Start(start); to?.AddChild(b.Root); float[] at = Ats; bool one = kind == 0;
        for (int i = 0; i < (one ? 1 : 3); i++) { var m = new MeshInstance3D { Mesh = b.K.Lod[i], MaterialOverride = mat }; if (!one) { m.VisibilityRangeBegin = at[i]; m.VisibilityRangeEnd = at[i + 1]; } b.M[i] = m; b.Root.AddChild(m); if (b.K.Green) m.SetInstanceShaderParameter(forceN, 1f); } return b;
    }
}
