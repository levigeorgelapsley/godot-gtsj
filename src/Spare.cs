using Godot;
using System;
using System.Collections.Generic;

/// --eyes: how near his arms, what he's carrying and his own neck come to his eyes, for every gun there is, stood, walking, running, aimed, fired, loaded and swung (--eyes=old, with his eyes left where they were when he runs; --eyegun=ID, only that; --eyepic=HOW,FILE, eight pictures one after another)
public partial class Main
{
    readonly Vector3[][] gunPts = new Vector3[Gid.All + 1][]; bool eyesOld; float nearGun, nearArm, nearNeck;
    // spots all over a gun, no more than so far apart
    Vector3[] GunPts(int i)
    {
        if (gunPts[i] != null) return gunPts[i]; var l = new Dictionary<Vector3I, Vector3>(); void All(Mesh m, Vector3 by) { if (m == null) return; var f = m.GetFaces(); for (int k = 0; k + 2 < f.Length; k += 3) for (int e = 0; e < 3; e++) { Vector3 a = f[k + e], b = f[k + (e + 1) % 3]; int n = 1 + (int)(a.DistanceTo(b) / .7f); for (int q = 0; q < n; q++) { var p = by + a.Lerp(b, q / (float)n); l.TryAdd(new((int)MathF.Round(p.X / .45f), (int)MathF.Round(p.Y / .45f), (int)MathF.Round(p.Z / .45f)), p); } } }
        All(arms[i].Mesh, Vector3.Zero); All(arms[i].Part, arms[i].Hinge); var r = new Vector3[l.Count]; l.Values.CopyTo(r, 0); return gunPts[i] = r;
    }
    /// is it where he'd see it, or as good as
    static bool Before(Vector3 d, Vector3 f) { float on = d.Dot(f); return on > -.15f && on > (d - f * on).Length() * .45f - .4f; }
    /// how near his eye the gun comes, and from where, held at that
    float GunNear(in Transform3D g, Vector3 eye, Vector3 f, out Vector3 way) { float best = 1e9f; way = -f; foreach (var p in GunPts(weapon)) { var d = g * p - eye; if (d.LengthSquared() < best && Before(d, f)) { best = d.LengthSquared(); way = d; } } best = MathF.Sqrt(best); way = best > 1e-3f ? way / best : Vector3.Down; return best; }
    /// the same for an arm: from the elbow to the ends of his fingers, and how thick it is
    static float ArmNear(Transform3D[] m, bool right, Vector3 eye, Vector3 f, out Vector3 way)
    {
        var E = Rag.Joint(m, right ? Rag.ArR : Rag.ArL, right ? Rag.ER : Rag.EL); var W = Rag.Joint(m, right ? Rag.FoR : Rag.FoL, right ? Rag.WR : Rag.WL); var S = Rag.Joint(m, right ? Rag.ArR : Rag.ArL, right ? Rag.SR : Rag.SL); var T = W + (W - E).Normalized() * 1.5f; float best = 1e9f; way = Vector3.Down;
        void Seg(Vector3 a, Vector3 b, float ra, float rb, int n) { for (int i = 0; i <= n; i++) { float u = i / (float)n; var d = a.Lerp(b, u) - eye; float l = d.Length() - Mathf.Lerp(ra, rb, u); if (l < best && Before(d + f * .8f, f)) { best = l; way_ = d; } } }
        way_ = Vector3.Down; Seg(S, E, 1.1f, .95f, 6); Seg(E, W, .95f, .7f, 8); Seg(W, T, .7f, .6f, 3); way = way_.LengthSquared() > 1e-4f ? way_.Normalized() : Vector3.Down; return best;
    }
    [ThreadStatic] static Vector3 way_;
    /// where his eye is and the way it looks, measured as his bones are
    (Vector3 eye, Vector3 f) EyeAt() => (cam.GlobalPosition * U - new Vector3((float)px, (float)feel.Ground(px, py), (float)py), -cam.GlobalTransform.Basis.Z.Normalized());
    /// the last thing before he's drawn, and only while it's being tried
    void HowNear(Transform3D[] m)
    {
        if (eyeRun == null || !first) return; var (eye, f) = EyeAt(); nearNeck = 1e9f; var n0 = m[Rag.Neck] * new Vector3(-.02f, 1.42f, 0) - eye; var n1 = Rag.Joint(m, Rag.Head, Rag.HD) - eye; for (int i = 0; i <= 4; i++) { var d = n0.Lerp(n1, i / 5f); if (Before(d + f * 1.1f, f)) nearNeck = Math.Min(nearNeck, d.Length() - 1.3f); } nearArm = Math.Min(ArmNear(m, false, eye, f, out _), ArmNear(m, true, eye, f, out _)); nearGun = weapon != 0 && gun.Visible && arms[weapon].Shown.Visible ? GunNear(new Transform3D(gun.Transform.Basis, gun.Transform.Origin - new Vector3((float)px, (float)feel.Ground(px, py), (float)py)), eye, f, out _) : 99;
    }

    // ---------------------------------------------------------------- trying it
    IEnumerator<double> eyeRun; double eyeWait; int eyeBad; Image eyeSheet; string eyeHow;
    void EyesTest(double dt) { if (!ready || t < 1) return; life = 100; wind = 1; if (stars > 0) Forgiven(null); if (eyeRun == null) { eyesOld = args["eyes"] == "old"; FirstOn(true); eyeRun = EyeSteps(); } if (!eyeRun.MoveNext()) { GD.Print(eyeBad == 0 ? "eyes: all as it should be" : $"eyes: {eyeBad} WRONG"); GetTree().Quit(); } }
    IEnumerator<double> EyeSteps()
    {
        void Key1(Key k, bool on) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on }); var (x0, y0) = Open(); float clip = cam.Near * U * 1.6f; if (args.TryGetValue("eyepic", out var ep)) { eyeHow = ep.Split(',')[0]; eyeSheet = Image.CreateEmpty(1920, 1080, false, Image.Format.Rgb8); } string only = args.GetValueOrDefault("eyegun", "");
        for (int w = 0; w < Gid.All; w++)
        {
            if (only != "" && arms[w].Id != only) continue; if (w > 0) GiveGun(arms[w].Id, 60); weapon = w; string line = $"  {arms[w].Id,-9}"; bool ok = true;
            foreach (string how in eyeHow != null ? new[] { eyeHow } : w == 0 ? new[] { "stand", "walk", "run", "down", "hit" } : arms[w].Grip == Grip.Swing ? new[] { "stand", "walk", "run", "down", "swing", "runswing" } : new[] { "stand", "walk", "run", "down", "aim", "fire", "up", "load", "runload", "turn" })
            {
                if (how == "load" && arms[w].Clip == 0) continue; px = x0; py = y0; yaw = pface = 0; gaze = how == "down" ? .7 : how == "up" ? -.6 : 0; loadT = 0; fireT = -9; aimAt = null; throwT = -1; swingT = 9; if (w > 0) shells = Math.Max(1, arms[w].Clip); Key1(Key.W, how is not ("stand" or "aim" or "fire" or "up" or "load" or "turn")); Key1(Key.Shift, how.StartsWith("run") || how == "down"); float a = 1e9f, g = 1e9f, z = 1e9f; int n = how is "run" or "down" ? 150 : 100;
                for (int i = 0; i < n; i++)
                {
                    if (Far(px, py, x0, y0) > 260) { px = x0; py = y0; } if (how is "aim" or "fire" or "up") { aimAt = new Vector3(MathF.Cos((float)gaze), -MathF.Sin((float)gaze), 0); if (how == "fire" && i > 30 && i % 12 == 0) { shells = Math.Max(1, arms[w].Clip); Trigger(); } } if (how.EndsWith("load")) loadT = Math.Max(.01, Now.Load * (1 - i / (double)n)); if (how == "turn") { yaw += .06; gaze = Math.Sin(i * .1); aimAt = i % 50 > 25 ? new Vector3((float)(Math.Cos(yaw) * Math.Cos(gaze)), -(float)Math.Sin(gaze), (float)(Math.Sin(yaw) * Math.Cos(gaze))) : null; } if (how is "swing" or "hit" or "runswing" && i % 45 == 5) { swung = true; swingT = 0; swingSide = i / 45 % 2; }
                    yield return 0; if (eyeSheet != null && how == eyeHow && i >= n - 64 && (i - n + 64) % 8 == 0) { var im = GetViewport().GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); im.Resize(640, 360); int c = (i - n + 64) / 8; eyeSheet.BlitRect(im, new Rect2I(0, 0, 640, 360), new Vector2I(c % 3 * 640, c / 3 * 360)); if (c == 7) eyeSheet.SavePng(args["eyepic"].Split(',')[1]); } if (i > 6 && scopeK < .5) { a = Math.Min(a, nearArm); g = Math.Min(g, nearGun); z = Math.Min(z, nearNeck); }
                }
                bool good = a > clip && g > clip && z > clip; ok &= good; line += $" {how} {(a > 50 ? "-" : a.ToString("0.0"))}/{(g > 50 ? "-" : g.ToString("0.0"))}/{(z > 50 ? "-" : z.ToString("0.0"))}{(good ? "" : "!")}";
            }
            if (!ok) eyeBad++; GD.Print(line); Key1(Key.W, false); Key1(Key.Shift, false);
        }
        GD.Print($"  (how near his eye his arm, his gun and his neck came, in the game's units; anything under {clip:0.00} would be cut open)");
    }
}
