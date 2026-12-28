shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, ambient_light_disabled, shadows_disabled;
#include "light.gdshaderinc"
// Water thrown up (src/Ski.cs): a handful of drops at a time, drawn out the way they're going, coming apart as they get old. INSTANCE_CUSTOM: which one, how old, how drawn out
varying float strong; varying flat vec3 info;
void vertex() { strong = COLOR.a; info = INSTANCE_CUSTOM.xyz; }
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p), k = info.y; vec2 q = vec2(UV.x * info.z, UV.y) * 0.42 + info.x * vec2(3.71, 7.13);
	float n = textureLod(g_noise, q, 0.0).b * 0.5 + textureLod(g_noise, q * 2.7 + 0.31, 0.0).b * 0.5, body = 1.0 - smoothstep(0.25, 1.0, r), cut = mix(0.36, 0.60, k) + 0.20 * r * r;
	float a = (smoothstep(cut, cut + 0.09, n) * body + body * body * 0.24 * (1.0 - k)) * strong; if (a < 0.006) discard;
	ALBEDO = vec3(0.86, 0.90, 0.91); ALPHA = min(a, 0.95); NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz * 0.9 + vec3(p.x, -p.y, 0.6)); LIT
}
