shader_type spatial;
render_mode ambient_light_disabled, cull_disabled, skip_vertex_transform;
#define OWN_LIGHT
#include "light.gdshaderinc"
// real/people.js of the browser game. The walk, the run and the stand are rows of a picture, 34 bones to a row, so moving somebody costs the processor nothing.
// COLOR: how much of each bone; CUSTOM0: colour and the dark of corners; CUSTOM1: cloth uv; CUSTOM2: which cloth, what sort of thing it is, how rough, a fourth; CUSTOM3: which bones
uniform sampler2D bones : filter_nearest, repeat_disable; uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic; uniform sampler2DArray cloth : filter_linear_mipmap, repeat_enable; uniform sampler2DArray face : filter_linear_mipmap;
instance uniform float sat = 0.0;   // (sat in a car: the light off the dash, by night)
instance uniform float force = 0.0;   // (1: a guard's clothes in the PSNI's bottle green; 2, 2.2, 2.4: one of the Ra, by which corner; one more than that, and the balaclava's green, white and orange; -1: player 2, whose blue jumper is the colour of wine)
instance uniform float headless = 0.0; varying vec4 v_few; varying vec4 k_few;   // (packed four to a slot: there are only 32)
#define v_up v_few.x
#define v_cut v_few.y
#define v_raw v_few.z
#define vn v_few.w
#define k_ao k_few.x
#define k_skin k_few.y
#define k_hair k_few.z
#define k_rough k_few.w
// moved by hand (clip_a.y is 0): the row is in by_hand. gone: which bones have come off him; only: this is just the bones that did. wound_*: where, as he was made, and how wide it has soaked
uniform sampler2D by_hand : filter_nearest, repeat_disable; instance uniform int gone = 0; instance uniform int only = 0; instance uniform vec4 wound_a = vec4(0.0); instance uniform vec4 wound_b = vec4(0.0); instance uniform vec4 wound_c = vec4(0.0); instance uniform vec4 wound_d = vec4(0.0); varying vec3 v_made;
float soaked(vec3 p, vec4 w, float n) { if (w.w <= 0.0) return 0.0; w.w = fract(w.w); vec3 d = p - w.xyz; if (d.y < 0.0) d.y *= 0.55; return smoothstep(w.w, w.w * 0.45, length(d) + (n - 0.5) * w.w * 1.1) + step(length(p - w.xyz), 0.013 + 0.012 * n); }
instance uniform vec4 clip_a = vec4(0.0, 1.0, 0.0, 0.0); instance uniform vec4 clip_b = vec4(0.0, 1.0, 0.0, 0.0);
const float TILES[16] = { 5.0000, 20.0000, 18.1818, 14.2857, 20.0000, 28.5714, 3.3333, 33.3333, 14.2857, 16.6667, 14.2857, 20.0000, 5.0000, 2.3810, 2.0000, 16.6667 }; const float BUMPS[16] = { 0.0000, 0.5000, 1.5000, 0.8000, 0.9000, 0.8000, 0.7500, 0.5000, 0.7000, 1.3000, 1.6000, 1.3000, 0.2500, 1.0000, 1.0000, 1.1000 };
varying vec4 vcol; varying vec2 vdet; varying flat vec3 vmt; varying flat vec4 vp0; varying flat vec4 vp1; varying flat vec4 vp2; varying flat vec4 vp3;
// a hole: how far out from the middle of it he is there, 1 at the torn edge (wound_*.w: the whole part is how wide, in 4 mm)
float holed(vec3 p, vec4 w, float n) { float r = floor(w.w) * 0.004; return r < 0.001 ? 9.0 : length(p - w.xyz) / (r * (0.62 + 0.8 * n)); }
void vertex() {
	ivec4 bi = ivec4(CUSTOM3 * 255.0 + 0.5); vec4 w = COLOR; w /= max(w.x + w.y + w.z + w.w, 0.01); v_made = VERTEX; v_raw = gone != 0 || only != 0 ? 1.0 : 0.0;
	v_cut = 0.0; if (v_raw > 0.0) { int off = only != 0 ? only : gone; for (int i = 0; i < 4; i++) if (bi[i] < 32 && ((off >> bi[i]) & 1) == 1) v_cut += w[i]; if (only != 0) v_cut = 1.0 - v_cut; } bi *= 3; bool own = clip_a.y < 0.5; mat4 m = mat4(0.0);
	float fa = clip_a.z * clip_a.y, fb = clip_b.z * clip_b.y; int ra = int(clip_a.x), rb = int(clip_b.x), na = max(int(clip_a.y), 1), nb = max(int(clip_b.y), 1); ivec4 rows = ivec4(ra + int(fa) % na, ra + (int(fa) + 1) % na, rb + int(fb) % nb, rb + (int(fb) + 1) % nb); float mb = clip_b.w; vec4 rw = vec4((1.0 - fract(fa)) * (1.0 - mb), fract(fa) * (1.0 - mb), (1.0 - fract(fb)) * mb, fract(fb) * mb);
	vec4 r0 = vec4(0.0), r1 = vec4(0.0), r2 = vec4(0.0); for (int i = 0; i < 4; i++) { if (w[i] <= 0.0) continue; if (own) { r0 += texelFetch(by_hand, ivec2(bi[i], ra), 0) * w[i]; r1 += texelFetch(by_hand, ivec2(bi[i] + 1, ra), 0) * w[i]; r2 += texelFetch(by_hand, ivec2(bi[i] + 2, ra), 0) * w[i]; continue; } for (int j = 0; j < 4; j++) { float q = w[i] * rw[j]; if (q <= 0.0) continue; r0 += texelFetch(bones, ivec2(bi[i], rows[j]), 0) * q; r1 += texelFetch(bones, ivec2(bi[i] + 1, rows[j]), 0) * q; r2 += texelFetch(bones, ivec2(bi[i] + 2, rows[j]), 0) * q; } }
	bool two = headless > 3.5; float less = two ? headless - 4.0 : headless; bool his = (CAMERA_VISIBLE_LAYERS & (two ? 2048u : 1024u)) != 0u;   // (only to the one whose eyes they are: with the screen split the other one sees all of him. 4 more: it is player 2's. Each camera leaves out the other man's layer: Halves.cs)
	v_up = less > 0.5 && his && PROJECTION_MATRIX[3][3] == 0.0 ? VERTEX.y : 0.0; if (less > 1.5 && his && PROJECTION_MATRIX[3][3] == 0.0) { float arm = 0.0; for (int i = 0; i < 4; i++) { int b = bi[i] / 3; if (b == 13 || b >= 3 && b <= 6 || b >= 18 && b <= 25) arm += w[i]; } if (arm > 0.45) v_up = 9.0; } vec4 p = vec4(VERTEX, 1.0); vec3 n = NORMAL; VERTEX = (MODELVIEW_MATRIX * vec4(dot(r0, p), dot(r1, p), dot(r2, p), 1.0)).xyz; NORMAL = normalize((MODELVIEW_MATRIX * vec4(dot(r0.xyz, n), dot(r1.xyz, n), dot(r2.xyz, n), 0.0)).xyz);
	vcol = vec4(CUSTOM0.rgb * CUSTOM0.rgb * 2.0, CUSTOM0.a); vdet = CUSTOM1.xy; vec4 mt = CUSTOM2 * 255.0; vn = mt.w / 255.0; vmt = vec3(mt.x, mt.y, mt.z / 255.0); int y = ra, wo = mt.y > 4.5 ? 106 : 102; if (own) { vp0 = texelFetch(by_hand, ivec2(wo, y), 0); vp1 = texelFetch(by_hand, ivec2(wo + 1, y), 0); vp2 = texelFetch(by_hand, ivec2(104, y), 0); vp3 = texelFetch(by_hand, ivec2(105, y), 0); } else { vp0 = texelFetch(bones, ivec2(wo, y), 0); vp1 = texelFetch(bones, ivec2(wo + 1, y), 0); vp2 = texelFetch(bones, ivec2(104, y), 0); vp3 = texelFetch(bones, ivec2(105, y), 0); }
}
vec3 tipped(vec3 n, vec3 pos, vec2 uv, vec2 b) { vec3 q0 = dFdx(pos), q1 = dFdy(pos); vec2 s0 = dFdx(uv), s1 = dFdy(uv); vec3 q1p = cross(q1, n), q0p = cross(n, q0), T = q1p * s0.x + q0p * s1.x, C = q1p * s0.y + q0p * s1.y; float d = max(dot(T, T), dot(C, C)), k = d == 0.0 ? 0.0 : inversesqrt(d); return normalize(n + (T * b.x + C * b.y) * k); }
void fragment() {
	if (v_up > 1.45 || v_cut > 0.5) discard;
	int lay = int(mod(vmt.x + 0.5, 32.0)), kind = int(vmt.y + 0.5); vec4 ct = texture(cloth, vec3(vdet * TILES[lay], float(lay))); vec3 base = vcol.rgb; float red = 0.0; vec2 fold = vec2(0.0), age = vec2(0.0); float clothk = 0.0, gl = 1.0; k_skin = 0.0; k_hair = 0.0;
	if (kind == 0) { base *= texture(map, UV).rgb; clothk = 1.0; vec4 fd = texture(cloth, vec3(vdet * vec2(vmt.x > 31.5 ? 2.0 : 2.38), vmt.x > 31.5 ? 14.0 : 13.0)); fold = (fd.rg * 2.0 - 1.0) * vn; base *= (0.95 + 0.1 * ct.a) * (0.72 + 0.56 * ct.b) * mix(1.0, 0.5 + fd.b, vn); }
	else if (kind == 1) { k_skin = 1.0; base *= 0.88 + 0.24 * ct.a; base = mix(base, base * vec3(1.0, 0.72, 0.68), vp2.x * 0.18 * ct.b); }
	else if (kind == 2) { if (vn + (ct.b - 0.5) * 1.7 < 0.42) discard; base *= clamp(0.12 + 1.8 * ct.b, 0.25, 1.7); k_hair = 1.0; }
	else if (kind == 3) base *= texture(map, UV).rgb * (0.94 + 0.12 * ct.a);
	else if (kind == 4) { vec4 a = texture(face, vec3(vdet, 0.0)), b = texture(face, vec3(vdet, 1.0)); k_skin = 1.0; base *= 0.9 + 0.2 * ct.a;
		base = mix(base, base * vec3(1.05, 0.6, 0.56), b.r * vp2.y * 0.62); base = mix(base, base * vec3(0.62, 0.44, 0.36), b.b * vp2.w * 0.62); base = mix(base, base * vec3(0.55, 0.38, 0.34), a.b * vp2.x * 0.75); base = mix(base, mix(base * 0.42, vp0.rgb * 0.5 + base * 0.18, 0.5), a.a * vp0.w * 0.75 * (0.55 + 0.9 * ct.b));
		base = mix(base, vp1.rgb, a.r * vp1.w); gl = 1.0 - 0.35 * a.r; base = mix(base, vp3.rgb * (0.6 + 0.8 * ct.b), min(1.0, a.g * vp2.z)); base = mix(base, base * vec3(0.2, 0.11, 0.1), b.g * 0.85); age = (texture(face, vec3(vdet, 2.0)).rg * 2.0 - 1.0) * vp2.x; }
	else if (kind == 5) { vec2 e = vec2(vdet.x * 1.3 - vp0.x, vdet.y - vp0.y); float r = length(e) / 0.47; base = mix(vec3(0.62, 0.57, 0.53), vec3(0.62, 0.36, 0.32), smoothstep(0.55, 1.0, abs(vdet.x)) * 0.6); vec3 ir = vp1.rgb * (0.75 + 1.1 * smoothstep(0.3, 0.85, r)); ir = mix(vec3(0.004), ir, smoothstep(0.36, 0.44, r)); ir *= 1.0 - 0.75 * smoothstep(0.8, 1.0, r); base = mix(ir, base, smoothstep(0.94, 1.06, r)); base *= 1.0 - 0.6 * smoothstep(0.05, 0.62, vdet.y); base += vec3(1.1) * (1.0 - smoothstep(0.05, 0.11, length(e - vec2(0.17, 0.2)))); }
	if (kind == 6) { bool wool = vn > 0.5; float fine = 1.0 - smoothstep(0.10, 0.45, length(fwidth(vdet * TILES[lay])) * 8.0); base *= (0.94 + 0.12 * ct.a) * mix(1.0, 0.60 + 0.80 * ct.b, fine); float worn_ = texture(g_noise, v_made.zy * 2.1 + v_made.x * 0.7).r; base *= 0.80 + 0.40 * worn_; clothk = lay == 8 ? 0.2 : 1.0;
		if (force > 2.9 && wool) base = (v_made.z > 0.027 ? vec3(0.010, 0.17, 0.05) : v_made.z > -0.027 ? vec3(0.52, 0.51, 0.48) : vec3(0.66, 0.17, 0.02)) * (0.55 + 0.9 * ct.b * fine + 0.45 * (1.0 - fine));
		else if (!wool && lay != 8) { float who = fract(force); base *= who > 0.3 ? vec3(0.62, 0.68, 0.86) : who > 0.1 ? vec3(1.12, 0.92, 0.78) : vec3(1.0); } }   // (a corner's own colours, so no two of them have the same coat)
	else if (force < -0.5 && (kind == 0 || kind == 3)) base = mix(base, base.bgr * vec3(1.25, 0.55, 0.75), smoothstep(0.004, 0.03, base.b - max(base.r, base.g)));
	else if (force > 0.5 && force < 1.5 && (kind == 0 || kind == 3)) { float lum = dot(base, vec3(0.3, 0.5, 0.2)), vis = smoothstep(0.10, 0.24, min(base.r, base.g) - base.b), pale = smoothstep(0.25, 0.45, min(base.r, min(base.g, base.b))); base = mix(mix(vec3(0.012, 0.03, 0.019) + lum * vec3(0.35, 0.95, 0.55), base * vec3(0.55, 0.62, 0.5), vis), base, pale); }
	vec2 bp = (ct.rg * 2.0 - 1.0) * BUMPS[lay] * (kind == 4 || kind == 1 ? 0.55 : 1.0) + fold * 2.0; vec3 n = tipped(NORMAL, VERTEX, vdet, bp); if (kind == 4) n = tipped(n, VERTEX, vdet, age * 0.75); NORMAL = n;
	if (wound_a.w + wound_b.w + wound_c.w + wound_d.w > 0.0) { float sn = texture(g_noise, v_made.zy * 1.9 + v_made.x).r * 0.65 + ct.b * 0.35, wet = clamp(max(max(soaked(v_made, wound_a, sn), soaked(v_made, wound_b, sn)), max(soaked(v_made, wound_c, sn), soaked(v_made, wound_d, sn))), 0.0, 1.0); // it soaks in first (the cloth goes dark and keeps its own colour a bit), and only lies on top where there's most
		base = mix(base, base * vec3(0.42, 0.07, 0.06) + vec3(0.012, 0.0006, 0.0004), smoothstep(0.0, 0.35, wet)); base = mix(base, mix(vec3(0.045, 0.0014, 0.001), vec3(0.017, 0.0007, 0.0005), smoothstep(0.55, 1.0, wet)) * (0.55 + 0.9 * ct.b), smoothstep(0.25, 0.75, wet) * 0.95); red = wet * wet;
		float hn = texture(g_noise, v_made.zy * 7.3 + v_made.x * 5.1).r, e = min(min(holed(v_made, wound_a, hn), holed(v_made, wound_b, hn)), min(holed(v_made, wound_c, hn), holed(v_made, wound_d, hn)));
		// outwards: the dark of it, the meat in strings, the fat, the torn lip, and the bruise round it
		float grain = texture(g_noise, v_made.zy * 23.0 + v_made.x * 17.0).r, in_ = 1.0 - smoothstep(0.94, 1.04, e); vec3 meat = mix(vec3(0.028, 0.0012, 0.001), vec3(0.135, 0.009, 0.007), smoothstep(0.35, 0.65, grain)); meat = mix(meat, vec3(0.3, 0.16, 0.07) * (0.5 + grain), smoothstep(0.7, 0.82, e) * smoothstep(0.38, 0.52, grain) * (k_skin > 0.5 ? 0.85 : 0.1)); meat = mix(vec3(0.004, 0.0003, 0.0003), meat, smoothstep(0.22, 0.6, e));
		if (k_skin > 0.5) base = mix(base, base * vec3(0.5, 0.16, 0.2), (1.0 - smoothstep(1.0, 2.1, e)) * 0.8); base = mix(base, meat, in_); red = max(red, in_); if (e < 1.05) { k_skin = 0.0; k_hair = 0.0; }
		float hh = (smoothstep(0.15, 1.0, e) - 0.55 * smoothstep(1.0, 1.35, e)) * 0.016 + grain * 0.004 * in_ + wet * 0.0012; vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1); if (e < 1.5) { n = normalize(abs(det) * n - sign(det) * (dFdx(hh) * r1 + dFdy(hh) * r2) * 1.4); NORMAL = n; }
	}
	if (v_raw > 0.0 && (!FRONT_FACING || v_cut > 0.36)) { base = vec3(0.05, 0.002, 0.0018) * (0.4 + 1.2 * ct.b); red = 1.0; }
	float ao = vcol.a, nv = clamp(dot(n, normalize(-VERTEX)), 0.0, 1.0), rim = pow(1.0 - nv, 3.0); ALBEDO = base; k_ao = ao; k_rough = clamp(vmt.z * gl + (kind == 0 ? 0.0 : (0.5 - ct.b) * 0.2), 0.06, 1.0); k_rough = mix(k_rough, 0.24 + 0.2 * ct.b, red); ROUGHNESS = k_rough; SPECULAR = 0.0;
	vec4 q_ = light_at(n, VERTEX, INV_VIEW_MATRIX); v_sun = q_.w; vec3 ind = q_.rgb * ao * (1.12 + 0.6 * sat); if (k_skin > 0.5) ind *= vec3(1.06, 0.98, 0.95); EMISSION = base * ind * (1.0 + rim * clothk * 0.35 * ao); EMISSION += base * vec3(0.10, 0.115, 0.13) * (sat * g_night * ao);
}
void light() {
	float nl = dot(NORMAL, LIGHT); vec3 sl = LIGHT_IS_DIRECTIONAL ? LIGHT_COLOR / PI * v_sun : LIGHT_COLOR / PI / (1.0 + max(LIGHT_COLOR.r, max(LIGHT_COLOR.g, LIGHT_COLOR.b)) / PI * ATTENUATION * 1.4); DIFFUSE_LIGHT += clamp(nl, 0.0, 1.0) * ATTENUATION * sl * (0.45 + 0.55 * k_ao); vec3 h = normalize(VIEW + LIGHT);
	if (k_skin > 0.5) DIFFUSE_LIGHT += sl * smoothstep(-0.35, 0.1, nl) * (1.0 - smoothstep(0.05, 0.45, nl)) * vec3(0.22, 0.075, 0.045) * k_ao * ATTENUATION;
	if (k_hair > 0.5) SPECULAR_LIGHT += (ALBEDO * 1.6 + 0.02) * sl * pow(clamp(dot(NORMAL, h), 0.0, 1.0), 26.0) * 0.8 * k_ao * step(0.0, nl) * ATTENUATION;
	else { float a = k_rough * k_rough, a2 = a * a, nh = clamp(dot(NORMAL, h), 0.0, 1.0), d = nh * nh * (a2 - 1.0) + 1.0; SPECULAR_LIGHT += sl * 0.04 * a2 / (d * d) * 0.25 * clamp(nl, 0.0, 1.0) * k_ao * ATTENUATION; }
}
