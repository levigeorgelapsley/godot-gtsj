// What a car's paint shows of the country round it: four pictures out of the game, straight ahead, right, behind and left, made one long strip. node tools/car-round.mjs FOLDER   (f0.png to f3.png: --cam=X,16,Y,AT...,90 --above --resolution 768x768, looking east, south, west and north). Needs ffmpeg. Writes textures/car_round.png
// across: all the way round from east. down: from .65 up to .65 down, as steep. Where there was sky it's clear: the game has its own sky for that
import { execFileSync as run } from 'child_process'; import { writeFileSync } from 'fs'; import { fileURLToPath } from 'url';
const dir = process.argv[2], N = 768, W = 2048, H = 384, out = Buffer.alloc(W * H * 4);
const face = [0, 1, 2, 3].map(i => run('ffmpeg', ['-loglevel', 'error', '-i', `${dir}/f${i}.png`, '-vf', `scale=${N}:${N}`, '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], { maxBuffer: 1 << 26 }));
for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
	const az = (x + .5) / W * 4, f = Math.floor(az + .5) % 4, a = (az - Math.floor(az + .5)) * Math.PI / 2, up = .65 - (y + .5) / H * 1.3, u = (Math.tan(a) * .5 + .5) * (N - 1), v = (.5 - up / Math.cos(a) * .5) * (N - 1);
	const x0 = Math.floor(u), y0 = Math.max(0, Math.floor(v)), c = [0, 1, 2].map(k => { const g = (i, j) => face[f][(Math.min(N - 1, j) * N + Math.min(N - 1, i)) * 3 + k], p = u - x0, q = v - y0; return (g(x0, y0) * (1 - p) + g(x0 + 1, y0) * p) * (1 - q) + (g(x0, y0 + 1) * (1 - p) + g(x0 + 1, y0 + 1) * p) * q; });
	const sky = up > .015 && (c[2] > c[1] * 1.03 || Math.min(...c) > 150), o = (y * W + x) * 4; out[o] = c[0]; out[o + 1] = c[1]; out[o + 2] = c[2]; out[o + 3] = sky ? 0 : 255;
}
const to = fileURLToPath(new URL('../textures/car_round.png', import.meta.url)); run('ffmpeg', ['-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgba', '-s', `${W}x${H}`, '-i', '-', to], { input: out }); console.log(to);
