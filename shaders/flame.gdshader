shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// A tongue of flame, licking up. INSTANCE_CUSTOM: which one, how strong, how wide for its height
global uniform float g_time; global uniform float g_night; global uniform sampler2D g_noise : filter_linear_mipmap, repeat_enable; varying flat vec4 info;
void vertex() { info = INSTANCE_CUSTOM; }
void fragment() {
	float y = 1.0 - UV.y, x = (UV.x - 0.5) * 2.0, t = g_time * 0.55 + info.x * 23.0; float n = textureLod(g_noise, vec2(UV.x * 0.10 + info.x * 5.3, y * 0.10 - t * 0.30), 1.0).r - 0.5, m = textureLod(g_noise, vec2(UV.x * 0.26 + info.x * 9.1, y * 0.20 - t * 0.62), 0.0).r - 0.5;
	x += n * 2.4 * y + m * 0.6 * y; float w = 0.85 * pow(1.0 - y, 0.75) * (0.55 + 0.45 * smoothstep(0.0, 0.22, y)), b = 1.0 - abs(x) / max(w, 0.02) + m * 1.5 * (0.3 + y) - y * 0.25, a = smoothstep(0.0, 0.42, b) * smoothstep(0.0, 0.20, y - 0.16 * x * x) * smoothstep(1.0, 0.8, y) * info.y;
	vec3 c = mix(vec3(1.5, 0.16, 0.012), vec3(3.0, 0.82, 0.08), smoothstep(0.12, 0.62, b)); c = mix(c, vec3(4.2, 2.2, 0.50), smoothstep(0.55, 1.05, b) * (1.0 - y * 0.8)); ALBEDO = c * a * (0.8 - 0.25 * g_night); ALPHA = a * 0.5;
}
