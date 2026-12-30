// The light of the browser game, shared by every material: sky from above and ground from below, by which way a thing faces; the parish's own light (game/atmos.js there: the dark
// at the foot of walls and hedges, the lamps, light out of windows, the shade of clouds); and how a layer lies on the one under it. The haze and the grade come last: src/Look.cs.
// Everything in the world is in the browser game's units (7.5 to a metre) under one node scaled by 1 / 7.5, so its numbers can be copied over as they are.
global uniform vec3 g_sky; global uniform vec3 g_ground; global uniform vec4 g_fog; global uniform float g_night; global uniform float g_time; global uniform vec3 g_sun; global uniform vec3 g_eye;
// pictures from above. g_map: R lamps, G windows, B shop fronts, A how built-up; g_top: how high things stand, and bridges; g_land: how high the ground is
global uniform sampler2D g_map : filter_linear, repeat_enable; global uniform sampler2D g_top : filter_linear, repeat_enable; global uniform sampler2D g_land : filter_linear, repeat_disable; global uniform sampler2D g_noise : filter_linear_mipmap, repeat_enable;
global uniform vec4 g_land_box; global uniform vec4 g_k; global uniform vec4 g_cloud; global uniform vec4 g_win; global uniform vec4 g_far;
const float U = 7.5;
#include "res://shaders/dusk.gdshaderinc"
varying float v_sun;
vec3 from_sky(vec3 nv, mat4 iv) { float y = (iv * vec4(nv, 0.0)).y; return mix(g_ground, g_sky, y * 0.5 + 0.5); }
float dither(vec2 p) { return fract(52.9829189 * fract(dot(p, vec2(0.06711056, 0.00583715)))); }
// all the light but the sun's. w: how much of the sun gets here
vec4 light_at(vec3 nv, vec3 v, mat4 iv) {
	vec3 P = (iv * vec4(v, 1.0)).xyz * U, N = (iv * vec4(nv, 0.0)).xyz; vec2 far = abs(P.xz - g_land_box.zw); float near = 1.0 - smoothstep(3100.0, 3800.0, max(far.x, far.y)), h0 = P.y - textureLod(g_land, (P.xz - g_land_box.xy) * g_k.w, 0.0).r;
	vec4 m = textureLod(g_map, (P.xz + N.xz * 24.0) * 9.765625e-5, 0.0) * near; float up = max(N.y, 0.0), wl = 1.0 - up, h = max(h0, 0.0);
	float ao = min((m.a * 0.8 * exp(-h / 38.0) + wl * 0.34 * exp(-h / 8.0) + max(-N.y, 0.0) * 0.34) * g_k.x, 0.78), sh = 1.0 - ao * 0.4;
	if (g_k.z > 0.0) { vec2 c = (P.xz + g_cloud.xy) / 7200.0; sh *= 1.0 - g_k.z * smoothstep(g_cloud.z, g_cloud.w, textureLod(g_noise, c, 0.0).r * 0.75 + textureLod(g_noise, c * 3.7, 0.0).r * 0.25); }
	vec3 l = mix(g_ground, g_sky, N.y * 0.5 + 0.5) * pow(vec3(1.0 - ao), vec3(1.0, 1.05, 1.12)); l = mix(l, vec3(dot(l, vec3(0.2126, 0.7152, 0.0722))), 0.4 * (1.0 - g_night));   // (the browser game has shade far bluer)
	if (g_night > 0.0) { float dk = textureLod(g_top, P.xz * 9.765625e-5, 0.0).g * near * 306.0, lh = dk > 0.0 ? mix(h0, abs(h0 - dk), smoothstep(-26.0, -4.0, h0 - dk)) : h0, u = 0.36 + 0.64 * up, lr = (m.r * m.r * m.r * 2.6 + m.r * m.r * 0.4 + m.r * 0.05) * g_k.y * u * (1.0 - smoothstep(34.0, 104.0, lh)); lr /= 1.0 + (0.35 + 2.0 * wl) * lr;
		vec3 a = mix(vec3(1.0, 0.47, 0.12), vec3(1.0, 0.50, 0.17), wl) * lr + vec3(1.0, 0.6, 0.27) * m.g * g_win.z * u * (1.0 - smoothstep(6.0, 64.0, lh)) + vec3(1.0, 0.74, 0.45) * m.b * g_win.w * 1.25 * u * (1.0 - smoothstep(14.0, 84.0, lh)); l += a / (1.0 + 0.55 * max(a.r, max(a.g, a.b))); }
	return vec4(l, sh); }
// ---- not in the browser game from here to the next line of dashes: what things are like close up
// greens as they are in Donegal, and not out of a tin
vec3 moss(vec3 c) { float w = smoothstep(1.02, 1.3, c.g / max(c.r, 1e-4)); return mix(c, mix(vec3(dot(c, vec3(0.2126, 0.7152, 0.0722))), c, 0.9) * vec3(1.0, 0.92, 1.0), w); }
// grain, bumps, blotches and the dirt of years, laid on by where a thing stands. how: how much. Only for things that stay where they are
void worn(inout vec3 c, inout vec3 n, vec3 v, mat4 iv, float how) {
	vec3 P = (iv * vec4(v, 1.0)).xyz * U, N = (iv * vec4(n, 0.0)).xyz, A = abs(N), T = vec3(1.0, 0.0, 0.0), B = vec3(0.0, 0.0, 1.0); vec2 q = P.xz; if (A.x > A.y && A.x > A.z) { q = P.zy; T = vec3(0.0, 0.0, 1.0); B = vec3(0.0, 1.0, 0.0); } else if (A.z > A.y) { q = P.xy; B = vec3(0.0, 1.0, 0.0); }
	float d = length(v), px = d * U * 0.0011, m = textureLod(g_noise, vec2(0.5), 8.0).r, big = textureLod(g_noise, q / 260.0, max(log2(px), 0.0)).r - m, k = 1.0 - smoothstep(14.0, 38.0, d); c *= 1.0 + big * 0.5 * how;
	if (k > 0.0) { float lo = max(log2(px * 256.0 / 17.0), 0.0), e = 0.14 + px, h = textureLod(g_noise, q / 17.0, lo).r, hx = textureLod(g_noise, (q + vec2(e, 0.0)) / 17.0, lo).r, hy = textureLod(g_noise, (q + vec2(0.0, e)) / 17.0, lo).r, mid = textureLod(g_noise, q.yx / 61.0, max(lo - 1.8, 0.0)).g; c *= 1.0 + k * how * ((h - m) * 0.4 + (mid - 0.5) * 0.22); N = normalize(N - (T * (hx - h) + B * (hy - h)) / e * 0.07 * how * k); n = normalize((vec4(N, 0.0) * iv).xyz); }
}
#ifndef SHINE
#define SHINE 0.0
#endif
varying float v_shine;
#define LIT { vec4 q_ = light_at(NORMAL, VERTEX, INV_VIEW_MATRIX); v_sun = q_.w; EMISSION += ALBEDO * q_.rgb; v_shine = SHINE * (1.0 - 0.88 * g_night) * (1.0 + 0.2 * g_dusk.w); if (v_shine > 0.0) EMISSION += g_sky * v_shine * 0.32 * pow(1.0 - clamp(dot(NORMAL, normalize(-VERTEX)), 0.0, 1.0), 5.0); }
// ----
// headlights: full on the road at their flat angle, but never burning out what is right in front of them
vec3 eased(vec3 c) { return c / (1.0 + max(c.r, max(c.g, c.b)) * 0.7); }
#ifndef OWN_LIGHT
void light() { vec3 c = clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * ATTENUATION * LIGHT_COLOR / PI; DIFFUSE_LIGHT += LIGHT_IS_DIRECTIONAL ? c * v_sun : eased(c);
	if (v_shine > 0.0 && LIGHT_IS_DIRECTIONAL) { vec3 h = normalize(VIEW + LIGHT); float nh = clamp(dot(NORMAL, h), 0.0, 1.0), a2 = 0.09, d = nh * nh * (a2 - 1.0) + 1.0, f = 0.04 + 0.96 * pow(1.0 - clamp(dot(VIEW, h), 0.0, 1.0), 5.0); SPECULAR_LIGHT += min(a2 / (d * d) * f, 1.6 - 1.38 * smoothstep(0.86, 0.5, g_sun.y)) * clamp(dot(NORMAL, LIGHT) * 4.0, 0.0, 1.0) * ATTENUATION * v_sun * v_shine * LIGHT_COLOR / PI; } }
#endif
// nearer the eye without moving on the screen
vec3 lifted(vec3 v, float k) { return v * (1.0 - k); }
