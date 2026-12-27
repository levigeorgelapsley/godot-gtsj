# His hands on the wheel and the sleeves of his jacket, for the driver's seat. Run: blender -b --python tools/hands.py   (a few seconds). Writes data/hands.gz, which src/Hands.cs reads.
# A left hand gripping a bar that runs along z through the middle, r .26. x is out from the hub, y towards the driver, +z the way his thumb points. In the game's units (15 to a metre in here). The right is its mirror, made in the game
import bpy, bmesh, gzip, math, os, struct, sys
import numpy as np, openvdb
np.random.seed(7)
def seg(P, a, b, ra, rb, flat=None):
    a, b = np.array(a, float), np.array(b, float); d = b - a; q = P - a; h = np.clip((q @ d) / (d @ d), 0, 1); v = q - h[..., None] * d
    if flat is not None: n = np.array(flat[0], float); n /= np.linalg.norm(n); v = v + (v @ n)[..., None] * n * (flat[1] - 1)
    return np.linalg.norm(v, axis=-1) - (ra + (rb - ra) * h)
def join(a, b, k): h = np.clip(k - np.abs(a - b), 0, None) / k; return np.minimum(a, b) - h * h * k * .25
# the four fingers: knuckle, the two joints, the tip; how thick. Pointing finger first
FING = []
for z, s, l, sp in ((.50, 1, .97, .05), (.17, 1.05, 1.05, .01), (-.16, 1, 1.0, -.03), (-.47, .88, .84, -.07)):
    FING.append([(.74, .06 + .05 * (1 - l) * 6, z + sp), (.52, -.50 * l - .02, z + sp * .5), (.04, -.50 * l + .02, z), (-.36, -.24, z - sp * .3), .172 * s, .150 * s, .135 * s, .115 * s])
WR = np.array((1.02, 1.42, -.05)); ARM = np.array((1.30, 2.35, -.12))
TH = [(.86, 1.02, .34), (.46, .62, .74), (.10, .47, 1.02), (-.20, .33, 1.24)]
def hand(P):
    # the back of it: one long bone to each knuckle, run together, and padded inside
    d = seg(P, WR + (0, 0, .10), FING[0][0], .30, .185)
    for i, z in ((1, .04), (2, -.06), (3, -.14)): d = join(d, seg(P, WR + (0, 0, z), FING[i][0], .30, .185 if i < 3 else .165), .16)
    d = join(d, seg(P, (.80, 1.05, -.30), (.56, .38, -.36), .27, .20), .25)       # the heel of it
    d = join(d, seg(P, (.72, 1.02, .22), (.48, .62, .58), .29, .215), .22)        # the ball of the thumb
    d = join(d, seg(P, TH[0], TH[1], .235, .19), .16); d = join(d, seg(P, TH[1], TH[2], .185, .165), .07); d = join(d, seg(P, TH[2], TH[3], .172, .125, ((-.35, .85, .2), 1.18)), .06)
    for a, b, c, e, r0, r1, r2, r3 in FING:
        f = seg(P, a, b, r0, r1); f = join(f, seg(P, b, c, r1 * 1.03, r2), .05); f = join(f, seg(P, c, e, r2 * 1.03, r3), .05); f = join(f, np.linalg.norm(P - np.array(b), axis=-1) - r1 * 1.08, .05)
        # (against each other they only touch: a wee crease is left)
        kn = np.linalg.norm((P - np.array(a)) * (1, 1, 1.05), axis=-1) - r0 * 1.12; d = join(d, join(f, kn, .08), .055)
    d = join(d, seg(P, WR, ARM, .36, .43, ((0, 0, 1), .84)), .3)
    # the nail of his thumb, set in
    c, n, along = nail(); q = P - c; u, w = q @ along, q @ np.cross(n, along); e = np.maximum(np.sqrt((u / .15) ** 2 + (w / .105) ** 2) * .105 - .105, np.abs(q @ n) - .022); d = np.minimum(d, e)
    return d
def nail():
    a, b = np.array(TH[2]), np.array(TH[3]); al = (b - a) / np.linalg.norm(b - a); n = np.array((-.30, .93, .1)); n -= al * (n @ al); n /= np.linalg.norm(n); return a + (b - a) * .86 + n * .118, n, al
def sculpt(f, lo, hi, h):
    lo = np.array(lo, float); n = [int(math.ceil((hi[i] - lo[i]) / h)) for i in range(3)]; g = np.stack(np.meshgrid(*[lo[i] + np.arange(n[i]) * h for i in range(3)], indexing='ij'), -1); v = f(g).astype(np.float32); grid = openvdb.FloatGrid(background=1.0); grid.copyFromArray(v, tolerance=0); p, t, q = grid.convertToPolygons(isovalue=0.0, adaptivity=0.0)
    p = np.asarray(p, float) * h + lo; q = np.asarray(q).reshape(-1, 4); T = np.concatenate([np.asarray(t).reshape(-1, 3), q[:, [0, 1, 2]], q[:, [0, 2, 3]]]) if len(q) else np.asarray(t); return p, T
def slope(f, p, e=.012):
    n = np.stack([f(p + np.eye(3)[i] * e) - f(p - np.eye(3)[i] * e) for i in range(3)], -1); return n / np.maximum(1e-9, np.linalg.norm(n, axis=-1, keepdims=True))
def shut(f, p, n): return np.clip(1 - sum(w * np.clip(d - f(p + n * d), 0, None) / d for d, w in ((.05, .30), (.12, .32), (.28, .30))), .25, 1)
def wind(p, T, n):   # every corner the way round the game draws them: clockwise, seen from outside
    c = np.cross(p[T[:, 1]] - p[T[:, 0]], p[T[:, 2]] - p[T[:, 0]]); out = np.einsum('ij,ij->i', c, n[T].mean(1)) > 0; T = T.copy(); T[out] = T[out][:, ::-1]; return T
def near(p, a, r): return np.exp(-np.sum((p - np.array(a)) ** 2, -1) / (r * r))
def noise(p, f, seeds=5):
    r = np.random.RandomState(3); s = 0
    for _ in range(seeds * 3): k = r.normal(size=3); k *= f / np.linalg.norm(k); s = s + np.sin(p @ k + r.uniform(0, 6.3))
    return s / math.sqrt(seeds * 3)
p, T = sculpt(hand, (-.75, -.95, -.95), (2.0, 2.5, 1.65), .042); n = slope(hand, p); T = wind(p, T, n)
skin = np.array((.52, .29, .20)); c = np.tile(skin, (len(p), 1)); red = np.zeros(len(p)); line = np.zeros(len(p))
for a, b, d, e, *r in FING:
    red += near(p, a, .20) * .8 + near(p, b, .16) + near(p, d, .14) * .8 + near(p, e, .16) * .7
    for j, o, w in ((b, a, .5), (d, b, .5)):   # the creases over a joint
        al = np.array(j) - np.array(o); al /= np.linalg.norm(al)
        for s in (-.045, 0, .045): line += np.exp(-((p - np.array(j)) @ al - s) ** 2 / .00016) * near(p, j, .19) * w
al = np.array(TH[2]) - np.array(TH[1]); al /= np.linalg.norm(al); red += near(p, TH[2], .2) + near(p, TH[1], .22) * .6
for s in (-.06, -.01, .045): line += np.exp(-((p - np.array(TH[2])) @ al - s) ** 2 / .0002) * near(p, TH[2], .22) * .8
c = c * (1 + .06 * noise(p, 5)[:, None] + .035 * noise(p, 34)[:, None]); red = np.clip(red, 0, 1)[:, None]; c = c * (1 - red * np.array((-.05, .16, .14))); c *= 1 - .30 * np.clip(line, 0, 1)[:, None]
nc, nn, na = nail(); q = p - nc; on = (np.hypot((q @ na) / .15, (q @ np.cross(nn, na)) / .105) < 1.02) & (q @ nn > -.03); c[on] = (.66, .43, .36); c[on & ((q @ na) > .115)] = (.74, .64, .55)
ao = shut(hand, p, n)[:, None]; c = c * (1 - (1 - ao) * np.array((.78, .95, 1.0))); hands = (p, n, np.clip(c, 0, 1), T)

# the sleeve: 1 long up y from the elbow to the wrist, in heavy wool that has gone into folds; hollow at the wrist, and the shirt in it
def sleeve():
    A, L = 56, 72; P, C, F = [], [], []
    def r_at(v, a):
        r = 1.04 - .36 * v ** 1.15; fold = 0
        for v0, tilt, ph, w, h in ((.10, .05, .4, .030, .085), (.19, -.06, 2.2, .026, .07), (.29, .045, 4.4, .024, .06), (.43, -.05, 1.1, .022, .045), (.60, .04, 3.3, .020, .035), (.76, -.035, 5.2, .017, .045), (.85, .03, .9, .014, .05), (.92, -.02, 2.9, .012, .035)): fold += h * math.exp(-((v - v0 - tilt * math.sin(a + ph)) / w) ** 2) * (.55 + .45 * math.sin(a * 1 + ph * 1.7))
        return r + fold + .012 * math.sin(a * 3 + v * 19)
    for j in range(L + 1):
        v = j / L
        for i in range(A): a = i / A * math.tau; r = r_at(v, a); P.append((math.cos(a) * r, v, math.sin(a) * r)); C.append(0)
    def ring(y, r, k):
        for i in range(A): a = i / A * math.tau; P.append((math.cos(a) * r, y, math.sin(a) * r)); C.append(k)
    for y, r, k in ((1.008, .672, 0), (1.010, .63, 0), (.985, .60, 2), (.95, .59, 2), (.95, .59, 1), (.99, .585, 1), (1.05, .575, 1), (1.085, .57, 1), (1.095, .555, 1), (1.09, .535, 1), (1.02, .52, 3), (.96, .50, 3)): ring(y, r, k)
    R = len(P) // A
    for j in range(R - 1):
        for i in range(A): a, b, c, d = j * A + i, j * A + (i + 1) % A, (j + 1) * A + (i + 1) % A, (j + 1) * A + i; F += [(a, d, c), (a, c, b)]
    P = np.array(P); F = np.array(F); K = np.array(C); q = P * (1, 6, 1); n = np.zeros_like(P); fn = np.cross(q[F[:, 1]] - q[F[:, 0]], q[F[:, 2]] - q[F[:, 0]])
    for i in range(3): np.add.at(n, F[:, i], fn)
    n /= np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True)); mid = np.hypot(P[:, 0], P[:, 2]); 
    if np.sum(n[: A * L, 0] * P[: A * L, 0] + n[: A * L, 2] * P[: A * L, 2]) < 0: n = -n
    F = wind(q, F, n); wool = np.array((.085, .064, .112)); shirt = np.array((.42, .52, .62)); c = np.where((K == 1)[:, None], shirt, wool); c[K == 2] = wool * .35; c[K == 3] = shirt * .4
    # paler on top of a fold and darker down in it; the hem's stitching
    low = np.array([sum(mid[max(0, min(L, j + o)) * A + i] for o in (-4, -2, 2, 4)) / 4 for j in range(L + 1) for i in range(A)]); k = np.clip((mid[: len(low)] - low) / .045, -1, 1); c[: len(low)] *= (1 + .42 * k)[:, None]; c[: len(low)] *= (1 + .10 * noise(q[: len(low)], 26))[:, None]; hem = np.abs(P[: len(low), 1] - .965) < .008; c[: len(low)][hem] *= .55
    return P, n, np.clip(c, 0, 1), F
D = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'data', 'hands.gz')
# each: how many points and corners; x, y, z in 1/8000ths; which way it faces; its colour (the root of it, so the dark ones keep their shades); the corners
with gzip.GzipFile(D, 'wb', 9, mtime=0) as z:
    for p, n, c, T in (hands, sleeve()):
        z.write(struct.pack('<ii', len(p), T.size)); a = np.zeros(len(p), dtype=[('p', '<i2', 3), ('n', 'i1', 3), ('c', 'u1', 3)]); a['p'] = np.round(p * 8000); a['n'] = np.round(n * 127); a['c'] = np.round(np.sqrt(c) * 255); z.write(a.tobytes()); z.write(T.astype('<u2').tobytes()); print('HANDS', len(p), 'points', len(T), 'faces', p.min(0).round(2), p.max(0).round(2))
print('HANDS file', os.path.getsize(D))
