using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

/// What each sort of car looks like and how it drives, out of data/cars.gz. Every car of a sort shares the one set of shapes
public class CarKind
{
    const float RealWheels = 260;   // how near the Polo has to be for them
    public string Name; public float Len, Wid; public double R, MaxSpeed, Accel, Turn, Mass, Off, Hold; readonly List<(Mesh m, Material mat, int lod, float far, int wheel, bool front, Vector3 at)> parts = new(); DoorCut cut; public DoorCut Door => cut?.Done(); public static Material DoorTrim; public readonly List<(int part, bool left, Vector3 at)> Mirrors = new();   // (Doors.cs)
    // the seats in these stood so high that nobody could be seen over them from behind: their backs are let down to his shoulders (they are the only dark things in there that aren't black)
    static void LowSeats(string name, float[] P, float[] C) { if (C == null || name is not ("polo" or "micra" or "subaru")) return; float from = name == "subaru" ? 11.5f : 13.5f; for (int i = 0; i + 2 < P.Length; i += 3) { float top = Math.Max(C[i], Math.Max(C[i + 1], C[i + 2])); if (top > .025f && top < .3f && P[i] > -21.6f && P[i] < -5 && Math.Abs(P[i + 2]) < 11.2f && P[i + 1] > from && P[i + 1] < 23.5f) P[i + 1] = from + (P[i + 1] - from) * (name == "polo" ? .1f : .42f); } if (name == "polo" && P.Length == 14628 * 3) foreach (var (a, b) in new[] { (3620, 3728), (4864, 4876) }) for (int i = a * 9; i < b * 9; i += 3) { P[i] = -20; P[i + 1] = 9; P[i + 2] = 0; } }   // (and the lip over the back window, and the shelf under it, are gone from the polo)
    public static Dictionary<string, CarKind> Load(World w)
    {
        var all = new Dictionary<string, CarKind>(); foreach (string file in new[] { "cars.gz", "cars2.gz", "cars3.gz" }) if (file == "cars.gz" || Godot.FileAccess.FileExists("res://data/" + file)) Load(w, Pack.Open(file), all); foreach (string k in all.Keys) if (k is not ("polo" or "micra" or "van" or "subaru" or "tractor") && Showroom.Of(k) == null) GD.PrintErr($"no line in Showroom.cs for the {k}"); return all;
    }
    static void Load(World w, Pack p, Dictionary<string, CarKind> all)
    {
        var mats = new List<Material>();
        foreach (var m in p.J.GetProperty("mats").EnumerateArray()) { var s = new ShaderMaterial { Shader = w.Sh("car") }; var glass = new ShaderMaterial { Shader = w.Glass(), RenderPriority = 2 }; glass.SetShaderParameter("map", p.Tex(Pack.I(m, "map"))); s.NextPass = glass; s.SetShaderParameter("map", p.Tex(Pack.I(m, "map"))); foreach (var (k, u) in new[] { ("from", "from_c"), ("to", "to_c") }) if (Pack.Has(m, k)) { var f = Pack.Fs(m.GetProperty(k)); s.SetShaderParameter(u, new Vector3(f[0], f[1], f[2])); } Polo.Round(w, s); Polo.Round(w, glass); mats.Add(s); }
        foreach (var c in p.J.GetProperty("cars").EnumerateArray())
        {
            double D(string k) => c.GetProperty(k).GetDouble(); var q = new CarKind { Name = Pack.S(c, "kind"), Len = Pack.F(c, "len"), Wid = Pack.F(c, "wid"), R = D("r"), MaxSpeed = D("maxSpeed"), Accel = D("accel"), Turn = D("turn"), Mass = D("mass"), Off = D("off"), Hold = D("hold") }; all[q.Name] = q;
            if (q.Name == "polo") foreach (var m in new[] { mats[Pack.I(c.GetProperty("parts")[0], "mat")], mats[Pack.I(c.GetProperty("parts")[0], "mat")].NextPass }) Polo.Sheet((ShaderMaterial)m);
            if (q.Name is "polo" or "micra") foreach (var a in c.GetProperty("parts").EnumerateArray()) if (Pack.I(a, "wheel") < 0) foreach (var m in new[] { mats[Pack.I(a, "mat")], mats[Pack.I(a, "mat")].NextPass }) ((ShaderMaterial)m).SetShaderParameter("sunroof", q.Name == "polo" ? new Vector4(-10, 6.5f, 6.4f, 22.2f) : new Vector4(-9, 6, 5.8f, 22.6f));
            if (Showroom.From.TryGetValue(q.Name, out var own)) foreach (var a in c.GetProperty("parts").EnumerateArray()) if (Pack.I(a, "wheel") < 0) { var m = (ShaderMaterial)mats[Pack.I(a, "mat")]; m.SetShaderParameter("from_c", own); m.SetShaderParameter("to_c", -Vector3.One); }
            foreach (var a in c.GetProperty("parts").EnumerateArray())
            {
                // turned (and mirrored, for the wheels of one side) here once, so all that's left is where it goes
                var e = Pack.Fs(a.GetProperty("m")); var B = new Basis(new Vector3(e[0], e[1], e[2]), new Vector3(e[4], e[5], e[6]), new Vector3(e[8], e[9], e[10])); var BN = B.Inverse().Transposed(); bool flip = B.Determinant() < 0; float[] P = p.Floats(a.GetProperty("p")), N = p.Floats(a.GetProperty("n")); int n = P.Length / 3;
                for (int i = 0; i < n; i++) { var v = B * new Vector3(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); var d = BN * new Vector3(N[i * 3], N[i * 3 + 1], N[i * 3 + 2]); (P[i * 3], P[i * 3 + 1], P[i * 3 + 2]) = (v.X, v.Y, v.Z); (N[i * 3], N[i * 3 + 1], N[i * 3 + 2]) = (d.X, d.Y, d.Z); }
                int[] I; if (Pack.Has(a, "i")) I = p.Ints(a.GetProperty("i")); else { I = new int[n]; for (int i = 0; i < n; i++) I[i] = i; } if (flip) for (int i = 0; i + 2 < I.Length; i += 3) (I[i + 1], I[i + 2]) = (I[i + 2], I[i + 1]);
                if (q.Name == "polo" && Pack.I(a, "wheel") >= 0) q.parts.Add((Polo.Wheel(e[14] < 0), mats[Pack.I(a, "mat")], 0, RealWheels, Pack.I(a, "wheel"), Pack.B(a, "front"), new Vector3(e[12], e[13], e[14]))); float[] F(string k) => Pack.Has(a, k) ? p.Floats(a.GetProperty(k)) : null; var C = F("c");
                if (q.Name == "polo" && Pack.I(a, "wheel") < 0 && Pack.I(a, "lod") == 0 && F("uv") is { } Q) { if (F("aM") is { } A) Polo.Smooth(P, N, A); bool Old(int i) => Polo.Old(P[i * 3], P[i * 3 + 1], P[i * 3 + 2], Q[i * 2], Q[i * 2 + 1]); var keep = new List<int>(); for (int i = 0; i + 2 < I.Length; i += 3) if (!(Old(I[i]) && Old(I[i + 1]) && Old(I[i + 2]))) { keep.Add(I[i]); keep.Add(I[i + 1]); keep.Add(I[i + 2]); } if (keep.Count < I.Length) { I = keep.ToArray(); foreach (bool left in new[] { false, true }) { q.Mirrors.Add((q.parts.Count, left, new Vector3(e[12], e[13], e[14]))); q.parts.Add((Polo.Side(left), mats[Pack.I(a, "mat")], 0, Pack.F(a, "far"), -1, false, new Vector3(e[12], e[13], e[14]))); } } }
                 LowSeats(q.Name, P, C); var M = Paints(q.Name, a, p, P, I, F("uv"), C, F("aM")); if (Pack.I(a, "wheel") < 0 && Pack.I(a, "lod") < 1 && DoorCut.Has(q.Name)) { DoorTrim ??= Polo.Trim(w); int at = q.parts.Count; var uv = F("uv"); (q.cut ??= DoorCut.For(q.Name)).Later(() => q.cut.Take(at, P, N, uv, C, M, I)); } q.parts.Add((World.Lump(P, N, 3, F("uv"), C, 3, I, M, 3), mats[Pack.I(a, "mat")], q.Name == "polo" && Pack.I(a, "wheel") >= 0 ? 1 : Pack.I(a, "lod"), Pack.I(a, "wheel") >= 0 ? RealWheels : Pack.F(a, "far"), Pack.I(a, "wheel"), Pack.B(a, "front"), new Vector3(e[12], e[13], e[14])));
            }
        }
    }
    // --paints: which colour is most of the outside of each, for the From in Showroom.cs (triangle by triangle, by how big they are)
    static float[] Paints(string name, JsonElement a, Pack p, float[] P, int[] I, float[] UV, float[] C, float[] M)
    {
        if (M == null) return new float[P.Length]; if (UV == null || Pack.I(a, "wheel") >= 0 || Pack.I(a, "lod") > 0 || Array.IndexOf(OS.GetCmdlineUserArgs(), "--paints") < 0) return M; var mat = p.J.GetProperty("mats")[Pack.I(a, "mat")]; var im = (p.Tex(Pack.I(mat, "map")) as Texture2D)?.GetImage(); if (im == null) { GD.Print($"  {name}: no sheet"); return M; } if (im.IsCompressed()) im.Decompress(); var by = new Dictionary<(int, int), (double w, double r, double g, double b)>(); double all = 0; float W(float u) => u - MathF.Floor(u);
        for (int i = 0; i + 2 < I.Length; i += 3) { int x = I[i], y = I[i + 1], z = I[i + 2]; float gl = M[x * 3], wz = M[x * 3 + 2]; if (gl < .9f || gl > 1.14f || wz > .2f) continue; Vector3 V(int k) => new(P[k * 3], P[k * 3 + 1], P[k * 3 + 2]); double area = (V(y) - V(x)).Cross(V(z) - V(x)).Length(); float u = (UV[x * 2] + UV[y * 2] + UV[z * 2]) / 3, v = (UV[x * 2 + 1] + UV[y * 2 + 1] + UV[z * 2 + 1]) / 3; var c = im.GetPixel((int)(W(u) * (im.GetWidth() - 1)), (int)(W(v) * (im.GetHeight() - 1))).SrgbToLinear(); if (C != null) c = new Color(c.R * C[x * 3], c.G * C[x * 3 + 1], c.B * C[x * 3 + 2]); double s = c.R + c.G + c.B; all += area; if (s < .02) continue; var key = ((int)(c.R / s * 12), (int)(c.G / s * 12)); var o = by.GetValueOrDefault(key); by[key] = (o.w + area, o.r + c.R * area, o.g + c.G * area, o.b + c.B * area); }
        var l = new List<(double w, double r, double g, double b)>(by.Values); l.Sort((x, y) => y.w.CompareTo(x.w)); GD.Print($"  paint {name}: from {(Pack.Has(mat, "from") ? mat.GetProperty("from").ToString() : "none")}"); for (int i = 0; i < Math.Min(3, l.Count); i++) GD.Print(FormattableString.Invariant($"     {l[i].w / all * 100:0}% ({l[i].r / l[i].w:0.0000}, {l[i].g / l[i].w:0.0000}, {l[i].b / l[i].w:0.0000})")); return M;
    }
    /// the word on the Garda cars, for car.gdshader
    public void Badge(Texture2D word) { foreach (var p in parts) foreach (var m in new[] { p.mat, p.mat.NextPass }) ((ShaderMaterial)m).SetShaderParameter("badge", word); }
    public Car Make(Node3D to, Feel f, Color? paint = null)
    {
        var c = new Car { Kind = this, Paint = paint, Sim = new CarSim { F = f, Len = Len, Wid = Wid, R = R, MaxSpeed = MaxSpeed, Accel = Accel, Turn = Turn, Mass = Mass, Off = Off, Hold = Hold } }; to.AddChild(c.Root); c.Root.AddChild(c.Body); float far = 0; foreach (var p in parts) if (p.lod == 1 && p.wheel < 0) far = p.far * 2; float Till((Mesh m, Material mat, int lod, float far, int wheel, bool front, Vector3 at) p) => (p.wheel >= 0 ? p.far : far) / World.U;
        foreach (var p in parts)
        {
            var i = new MeshInstance3D { Mesh = p.m, MaterialOverride = p.mat, Position = p.at }; if (far > 0 && p.lod == 0) i.VisibilityRangeEnd = Till(p); if (p.lod == 1) i.VisibilityRangeBegin = Till(p); if (paint is Color k) i.SetInstanceShaderParameter("paint", new Vector3(k.R, k.G, k.B)); c.Bits.Add(i);
            if (p.wheel >= 0) { c.Root.AddChild(i); c.Wheels.Add((i, p.front)); } else c.Body.AddChild(i);
        }
        return c;
    }
}

public partial class Car
{
    public CarKind Kind; public CarSim Sim; public Node3D Root = new(), Body = new(); public List<MeshInstance3D> Bits = new(); public List<(MeshInstance3D m, bool front)> Wheels = new();
    double pitch, roll, vf, acc, lr, lrV, lp, lpV; float spin; bool placed; public bool Parked; float lamp = -1, tail = -1;
    /// what it is lined with, for looking at from the inside
    public void Lining(bool on, Vector3 eye = default, bool two = false) { float front = eye.X + 18; foreach (var b in Bits) if (!Wheels.Exists(w => w.m == b)) { b.SetInstanceShaderParameter("eye", eye); b.SetInstanceShaderParameter("lined", on ? new Vector3(two ? 2 : 1, front, (float)Sim.Wid / 2 - 3.5f) : Vector3.Zero); } }
    /// Stands it on the ground on its four wheels, leans it on its springs, turns the wheels. (sync3D of the browser game)
    public void Show(double dt, float night)
    {
        var c = Sim; var F = c.F; using var _ = Feel.From(c.High); double ca = Math.Cos(c.Angle), sa = Math.Sin(c.Angle), wb = c.Len * 0.32, tw = c.Wid * 0.45, hF = F.Ground(c.X + ca * wb, c.Y + sa * wb), hB = F.Ground(c.X - ca * wb, c.Y - sa * wb), hR = F.Ground(c.X - sa * tw, c.Y + ca * tw), hL = F.Ground(c.X + sa * tw, c.Y - ca * tw);
        double p = Math.Atan2(hF - hB, 2 * wb), r = -Math.Atan2(hR - hL, 2 * tw), gz = Math.Max((hF + hB + hR + hL) / 4, F.Ground(c.X, c.Y)), k = placed ? 1 - Math.Pow(0.65, dt * 60) : 1; placed = true; pitch += (p - pitch) * k; roll += (r - roll) * k;
        Root.Transform = new Transform3D(new Basis(Vector3.Up, (float)-c.Angle) * new Basis(Vector3.Back, (float)pitch) * new Basis(Vector3.Right, (float)roll), new Vector3((float)c.X, (float)gz, (float)c.Y));
        double v = c.Vx * ca + c.Vy * sa; if (dt > 0) { double a = Math.Clamp((v - vf) / dt, -900, 900); acc += (a - acc) * 0.25; vf = v; double soft = Kind.Name is "tractor" or "van" ? 1.35 : Showroom.Of(Kind.Name)?.Soft ?? 1, sp = Math.Min(1.2, Math.Abs(v) / c.MaxSpeed), tr = -c.Steer * sp * 0.085 * soft, tp = Math.Clamp(acc * 0.00011, -0.05, 0.035) * soft; for (int i = 0; i < 2; i++) { double h = dt / 2; lrV += (150 * (tr - lr) - 13 * lrV) * h; lr += lrV * h; lpV += (170 * (tp - lp) - 12 * lpV) * h; lp += lpV * h; } }
        Body.Basis = new Basis(Vector3.Back, (float)lp) * new Basis(Vector3.Right, (float)lr); double cap = Kind.Name switch { "tractor" => 0.14, "subaru" => 0.2, "van" => 0.24, "micra" => 0.33, "polo" => 0.42, _ => Showroom.Of(Kind.Name)?.Cap ?? 0.3 };
        if (Wheels.Count > 0) { double om = v / Math.Max(1, Wheels[0].m.Position.Y); spin -= (float)Math.Clamp(om / (1 + Math.Abs(om) / 40) * dt, -cap, cap); } var turn = new Basis(Vector3.Back, spin); var steer = new Basis(Vector3.Up, (float)(-c.Steer * 0.45)) * turn; foreach (var (m, front) in Wheels) m.Basis = front ? steer : turn;
        float l = night > 0.4f && !Parked ? 1 : 0, t = c.Braking ? 3.65f : l > 0 ? 1.31f : Parked ? 0.1f : 0.41f; if (l != lamp || t != tail) { lamp = l; tail = t; foreach (var b in Bits) { b.SetInstanceShaderParameter("lamp", new Vector4(l, 0, 0, 0)); b.SetInstanceShaderParameter("tail", t); } }
    }
}
