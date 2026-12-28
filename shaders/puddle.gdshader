shader_type spatial;
render_mode skip_vertex_transform, blend_mix, depth_draw_never, cull_disabled, specular_disabled, ambient_light_disabled, shadows_disabled;
#include "light.gdshaderinc"
// what a blade leaves in the water when it comes out (Dip in src/Ski.cs): a swirl with a ring of froth, that spreads and goes. UV: across it, -1 to 1. UV2: how old, 0 to 1, and which one
uniform float lift = 0.006; varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz * U; VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz * (1.0 - lift); NORMAL = (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz; }
void fragment() {
	float r = length(UV), q = UV2.x, a = atan(UV.y, UV.x), n = textureLod(g_noise, wp.xz / 13.0, 0.0).b * 0.6 + textureLod(g_noise, wp.zx / 5.1, 0.0).b * 0.4, w = r * 7.0 - a + UV2.y * 6.0 - q * 5.0;
	float ring = smoothstep(0.22, 0.0, abs(r - 0.62 - 0.12 * n)), arm = smoothstep(0.35, 1.0, sin(w)) * smoothstep(0.75, 0.2, r), froth = max(ring * 0.8, arm) * (1.0 - q), white_ = smoothstep(0.0, 0.16, n - (0.72 - 0.42 * froth)) * min(1.0, froth * 2.0), dark = smoothstep(0.7, 0.1, r) * 0.38 * (1.0 - q);
	float A = max(white_ * 0.85, dark) * (1.0 - smoothstep(0.7, 1.0, q)) * smoothstep(1.0, 0.85, r); if (A < 0.004) discard;
	ALBEDO = mix(vec3(0.035, 0.060, 0.050), vec3(0.84, 0.87, 0.86), smoothstep(0.0, 0.5, white_)); ALPHA = A; NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); LIT
}
