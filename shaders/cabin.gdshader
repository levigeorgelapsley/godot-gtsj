shader_type spatial;
render_mode diffuse_lambert, specular_disabled, ambient_light_disabled, cull_back;
#define SHINE sh
#include "light.gdshaderinc"
#include "round.gdshaderinc"
// the Polo's insides (tools/polo-parts.py). CUSTOM1: gloss, metal, and what sort: 0 smooth, .5 moulded plastic, 1 leather, 2 a mirror, 3 lit from behind
varying vec3 vc; varying vec3 vm; varying vec3 vp; varying vec3 vno;
void vertex() { vc = CUSTOM0.rgb; vm = CUSTOM1.xyz; vp = VERTEX; vno = NORMAL; }
float rise(vec2 q, float k, float lod) { return textureLod(g_noise, q * k, lod).r * 0.6 + textureLod(g_noise, q.yx * k * 2.3 + 0.37, lod).g * 0.4; }
void fragment() {
	vec3 c = vc, n = normalize(vno), P = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz * U; float gloss = vm.x, sort = vm.z; vec3 v = normalize(-VERTEX);
	if (sort > 0.2 && sort < 1.5) { vec3 a = abs(n), T = vec3(1.0, 0.0, 0.0), B = vec3(0.0, 0.0, 1.0); vec2 q = vp.xz; if (a.x > a.y && a.x > a.z) { q = vp.zy; T = vec3(0.0, 0.0, 1.0); B = vec3(0.0, 1.0, 0.0); } else if (a.z > a.y) { q = vp.xy; B = vec3(0.0, 1.0, 0.0); }
		float fade = 1.0 - smoothstep(20.0, 60.0, length(VERTEX) * U), k = sort > 0.8 ? 0.62 : 0.85, px = length(VERTEX) * U * 0.0011, lod = max(log2(px * 256.0 * k), 0.0), e = 0.02 + px, h = rise(q, k, lod); vec2 g = vec2(rise(q + vec2(e, 0.0), k, lod), rise(q + vec2(0.0, e), k, lod)) - h; n = normalize(n - (T * g.x + B * g.y) / e * (sort > 0.8 ? 0.016 : 0.009) * fade); c *= 0.9 + 0.2 * h; gloss *= 0.8 + 0.4 * h;
		c = mix(c, vec3(0.10, 0.095, 0.085), 0.10 * smoothstep(0.5, 1.0, n.y) * textureLod(g_noise, q * 0.02, 0.0).r); }      // (and a wee bit of dust on what looks up)
	NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(n, 0.0)).xyz); float nv = clamp(dot(NORMAL, v), 0.0, 1.0), sh = min(gloss, 1.0) * 0.8, fr = (0.04 + 0.96 * pow(1.0 - nv, 5.0)) * gloss; vec3 r = normalize((INV_VIEW_MATRIX * vec4(reflect(-v, NORMAL), 0.0)).xyz);
	ALBEDO = c * (1.0 - 0.7 * vm.y); EMISSION = vec3(0.0); if (sort > 2.5) EMISSION = c * (0.6 + 1.1 * g_night);
	LIT
	// (a mirror: what's behind him, the back window and the dark round it)
	if (sort > 1.5 && sort < 2.5) { ALBEDO = vec3(0.0); vec2 q = abs(vec2(vp.z + 6.2, vp.y - 2.72)) / vec2(1.72, 0.46); float win = smoothstep(1.04, 0.98, pow(pow(q.x, 5.0) + pow(q.y, 5.0), 0.2)); EMISSION = mix(vec3(0.02, 0.02, 0.022) * (g_sky + 0.05), car_sky(r, P, 0.0) * 0.75, win); }
	else if (gloss > 0.02) EMISSION += car_sky(r, P, clamp(1.1 - gloss * 0.6, 0.0, 0.9)) * (fr * 0.35 + c * vm.y * 0.75);
}
