shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// and the glow round one that's lit: seen from a long way off, stronger by night
global uniform float g_night;
void vertex() { vec4 c = MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0); float d = -c.z; POSITION = PROJECTION_MATRIX * (c + vec4(VERTEX.xy * (0.9 + d * 0.011) * (0.75 + 0.5 * g_night), 0.6, 0.0)); }
void fragment() { float r = length(UV - 0.5) * 2.0, a = max(0.0, 1.0 - r); ALBEDO = (vec3(0.05, 0.2, 1.0) * pow(a, 2.2) * 0.9 + vec3(0.55, 0.75, 1.0) * smoothstep(0.22, 0.03, r) * 1.2) * (0.55 + 0.45 * g_night); }
