using Godot;
using System;
using System.Collections.Generic;

/// Seeing it through his own eyes. V, or the right stick pressed in, goes in and out of it
public partial class Main
{
    bool first, bobbing; double eyeOn, eyeUp; readonly Transform3D[] eyeM = new Transform3D[34]; double gaze, headY, headP = 0.05, headT, eyeZ, ffov = 66; Cabin cabin; readonly Dictionary<string, Cabin> cabins = new();
    void FirstOn(bool on)
    {
        SeenHide(); first = on; cinit = chase = false; eyeZ = double.NaN; headY = 0; headP = 0.05; gaze = 0; cam.Near = on ? 0.05f : 0.25f; me.Cut(on); if (cabin != null) { car?.Lining(false); cabin.GetParent()?.RemoveChild(cabin); cabin = null; }
    }
    /// the mouse or the right stick, in radians. True if it was used up here
    bool Look(double x, double y)
    {
        if (!first) return false; if (car == null) { yaw += x; gaze = Math.Clamp(gaze + y, -1.4, 1.35); return true; }
        headY = Math.Clamp(headY + x, -2.5, 2.5); headP = Math.Clamp(headP + y, -0.9, 0.9); headT = t; return true;
    }
    // his eyes, on foot
    void Eyes(double dt)
    {
        double g = feel.Ground(px, py) + overUp; if (double.IsNaN(eyeZ)) eyeZ = g; eyeZ += (g - eyeZ) * Math.Min(1, dt * 14); double v = Math.Sqrt(pvx * pvx + pvy * pvy), k = Math.Min(1, v / 122), a = me.Step * Math.Tau, bob = Math.Sin(a * 2) * 0.45 * k, sway = Math.Sin(a) * 0.3 * k, cy = Math.Cos(yaw), sy = Math.Sin(yaw), on = 2.2 + 1.2 * Math.Max(0, gaze);
        // his eyes go with his neck: he leans into a run and goes up and down in it, and with them left where they were he saw down his own collar (the friend's Claude found it)
        { var n = me.Take(eyeM)[Rag.Neck] * new Vector3(-.02f, 1.475f, 0); double q = Math.Min(1, dt * 20), lean = Math.Max(0, n.X * cy + n.Z * sy - .2) * 1.12 + .35 * k; eyeOn += (lean - eyeOn) * (lean > eyeOn ? Math.Min(1, dt * 45) : q * .5); eyeUp += ((n.Y - me.Eye - .6) * .5 - eyeUp) * q; on += eyeOn; bob = eyeUp; }
        cam.Transform = new Transform3D(new Basis(Vector3.Up, (float)(-yaw - Math.PI / 2)) * new Basis(Vector3.Right, (float)-gaze), P(px + cy * on - sy * sway, eyeZ + me.Eye + bob, py + sy * on + cy * sway)); ffov += (66 + (v > 80 ? 5 : 0) - ffov) * Math.Min(1, dt * 5); cam.Fov = (float)ffov;
    }
    // his eyes, at the wheel
    void Wheel(double dt)
    {
        var c = car.Sim; if (cabin == null) { if (!cabins.TryGetValue(car.Kind.Name, out cabin)) cabins[car.Kind.Name] = cabin = new Cabin(world, car.Kind); car.Body.AddChild(cabin); Layered(cabin, MyLayer); car.Lining(true, cabin.Eye, noKeys); }
        double lx = Curve(Axis(JoyAxis.RightX), 0.2, 1), ly = Curve(Axis(JoyAxis.RightY), 0.2, 1); if (lx != 0 || ly != 0) Look(lx * 3 * dt, ly * 1.6 * dt);
        if (t - headT > 1.2 && Math.Abs(c.Speed) > 40) { double q = Math.Min(1, dt * 4); headY -= headY * q; headP += (0.05 - headP) * q; }
        cabin.Show(c.Steer, Math.Abs(c.Speed) * 0.19, night); var T = car.Root.Transform * car.Body.Transform; var B = T.Basis; float sh = (float)c.Shake * 0.05f; var at = T * (cabin.Eye + new Vector3(0, ((float)rnd.NextDouble() * 2 - 1) * sh, ((float)rnd.NextDouble() * 2 - 1) * sh));
        // he leans into a look over his shoulder, and the road pulls away from him as he goes faster
        at += B.Z * (float)(Math.Sin(headY) * 1.5); cam.Transform = new Transform3D(new Basis(B.Z, B.Y, -B.X).Orthonormalized() * new Basis(Vector3.Up, (float)-headY) * new Basis(Vector3.Right, (float)-headP), at / U);
        double fast = Math.Min(1.2, Math.Abs(c.Speed) / 625), to = 62 + 9 * fast * fast + (c.Boosting || c.Turbo > 0 ? 6 : 0); ffov += (to - ffov) * Math.Min(1, dt * 4); cam.Fov = (float)ffov;
    }
}

/// What's in front of him in a car: the dash, the clock, the wheel, and his own two arms. Only there while he's looking out of his own eyes
public partial class Cabin : Node3D
{
    public Vector3 Eye; readonly Node3D wheel = new(), needle = new(), revs = new(); double rev = .85; readonly MeshInstance3D[] upper = new MeshInstance3D[2], fore = new MeshInstance3D[2], cuff = new MeshInstance3D[2], hand = new MeshInstance3D[2]; readonly Vector3 hub; readonly Basis tilt; readonly ShaderMaterial glass; float dark = -1; public const float Rim = 2.9f; /* his hands on it, made round it (HandMaker.cs) */ public static (Mesh L, Mesh R, Material M) Grips; readonly MeshInstance3D[] grip = new MeshInstance3D[2]; float turn;
    /// his right arm is out the window
    public bool OneHand; public static readonly Dictionary<string, Vector3> Eyes = new() { ["polo"] = new(-9.5f, 21.8f, 6.2f), ["micra"] = new(-8.5f, 22.8f, 5.9f), ["van"] = new(-4, 28, 6.5f), ["subaru"] = new(-10, 20.8f, 6.2f), ["tractor"] = new(-16, 36, 0) };
    static ShaderMaterial Mat(World w, float r, float g, float b, Texture2D map = null, float glow = 0) { var m = new ShaderMaterial { Shader = w.Sh("plain") }; m.SetShaderParameter("col", new Vector4(r, g, b, 1)); m.SetShaderParameter("grain", 0f); if (map != null) { m.SetShaderParameter("map", map); m.SetShaderParameter("has_map", true); } if (glow > 0) m.SetShaderParameter("glow", Vector3.One * glow); return m; }
    static MeshInstance3D Put(Node3D to, Mesh m, Material mat, Vector3 at, Vector3 turn = default) { var i = new MeshInstance3D { Mesh = m, MaterialOverride = mat, Position = at, Rotation = turn, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; to.AddChild(i); return i; }
    // a speedometer's face, 0 to 220
    static Texture2D Face()
    {
        const int S = 256; var im = Image.CreateEmpty(S, S, true, Image.Format.Rgba8); for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            { double u = (x + 0.5) / S * 2 - 1, v = 1 - (y + 0.5) / S * 2, r = Math.Sqrt(u * u + v * v), a = 225 - Math.Atan2(v, u) * 180 / Math.PI; a = (a % 360 + 360) % 360; double q = a / 270 * 11, near = Math.Abs(q - Math.Round(q)) * 270 / 11 * Math.PI / 180 * r, half = Math.Abs(q * 2 - Math.Round(q * 2)) * 135 / 11 * Math.PI / 180 * r; bool big = a <= 271 && r > 0.68 && r < 0.9 && near < 0.018, small = a <= 271 && r > 0.8 && r < 0.9 && half < 0.01, ring = r > 0.95; float c = big || small ? 0.95f : ring ? 0.35f : 0.03f; im.SetPixel(x, y, new Color(c, c, c)); }
        im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im);
    }
    public Cabin(World w, CarKind k)
    {
        Eye = Eyes.GetValueOrDefault(k.Name, Showroom.Of(k.Name)?.Eye ?? new Vector3(-9, 23, 7)); bool tractor = k.Name == "tractor"; float wide = tractor ? 12 : k.Wid - 5; hub = Eye + new Vector3(8.6f, -5.7f, 0); var axis = new Vector3(-1, 0.42f, 0).Normalized(); tilt = new Basis(axis.Cross(Vector3.Back), axis, Vector3.Back);
        var black = Mat(w, 0.022f, 0.022f, 0.025f); var grey = Mat(w, 0.05f, 0.05f, 0.055f); var trim = Mat(w, 0.16f, 0.16f, 0.17f); var wool = Mat(w, 0.035f, 0.032f, 0.095f); var shirt = Mat(w, 0.42f, 0.52f, 0.62f); var skin = Mat(w, 0.52f, 0.29f, 0.2f); float mid = tractor ? Eye.Z : 0;
        AddChild(wheel); wheel.Position = hub;
        if (k.Name == "polo")
        {
            // (built in Blender: src/Polo.cs)
            Put(this, Polo.Inside(0), Polo.Trim(w), Eye); Put(wheel, Polo.Inside(1), Polo.Trim(w), Vector3.Zero); var faces = GD.Load<Texture2D>("res://textures/polo_dials.png"); var hot = Mat(w, .9f, .05f, .02f, null, .8f); var nub = Mat(w, .01f, .01f, .011f);
            for (int i = 0; i < 2; i++) { var d = new Node3D { Position = Eye + new Vector3(12.0f, -5.22f, i == 0 ? -1.62f : 1.62f), Basis = new Basis(Vector3.Back, Vector3.Up, Vector3.Left) * new Basis(Vector3.Right, -0.3f) }; AddChild(d); var face = Mat(w, 1, 1, 1, faces, .5f); Put(d, new QuadMesh { Size = new(2.74f, 2.74f) }, face, Vector3.Zero); face.SetShaderParameter("part", new Vector4(i * .5f, 0, .5f, 1)); var at = i == 0 ? revs : needle; d.AddChild(at); Put(at, new BoxMesh { Size = new(.055f, 1.05f, .03f) }, hot, new(0, .42f, .10f)); Put(at, new CylinderMesh { TopRadius = .17f, BottomRadius = .2f, Height = .16f }, nub, new(0, 0, .1f), new(Mathf.Pi / 2, 0, 0)); }
        }
        else
        {
            // the dash: a top that slopes to the glass, a face, a shelf, a hood over the clock, two vents, a radio
            Put(this, new BoxMesh { Size = new(9, 0.7f, wide) }, black, new(Eye.X + 16.2f, Eye.Y - 4.9f, mid), new(0, 0, -0.06f)); Put(this, new BoxMesh { Size = new(0.8f, 5, wide) }, grey, new(Eye.X + 12, Eye.Y - 7.3f, mid), new(0, 0, 0.18f)); Put(this, new CylinderMesh { TopRadius = 0.6f, BottomRadius = 0.6f, Height = wide }, black, new(Eye.X + 11.9f, Eye.Y - 4.95f, mid), new(Mathf.Pi / 2, 0, 0));
            Put(this, new BoxMesh { Size = new(3, 0.35f, 5.4f) }, black, new(Eye.X + 11.6f, Eye.Y - 3.75f, Eye.Z), new(0, 0, 0.12f)); foreach (int s in new[] { -1, 1 }) Put(this, new BoxMesh { Size = new(2.8f, 2.4f, 0.4f) }, black, new(Eye.X + 11.7f, Eye.Y - 4.9f, Eye.Z + s * 2.6f));
            if (!tractor) { foreach (float z in new[] { -2.2f, 2.2f }) Put(this, new BoxMesh { Size = new(0.3f, 1.3f, 3) }, trim, new(Eye.X + 11.45f, Eye.Y - 6.3f, z), new(0, 0, 0.18f)); Put(this, new BoxMesh { Size = new(0.3f, 1.7f, 6.4f) }, black, new(Eye.X + 11.1f, Eye.Y - 8.3f, 0), new(0, 0, 0.18f)); Put(this, new BoxMesh { Size = new(0.2f, 0.7f, 3) }, Mat(w, 0.2f, 0.75f, 0.35f, null, 0.5f), new(Eye.X + 10.95f, Eye.Y - 8.2f, 0), new(0, 0, 0.18f)); }
            // the doors: a sill along under each window, with a pull on it; and the mirror
            if (!tractor) { foreach (int s in new[] { -1, 1 }) { float z = s * (k.Wid / 2 - 2.6f); Put(this, new BoxMesh { Size = new(34, 9, 2.6f) }, grey, new(Eye.X - 2, Eye.Y - 9.6f, z)); Put(this, new CapsuleMesh { Radius = 0.6f, Height = 30 }, black, new(Eye.X - 2, Eye.Y - 5.1f, z - s * 0.9f), new(0, 0, Mathf.Pi / 2)); Put(this, new BoxMesh { Size = new(6, 0.5f, 0.8f) }, trim, new(Eye.X + 4, Eye.Y - 7, z - s * 1.6f)); }
                Put(this, new BoxMesh { Size = new(0.5f, 1.3f, 4.6f) }, black, new(Eye.X + 9.5f, Eye.Y + 2.6f, 0), new(0, 0.25f, 0)); Put(this, new BoxMesh { Size = new(0.1f, 1.05f, 4.3f) }, glass = Mat(w, 0.2f, 0.24f, 0.28f), new(Eye.X + 9.2f, Eye.Y + 2.6f, 0.08f), new(0, 0.25f, 0)); }
            // the clock faces him
            var clock = new Node3D { Position = new(Eye.X + 11.05f, Eye.Y - 5.1f, Eye.Z), Basis = new Basis(Vector3.Back, Vector3.Up, Vector3.Left) * new Basis(Vector3.Right, -0.3f) }; AddChild(clock); Put(clock, new QuadMesh { Size = new(2.3f, 2.3f) }, Mat(w, 1, 1, 1, Face(), 0.35f), Vector3.Zero); clock.AddChild(needle); Put(needle, new BoxMesh { Size = new(0.09f, 0.95f, 0.05f) }, Mat(w, 0.9f, 0.08f, 0.03f, null, 0.6f), new(0, 0.4f, 0.06f));
            // the wheel
            Put(wheel, new TorusMesh { InnerRadius = Rim - 0.26f, OuterRadius = Rim + 0.26f, Rings = 40, RingSegments = 12 }, black, Vector3.Zero); Put(wheel, new CylinderMesh { TopRadius = 0.85f, BottomRadius = 1.05f, Height = 0.6f }, grey, new(0, -0.15f, 0)); foreach (float a in new[] { 1.45f, -1.45f, Mathf.Pi }) Put(wheel, new BoxMesh { Size = new(Rim, 0.22f, 0.6f) }, grey, new(Mathf.Cos(a) * Rim / 2, -0.1f, Mathf.Sin(a) * Rim / 2), new(0, -a, 0));
            Put(this, new CylinderMesh { TopRadius = 0.7f, BottomRadius = 0.7f, Height = 5 }, black, hub - axis * 2.8f).Basis = tilt;
        }
        for (int i = 0; i < 2; i++) { upper[i] = Put(this, new CapsuleMesh { Radius = 1.05f, Height = 7 }, wool, Vector3.Zero); fore[i] = Put(this, new CylinderMesh { TopRadius = 0.66f, BottomRadius = 1, Height = 1 }, wool, Vector3.Zero); cuff[i] = Put(this, new CylinderMesh { TopRadius = 0.55f, BottomRadius = 0.6f, Height = 0.7f }, shirt, Vector3.Zero); hand[i] = Put(this, new CapsuleMesh { Radius = 0.56f, Height = 1.9f }, skin, Vector3.Zero); if ((i == 0 ? Grips.L : Grips.R) is { } own) { grip[i] = Put(this, own, Grips.M, Vector3.Zero); upper[i].Visible = fore[i].Visible = cuff[i].Visible = hand[i].Visible = false; } }
    }
    static void Between(MeshInstance3D m, Vector3 a, Vector3 b, float len) { var y = b - a; float l = y.Length(); y /= l; var x = y.Cross(Vector3.Back).Normalized(); m.Transform = new Transform3D(new Basis(x, y * (l / len), x.Cross(y)), (a + b) / 2); }
    public void Show(double steer, double kmh, float night)
    {
        if (night != dark && glass != null) { dark = night; float g = 1 - 0.85f * Mathf.Clamp(night, 0, 1); glass.SetShaderParameter("col", new Vector4(0.2f * g, 0.24f * g, 0.28f * g, 1)); }
        turn += ((float)steer * 1.25f - turn) * 0.35f; wheel.Basis = tilt * new Basis(Vector3.Up, -turn); needle.Rotation = new Vector3(0, 0, Mathf.DegToRad((float)(135 - Math.Min(kmh, 225) / 220 * 270))); { double lo = 0, hi = 22; foreach (double g in new[] { 22.0, 42, 66, 95, 240 }) { hi = g; if (kmh < g) break; lo = g; } double r = kmh < 1 ? .85 : Math.Max(.85, 1.5 + 2.6 * (kmh - lo) / (hi - lo)); rev += (r - rev) * .12; revs.Rotation = new Vector3(0, 0, Mathf.DegToRad((float)(135 - rev / 7 * 270))); }
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1; float a = s * 1.25f + (grip[i] != null ? turn * .32f : turn); var on = tilt.X * Mathf.Cos(a) + tilt.Z * Mathf.Sin(a); var rim = hub + on * Rim; var along = -tilt.X * Mathf.Sin(a) + tilt.Z * Mathf.Cos(a);
            if (grip[i] != null) { var x = s > 0 ? -along : along; grip[i].Transform = new Transform3D(new Basis(x, on, x.Cross(on)).Orthonormalized().Scaled(Vector3.One * .15f), rim); continue; } var elbow = Eye + new Vector3(3, -8.6f, s * 5.4f); var wrist = rim + tilt.Y * 0.75f + on * 0.25f; wrist += (elbow - wrist).Normalized() * 0.7f; var sleeve = wrist + (elbow - wrist).Normalized() * 0.55f;
            Between(upper[i], Eye + new Vector3(-1.5f, -5.4f, s * 4.4f), elbow, 7); Between(fore[i], elbow, sleeve, 1); Between(cuff[i], sleeve, wrist, 0.7f); Between(hand[i], rim + tilt.Y * 0.3f - along * 0.8f, rim + tilt.Y * 0.3f + along * 0.8f, 1.9f);
        }
        if (grip[1] != null) grip[1].Visible = !OneHand; else if (hand[1].Visible == OneHand) upper[1].Visible = fore[1].Visible = cuff[1].Visible = hand[1].Visible = !OneHand;
    }
}
