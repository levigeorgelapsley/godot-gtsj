using Godot;
using System;
using System.Text.Json;

/// Day into night and back. The browser game had one light for day and one for night, and three seconds between them. Here the sun goes over from east to west and down behind Donegal, the light warms and goes, there's an afterglow, the lamps and windows come on a few at a time, and then the moon is up: three hours of the game's clock, so three minutes of playing, at each end of the day.
/// All of it goes by `shown`, the hour that's drawn. That's the clock's own hour, but when somebody turns the clock on (N, or a bed) it runs after it, so the day is seen going by and nothing jumps
public partial class Main
{
    const double SunUp = 6.1, SunDown = 20.9; double shown = -1, shownWas = -1; int tierWas = -1; Vector3 toSun;
    static double Ease(double a, double b, double x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// 0 by day, 1 by night: how much of the night's own numbers there is in the picture
    static double Darkness(double h) => h < 12 ? 1 - Ease(5.2, 7.8, h) : Ease(19.2, 22, h);
    /// how red it is: most of it just as the sun goes, or comes
    static double Gloaming(double h) => h < 12 ? Ease(4.9, 6.2, h) * (1 - Ease(6.7, 9.2, h)) : Ease(17.4, 20.4, h) * (1 - Ease(20.9, 22.1, h));
    /// which way the sun is, and how high (radians, less than nothing when it's down)
    static (Vector3 to, double high) SunAt(double h) { double s = (h - SunUp) / (SunDown - SunUp), a = Math.PI * s, up = 1.011 * (s is < 0 or > 1 ? -.35 * Math.Abs(Math.Sin(a)) : Math.Pow(Math.Sin(a), .8)); return (new((float)(Math.Cos(a) * Math.Cos(up)), (float)Math.Sin(up), (float)(Math.Sin(a) * Math.Cos(up))), up); }

    // the two sets of numbers, read once
    sealed class Lit_ { public float[] Fog, Hemi0, Hemi1, Col, To, G, Air; public float Hemi, Sun, Exposure; } Lit_ noonL, midL;
    Lit_ LitOf(string k) { var d = world.Light.GetProperty(k); var h = d.GetProperty("hemi"); var s = d.GetProperty("sun"); var a = air.GetProperty(k); return new Lit_ { Fog = Pack.Fs(d.GetProperty("fog")), Hemi0 = Pack.Fs(h[0]), Hemi1 = Pack.Fs(h[1]), Hemi = h[2].GetSingle(), Col = Pack.Fs(s[0]), Sun = s[1].GetSingle(), To = Pack.Fs(s[2]), Exposure = d.GetProperty("exposure").GetSingle(), G = Pack.Fs(a.GetProperty("G")), Air = Pack.Fs(a.GetProperty("air")) }; }
    static Vector3 V3(float[] f, int i = 0) => new(f[i], f[i + 1], f[i + 2]);

    void SetNight(bool now = false)
    {
        nightTo = hour > 20.5 || hour < 6.5 ? 1 : 0; double dt = GetProcessDeltaTime();
        // the hour that's drawn goes after the clock: forward, unless it's only a wee bit back
        if (shown < 0 || now) shown = hour; else { double on = ((hour - shown) % 24 + 24) % 24, step = Math.Min(dt, .1) * 2.2; if (on > 20) on -= 24; shown = Math.Abs(on) <= step ? hour : shown + Math.Sign(on) * step; shown = (shown % 24 + 24) % 24; }
        float n = (float)Darkness(shown); if (inRoom != null) { if (Math.Abs(n - night) > .01f || now) { night = n; roomHour = null; } shownWas = -1; return; }
        if (shown == shownWas && !refog && !now) return; shownWas = shown; refog = false; night = n; noonL ??= LitOf("13"); if (midL == null) { midL = LitOf("23"); midL.Hemi0 = new[] { .235f, .305f, .455f }; midL.Col = new[] { .47f, .60f, .92f }; }   // (moonlight not so blue)
        var d = noonL; var e = midL; float Mix(float a, float b) => a + (b - a) * n; void G(string k, Variant v) => RenderingServer.GlobalShaderParameterSet(k, v);
        float red = (float)Gloaming(shown), after = (float)(shown < 12 ? Ease(4.4, 5.6, shown) * (1 - Ease(6, 7, shown)) : Ease(20, 20.9, shown) * (1 - Ease(21.3, 22.6, shown)));   // (after: the light there still is with the sun just gone)
        var (to, high) = SunAt(shown); bool up = high > -.01; double deg = high * 57.3;
        // the light from the sky and off the ground
        G("g_sky", (V3(d.Hemi0) * d.Hemi).Lerp(V3(e.Hemi0) * e.Hemi, n) / Mathf.Pi * Vector3.One.Lerp(new(.92f, .92f, 1.12f), red) * Mix(.88f, 1) * (1 + 1.1f * after)); G("g_ground", (V3(d.Hemi1) * d.Hemi).Lerp(V3(e.Hemi1) * e.Hemi, n) / Mathf.Pi * Vector3.One.Lerp(new(1.10f, .90f, .80f), red) * Mix(.88f, 1) * (1 + 1.1f * after)); G("g_night", n);
        // the sun, yellower and weaker as it gets low; and once it's well gone, the moon
        float moon = (float)(shown < 12 ? 1 - Ease(4.8, 5.95, shown) : Ease(20.95, 22, shown)); Vector3 dir, col; float power;
        if (up) { dir = to; if (dir.Y < .07f) dir = new Vector3(dir.X, .07f, dir.Z).Normalized(); col = new Vector3(1, .42f, .13f).Lerp(V3(d.Col), (float)Ease(5, 60, deg)); power = d.Sun * (float)(Ease(-.5, 7, deg) * (.55 + .45 * Ease(4, 34, deg))); } else { dir = V3(e.To).Normalized(); col = V3(e.Col); power = e.Sun * moon; }
        toSun = dir; sun.LightColor = new Color(col.X, col.Y, col.Z).LinearToSrgb(); sun.LightEnergy = power / Mathf.Pi; sun.Visible = power > .002f; sun.LookAtFromPosition(dir, Vector3.Zero, Vector3.Right); G("g_sun", dir); G("g_dusk", new Vector4(to.X, to.Y, to.Z, red));
        // the haze, which takes the colour of the sky low down
        var fog = V3(d.Fog).Lerp(V3(e.Fog), n).Lerp(new Vector3(.74f, .47f, .34f), red * .6f); G("g_fog", new Vector4(fog.X, fog.Y, fog.Z, 1));
        var A = new float[d.G.Length]; for (int i = 0; i < A.Length; i++) A[i] = Mix(d.G[i], e.G[i]); // (warm in the light and cool in the shade as the sun goes, deeper by day, richer at night)
        A[12] += .00002f * (1 - n) + .0001f * red; A[32] -= .02f * red; A[34] += .03f * red; A[35] += .08f * (1 - n); A[36] += .06f * red; A[37] += .015f * red; A[38] -= .06f * red; A[39] += .05f + .09f * n;
        Vector4 Q(float[] v, int i) => new(v[i], v[i + 1], v[i + 2], v[i + 3]); var glow = Q(d.Air, 4).Lerp(Q(e.Air, 4), n).Lerp(new Vector4(.98f, .56f, .27f, .75f), red);
        G("g_k", new Vector4(A[4], A[5], A[6], landK)); G("g_cloud", Q(A, 8)); G("g_win", Q(A, 12)); look.Now = new Look.Hour { Fog = new(fog.X, fog.Y, fog.Z, 0), FogAt = Haze(Mix(d.Fog[3], e.Fog[3]), Mix(d.Fog[4], e.Fog[4]), n, A[12], A[13]), Sun = new(to.X, to.Y, to.Z, 0), Haze = glow, Darks = Q(A, 32), Lights = Q(A, 36), Exposure = Mix(d.Exposure, 1.75f), Night = n };
    }
}
/// --hourpics=FOLDER,6,13,20.5 with --cam or a place to stand: the same picture at each of those hours, and how long the card took over it. --after=99999999 --shot=no with it
public partial class Main
{
    int hpN = -1; double hpMs; void HourPics()
    {
        var f = args["hourpics"].Split(','); int i = Math.Max(0, hpN) / 90, k = Math.Max(0, hpN) % 90; if (hpN < 0) { RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); hour = double.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture); SetNight(true); if (valley.Missing(px, py) < 2000 && t < 6) return; } hpN++;
        if (k == 0) { if (i + 1 >= f.Length) { GetTree().Quit(); return; } hour = double.Parse(f[i + 1], System.Globalization.CultureInfo.InvariantCulture); SetNight(true); hpMs = 0; } if (k >= 60) hpMs += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()); if (k == 89) { GetViewport().GetTexture().GetImage().SavePng($"{f[0]}/h{f[i + 1]}.png"); GD.Print($"at {f[i + 1]}: card {hpMs / 30:0.00} ms"); }
    }
}
/// --dusk: a whole day a frame at a time, looking for anything that jumps; then the clock turned on by hand
public partial class Main
{
    void DuskTest()
    {
        int bad = 0; void Is(string s, bool ok) { GD.Print($"  {s}: {(ok ? "yes" : "NO")}"); if (!ok) bad++; } double most = 0, mostN = 0, mostR = 0, turn = 0, at = 0, low = 1e9; float pw = -1, pn = 0, pr = 0; Vector3 pd = default;
        for (int i = 0; i <= 24 * 3600; i++) { hour = 13 + i / 3600.0; if (hour >= 24) hour -= 24; SetNight(true); float p = sun.LightEnergy, r = (float)Gloaming(hour); if (pw >= 0) { double d = Math.Abs(p - pw); if (d > most) { most = d; at = hour; } mostN = Math.Max(mostN, Math.Abs(night - pn)); mostR = Math.Max(mostR, Math.Abs(r - pr)); if (Math.Min(p, pw) > .012f) turn = Math.Max(turn, toSun.AngleTo(pd) * 57.3); } pw = p; pn = night; pr = r; pd = toSun; low = Math.Min(low, p + night); }
        Is($"no frame in a day changes the sun by more than a hundredth of itself ({most / 3.25 * 100:0.00} in 100, at {at:0.00})", most < .0325); Is($"nor the night ({mostN * 100:0.000} in 100), nor the red of the sky ({mostR * 100:0.000})", mostN < .002 && mostR < .002); Is($"nor turns the light while it can be seen ({turn:0.00} degrees)", turn < .1);
        hour = 13; SetNight(true); Is("noon is noon", night == 0 && Math.Abs(sun.LightEnergy - 10.2f / Mathf.Pi) < .15f); hour = 23; SetNight(true); Is("eleven at night is night", night == 1); hour = 13; SetNight(true); hour = 23; double was = shown; SetNight(); Is("turned on by hand, it isn't night yet", night == 0); int n = 0; double jump = 0; for (; n < 3000 && shown != hour; n++) { double s0 = shown; SetNight(); jump = Math.Max(jump, Math.Abs(shown - s0)); } Is($"and it gets there, a bit at a time ({n} frames)", shown == hour && night == 1 && jump < .3);
        GD.Print(bad == 0 ? "dusk: all as it should be" : $"dusk: {bad} WRONG"); GetTree().Quit();
    }
}
