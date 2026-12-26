using Godot;
using System;
using System.Collections.Generic;

/// Pictures of all of it in one go: --roomtour=FOLDER --shot=no --after=99999999 [--only=pub_derry,home] [--hours=13,22] [--what=in,front]. Two corners of every room and him coming in, and every front from across the street
public partial class Main
{
    IEnumerator<double> tour; double tourWait;
    void RoomTour(double dt) { if (!ready) return; tour ??= Tour().GetEnumerator(); if ((tourWait -= dt) > 0) return; if (!tour.MoveNext()) { args.Remove("roomtour"); GetTree().Quit(); return; } tourWait = tour.Current; }
    IEnumerable<double> Tour()
    {
        string to = args["roomtour"]; var only = args.TryGetValue("only", out var o) ? new HashSet<string>(o.Split(',')) : null; var hours = args.GetValueOrDefault("hours", "13,22").Split(','); var what = args.GetValueOrDefault("what", "in,front"); if (car != null) InOut(); var rid = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(rid, true);
        void Save(string n) { GetViewport().GetTexture().GetImage().SavePng($"{to}/{n}.png"); GD.Print($"{n}: card {RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid):0.0} ms, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} calls, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} triangles"); }
        yield return 1.5; foreach (var r in rooms)
        {
            if (only != null && !only.Contains(r.Id)) continue; foreach (var h in hours)
            {
                hour = Num(h); SetNight(true); if (what.Contains("in")) { GoIn(r.Id, true); yield return 1; Save($"{r.Id}-{h}-him"); float x = r.W / 2 - 7, z = r.D / 2 - 7, up = r.H * .76f; eyeAt = new[] { -x, up, z, x * .45f, 12, -z * .6f, 72 }; yield return .5; Save($"{r.Id}-{h}-a"); eyeAt = new[] { x, up, z * .2f, -x * .5f, 12, -z * .5f, 72 }; yield return .5; Save($"{r.Id}-{h}-b"); eyeAt = new[] { x, up, -z, -x * .6f, 10, z * .7f, 72 }; yield return .5; Save($"{r.Id}-{h}-c"); eyeAt = null; GoOut(true); }
                if (what.Contains("front")) { args["front"] = $"{r.Id},{args.GetValueOrDefault("from", "110,46,30")}"; FrontPic(); yield return .3; for (int i = 0; i < 200 && valley.Missing(px, py) < 1200; i++) yield return .1; yield return 1.5; Save($"{r.Id}-{h}-front"); args.Remove("cam"); }
            }
        }
    }
}
