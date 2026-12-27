shader_type spatial;
render_mode ambient_light_disabled, skip_vertex_transform, cull_back;
#define OWN_LIGHT
#include "light.gdshaderinc"
// The insides of buildings, and the fronts put on them in the street (src/RoomKit.cs makes the shapes, src/RoomArt.cs the pictures).
// CUSTOM0: colour, and how much it shines by itself. COLOR: which stuff it's made of, how polished, what sort of thing (below), how dark the corner it's in
// 0 a thing, 1 a pane with the daylight behind it, 2 a telly, 3 a fire, 4 printed (from the sheet), 5 a lamp that's lit when it's dark outside, 6 printed, and lit when it's dark outside, 7 a match on the telly, filmed (textures/pub_telly.jpg: 64 pictures, 12 a second), 8 white glass with a lamp in it, 9 a window with the street behind it (textures/pub_panes.jpg), 10 coals that are lit
uniform sampler2DArray stuff : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D art : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform sampler2D foot : filter_linear, repeat_disable;
uniform vec4 box = vec4(0.0); uniform vec3 day = vec3(1.0); uniform float dusk = 0.0;   // box: half as wide, half as deep, how high (0: it's out in the street)
varying vec3 v_at; varying vec3 v_up; varying vec4 v_col; varying flat vec4 v_is; varying flat float k_rough; varying vec3 v_f0; varying vec3 v_flat; varying float v_joint;
// photographs (src/RoomPhoto.cs, tools/pub-textures.mjs): colour over what it comes to on average (a quarter); which way it leans, and how rough. ROUGH: how rough each is on average, as it was photographed
uniform float photo = 0.0; uniform sampler2DArray photo_colour : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2DArray photo_shape : filter_linear_mipmap_anisotropic, repeat_enable;
const float ROUGH[15] = float[](0.248, 0.540, 0.861, 0.661, 0.923, 0.751, 0.242, 0.284, 0.234, 0.461, 0.861, 0.127, 0.799, 0.659, 0.5); const float LEAN[15] = float[](0.8, 0.2, 0.7, 0.8, 0.75, 0.8, 0.7, 0.8, 0.6, 0.8, 0.6, 0.8, 0.0, 0.0, 0.0);
float dice(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
void vertex() { v_at = VERTEX; v_up = NORMAL; v_col = CUSTOM0; v_is = COLOR; VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); }
vec3 tipped(vec3 n, vec3 pos, vec2 uv, vec2 b) { vec3 q0 = dFdx(pos), q1 = dFdy(pos); vec2 s0 = dFdx(uv), s1 = dFdy(uv); vec3 q1p = cross(q1, n), q0p = cross(n, q0), T = q1p * s0.x + q0p * s1.x, C = q1p * s0.y + q0p * s1.y; float d = max(dot(T, T), dot(C, C)), k = d == 0.0 ? 0.0 : inversesqrt(d); return normalize(n + (T * b.x + C * b.y) * k); }
float puff(vec2 p) { return textureLod(g_noise, p, 0.0).r; }
// what bare metal sees, in the room made of photographs (The Wee Cannon, src/RoomSets.cs): the box of the room from where it is, with its windows, lamps, lit shelves and the bar in their places. soft: how blurred
vec3 seen_in(vec3 p, vec3 d, float soft) {
	d += vec3(1e-4); vec3 to = vec3(box.x, d.y > 0.0 ? box.z : 0.0, box.y) * vec3(sign(d.x), 1.0, sign(d.z)), k = (to - p) / d; float t = min(k.x, min(k.y, k.z)); vec3 h = p + d * t; float s = 0.6 + soft * t * 0.5;
	vec3 wall = mix(vec3(0.03, 0.055, 0.045), vec3(0.17, 0.095, 0.07), smoothstep(20.0 - s, 20.0 + s, h.y)), c;
	if (k.y <= t + 1e-3) { if (d.y > 0.0) { vec2 q = abs(fract(h.xz / vec2(62.0, 50.0)) - 0.5) * vec2(62.0, 50.0); c = vec3(0.26, 0.24, 0.2) + vec3(2.6, 2.2, 1.7) * (1.0 - smoothstep(5.0 - min(s, 4.0), 5.0 + s, length(q))) * 25.0 / (25.0 + s * s); } else c = vec3(0.1, 0.045, 0.032); }
	else if (k.z <= t + 1e-3 && d.z < 0.0) { float y = h.y; c = mix(vec3(0.09, 0.062, 0.035), vec3(0.2, 0.14, 0.075), smoothstep(17.0, 30.0, y)); for (int i = 0; i < 2; i++) c += vec3(1.7, 1.25, 0.7) * (1.0 - smoothstep(0.4, 0.8 + s, abs(y - 25.0 - 8.6 * float(i)))) / (1.0 + s * 0.6); c *= 0.75 + 0.25 * sin(h.x * 2.4) * (1.0 - smoothstep(0.6, 2.5, s)); }
	else { float a = k.z <= t + 1e-3 ? h.x : h.z, w = abs(fract(a / 46.0) - 0.5) * 46.0; c = wall + day * 0.85 * (1.0 - smoothstep(8.0 - min(s, 6.0), 8.0 + s, w)) * smoothstep(25.0 - s, 25.0 + s, h.y) * (1.0 - smoothstep(48.0 - s, 48.0 + s, h.y)); }
	if (p.y > 19.4 && d.y < 0.0) { float b = (19.6 - p.y) / d.y; vec3 g = p + d * b; if (b < t) c = mix(c, vec3(0.17, 0.085, 0.05), smoothstep(-51.0, -49.0, g.z) * (1.0 - smoothstep(-36.0, -34.0, g.z))); }
	return c; }
void fragment() {
	int lay = int(v_is.r * 255.0 + 0.5), what = int(v_is.b * 255.0 + 0.5); float gl = v_is.g; vec3 c = v_col.rgb, e = vec3(0.0); vec3 n = NORMAL; float d = length(VERTEX);
	float bare = 0.0, map = -1.0; v_flat = n; v_joint = 0.0;
	if (what == 8) { map = 0.12; gl = 1.0; float f = max(dot(n, -normalize(VERTEX)), 0.0); e = c * v_col.a * mix(vec3(0.42, 0.33, 0.22), vec3(1.0), pow(f, 1.1)); }
	else if (what == 10) { float a = puff(v_at.zy * 0.05 + v_at.x * 0.031), b = puff(v_at.xz * 0.11 + v_at.y * 0.07 + 0.3), k = puff(vec2(g_time * 0.021, 0.37) + v_at.zy * 0.013), f = smoothstep(0.74, 1.12, a * 0.45 + b * 0.4 + puff(v_at.zy * 0.31 + v_at.x * 0.23) * 0.4 + (0.35 - v_up.y * 0.22) * 0.7 + (k - 0.5) * 0.5); map = 0.95; gl = 0.0; e = mix(vec3(0.42, 0.022, 0.001), vec3(1.15, 0.24, 0.022), f * f) * f * v_col.a; c = mix(c, vec3(0.12, 0.1, 0.09), smoothstep(0.5, 0.7, b) * 0.5); }
	else if (photo > 0.5 && lay == 14 && (what == 0 || what == 5)) { map = mix(0.95, 0.16, gl * 0.85); gl = clamp((0.95 - map) / 0.79, 0.0, 1.0); e = c * v_col.a; }
	else if (photo > 0.5 && (what == 0 || what == 5)) {
		if (lay >= 32) { lay -= 32; bare = 1.0; } vec2 q = UV, dx = dFdx(UV), dy = dFdy(UV);
		// tiles and courses: each stretch of them starts somewhere else in the photograph, a whole number of tiles along, so the joints still meet
		if (lay == 5) q += floor(vec2(dice(floor(UV)), dice(floor(UV) + 7.7)) * 9.0) / 9.0; else if (lay == 6) q += vec2(0.0, floor(dice(vec2(floor(UV.x), 3.0)) * 33.0) / 33.0); else if (lay == 4) q.x += floor(dice(vec2(floor(UV.y), 5.0)) * 6.0) / 6.0;
		vec3 t = textureGrad(photo_colour, vec3(q, float(lay)), dx, dy).rgb * 4.0, h = textureGrad(photo_shape, vec3(q, float(lay)), dx, dy).rgb; if (lay == 6) c = vec3(0.089, 0.133, 0.082); c *= t;
		// mortar is grey and brick isn't: softly, so that the edges of the bricks beside it are in it too
		if (lay == 4) { vec3 j = textureGrad(photo_colour, vec3(q, 4.0), dx * 2.0 + vec2(0.006, 0.0), dy * 2.0 + vec2(0.0, 0.006)).rgb; v_joint = smoothstep(1.15, 1.9, j.b / max(j.r, 0.01)); }
		vec2 b = (h.rg * 2.0 - 1.0); b = vec2(b.x, -b.y) / sqrt(max(1.0 - dot(b, b), 0.2)) * LEAN[lay]; n = tipped(n, VERTEX, UV, b);
		// how dirty: big soft patches, the same over everything there
		vec2 w = abs(v_up.y) > 0.7 ? v_at.xz : abs(v_up.x) > 0.7 ? v_at.zy : v_at.xy; float g = texture(photo_colour, vec3(w / 83.0, 12.0)).g * 2.4 + texture(photo_colour, vec3(w.yx / 37.5 + 0.37, 12.0)).g * 1.6 - 1.0; g = clamp(g, -1.0, 1.0);
		if (lay == 13) g *= 0.15; c *= 1.0 + g * 0.16; map = clamp(h.b + (mix(0.95, 0.16, gl * 0.85) - ROUGH[lay]) * 0.65 - g * 0.07, 0.07, 0.98); gl = clamp((0.95 - map) / 0.79, 0.0, 1.0); e = c * v_col.a * (what == 5 ? dusk : 1.0); if (v_col.a > 0.0) gl = 0.0;
	} else if (what == 0 || what == 5) {
		vec4 t = texture(stuff, vec3(UV, float(lay))); c *= t.rgb * t.rgb; float k = 1.0 - smoothstep(5.0, 22.0, d);
		if (k > 0.0) { const float s = 1.0 / 384.0; float hx = texture(stuff, vec3(UV + vec2(s, 0.0), float(lay))).a - t.a, hy = texture(stuff, vec3(UV + vec2(0.0, s), float(lay))).a - t.a; n = tipped(n, VERTEX, UV, -vec2(hx, hy) * 2.6 * k); }
		gl *= 0.45 + 0.75 * t.a; e = c * v_col.a * (what == 5 ? dusk : 1.0); if (v_col.a > 0.0) gl = 0.0;
	} else if (what == 1) { vec2 q = UV; float net = 0.8 + 0.2 * sin(q.x * 900.0) * sin(q.y * 700.0) * (1.0 - smoothstep(3.0, 9.0, d)); e = c * day * (0.35 + 0.65 * smoothstep(0.0, 0.8, 1.0 - q.y)) * net * v_col.a; c *= 0.2; gl = 0.35; }
	else if (what == 2) {   // a match on the telly: grass in stripes, two teams, and a ball; the picture jumps now and then
		vec2 q = UV; float T = g_time + floor(g_time / 7.0) * 13.0, cut = floor(g_time / 7.0); q.x += sin(T * 0.3) * 0.12; vec3 g = mix(vec3(0.03, 0.22, 0.03), vec3(0.05, 0.33, 0.05), step(0.5, fract(q.x * 5.0 + q.y * 0.6 + cut * 0.37))); if (q.y < 0.24) g = mix(vec3(0.12, 0.12, 0.16), vec3(0.5, 0.35, 0.3), puff(floor(q * vec2(90.0, 60.0)) * 0.137));
		for (int i = 0; i < 8; i++) { float f = float(i); vec2 p = vec2(0.5 + 0.42 * sin(T * (0.31 + f * 0.043) + f * 2.4 + cut), 0.6 + 0.26 * sin(T * (0.23 + f * 0.06) + f * 1.7)); vec2 o = (q - p) * vec2(1.0, 0.55); if (length(o) < 0.022) g = i % 2 == 0 ? vec3(0.8, 0.75, 0.05) : vec3(0.75, 0.05, 0.05); } if (abs(q.y - 0.94) < 0.04 && UV.x < 0.45) g = vec3(0.02, 0.05, 0.3);
		e = g * v_col.rgb * v_col.a * (0.92 + 0.08 * sin(UV.y * 260.0)); c = vec3(0.01); gl = 0.7; }
	else if (what == 9) {   // the street's 10 metres off: where on it whoever's looking looks. Etched glass: the same, but a blur, and white with whatever light there is
		vec3 r = normalize((INV_VIEW_MATRIX * vec4(normalize(VERTEX), 0.0)).xyz); bool ns = abs(v_up.z) > 0.5; vec3 h = v_at + r * 150.0 / max(abs(ns ? r.z : r.x), 0.12); vec2 q = vec2((ns ? h.x : h.z) / 600.0, 1.0 - (h.y / 15.0 + 1.0) / 13.333); float k = texture(art, UV).r;
		vec2 dx = dFdx(q), dy = dFdy(q); float far = max(length(dx), length(dy)), g = mix(max(far, 0.0011), 0.022, k), m = 0.004 + g * 1.5; q.y = clamp(q.y, m, 1.0 - m); q.x = fract(q.x); dx = vec2(g, 0.0); dy = vec2(0.0, g / 3.0);
		vec3 a = textureGrad(art, vec2(q.x, q.y / 2.9985), dx, dy).rgb, b = textureGrad(art, vec2(q.x, (q.y + 1.0) / 2.9985), dx, dy).rgb; e = a * day * 0.95 + b * dusk * 0.5; e = mix(e, e * 0.72 + day * 0.34 + dusk * vec3(0.05, 0.031, 0.016), k) * v_col.a; c = mix(vec3(0.004), vec3(0.1), k); gl = mix(0.92, 0.3, k); }
	else if (what == 7) { float f = floor(mod(g_time * 12.0, 64.0)); vec2 q = (vec2(mod(f, 8.0), floor(f / 8.0)) + clamp(UV, vec2(0.004), vec2(0.996))) / 8.0; vec3 g = textureGrad(art, q, dFdx(UV) / 8.0, dFdy(UV) / 8.0).rgb; e = g * v_col.a; c = vec3(0.004); gl = 0.85; }
	else if (what == 3) { float y = 1.0 - UV.y, w = puff(vec2(UV.x * 0.13 + v_col.r * 3.0, UV.y * 0.09 + g_time * 0.115)) * 0.65 + puff(vec2(UV.x * 0.31, UV.y * 0.17 + g_time * 0.21)) * 0.5, f = w * 1.35 - y * 0.95 - pow(abs(UV.x * 2.0 - 1.0), 2.0) * 0.55 + 0.02; if (f < 0.1) discard; e = mix(vec3(1.3, 0.16, 0.01), vec3(2.2, 1.1, 0.25), smoothstep(0.12, 0.55, f)) * v_col.a; c = vec3(0.0); gl = 0.0; n = vec3(0.0, 0.0, 1.0); }
	else { vec4 a = texture(art, UV); c *= a.rgb; e = c * v_col.a * (what == 6 ? dusk : 1.0); }
	// the dark at the foot of things and in the corners
	float ao = v_is.a; if (box.z > 0.0) { vec2 q = v_at.xz / (box.xy * 2.0) + 0.5; float f = texture(foot, q).r, up = v_at.y; ao *= mix(1.0, f, exp(-max(up, 0.0) / 5.5) * (v_up.y > 0.7 || up < 0.4 ? 1.0 : 0.75)); vec2 ed = box.xy - abs(v_at.xz); float side = abs(v_up.y) > 0.7 ? min(ed.x, ed.y) : max(ed.x, ed.y) > min(ed.x, ed.y) + 2.0 && min(ed.x, ed.y) < 2.5 ? max(min(ed.x, ed.y), abs(v_up.x) > 0.7 ? ed.y : ed.x) : 99.0; ao *= 0.6 + 0.4 * smoothstep(0.0, 15.0, side); if (v_up.y < 0.7 && min(ed.x, ed.y) < 2.5) ao *= 0.66 + 0.34 * smoothstep(0.0, 11.0, box.z - up); }
	v_f0 = mix(vec3(0.04), c, bare); vec3 lit = c; if (bare > 0.5) { float up = (INV_VIEW_MATRIX * vec4(reflect(normalize(VERTEX), n), 0.0)).y; lit *= 0.3 + 0.9 * smoothstep(-0.35 - map * 0.5, 0.35 + map * 0.5, up); if (lay == 13) { vec3 r = reflect(normalize(VERTEX), n); lit = c * (0.12 + 1.25 * smoothstep(-0.12, 0.3, up) * (1.0 - 0.45 * smoothstep(0.45, 0.8, up)) + 1.5 * smoothstep(0.16, 0.05, abs(r.x - 0.45)) + 0.7 * smoothstep(0.1, 0.03, abs(r.x + 0.6))); } }
	if (bare > 0.5 && box.z > 0.0) { vec3 r = normalize((INV_VIEW_MATRIX * vec4(reflect(normalize(VERTEX), n), 0.0)).xyz); e += c * seen_in(v_at, r, map * map * (lay == 13 ? 0.3 : 1.2)) * (lay == 13 ? 0.95 : 1.25) * ao; lit *= 0.12; }
	ALBEDO = c * (1.0 - 0.75 * bare); NORMAL = n; k_rough = map >= 0.0 ? map : mix(0.95, 0.16, clamp(gl, 0.0, 1.0)); SPECULAR = 0.0; ROUGHNESS = k_rough; vec4 q_ = light_at(n, VERTEX, INV_VIEW_MATRIX); v_sun = q_.w; float nv = clamp(dot(n, normalize(-VERTEX)), 0.0, 1.0); AO = 1.0;
	EMISSION = e + lit * q_.rgb * ao * (1.0 - 0.3 * v_joint) + g_sky * gl * ao * (map >= 0.0 ? 0.45 : 1.0) * (0.05 + 0.9 * pow(1.0 - nv, 4.0)) * (box.z > 0.0 ? 0.8 : 0.35); v_shine = ao;
}
void light() {
	float nl = dot(NORMAL, LIGHT); nl += v_joint * 1.1 * (nl - dot(v_flat, LIGHT));   // (the joints catch a light along the wall)
	 vec3 s = LIGHT_COLOR / PI * ATTENUATION; if (LIGHT_IS_DIRECTIONAL) s *= v_sun; else s /= 1.0 + max(s.r, max(s.g, s.b)) * 0.35; s *= 0.35 + 0.65 * v_shine; DIFFUSE_LIGHT += s * clamp(nl, 0.0, 1.0);
	vec3 h = normalize(VIEW + LIGHT); float a = ROUGHNESS * ROUGHNESS, a2 = a * a, nh = clamp(dot(NORMAL, h), 0.0, 1.0), q = nh * nh * (a2 - 1.0) + 1.0, f = pow(1.0 - clamp(dot(VIEW, h), 0.0, 1.0), 5.0); SPECULAR_LIGHT += s * min(a2 / (q * q) * (v_f0 + (1.0 - v_f0) * f) * 0.3, vec3(3.0)) * clamp(nl * 3.0, 0.0, 1.0);
}
