shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, cull_back;
#define OWN_LIGHT
#include "light.gdshaderinc"
#include "round.gdshaderinc"
// the boat (tools/boat-parts.py), after ski.gdshader. CUSTOM1: gloss, metal, and what sort: 0 smooth, .5 moulded plastic, 2 varnished wood (its metal says which way the grain goes: 0 along the boat, a wee bit across it), 4 painted (then CUSTOM0 says where: red the outside, green the inside, blue the console). paint: what colour it is
uniform bool racing = false; uniform vec3 paint = vec3(0.4, 0.02, 0.015); uniform sampler2D words : filter_linear_mipmap_anisotropic, repeat_disable;
varying vec3 vc; varying vec3 vm; varying vec3 vp; varying vec3 vno; varying float v_gloss; varying vec3 v_r;
void vertex() { vc = CUSTOM0.rgb; vm = CUSTOM1.xyz; vp = VERTEX; vno = NORMAL; }
float edge(float d) { float w = max(fwidth(d), 0.001); return smoothstep(w, -w, d); }                       // inside is under nought
float top(float x) { float a = max(x + 14.0, 0.0); return 9.0 + 0.0016 * a * a; }   // how high its side is
float word(vec2 q) { return abs(q.x) < 0.5 && abs(q.y) < 0.5 ? smoothstep(0.36, 0.60, texture(words, vec2(q.x + 0.5, 0.5 - q.y)).r) : 0.0; }
float beads(vec2 q) { return smoothstep(0.57, 0.72, textureLod(g_noise, q * 0.37, 0.0).b * 0.55 + textureLod(g_noise, q.yx * 0.59 + 0.4, 0.0).b * 0.45); }
void fragment() {
	vec3 n = normalize(vno), c = vc, P = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz * U, a = abs(n), v = normalize(-VERTEX); float gloss = vm.x, metal = vm.y, sort = vm.z, d = length(VERTEX) * U, near = 1.0 - smoothstep(35.0, 110.0, d);
	vec3 T = vec3(1.0, 0.0, 0.0), B = vec3(0.0, 0.0, 1.0); vec2 q = vp.xz; if (a.x > a.y && a.x > a.z) { q = vp.zy; T = vec3(0.0, 0.0, 1.0); B = vec3(0.0, 1.0, 0.0); } else if (a.z > a.y) { q = vp.xy; B = vec3(0.0, 1.0, 0.0); }
	if (sort > 3.0) {
		float o = vc.r + vc.g + vc.b, s = vp.z > 0.0 ? 1.0 : -1.0, f = textureLod(g_noise, q * 0.013, 1.0).r, fine = textureLod(g_noise, q * vec2(0.21, 0.035), 0.0).g; vec3 white = vec3(0.78, 0.77, 0.72);
		if (racing) { c = paint * (0.96 + 0.08 * f); c = mix(c, vec3(0.012), word(vec2(s * (abs(vp.x) - 33.0) * sign(vp.x) / 11.0, (vp.y - 0.66) / 1.15)) * smoothstep(0.0, 0.15, n.z * s) * step(a.y, 0.8)); c = mix(c, c * vec3(0.80, 0.80, 0.62), smoothstep(0.35, -0.5, vp.y + 0.4 * fine) * 0.35); }
		else if (vc.r > max(vc.g, vc.b)) { // its colour, a white line where the water comes to, and what keeps the weed off under that
			float h = vp.y - top(vp.x); c = paint * (0.9 + 0.2 * f); c = mix(c, white, edge(abs(h + 2.2) - 0.16) * step(-37.9, vp.x)); c = mix(c, white, edge(abs(vp.y - 0.1) - 0.42)); c = mix(c, vec3(0.16, 0.030, 0.022), edge(vp.y + 0.32));
			c = mix(c, white, word(vec2(s * (vp.x - 20.0) / 13.0, (vp.y - 7.3 - 0.07 * (vp.x - 20.0)) / 3.25)) * smoothstep(0.0, 0.15, n.z * s));
			c = mix(c, c * vec3(0.60, 0.62, 0.50), smoothstep(1.8, -0.8, vp.y + 1.6 * fine) * 0.55); c = mix(c, c * 0.72, smoothstep(0.56, 0.74, fine) * smoothstep(-1.0, -5.0, h) * 0.5); }        // (the river's left its mark, and the rain's run down it)
		else { c = vc.g > vc.b ? vec3(0.60, 0.59, 0.53) : white; if (vc.g > vc.b) { c = mix(c, c * vec3(0.55, 0.50, 0.40), smoothstep(5.0, 1.2, vp.y + 3.0 * f - 1.0) * 0.65); gloss *= 0.8; } }
		c *= o; gloss *= 0.85 + 0.25 * f; }
	else if (sort > 1.5) { // the grain: long streaks, bent a bit, and a different bit of tree in every board
		vec2 g = metal > 0.03 ? vp.zx : vec2(vp.x, a.z > a.y ? vp.y : vp.z); metal = 0.0; float bend = textureLod(g_noise, g * vec2(0.011, 0.03), 1.0).r, ring = 0.5 + 0.5 * sin((g.y + bend * 7.0) * 5.2), thin = textureLod(g_noise, g * vec2(0.035, 0.9), 0.0).g; float far = 1.0 - smoothstep(90.0, 260.0, d);
		c *= mix(1.0, (0.62 + 0.55 * ring) * (0.72 + 0.56 * thin), far); c = mix(c, vec3(0.30, 0.26, 0.20) * (0.7 + 0.5 * thin), smoothstep(0.5, 0.75, textureLod(g_noise, q * 0.021, 0.0).b) * 0.2 * step(vp.y, 2.0)); if (vp.y < 2.0) gloss *= 0.35; }        // (worn grey where he walks)
	else if (sort > 0.2) { float e = 0.05, h = textureLod(g_noise, q * 0.8, 0.0).g; vec2 g = vec2(textureLod(g_noise, (q + vec2(e, 0.0)) * 0.8, 0.0).g, textureLod(g_noise, (q + vec2(0.0, e)) * 0.8, 0.0).g) - h; n = normalize(n - (T * g.x + B * g.y) * 0.35 * near); c *= 0.85 + 0.3 * h; }
	// wet: drops stood on what looks up, and run down what doesn't
	if (near > 0.0 && sort != 1.0) { vec2 w = a.y > 0.6 ? q : q * vec2(1.0, 0.45); float e = 0.05, b = beads(w); vec2 g = vec2(beads(w + vec2(e, 0.0)), beads(w + vec2(0.0, e))) - b; n = normalize(n - (T * g.x + B * g.y) * 0.09 * near); gloss = mix(gloss, max(gloss, 1.6), b * near * 0.8); }
	NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(n, 0.0)).xyz); vec3 r = normalize((INV_VIEW_MATRIX * vec4(reflect(-v, NORMAL), 0.0)).xyz); float nv = clamp(dot(NORMAL, v), 0.0, 1.0), fr = min(1.0, (0.045 + 0.955 * pow(1.0 - nv, 5.0)) * min(gloss, 1.6)), low = smoothstep(-0.35, 0.1, r.y);
	ALBEDO = c * (1.0 - 0.7 * fr) * (1.0 - 0.75 * metal); EMISSION = vec3(0.0);
	LIT
	// (what's under it to be shown is the river, and not a road)
	vec3 sky = mix(vec3(0.05, 0.075, 0.07) * (g_sky + 0.04), car_sky(r, P, clamp(0.9 - gloss * 0.6, 0.0, 0.8)), low); if (gloss > 0.02) EMISSION += sky * (fr * 0.9 + c * metal * 0.85);
	v_gloss = gloss; v_r = r;
}
void light() {
	vec3 c = clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * ATTENUATION * LIGHT_COLOR / PI; DIFFUSE_LIGHT += LIGHT_IS_DIRECTIONAL ? c * v_sun : eased(c);
	if (LIGHT_IS_DIRECTIONAL && v_gloss > 0.01) { float sd = max(dot(v_r, g_sun), 0.0), cap = min(1.0, v_gloss); SPECULAR_LIGHT += LIGHT_COLOR * ATTENUATION * v_gloss * (pow(sd, 350.0) * 0.9 + (pow(sd, 1400.0) * 2.2 * cap + pow(sd, 60.0) * 0.05) * step(0.6, v_gloss) + pow(sd, 24.0) * 0.02); }
}
