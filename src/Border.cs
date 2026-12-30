using Godot;
using System;
using System.Collections.Generic;

/// The border: which side of it anything is on, where the roads go over it, the signs there, and what's said as he crosses. The line is data/border.json.
/// Up (north) is the North, down is the Republic. Ask with Street(), never px and py: the rooms are far off the top of the map. Forces.cs is who polices which side, BorderTest.cs the tests
public partial class Main
{
    /// the line, x and y by turns, from the top of the map to the bottom, in the game's units. Read before the paper map is begun, which draws it on another thread
    double[] line; int[][] bands; /* which bits of the line are at each height */ bool[] nth; /* which bits of road are in the North */ bool up; /* and is he */ event Action<bool> Crossed; double lineX, lineY, crossT = -99; bool lineOn; readonly Random borderDice = new(90);
    /// somewhere a road goes over it. A: the way north along that road; I, J: the bits of road before and after the line, going that way
    record Crossing(string Name, double X, double Y, double A, int Code, int I, int J); readonly List<Crossing> crossings = new();
    static readonly (string name, double x, double y)[] CrossNames = { ("LIFFORD BRIDGE", -17224, 90068), ("THE KILLEA ROAD", 18769, -31727), ("THE CARRIGANS ROAD", 20301, -16947), ("THE BACK LANE", 20829, -21626), ("THE SHORE LANE", 22676, -10997) };
    static readonly string[] NorthSay = { "Yer in the North now. Miles an hour, and mind yerself", "Pounds from here on. They'll take yer euro and laugh", "The North. Same rain, different road signs" }, SouthSay = { "Home again. The roads get worse from here", "Back in the Republic. Ye can smell the turf", "Donegal. Mind the first pothole, it's a big one" };

    static double[] LineRead() { var l = new List<double>(); using var d = System.Text.Json.JsonDocument.Parse(FileAccess.GetFileAsString("res://data/border.json")); foreach (var v in d.RootElement.GetProperty("line").EnumerateArray()) l.Add(v.GetDouble() * U); return l.ToArray(); }
    /// is that in the North? (a line across to the west, and how often it's met; the North is shut in by the far edges of the map)
    bool North(double x, double y)
    {
        if (x < -45000) return false; if (x > 27000) return true; if (y < line[1]) return x > line[0]; if (y >= line[^1]) return x > line[^2];
        if (bands == null) { bands = new int[(int)((line[^1] - line[1]) / 1000) + 1][]; for (int k = 0; k < bands.Length; k++) { var l = new List<int>(); double y0 = line[1] + k * 1000; for (int i = 3; i < line.Length; i += 2) if (Math.Max(line[i], line[i - 2]) >= y0 && Math.Min(line[i], line[i - 2]) <= y0 + 1000) l.Add(i); bands[k] = l.ToArray(); } }
        bool c = false; foreach (int i in bands[(int)((y - line[1]) / 1000)]) { double ay = line[i - 2], by = line[i]; if (ay > y != by > y && line[i - 3] + (line[i - 1] - line[i - 3]) * (y - ay) / (by - ay) < x) c = !c; } return c;
    }
    /// how far to the line, whichever side
    double ToLine(double x, double y) { double b = 1e18; for (int i = 2; i < line.Length; i += 2) { double ax = line[i - 2], ay = line[i - 1], dx = line[i] - ax, dy = line[i + 1] - ay, u = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / Math.Max(1, dx * dx + dy * dy), 0, 1), ex = ax + dx * u - x, ey = ay + dy * u - y; b = Math.Min(b, ex * ex + ey * ey); } return Math.Sqrt(b); }

    void BorderMake()
    {
        line = LineRead(); var ND = traffic.ND; nth = new bool[ND.Count]; for (int i = 0; i < nth.Length; i++) nth[i] = North(ND[i].X, ND[i].Y); traffic.Nth = nth;
        for (int i = 0; i < ND.Count; i++) foreach (int j in ND[i].To)
            {
                var a = ND[i]; var b = ND[j]; if (j < i || a.Code > 3 || b.Code > 3 || nth[i] == nth[j]) continue; double lo = 0, hi = 1; for (int k = 0; k < 20; k++) { double u = (lo + hi) / 2; if (North(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u) == nth[i]) lo = u; else hi = u; } double x = a.X + (b.X - a.X) * lo, y = a.Y + (b.Y - a.Y) * lo;
                if (crossings.Exists(c => Far(c.X, c.Y, x, y) < 250)) continue; int s = nth[i] ? j : i, n = nth[i] ? i : j; string name = crossings.Exists(c => c.Name == "THE TURF TRACK") ? "THE OTHER TURF TRACK" : "THE TURF TRACK"; double bd = 300; foreach (var q in CrossNames) { double d = Far(q.x, q.y, x, y); if (d < bd) { bd = d; name = q.name; } } crossings.Add(new Crossing(name, x, y, Math.Atan2(ND[n].Y - ND[s].Y, ND[n].X - ND[s].X), Math.Max(a.Code, b.Code), s, n));
            }
        var (hx, hy) = Street(); up = North(hx, hy); lineX = hx; lineY = hy; SignsFind(); Crossed += n => { if (HandOver(false)) crossT = t; else Over(n); };
    }
    /// so far along the road from a crossing, on that side of it: where, and the way it's going there (away from the line)
    (double x, double y, double a, int at) Along(Crossing c, bool north, double far)
    {
        var ND = traffic.ND; int was = north ? c.I : c.J, i = north ? c.J : c.I; double x = c.X, y = c.Y, a = c.A + (north ? 0 : Math.PI); for (int g = 0; g < 200; g++) { var n = ND[i]; double l = Far(x, y, n.X, n.Y); if (l > .5) a = Math.Atan2(n.Y - y, n.X - x); if (l >= far) return (x + Math.Cos(a) * far, y + Math.Sin(a) * far, a, i); far -= l; x = n.X; y = n.Y; int b = -1; double bd = 2.4; foreach (int j in n.To) { if (j == was || ND[j].Code > 3) continue; double u = Math.Abs(CarSim.WrapA(Math.Atan2(ND[j].Y - n.Y, ND[j].X - n.X) - a)); if (u < bd) { bd = u; b = j; } } if (b < 0) break; was = i; i = b; } return (x, y, a, i);
    }

    /// has he gone over? Only once he's a bit past it, so that standing on the line does nothing; and somebody lifted, loaded or carried a long way off hasn't crossed at all
    void BorderOn(double dt)
    {
        if (!ready) return; if (args.ContainsKey("border")) BorderTest(dt); if (args.ContainsKey("mix")) MixTest(dt); var (x, y) = Street(); double went = lineOn ? Far(x, y, lineX, lineY) : 1e9; lineOn = true; lineX = x; lineY = y; bool n = North(x, y); if (n == up) return;
        if (liftT >= 0) return; if (went > 1500) { up = n; HandOver(true); return; } if (ToLine(x, y) < 60) return; up = n; Crossed?.Invoke(n);
    }
    void Over(bool north) { if (t - crossT < 20) return; crossT = t; var l = north ? NorthSay : SouthSay; Note(l[borderDice.Next(l.Length)]); }

    // ---------------------------------------------------------------- on the paper map
    /// dashes, for the map's own thread
    public static void Dashes(MapData.Pen s, double[] line, Color c) { double on = 300, gap = 260, u = 0; bool ink = true; for (int i = 2; i < line.Length; i += 2) { double ax = line[i - 2], ay = line[i - 1], l = Far(ax, ay, line[i], line[i + 1]), k = 0; if (l < 1) continue; double dx = (line[i] - ax) / l, dy = (line[i + 1] - ay) / l; while (k < l) { double e = Math.Min(l, k + (ink ? on : gap) - u); if (ink) s.Line(ax + dx * k, ay + dy * k, ax + dx * e, ay + dy * e, 20, c); u += e - k; k = e; if (u >= (ink ? on : gap) - .01) { u = 0; ink = !ink; } } } }
    void BigBorder(Piece p)
    {
        var ink = new Color("7d1f56"); var pale = new Color(1, .98f, .9f, .92f); if (bigZoom > .02) foreach (var c in crossings) { if (c.Code > 2 && bigZoom < .1) continue; var q = bigMap.On(c.X, c.Y); if (q.X > 0 && q.Y > 0 && q.X < page.X && q.Y < page.Y) p.Text(Piece.Slim, c.Name, q.X + 16, q.Y + 6, 19, ink, 0, 6, pale); }
        // whose is which, either side of it, where there's room
        if (bigZoom < .006) return; var put = new List<Vector2>(); foreach (var v in feel.Towns) put.Add(bigMap.On(v.X, v.Y)); int towns = put.Count; var side = new List<bool>(); bool Room(Vector2 q, bool n) { for (int k = 0; k < put.Count; k++) if (k < towns ? Math.Abs(put[k].X - q.X) < 150 && Math.Abs(put[k].Y - q.Y) < 40 : put[k].DistanceTo(q) < (side[k - towns] == n ? 330 : 60)) return false; return true; } for (int i = 20; i < line.Length - 8; i += 4) { double dx = line[i + 2] - line[i - 2], dy = line[i + 3] - line[i - 1], l = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), o = 34 / bigZoom; foreach (int s in new[] { -1, 1 }) { double x = line[i] - dy / l * o * s, y = line[i + 1] + dx / l * o * s; var q = bigMap.On(x, y); if (q.X < 0 || q.Y < 0 || q.X > page.X || q.Y > page.Y || bigZoom > .02 && crossings.Exists(c => bigMap.On(c.X, c.Y).DistanceTo(q) < 170)) continue; bool n = North(x, y); if (!Room(q, n)) continue; put.Add(q); side.Add(n); p.Text(Piece.Slim, n ? "THE NORTH" : "DONEGAL", q.X, q.Y + 7, 20, ink, n ? 0 : 1, 6, pale); } }
    }

    // ---------------------------------------------------------------- the signs, one each way at each road over it
    record Sign_(double X, double Y, double A, bool North); readonly List<Sign_> signs = new(); const float SignW = 58;
    /// where they'll stand: on the left as he drives, on dry ground, clear of walls and trees. Two posts each, that can be run into
    void SignsFind()
    {
        foreach (var c in crossings) if (c.Code <= 2) foreach (bool n in new[] { true, false }) for (double d = 90; d < 1600; d += 30)
                    {
                        var (x, y, a, at) = Along(c, n, d); double o = traffic.ND[at].Hw + 14 + SignW / 2, sa = Math.Sin(a), ca = Math.Cos(a), X = x + sa * o, Y = y - ca * o, g = feel.Ground(X, Y); if (North(X, Y) != n || Math.Abs(g - feel.Ground(x, y)) > 16) continue; bool ok = true; for (double u = -SignW / 2; u <= SignW / 2 && ok; u += SignW / 4) { double px_ = X + sa * u, py_ = Y - ca * u; ok = !feel.Inside(px_, py_, 9) && !feel.Wet(px_, py_, 12) && !feel.OnCars(px_, py_, 5) && Math.Abs(feel.Ground(px_, py_) - g) < 14; if (ok) foreach (var q in feel.TreesBy(px_, py_)) if (Far(q.X, q.Y, px_, py_) < q.R * .5 + 6) ok = false; } if (!ok) continue;
                        signs.Add(new(X, Y, a, n)); foreach (int s in new[] { -1, 1 }) feel.Add(new Feel.Box(X + sa * s * 20, Y - ca * s * 20, 3, 3, a) { Low = true }); break;
                    }
    }
    void SignsMake()
    {
        var steel = Kit.Of(Stuff.Metal, "8d9296", .5f); var back = Kit.Of(Stuff.Metal, "9a9ea0", .35f); foreach (var s in signs)
        {
            var k = new Kit(); const float H = 34, low = 21; foreach (int e in new[] { -1, 1 }) k.Post(0, -14, e * 20, 1.3f, 1.3f, low + H + 12, steel); k.Box(1.7f, low, 0, 1.2f, H, SignW, back, 0, .2f);
            var art = s.North ? Art.Words("border north", 560, 328, "14171a", "f6f3ea", ("NORTHERN IRELAND", .30f, "ffffff", 'b'), ("Speed limits in miles", .17f, "ffffff", 'p'), ("Pounds only. Aye, even ye", .13f, "f7bd1c", 'p')) : Art.Words("border south", 560, 328, "0e6b3f", "f6f3ea", ("FÁILTE GO DÚN NA nGALL", .19f, "f7bd1c", 'b'), ("WELCOME TO DONEGAL", .24f, "ffffff", 'b'), ("Mind the potholes", .15f, "ffffff", 'p'));
            k.Card(2.45f, low + H / 2, 0, SignW - 1, H - 1, 0, art, .22f, .2f, 6); var daub = s.North ? Art.Words("border daub", 300, 90, "8f9395", null, ("WHAT BORDER?", .8f, "8a1d22", 'h')) : Art.Words("border daub 2", 300, 90, "8f9395", null, ("Haste ye back, hi", .7f, "1c2f6b", 'h')); k.Card(1.0f, low + H * .56f, 0, 35, 10.5f, Mathf.Pi, daub, 0, .1f);
            // (stood so that it looks back at whoever has just come over)
            root.AddChild(new MeshInstance3D { Mesh = k.Mesh(), MaterialOverride = frontMat, VisibilityRangeEnd = 260, Transform = new Transform3D(new Basis(Vector3.Up, (float)-(s.A + Math.PI)), new Vector3((float)s.X, (float)feel.Ground(s.X, s.Y), (float)s.Y)) });
        }
    }
}
