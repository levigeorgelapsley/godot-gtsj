shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// the glow round a street lamp: always face on, and bigger the further off it is, as it seems to be at night
global uniform float g_night;
void vertex() { vec4 c = MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0); float d = -c.z; POSITION = PROJECTION_MATRIX * (c + vec4(VERTEX.xy * (1.5 + d * 0.012), 0.35, 0.0)); }
void fragment() { float r = length(UV - 0.5) * 2.0, a = max(0.0, 1.0 - r); ALBEDO = vec3(1.0, 0.62, 0.3) * (pow(a, 2.4) * 1.15 + smoothstep(0.16, 0.05, r) * 3.0) * smoothstep(0.35, 0.7, g_night); }
