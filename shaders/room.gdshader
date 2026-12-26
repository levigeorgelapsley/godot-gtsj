shader_type spatial;
render_mode ambient_light_disabled, skip_vertex_transform, cull_back;
#define OWN_LIGHT
#include "light.gdshaderinc"
// The insides of buildings, and the fronts put on them in the street (src/RoomKit.cs makes the shapes, src/RoomArt.cs the pictures).
// CUSTOM0: colour, and how much it shines by itself. COLOR: which stuff it's made of, how polished, what sort of thing (below), how dark the corner it's in
// 0 a thing, 1 a pane with the daylight behind it, 2 a telly, 3 a fire, 4 printed (from the sheet), 5 a lamp that's lit when it's dark outside, 6 printed, and lit when it's dark outside
uniform sampler2DArray stuff : filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D art : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform sampler2D foot : filter_linear, repeat_disable;
uniform vec4 box = vec4(0.0); uniform vec3 day = vec3(1.0); uniform float dusk = 0.0;   // box: half as wide, half as deep, how high (0: it's out in the street)
varying vec3 v_at; varying vec3 v_up; varying vec4 v_col; varying flat vec4 v_is; varying flat float k_rough;
void vertex() { v_at = VERTEX; v_up = NORMAL; v_col = CUSTOM0; v_is = COLOR; VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); }
vec3 tipped(vec3 n, vec3 pos, vec2 uv, vec2 b) { vec3 q0 = dFdx(pos), q1 = dFdy(pos); vec2 s0 = dFdx(uv), s1 = dFdy(uv); vec3 q1p = cross(q1, n), q0p = cross(n, q0), T = q1p * s0.x + q0p * s1.x, C = q1p * s0.y + q0p * s1.y; float d = max(dot(T, T), dot(C, C)), k = d == 0.0 ? 0.0 : inversesqrt(d); return normalize(n + (T * b.x + C * b.y) * k); }
float puff(vec2 p) { return textureLod(g_noise, p, 0.0).r; }
void fragment() {
	int lay = int(v_is.r * 255.0 + 0.5), what = int(v_is.b * 255.0 + 0.5); float gl = v_is.g; vec3 c = v_col.rgb, e = vec3(0.0); vec3 n = NORMAL; float d = length(VERTEX);
	if (what == 0 || what == 5) {
		vec4 t = texture(stuff, vec3(UV, float(lay))); c *= t.rgb * t.rgb; float k = 1.0 - smoothstep(5.0, 22.0, d);
		if (k > 0.0) { const float s = 1.0 / 384.0; float hx = texture(stuff, vec3(UV + vec2(s, 0.0), float(lay))).a - t.a, hy = texture(stuff, vec3(UV + vec2(0.0, s), float(lay))).a - t.a; n = tipped(n, VERTEX, UV, -vec2(hx, hy) * 2.6 * k); }
		gl *= 0.45 + 0.75 * t.a; e = c * v_col.a * (what == 5 ? dusk : 1.0); if (v_col.a > 0.0) gl = 0.0;
	} else if (what == 1) { vec2 q = UV; float net = 0.8 + 0.2 * sin(q.x * 900.0) * sin(q.y * 700.0) * (1.0 - smoothstep(3.0, 9.0, d)); e = c * day * (0.35 + 0.65 * smoothstep(0.0, 0.8, 1.0 - q.y)) * net * v_col.a; c *= 0.2; gl = 0.35; }
	else if (what == 2) {   // a match on the telly: grass in stripes, two teams, and a ball; the picture jumps now and then
		vec2 q = UV; float T = g_time + floor(g_time / 7.0) * 13.0, cut = floor(g_time / 7.0); q.x += sin(T * 0.3) * 0.12; vec3 g = mix(vec3(0.03, 0.22, 0.03), vec3(0.05, 0.33, 0.05), step(0.5, fract(q.x * 5.0 + q.y * 0.6 + cut * 0.37))); if (q.y < 0.24) g = mix(vec3(0.12, 0.12, 0.16), vec3(0.5, 0.35, 0.3), puff(floor(q * vec2(90.0, 60.0)) * 0.137));
		for (int i = 0; i < 8; i++) { float f = float(i); vec2 p = vec2(0.5 + 0.42 * sin(T * (0.31 + f * 0.043) + f * 2.4 + cut), 0.6 + 0.26 * sin(T * (0.23 + f * 0.06) + f * 1.7)); vec2 o = (q - p) * vec2(1.0, 0.55); if (length(o) < 0.022) g = i % 2 == 0 ? vec3(0.8, 0.75, 0.05) : vec3(0.75, 0.05, 0.05); } if (abs(q.y - 0.94) < 0.04 && UV.x < 0.45) g = vec3(0.02, 0.05, 0.3);
		e = g * v_col.rgb * v_col.a * (0.92 + 0.08 * sin(UV.y * 260.0)); c = vec3(0.01); gl = 0.7; }
	else if (what == 3) { float y = 1.0 - UV.y, w = puff(vec2(UV.x * 0.13 + v_col.r * 3.0, UV.y * 0.09 + g_time * 0.115)) * 0.65 + puff(vec2(UV.x * 0.31, UV.y * 0.17 + g_time * 0.21)) * 0.5, f = w * 1.35 - y * 0.95 - pow(abs(UV.x * 2.0 - 1.0), 2.0) * 0.55 + 0.02; if (f < 0.1) discard; e = mix(vec3(1.3, 0.16, 0.01), vec3(2.2, 1.1, 0.25), smoothstep(0.12, 0.55, f)) * v_col.a; c = vec3(0.0); gl = 0.0; n = vec3(0.0, 0.0, 1.0); }
	else { vec4 a = texture(art, UV); c *= a.rgb; e = c * v_col.a * (what == 6 ? dusk : 1.0); }
	// the dark at the foot of things and in the corners
	float ao = v_is.a; if (box.z > 0.0) { vec2 q = v_at.xz / (box.xy * 2.0) + 0.5; float f = texture(foot, q).r, up = v_at.y; ao *= mix(1.0, f, exp(-max(up, 0.0) / 5.5) * (v_up.y > 0.7 || up < 0.4 ? 1.0 : 0.75)); vec2 ed = box.xy - abs(v_at.xz); float side = abs(v_up.y) > 0.7 ? min(ed.x, ed.y) : max(ed.x, ed.y) > min(ed.x, ed.y) + 2.0 && min(ed.x, ed.y) < 2.5 ? max(min(ed.x, ed.y), abs(v_up.x) > 0.7 ? ed.y : ed.x) : 99.0; ao *= 0.6 + 0.4 * smoothstep(0.0, 15.0, side); if (v_up.y < 0.7 && min(ed.x, ed.y) < 2.5) ao *= 0.66 + 0.34 * smoothstep(0.0, 11.0, box.z - up); }
	ALBEDO = c; NORMAL = n; k_rough = mix(0.95, 0.16, clamp(gl, 0.0, 1.0)); SPECULAR = 0.0; ROUGHNESS = k_rough; vec4 q_ = light_at(n, VERTEX, INV_VIEW_MATRIX); v_sun = q_.w; float nv = clamp(dot(n, normalize(-VERTEX)), 0.0, 1.0); AO = 1.0;
	EMISSION = e + c * q_.rgb * ao + g_sky * gl * ao * (0.05 + 0.9 * pow(1.0 - nv, 4.0)) * (box.z > 0.0 ? 0.8 : 0.35); v_shine = ao;
}
void light() {
	float nl = dot(NORMAL, LIGHT); vec3 s = LIGHT_COLOR / PI * ATTENUATION; if (LIGHT_IS_DIRECTIONAL) s *= v_sun; else s /= 1.0 + max(s.r, max(s.g, s.b)) * 0.35; s *= 0.35 + 0.65 * v_shine; DIFFUSE_LIGHT += s * clamp(nl, 0.0, 1.0);
	vec3 h = normalize(VIEW + LIGHT); float a = ROUGHNESS * ROUGHNESS, a2 = a * a, nh = clamp(dot(NORMAL, h), 0.0, 1.0), q = nh * nh * (a2 - 1.0) + 1.0, f = 0.04 + 0.96 * pow(1.0 - clamp(dot(VIEW, h), 0.0, 1.0), 5.0); SPECULAR_LIGHT += s * min(a2 / (q * q) * f * 0.3, 3.0) * clamp(nl * 3.0, 0.0, 1.0);
}
