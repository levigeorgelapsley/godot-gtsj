shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, ambient_light_disabled, shadows_disabled;
#include "light.gdshaderinc"
// Smoke, dust and spray: a ragged ball turned to the eye, lit from above like anything else. INSTANCE_CUSTOM: which one, how old
varying vec4 col; varying flat vec2 info;
void vertex() { col = COLOR; info = INSTANCE_CUSTOM.xy; }
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p), n = textureLod(g_noise, UV * 0.17 + info.x * vec2(3.7, 7.1), 1.0).r * 0.65 + textureLod(g_noise, UV * 0.46 + info.x * vec2(1.3, 2.9), 0.0).r * 0.35; float a = smoothstep(1.0, 0.38, r + (n - 0.5) * 0.8) * col.a; if (a < 0.004) discard;
	ALBEDO = col.rgb * (0.7 + 0.6 * n); ALPHA = a; NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz * 0.8 + vec3(p.x, -p.y, 0.7)); LIT
}
