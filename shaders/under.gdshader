shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform;
// the soft dark on the ground under a person or a car
void vertex() { VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz * (1.0 - 0.004); }
void fragment() { vec2 q = abs(UV * 2.0 - 1.0); vec2 e = 1.0 - smoothstep(0.25, 1.0, q); ALBEDO = vec3(0.004, 0.005, 0.007); ALPHA = 0.62 * e.x * e.y; }
