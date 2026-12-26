shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, shadows_disabled;
// wires are a dot wide however far off they are: they thin out, or they'd be a black smear along every far road
global uniform vec4 g_far; varying float far;
void vertex() { far = length((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz) * 7.5; }
void fragment() { ALBEDO = vec3(0.016); ALPHA = 0.85 * (1.0 - smoothstep(350.0, g_far.z, far)); }
