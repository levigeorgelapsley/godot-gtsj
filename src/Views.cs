using Godot;
using System;
using System.Collections.Generic;

/// A test: goes round the same places every time, takes a picture at each and says what the card had to do for it, so that before and after can be laid side by side.
/// --views=FOLDER --shot=no --after=99999999 [--q=high,ultra] [--only=road,hill] [--hour=13]
public partial class Main
{
    sealed record View(string Name, double X, double Y, double A, double H, double Down, double Fov); List<View> views; string[] viewQ; int viewAt = -1, viewN; double viewMs, viewCpu; readonly System.Diagnostics.Stopwatch viewT = new();
    void ViewsMake()
    {
        views = new(); var only = args.TryGetValue("only", out var o) ? new HashSet<string>(o.Split(',')) : null; void V(string n, double x, double y, double a, double h, double d, double f = 60) { if (only == null || only.Contains(n)) views.Add(new(n, x, y, a, h, d, f)); }
        // a road in the country half way from Killea to Carrigans, a field beside it, the highest ground near, and two towns
        Feel.Town T(string n) => feel.Towns.Find(v => v.Name.Replace(" ", "").Equals(n, StringComparison.OrdinalIgnoreCase)); var a0 = T("killea"); var b0 = T("lifford"); var way = traffic.Route(Near(a0.X, a0.Y), Near(b0.X, b0.Y)); int k = way.Count / 3; double Best(int i) { var n = traffic.ND[way[i]]; double w = 1e9; foreach (var t in feel.Towns) w = Math.Min(w, Math.Sqrt((t.X - n.X) * (t.X - n.X) + (t.Y - n.Y) * (t.Y - n.Y)) - t.R); return w; }
        for (int i = way.Count / 8; i < way.Count * 3 / 4; i++) if (Best(i) > Best(k)) k = i; var p = traffic.ND[way[k]]; var q = traffic.ND[way[k + 1]]; double ra = Math.Atan2(q.Y - p.Y, q.X - p.X); V("road", p.X + 20 * Math.Sin(ra), p.Y - 20 * Math.Cos(ra), ra, 31, 0.03); V("chase", p.X, p.Y, ra + Math.PI, 70, 0.12);
        double hx = p.X, hy = p.Y, hh = -1e9; for (double x = p.X - 6000; x <= p.X + 6000; x += 100) for (double y = p.Y - 6000; y <= p.Y + 6000; y += 100) { double h = feel.Land(x, y); if (h > hh) { hh = h; hx = x; hy = y; } } double ha = Math.Atan2(p.Y - hy, p.X - hx); V("hill", hx, hy, ha, 31, 0.1); V("hill2", hx, hy, ha + 1.6, 31, 0.08);
        // somewhere in the open: well away from hedges, roads and houses, with the ground falling away in front
        double fx = 0, fy = 0, fa = 0, best = -1e9; var r = new Random(3); for (int i = 0; i < 4000; i++) { double x = p.X + (r.NextDouble() - 0.5) * 12000, y = p.Y + (r.NextDouble() - 0.5) * 12000, a = r.NextDouble() * 6.28; if (feel.Water(x, y, out _) < 300 || feel.Inside(x, y, 60) || grass.Open(x, y) < 80) continue; double s = 0; for (int j = 1; j <= 8; j++) s = Math.Max(s, (feel.Land(x + Math.Cos(a) * j * 150, y + Math.Sin(a) * j * 150) - feel.Land(x, y)) / j); double v = -s * 5 - Math.Abs(feel.Land(x + Math.Cos(a) * 1200, y + Math.Sin(a) * 1200) - feel.Land(x, y) + 90); if (v > best) { best = v; fx = x; fy = y; fa = a; } } V("field", fx, fy, fa, 31, 0.08); V("field2", fx, fy, fa + 2.2, 31, 0.06); V("fieldlong", fx, fy, fa, 45, 0.05, 25);
        foreach (var n in new[] { "strabane", "stjohnston", "derry" }) { var t = T(n); if (t == null) continue; var c = traffic.ND[Near(t.X, t.Y)]; var d = traffic.ND[c.To[0]]; V(n, c.X, c.Y, Math.Atan2(d.Y - c.Y, d.X - c.X), 45, 0.04); }
        // --spots=x,y,facing,height,down,wide;...: places of one's own instead
        if (args.TryGetValue("spots", out var own)) { views.Clear(); int no = 0; foreach (var s in own.Split(';')) { var f = Array.ConvertAll(s.Split(','), z => double.Parse(z, System.Globalization.CultureInfo.InvariantCulture)); views.Add(new($"s{no++}", f[0], f[1], f[2], f.Length > 3 ? f[3] : 45, f.Length > 4 ? f[4] : .05, f.Length > 5 ? f[5] : 60)); } }
        viewQ = args.GetValueOrDefault("q", "high").Split(','); foreach (var v in views) GD.Print($"view {v.Name}: {v.X:0},{v.Y:0} facing {v.A:0.00}"); GD.Print($"plugged in: {OS.HasFeature("windows")}, window {DisplayServer.WindowGetSize()}"); RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
    }
    // one place after another: wait till all of it is up, then a hundred frames timed, then the picture
    void Views()
    {
        if (views == null) { ViewsMake(); NextView(); return; } if (!ready || viewAt < 0) return; var rid = GetViewport().GetViewportRid(); viewN++; if (viewN < 60) return;
        if (valley.Missing(views[viewAt / viewQ.Length].X, views[viewAt / viewQ.Length].Y) < 9999 && viewT.ElapsedMilliseconds < 20000) { viewN = 30; return; } if (viewN > 180) { viewMs += RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid); viewCpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid) + RenderingServer.GetFrameSetupTimeCpu(); }
        if (viewN < 260) return; var v = views[viewAt / viewQ.Length]; string q = viewQ[viewAt % viewQ.Length]; GetViewport().GetTexture().GetImage().SavePng($"{args["views"]}/{v.Name}-{q}.png"); GD.Print($"{v.Name} {q}: card {viewMs / (viewN - 180):0.00} ms, drawing {viewCpu / (viewN - 180):0.00} ms, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} calls, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} triangles, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) >> 20} MB on the card, grass {grass.WorkMs / Math.Max(1, grass.Patches):0.00} ms a patch ({grass.Patches}), far squares {valley.Lites}, {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 >> 20} MB (ours {GC.GetTotalMemory(false) >> 20}, held {GC.GetGCMemoryInfo().TotalCommittedBytes >> 20}, engine {OS.GetStaticMemoryUsage() >> 20}, not in use {GC.GetGCMemoryInfo().FragmentedBytes >> 20}, private {System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64 >> 20})"); NextView();
    }
    void NextView()
    {
        viewAt++; viewN = 0; viewMs = viewCpu = 0; viewT.Restart(); if (viewAt >= views.Count * viewQ.Length) { GetTree().Quit(); viewAt = -1; return; } Tier(Math.Max(0, Array.IndexOf(Tiers, viewQ[viewAt % viewQ.Length]))); var v = views[viewAt / viewQ.Length]; double g = feel.Ground(v.X, v.Y) + v.H; FormattableString s = $"{v.X:0.0},{g:0.0},{v.Y:0.0},{v.X + Math.Cos(v.A) * 1000:0.0},{g - v.Down * 1000:0.0},{v.Y + Math.Sin(v.A) * 1000:0.0},{v.Fov}"; args["cam"] = FormattableString.Invariant(s);
    }
}

public partial class Main
{
    // what's in the files, for whoever has to work on them. --tell
    void Tell()
    {
        void P(System.Text.Json.JsonElement e, string at, int deep) { foreach (var k in e.EnumerateObject()) { string s = k.Value.ToString(); GD.Print($"{at}{k.Name} {k.Value.ValueKind} {(k.Value.ValueKind == System.Text.Json.JsonValueKind.Array ? k.Value.GetArrayLength() : 0)} {s[..Math.Min(100, s.Length)].Replace("\n", " ")}"); if (deep > 0 && k.Value.ValueKind == System.Text.Json.JsonValueKind.Object) P(k.Value, at + "  ", deep - 1); } }
        P(feel.Base.J, "base ", 1); P(Pack.Open("map.gz").J, "map ", 0); GD.Print(world.Light.GetProperty("13").GetProperty("fog").ToString() + world.Light.GetProperty("23").GetProperty("fog")); foreach (var s in feel.Base.J.GetProperty("trees").GetProperty("sorts").EnumerateArray()) GD.Print("tree " + s.GetProperty("g").ToString()[..200] + " corners " + s.GetProperty("g").GetProperty("i").GetProperty("n")); GD.Print("trees " + feel.Trees); int i = 0; foreach (var m in world.MatJ.EnumerateArray()) { string s = m.ToString(); if (i < 400) GD.Print($"mat {i} {s[..Math.Min(330, s.Length)]}"); i++; }
        valley.Tell(GD.Print);
    }
}
