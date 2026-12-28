shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, cull_back;
#define OWN_LIGHT
#include "light.gdshaderinc"
#include "round.gdshaderinc"
// the jet ski (tools/ski-parts.py). CUSTOM1: gloss, metal, and what sort: 0 smooth, .5 moulded plastic, 1 the mat he stands on, 4 painted (then CUSTOM0 says which half: red the deck, green the hull, blue neither). What's painted on it, and the water stood on it, are worked out here
uniform sampler2D words : filter_linear_mipmap_anisotropic, repeat_disable;
varying vec3 vc; varying vec3 vm; varying vec3 vp; varying vec3 vno; varying float v_gloss; varying vec3 v_r;
void vertex() { vc = CUSTOM0.rgb; vm = CUSTOM1.xyz; vp = VERTEX / 0.84; vno = NORMAL; }
float edge(float d) { float w = max(fwidth(d), 0.001); return smoothstep(w, -w, d); }                       // inside is under nought
float bond(float x) { return 0.42 + x * 0.052 + max(x - 12.0, 0.0) * 0.03; }   // how high the join is
float word(vec2 q, float row) { return abs(q.x) < 0.5 && abs(q.y) < 0.5 ? smoothstep(0.36, 0.60, texture(words, vec2(q.x + 0.5, (0.5 - q.y + row) / 3.0)).r) : 0.0; }
float beads(vec2 q) { return smoothstep(0.57, 0.72, textureLod(g_noise, q * 0.37, 0.0).b * 0.55 + textureLod(g_noise, q.yx * 0.59 + 0.4, 0.0).b * 0.45); }
void fragment() {
	vec3 n = normalize(vno), c = vc, P = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz * U, a = abs(n), v = normalize(-VERTEX); float gloss = vm.x, metal = vm.y, sort = vm.z, d = length(VERTEX) * U, near = 1.0 - smoothstep(35.0, 110.0, d);
	vec3 T = vec3(1.0, 0.0, 0.0), B = vec3(0.0, 0.0, 1.0); vec2 q = vp.xz; if (a.x > a.y && a.x > a.z) { q = vp.zy; T = vec3(0.0, 0.0, 1.0); B = vec3(0.0, 1.0, 0.0); } else if (a.z > a.y) { q = vp.xy; B = vec3(0.0, 1.0, 0.0); }
	if (sort > 3.0) {
		float o = vc.r + vc.g + vc.b, s = vp.z > 0.0 ? 1.0 : -1.0, h = vp.y - bond(vp.x); vec3 white = vec3(0.82, 0.82, 0.80), black = vec3(0.010), red = vec3(0.68, 0.018, 0.016); c = white;
		if (vc.r > max(vc.g, vc.b)) { // four stripes, down off the bonnet and along to the back, thinner once they've turned
			float lo = 3.3 + (h - 0.45) * 1.95, hi = 0.3 + (h - 1.35) * 1.25, u = min((lo - vp.x) / max(lo - hi, 0.5), (h - 0.45) / 0.95), w = max(fwidth(u), 0.001), on = smoothstep(0.0, w, u) * smoothstep(1.0, 1.0 - w, u) * smoothstep(-13.4, -13.3, vp.x) * step(abs(n.y), 0.93) * step(-0.1, n.z * s) * step(vp.x, 12.5);
			vec3 k = mix(mix(mix(red, vec3(0.80, 0.075, 0.012), smoothstep(0.36 - w, 0.36, u)), vec3(0.88, 0.20, 0.010), smoothstep(0.58 - w, 0.58, u)), vec3(0.92, 0.50, 0.015), smoothstep(0.79 - w, 0.79, u)); c = mix(c, k, on);
			float side = smoothstep(0.25, 0.4, a.z) * step(0.0, n.z * s); c = mix(c, black, word(vec2(s * (vp.x - 3.9) / 10.4, (vp.y - 3.85 + 0.035 * (vp.x - 3.9)) / 1.75), 0.0) * side);
			c = mix(c, red, word(vec2(s * (vp.x + 15.0) / 9.0, (vp.y - 2.35) / 1.6), 1.0) * side); c = mix(c, black, word(vec2(s * (vp.x + 15.1) / 8.6, (vp.y - 1.05) / 1.3), 2.0) * side); }
		else if (vc.g > vc.b) { float t = smoothstep(17.6, 8.0, vp.x); c = mix(c, red, edge(max(h + 0.75, -h - 0.85 - 1.75 * t)) * step(vp.x, 17.5) * step(-17.99, vp.x));
			c = mix(c, c * vec3(0.62, 0.63, 0.54), smoothstep(-0.4, -2.2, vp.y + 0.5 * textureLod(g_noise, q * 0.05, 0.0).r) * 0.6); }        // (the river's left its mark along the bottom)
		c *= o; float f = textureLod(g_noise, q * 0.013, 1.0).r; gloss *= 0.88 + 0.2 * f; }
	else if (sort > 0.8) { // foam rubber, cut in diamonds
		vec2 w = vec2(q.x + q.y, q.x - q.y) / 1.15, u = abs(fract(w) - 0.5), z = sign(fract(w) - 0.5); vec2 g = smoothstep(vec2(0.36), vec2(0.45), u); float far = 1.0 - smoothstep(70.0, 200.0, d); n = normalize(n + (T * (g.x * z.x + g.y * z.y) + B * (g.x * z.x - g.y * z.y)) * 0.5 * far); c *= mix(0.86, 1.0 - 0.62 * max(g.x, g.y), far); c *= 0.8 + 0.4 * textureLod(g_noise, q * 0.4, 0.0).g; }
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
