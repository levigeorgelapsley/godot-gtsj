using Godot;
using System;
using System.Threading.Tasks;

/// What the insides of buildings are made of: wood, tiles, carpet and the rest, each worked out in code into one layer of a picture. rgb is what the colour is multiplied by (its square root), a how high it stands
public static class Stuff
{
    public const int Paint = 0, Wood = 1, Boards = 2, Lino = 3, Tiles = 4, Stone = 5, Carpet = 6, Paper = 7, Plaster = 8, Flags = 9, Leather = 10, Metal = 11, Quarry = 12, Groove = 13, Cloth = 14, Ceiling = 15, Brick = 16, N = 17; const int S = 384;
    /// how many units (7.5 to a metre, for people twice life size) one go of each covers, before it's repeated
    public static readonly float[] Size = { 46, 30, 44, 26, 26, 52, 30, 26, 64, 70, 9, 22, 30, 26, 9, 44, 40 };
    static float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 974711); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffff) / 65535f; }
    // smooth noise that comes round again after w by h
    static float Noise(float x, float y, int w, int h, int s) { x *= w; y *= h; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); float H(int a, int b) => Hash((a % w + w) % w, (b % h + h) % h, s); return Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), u), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), u), v); }
    static float Rough(float x, float y, int n, int s, int o = 4) { float a = 0, k = .5f, t = 0; for (int i = 0; i < o; i++) { a += Noise(x, y, n << i, n << i, s + i) * k; t += k; k *= .5f; } return a / t; }
    static float Grain(float x, float y, int s) { float bend = (Noise(x, y, 2, 3, s) - .5f) * .16f; float a = Noise(x, y + bend, 3, 26, s + 1), b = Noise(x, y + bend, 5, 90, s + 2); return a * .6f + b * .4f; }
    static float Edge(float u, float w) => Mathf.SmoothStep(0, w, Math.Min(u, 1 - u));
    static (float r, float g, float b, float h) At(int k, float x, float y)
    {
        switch (k)
        {
            case Paint: { float n = Rough(x, y, 5, 1), f = Noise(x, y, 120, 120, 9); return (.93f + .07f * n, .93f + .07f * n, .93f + .07f * n, .5f + .05f * f + .05f * n); }
            case Wood: { float g = Grain(x, y, 11), v = .72f + .36f * g; return (v, v * .975f, v * .94f, .35f + .3f * g); }
            case Boards: { int r = (int)(y * 10); float fy = y * 10 - r, off = Hash(r, 3, 5), u = x + off; int c = (int)Math.Floor(u * 2); float fx = u * 2 - c; c &= 1; float tone = .74f + .24f * Hash(r, c, 7), g = Grain((x + r * .31f) % 1, (y + r * .17f) % 1, 21), wear = Rough(x, y, 3, 31), e = Edge(fy, .05f) * Edge(fx, .006f), v = tone * (.72f + .34f * g) * (.86f + .22f * wear) * (.35f + .65f * e); return (v, v * .975f, v * .94f, (.35f + .2f * g + .25f * wear) * e); }
            case Lino: { bool a = ((int)(x * 2) + (int)(y * 2)) % 2 == 0; float w = Rough(x, y, 4, 41), e = Edge(x * 2 % 1, .012f) * Edge(y * 2 % 1, .012f), v = (a ? .97f : .46f) * (.86f + .16f * w) * (.8f + .2f * e); return (v, v, v * .98f, .55f * e + .25f * w); }
            case Tiles: { int r = (int)(y * 8); float u = (x * 4 + r % 2 * .5f) % 4; int c = (int)u; float e = Edge(u - c, .035f) * Edge(y * 8 - r, .07f), t = .94f + .06f * Hash(c, r, 3), v = e > .4f ? t : .62f; return (v, v, v * .99f, e); }
            case Brick: { int r = (int)(y * 12); float u = (x * 4 + r % 2 * .5f) % 4; int c = (int)u; float e = Edge(u - c, .06f) * Edge(y * 12 - r, .16f), n = Rough(x, y, 12, 51), t = .66f + .3f * Hash(c, r, 13), v = e > .5f ? t * (.82f + .3f * n) : .78f; return e > .5f ? (v, v * .93f, v * .9f, .4f + .4f * e * (.7f + .5f * n)) : (v, v, v * .98f, .2f + .1f * n); }
            case Stone:
            {
                const int n = 6; float d1 = 9, d2 = 9; int id = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int cx = (int)(x * n) + i, cy = (int)(y * n * 1.5f) + j, a = (cx + n) % n, b = (cy + n * 3 / 2) % (n * 3 / 2); float dx = cx + .2f + .6f * Hash(a, b, 1) - x * n, dy = (cy + .2f + .6f * Hash(a, b, 2) - y * n * 1.5f) * .95f, d = MathF.Sqrt(dx * dx + dy * dy); if (d < d1) { d2 = d1; d1 = d; id = a * 31 + b; } else if (d < d2) d2 = d; }
                float e = Mathf.SmoothStep(.02f, .16f, d2 - d1), q = Rough(x, y, 9, 61), t = .6f + .34f * Hash(id, 1, 3), v = Mathf.Lerp(.7f, t * (.8f + .35f * q), e), warm = Hash(id, 2, 9) * .1f; return (v * (1 + warm * .4f), v, v * (1 - warm), .15f + e * (.45f + .4f * q));
            }
            case Carpet:
            {
                float n = Noise(x, y, 170, 170, 3); float u = x * 2, w = y * 2; int cx = (int)u, cy = (int)w; u = u - cx - .5f; w = w - cy - .5f; float r = MathF.Sqrt(u * u + w * w), a = MathF.Atan2(w, u), petal = .27f + .1f * MathF.Cos(a * 6), v = .58f; if (r < petal) v = .86f; if (r < petal - .06f) v = .66f; if (r < .1f) v = 1; float q = Math.Abs(Math.Abs(u) + Math.Abs(w) - .5f); if (q < .035f) v = .95f; float cu = .5f - Math.Abs(u), cw = .5f - Math.Abs(w); if (MathF.Sqrt(cu * cu + cw * cw) < .1f) v = .4f; v *= .8f + .3f * n; return (v, v * .97f, v * .97f, .3f + .4f * n);
            }
            case Paper:
            {
                float s = Mathf.SmoothStep(.47f, .53f, Math.Abs(x * 4 % 1 - .5f) * 2), v = .93f + .05f * s; float u = x * 2 % 1 - .5f, w = (y * 2 + (int)(x * 2) * .5f) % 1 - .5f; float b = MathF.Sqrt(u * u * 2.6f + w * w), a = MathF.Atan2(w, u * 1.6f), leaf = .2f + .13f * MathF.Cos(a * 4) * MathF.Cos(a * 4) + .05f * MathF.Cos(a * 10); bool on = b < leaf && b > leaf - .07f || b < .1f && b > .05f || Math.Abs(u) < .018f && Math.Abs(w) < .42f; if (on) v *= .8f; v *= .95f + .07f * Rough(x, y, 4, 71); return (v, v * (on ? .95f : 1), v * (on ? .9f : .99f), on ? .6f : .5f);
            }
            case Plaster: { float n = Rough(x, y, 5, 81, 5), m = Rough(x, y, 30, 91, 3), v = .84f + .16f * n; return (v, v * .995f, v * .98f, .3f + .3f * n + .35f * m); }
            case Flags: { int r = (int)(y * 4); float o = Hash(r, 0, 3) * .5f, u = (x + o) * 3; int c = (int)u % 3; float e = Edge(u % 1, .03f) * Edge(y * 4 - r, .04f), n = Rough(x, y, 7, 101, 5), t = .74f + .22f * Hash(c, r, 8), v = t * (.8f + .3f * n) * (.45f + .55f * e); return (v, v * .985f, v * .95f, e * (.5f + .35f * n)); }
            case Leather: { float n = Noise(x, y, 26, 26, 3), m = Noise(x, y, 60, 60, 5), v = .84f + .18f * n; return (v, v, v, .3f + .4f * n + .2f * m); }
            case Metal: { float n = Noise(x, y, 3, 170, 3), v = .82f + .2f * n; return (v, v, v, .75f + .15f * n); }
            case Quarry: { int c = (int)(x * 5), r = (int)(y * 5); float e = Edge(x * 5 - c, .04f) * Edge(y * 5 - r, .04f), n = Rough(x, y, 8, 111), t = .7f + .3f * Hash(c, r, 21), v = e > .5f ? t * (.85f + .2f * n) : .5f; return e > .5f ? (v, v * .96f, v * .93f, .6f + .2f * n) : (v, v, v, .25f); }
            case Groove: { int c = (int)(x * 8); float f = x * 8 - c, e = Edge(f, .09f), g = Grain(y, (x + c * .23f) % 1, 121 + c), v = (.78f + .16f * Hash(c, 1, 4)) * (.8f + .24f * g) * (.45f + .55f * e); return (v, v * .98f, v * .95f, .55f * e + .12f * g); }
            case Cloth: { float a = MathF.Sin(x * MathF.Tau * 24), b = MathF.Sin(y * MathF.Tau * 24), n = Noise(x, y, 8, 8, 5), v = .82f + .05f * a * b + .1f * n; return (v, v, v, .4f + .2f * a * b); }
            default: { float u = x * 2 % 1, w = y * 2 % 1, e = Edge(u, .035f) * Edge(w, .035f); float n = Noise(x, y, 60, 60, 7), hole = n > .74f ? .82f : 1, v = e > .5f ? .95f * hole : 1; return (v, v, v * .985f, e > .5f ? .4f + .1f * n - (1 - hole) : .75f); }
        }
    }
    static Texture2DArray made; static Image[] cut; static Task job;
    /// begun early, on other threads
    public static void Begin() => job ??= Task.Run(() => { var l = new Image[N]; Parallel.For(0, N, new ParallelOptions { MaxDegreeOfParallelism = 3 }, k => { var b = new byte[S * S * 4]; for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) { var (r, g, u, h) = At(k, (i + .5f) / S, (j + .5f) / S); int o = (j * S + i) * 4; b[o] = B(r); b[o + 1] = B(g); b[o + 2] = B(u); b[o + 3] = B(h); } l[k] = Image.CreateFromData(S, S, false, Image.Format.Rgba8, b); l[k].GenerateMipmaps(); }); cut = l; });
    static byte B(float v) => (byte)(Math.Clamp(v, 0, 1) * 255);
    public static Texture2DArray Sheet() { if (made != null) return made; Begin(); job.Wait(); var a = new Godot.Collections.Array<Image>(cut); made = new Texture2DArray(); made.CreateFromImages(a); GC.KeepAlive(a); GC.KeepAlive(cut); cut = null; return made; }
}
