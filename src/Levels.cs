using System;
using System.Collections.Generic;

/// Two roads one over the other, at the Craigavon Bridge. Everything else in the game has one height for a spot, the highest; here it depends on who's asking: the top deck, the bottom one, or the river and its banks.
/// Whoever is being moved says how high he is (using var _ = Feel.From(z)), and Ground, Deck, Water's Wet, BoxesBy and Inside then answer for the level he's on. Nobody said: the top, as it always was
public partial class Feel
{
    [ThreadStatic] static double eye; [ThreadStatic] static bool eyed;
    /// how high whoever is asking is, till it's let go of. NaN: on top
    public readonly struct Eyed : IDisposable { readonly double e; readonly bool h; public Eyed(double z) { e = eye; h = eyed; Stand(z); } public void Dispose() { eye = e; eyed = h; } }
    public static Eyed From(double z) => new(z); public static void Stand(double z) { eyed = !double.IsNaN(z); eye = z; } public static double Eye => eyed ? eye : double.NaN;
    /// what he can step or drive up on to; more than that over him, and he's under it
    const double Up = 20; public const double Under_ = 53;   // (from the top deck to the bottom one)
    const double LvX0 = 59400, LvX1 = 62300, LvY0 = -43100, LvY1 = -40700;
    double[] lvX, lvY, lvS, lvTop; double lvL, lvA, lvB; const double LvStep = 8; readonly Grid<Span> low = new(512); readonly Grid<Box> onLow = new(400), onWater = new(400);
    /// near enough the bridge that it matters which level he's on
    public bool ByLevels(double x, double y) => lvX != null && x > LvX0 && x < LvX1 && y > LvY0 && y < LvY1;
    /// how far along it from the Waterside, and out from the middle
    (double s, double o) Along(double x, double y) { double best = 1e18, at = 0; for (int i = 1; i < lvX.Length; i++) { double t = SegT(x, y, lvX[i - 1], lvY[i - 1], lvX[i], lvY[i]), u = lvX[i - 1] + (lvX[i] - lvX[i - 1]) * t - x, v = lvY[i - 1] + (lvY[i] - lvY[i - 1]) * t - y, d = u * u + v * v; if (d < best) { best = d; at = lvS[i - 1] + (lvS[i] - lvS[i - 1]) * t; } } return (at, Math.Sqrt(best)); }
    double TopAt(double s) { double u = Math.Clamp(s / LvStep, 0, lvTop.Length - 1.001); int i = (int)u; return lvTop[i] + (lvTop[i + 1] - lvTop[i]) * (u - i); }
    /// 2 on top (or nowhere near), 1 under the top deck, 0 under the both of them
    public int Level(double x, double y, double z) { if (double.IsNaN(z) || !ByLevels(x, y)) return 2; var (s, o) = Along(x, y); if (o > 150) return 2; double top = TopAt(s); return top <= z + Up ? 2 : s < lvA || s > lvB || top - Under_ <= z + Up ? 1 : 0; }
    /// is one of them on a different level from the other
    public bool Apart(double ax, double ay, double az, double bx, double by, double bz) => ByLevels(ax, ay) && ByLevels(bx, by) && Level(ax, ay, az) != Level(bx, by, bz);
    /// how high the underneath of what's over him is there. 1e9: the sky
    public double Roof(double x, double y) { if (!eyed || !ByLevels(x, y)) return 1e9; var (s, o) = Along(x, y); if (o > 136) return 1e9; double top = TopAt(s); return top <= eye + Up ? 1e9 : s > lvA && s < lvB && o < 110 && top - Under_ > eye + Up ? top - Under_ - 10 : top - 19; }
    double Highest(Grid<Span> g, double x, double y) { double h = -1e9; foreach (var q in g.At(x, y)) { double dx = q.Bx - q.Ax, dy = q.By - q.Ay, l = q.L == 0 ? 1 : q.L, u = ((x - q.Ax) * dx + (y - q.Ay) * dy) / l, v = Math.Abs((x - q.Ax) * dy - (y - q.Ay) * dx) / l; if (v > q.B.W || u < -3 || u > l + 3) continue; h = Math.Max(h, Top(q.B, q.S + u)); } return h; }
    double LowDeck(double x, double y) { if (!ByLevels(x, y)) return -1e9; double h = Highest(low, x, y); return eyed && h > eye + Up ? -1e9 : h; }
    List<Box> BoxesOn(double x, double y) { if (!eyed || !ByLevels(x, y)) return boxes.At(x, y); int l = Level(x, y, eye); return (l == 2 ? boxes : l == 1 ? onLow : onWater).At(x, y); }

    /// the bridge's line, before anything of it is made: from here on a box can be for one level and not the others. Lines: where the bottom deck starts and stops
    public void Levels(double[] x, double[] y)
    {
        lvX = null; var S = new double[x.Length]; for (int i = 1; i < x.Length; i++) S[i] = S[i - 1] + Math.Sqrt((x[i] - x[i - 1]) * (x[i] - x[i - 1]) + (y[i] - y[i - 1]) * (y[i] - y[i - 1])); lvL = S[^1]; lvS = S; int n = (int)(lvL / LvStep) + 2; var top = new double[n]; for (int i = 0; i < n; i++) { double s = Math.Clamp(i * LvStep, 1, lvL - 1); int k = 1; while (k < x.Length - 1 && S[k] < s) k++; double t = (s - S[k - 1]) / (S[k] - S[k - 1]); top[i] = Deck(x[k - 1] + (x[k] - x[k - 1]) * t, y[k - 1] + (y[k] - y[k - 1]) * t); }
        lvTop = top; lvY = y; lvA = 0; lvB = lvL; lvX = x;
        // what the map had there already: the walls along the edge of the road are the top deck's, and the rest is for everybody
        var had = new HashSet<Box>(); for (double a = LvX0; a <= LvX1; a += 400) for (double b = LvY0; b <= LvY1; b += 400) foreach (var q in boxes.At(a, b)) if (ByLevels(q.X, q.Y)) had.Add(q); boxes.Drop(had.Contains); foreach (var q in had) { var (s, o) = Along(q.X, q.Y); Add(q.Low && s > 1 && s < lvL - 1 && o > 70 && o < 125 && Land(q.X, q.Y) < TopAt(s) - Up ? q with { On = 2 } : q); }
    }
    public void Ends(double a, double b) { lvA = a; lvB = b; }
    /// a bit of road that's under another, or leads to it
    public void AddLow(double ax, double ay, double bx, double by, double w, double z0, double z1) { double l = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)); low.Put(new Span(ax, ay, bx, by, l, 0, new Bridge { W = w, L = l, Z0 = z0, Z1 = z1 }), Math.Min(ax, bx) - w, Math.Min(ay, by) - w, Math.Max(ax, bx) + w, Math.Max(ay, by) + w); }
    /// tar, as far as cars, grass and the maps are concerned
    public void AddRoad(double ax, double ay, double bx, double by, double hw) => side.Put(new Seg(ax, ay, bx, by, hw, false, -1, 0), Math.Min(ax, bx) - 235, Math.Min(ay, by) - 235, Math.Max(ax, bx) + 235, Math.Max(ay, by) + 235);
    /// takes away whatever has its middle there, high or low
    public void Clear(double x, double y, double r) { foreach (var g in new[] { boxes, onLow, onWater }) g.Drop(b => Math.Abs(b.X - x) < r && Math.Abs(b.Y - y) < r); }

    /// digs the ground out from under the bottom deck, where a hump of the bank would come up through it
    public int Dig(double wide, double under) { int n = 0; for (int j = Math.Max(0, (int)((LvY0 - Y0) / Step)); j < NY && Y0 + j * Step < LvY1; j++) for (int i = Math.Max(0, (int)((LvX0 - X0) / Step)); i < NX && X0 + i * Step < LvX1; i++) { var (s, o) = Along(X0 + i * Step, Y0 + j * Step); if (s < lvA + 10 || s > lvB - 10 || o > wide) continue; float to = (float)(TopAt(s) - Under_ - under); if (H[j * NX + i] > to) { H[j * NX + i] = to; n++; } } return n; }
    /// how high the road, or the ground, is under the top deck there
    public double UnderAt(double x, double y) { using var _ = From(double.NaN); return Math.Max(Land(x, y), LowDeck(x, y)); }
    public (double s, double o) AlongFor(double x, double y) => Along(x, y);
    /// right on the line of the top deck
    public bool OnTopLine(double x, double y) => ByLevels(x, y) && Along(x, y).o < 4;

    /// how high somebody has got to, from one frame to the next. Nothing, till he's near the bridge; and on top, if he's been put down there all at once
    public sealed class Hold
    {
        double x, y; public double Z { get; private set; } = double.NaN; public void Set(double X, double Y, double z) { x = X; y = Y; Z = z; }
        public double At(Feel f, double X, double Y) { if (!f.ByLevels(X, Y)) return Z = double.NaN; if (Math.Abs(X - x) + Math.Abs(Y - y) > 200) Z = double.NaN; x = X; y = Y; using var _ = From(Z); return Z = f.Ground(X, Y); }
    }
}
